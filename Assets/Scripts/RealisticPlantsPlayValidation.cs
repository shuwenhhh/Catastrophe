#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Disposable runtime QA. It is never referenced by a scene or player build.
public sealed class RealisticPlantsPlayValidation : MonoBehaviour
{
    const string Folder = "Validation/RealisticPlants";
    string report;

    void Check(bool condition, string message)
    {
        File.AppendAllText(report, (condition ? "PASS " : "FAIL ") + message + "\n");
        if (!condition) throw new Exception(message);
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(Folder);
        report = Folder + "/play-validation.txt";
        File.WriteAllText(report, DateTime.UtcNow + "\n");
        Application.runInBackground = true;
        yield return new WaitForSecondsRealtime(2f);
        IEnumerator run = AllChecks();
        while (true)
        {
            bool more;
            object current = null;
            try { more = run.MoveNext(); if (more) current = run.Current; }
            catch (Exception ex)
            {
                File.AppendAllText(report, "FAIL " + ex + "\n");
                break;
            }
            if (!more) break;
            yield return current;
        }
        EditorApplication.isPlaying = false;
    }

    IEnumerator AllChecks()
    {
        GameFlowUI flow = Object.FindAnyObjectByType<GameFlowUI>();
        if (flow) flow.ResumeGame();
        IEnumerator window = TestPlant("Window green plant", 0);
        while (window.MoveNext()) yield return window.Current;
        IEnumerator shelf = TestPlant("Shelf Plant 02", 1);
        while (shelf.MoveNext()) yield return shelf.Current;
        Check(true, "Both refined plants passed runtime rendering, pushing, falling and scoring checks.");
    }

    IEnumerator TestPlant(string name, int index)
    {
        GameObject plant = GameObject.Find(name);
        Check(plant, name + " exists in runtime scene");
        Transform visual = plant.transform.Find("Refined Botanical Model");
        Check(visual && visual.GetComponent<MeshRenderer>().enabled, name + " refined renderer is active");
        Check(visual.GetComponent<MeshRenderer>().sharedMaterials.Length == 6,
            name + " keeps six authored surface materials");
        Check(plant.GetComponentsInChildren<Renderer>(true).Where(r => r.transform != visual).All(r => !r.enabled),
            name + " does not double-render the legacy model");

        Valuable item = plant.GetComponent<Valuable>();
        Rigidbody body = plant.GetComponent<Rigidbody>();
        Collider collider = plant.GetComponent<Collider>();
        Check(item && body && collider, name + " retains Valuable, Rigidbody and Collider");
        Bounds renderBounds = visual.GetComponent<Renderer>().bounds;
        Check(collider.bounds.Contains(renderBounds.center), name + " collider remains centred on new model");

        GameSaveStore.PropState original = item.CaptureSave();
        Vector3 fixture = new Vector3(26f + index * 3f, 1.03f, 26f);
        GameObject support = GameObject.CreatePrimitive(PrimitiveType.Cube);
        support.name = "Disposable plant support";
        support.transform.position = new Vector3(fixture.x, .98f, fixture.z);
        support.transform.localScale = new Vector3(2.5f, .1f, 2.5f);
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Disposable plant landing floor";
        floor.transform.position = new Vector3(fixture.x, -.05f, fixture.z);
        floor.transform.localScale = new Vector3(3f, .1f, 3f);

        body.isKinematic = true;
        Bounds cb = collider.bounds;
        plant.transform.position += fixture - new Vector3(cb.center.x, cb.min.y, cb.center.z);
        body.position = plant.transform.position;
        Physics.SyncTransforms();
        Vector3 start = body.position;
        bool accepted = item.TryNudge(Vector3.forward);
        float maxTravel = 0f;
        float stop = Time.realtimeSinceStartup + 1f;
        while (Time.realtimeSinceStartup < stop)
        {
            maxTravel = Mathf.Max(maxTravel, Vector3.ProjectOnPlane(body.position - start, Vector3.up).magnitude);
            yield return null;
        }
        Check(accepted && maxTravel > .035f, name + " still responds to a push; travel=" + maxTravel);
        Check(!item.IsDestroyed, name + " is not scored while sliding on its support");

        item.RestoreSave(original);
        body.isKinematic = true;
        plant.transform.position = new Vector3(fixture.x, 1.85f, fixture.z);
        body.position = plant.transform.position;
        body.rotation = Quaternion.Euler(18f, 0f, 12f);
        plant.transform.rotation = body.rotation;
        Object.Destroy(support);
        Physics.SyncTransforms();
        int receiptBefore = GameManager.I.Receipt.Count;
        float noiseBefore = NoiseManager.I.noise;
        item.ActivatePhysics();
        yield return new WaitForSecondsRealtime(3f);
        Check(body.position.y < 1.2f, name + " falls under gravity");
        Check(item.IsDestroyed, name + " impact is registered as broken");
        Check(GameManager.I.Receipt.Count == receiptBefore + 1, name + " is priced exactly once");
        Check(NoiseManager.I.noise > noiseBefore, name + " impact produces Noise");
        Object.Destroy(floor);
    }
}
#endif
