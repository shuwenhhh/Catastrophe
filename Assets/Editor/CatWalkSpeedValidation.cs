using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CatWalkSpeedValidation
{
    static double ready;
    static CatWalkSpeedValidation()
    {
        EditorApplication.playModeStateChanged += s => {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("CheckCatWalkSpeed", false)) return;
            SessionState.SetBool("CheckCatWalkSpeed", false);
            ready = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += Check;
        };
    }
    [MenuItem("Catastrophe/Verify Cat Walk Speed")]
    static void Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before validation.");
        SessionState.SetBool("CheckCatWalkSpeed", true);
        EditorApplication.isPlaying = true;
    }
    static void Check()
    {
        if (EditorApplication.timeSinceStartup < ready) return;
        EditorApplication.update -= Check;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(CatController);
        try
        {
            var cat = UnityEngine.Object.FindFirstObjectByType<CatController>();
            if (!cat) throw new Exception("No runtime cat");
            float speed = (float)type.GetField("moveSpeed", flags).GetValue(cat);
            float jump = (float)type.GetField("jumpMoveSpeed", flags).GetValue(cat);
            var animator = cat.GetComponentInChildren<Animator>();
            float expectedWalk = .23f / .64f * Mathf.Abs(animator.transform.lossyScale.x) * 2.9f;
            var walk = Array.Find(animator.runtimeAnimatorController.animationClips, c => c && c.name.EndsWith("Cat_Walk"));
            if (!walk || !AssetDatabase.GetAssetPath(walk).EndsWith("/RoomierWalk.fbx") || !walk.isLooping)
                throw new Exception("The runtime cat is missing its looping wider walk");
            var paw = Array.Find(animator.GetComponentsInChildren<Transform>(), t => t.name == "Front_R_Paw");
            walk.SampleAnimation(animator.gameObject, 0f);
            Vector3 start = animator.transform.InverseTransformPoint(paw.position);
            walk.SampleAnimation(animator.gameObject, walk.length * .60f);
            Vector3 end = animator.transform.InverseTransformPoint(paw.position);
            float plantedTravel = Mathf.Abs(end.z - start.z);
            if (Mathf.Abs(plantedTravel - .23f * .60f / .64f) > .01f || Mathf.Abs(end.y - start.y) > .008f)
                throw new Exception($"Unexpected planted paw motion {end - start}");
            if (Mathf.Abs(speed - expectedWalk) > .002f || Mathf.Abs(jump - 1.8f) > .0001f) throw new Exception($"Unexpected stride-derived runtime speed: walk={speed:F3}, jump={jump:F3}");
            // Disposable Play state only: exercise the real movement method in open space.
            var rb = cat.GetComponent<Rigidbody>(); rb.position = new Vector3(0, 5, 0);
            rb.rotation = Quaternion.LookRotation(Vector3.right);
            cat.transform.SetPositionAndRotation(rb.position, rb.rotation);
            Physics.SyncTransforms();
            var direction = type.GetField("moveDirection", flags);
            var tick = type.GetMethod("FixedUpdate", flags);
            direction.SetValue(cat, Vector3.right); tick.Invoke(cat, null);
            float moving = rb.linearVelocity.x;
            direction.SetValue(cat, Vector3.zero); tick.Invoke(cat, null);
            float stopped = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up).magnitude;
            if (Mathf.Abs(moving - expectedWalk) > .002f || stopped > .001f) throw new Exception("Move/stop mismatch");
            Directory.CreateDirectory("Validation");
            File.WriteAllText("Validation/CatWalkSpeed.txt", $"PASS runtime {cat.name}: sampled planted paw travel={plantedTravel:F3} over 60% cycle, cadence=2.9 cycles/s; derived moveSpeed={speed:F3}, actual horizontal velocity={moving:F3}, stopped={stopped:F3}, jumpMoveSpeed={jump:F2}.\n");
        }
        catch (Exception e) { Debug.LogException(e); File.WriteAllText("Validation/CatWalkSpeed.txt", "FAIL " + e); }
        finally { EditorApplication.isPlaying = false; }
    }
}
