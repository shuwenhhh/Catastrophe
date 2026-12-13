using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class NaturalJumpSetup
{
    public const string Folder = "Assets/Art/SmoothKitten3D/NaturalJump";
    public const string Output = "Validation/NaturalJump";
    public const string Prefab = "Assets/Resources/SmoothKitten3D/SmoothKitten3D.prefab";
    public const string ClipPath = Folder + "/Cat_Jump_Natural_A.anim";

    static NaturalJumpSetup() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (bool highTuck in new[] { false, true })
        {
            string output = highTuck ? "Validation/HighTuckJump" : Output;
            if (!File.Exists(output + "/install.request")) continue;
            File.Delete(output + "/install.request");
            try { Install(highTuck); File.WriteAllText(output + "/install.txt", "PASS installed and previewed " + (highTuck ? "high tuck B\n" : "natural step-up A\n")); }
            catch (Exception e) { File.WriteAllText(output + "/install.txt", "FAIL " + e); Debug.LogException(e); }
        }
    }

    [MenuItem("Catastrophe/Jump/Install Natural Step Up A")]
    public static void Install() => Install(false);

    [MenuItem("Catastrophe/Jump/Install High Tuck B")]
    public static void InstallHighTuck() => Install(true);

    static void Install(bool highTuck)
    {
        string variant = highTuck ? "HighTuckJump" : "NaturalJump";
        string clipName = highTuck ? "Cat_Jump_HighTuck_B" : "Cat_Jump_Natural_A";
        string Folder = "Assets/Art/SmoothKitten3D/" + variant;
        string Output = "Validation/" + variant;
        string ClipPath = Folder + "/" + clipName + ".anim";
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Exit Play before installing.");
        Directory.CreateDirectory(Output);
        string backup = "../ArtSource/" + variant + "Backup";
        Directory.CreateDirectory(backup);
        if (!File.Exists(backup + "/SmoothKitten3D.prefab")) File.Copy(Prefab, backup + "/SmoothKitten3D.prefab");
        string model = Folder + "/" + variant + "Kitten.fbx";
        string motion = Folder + "/" + variant + "Animation.fbx";
        foreach (string path in new[] { model, motion })
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = path == motion;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            if (path == motion)
            {
                var definitions = importer.defaultClipAnimations;
                foreach (var c in definitions)
                {
                    c.loopTime = c.loopPose = false;
                    c.keepOriginalPositionY = c.keepOriginalPositionXZ = c.keepOriginalOrientation = true;
                    c.lockRootHeightY = c.lockRootPositionXZ = c.lockRootRotation = true;
                }
                importer.clipAnimations = definitions;
            }
            importer.SaveAndReimport();
        }
        var source = AssetDatabase.LoadAllAssetsAtPath(motion).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var old = root.transform.Find("Rigged Model");
            var oldAnimator = old.GetComponentInChildren<Animator>();
            var materials = old.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials;
            var prior = oldAnimator.runtimeAnimatorController;
            var previousOverrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            if (prior is AnimatorOverrideController priorOverrides) priorOverrides.GetOverrides(previousOverrides);
            var originalController = prior is AnimatorOverrideController oc ? oc.runtimeAnimatorController : prior;
            string controllerPath = Folder + "/" + variant + ".controller";
            if (!File.Exists(controllerPath)) AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(originalController), controllerPath);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            var jump = controller.layers[0].stateMachine.states.First(s => s.state.name == "Jump").state;
            jump.timeParameter = "JumpPhase"; jump.timeParameterActive = true;
            foreach (var t in jump.transitions) t.duration = .08f;
            foreach (var t in controller.layers[0].stateMachine.anyStateTransitions)
                if (t.destinationState == jump) t.duration = .025f;

            var next = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model), root.scene);
            next.name = "Rigged Model"; next.transform.SetParent(root.transform, false);
            next.transform.localPosition = old.localPosition;
            next.transform.localRotation = old.localRotation;
            next.transform.localScale = old.localScale;
            var animator = next.GetComponent<Animator>();
            if (!animator) animator = next.AddComponent<Animator>();
            foreach (var skin in next.GetComponentsInChildren<SkinnedMeshRenderer>())
            { skin.sharedMaterials = materials; skin.updateWhenOffscreen = true; }
            var brows = old.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "White eyebrow dots");
            if (brows) brows.SetParent(next.GetComponentsInChildren<Transform>().First(t => t.name == "Head"), false);

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (!clip) { clip = Object.Instantiate(source); AssetDatabase.CreateAsset(clip, ClipPath); }
            else EditorUtility.CopySerialized(source, clip);
            clip.name = clipName; clip.ClearCurves();
            var rootBone = next.GetComponentsInChildren<Transform>().First(t => t.name == "Root");
            string prefix = AnimationUtility.CalculateTransformPath(rootBone.parent, animator.transform);
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                var mapped = binding;
                mapped.path = string.IsNullOrEmpty(binding.path) ? prefix : string.IsNullOrEmpty(prefix) ? binding.path : prefix + "/" + binding.path;
                if (!string.IsNullOrEmpty(mapped.path) && !animator.transform.Find(mapped.path))
                    throw new Exception("Unbound animation path: " + mapped.path);
                AnimationUtility.SetEditorCurve(clip, mapped, AnimationUtility.GetEditorCurve(source, binding));
            }
            clip.EnsureQuaternionContinuity();
            var overrides = new AnimatorOverrideController(controller) { name = variant };
            foreach (var pair in previousOverrides)
                if (pair.Key != jump.motion) overrides[pair.Key] = pair.Value;
            overrides[(AnimationClip)jump.motion] = clip;
            string overridesPath = Folder + "/" + variant + ".overrideController";
            var saved = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridesPath);
            if (saved) { EditorUtility.CopySerialized(overrides, saved); Object.DestroyImmediate(overrides); overrides = saved; }
            else AssetDatabase.CreateAsset(overrides, overridesPath);
            animator.runtimeAnimatorController = overrides; animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Object.DestroyImmediate(old.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            EditorUtility.SetDirty(clip); EditorUtility.SetDirty(controller); EditorUtility.SetDirty(overrides);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        Preview(highTuck);
    }

    [MenuItem("Catastrophe/Jump/Preview Natural Step Up A")]
    public static void Preview() => Preview(false);

    [MenuItem("Catastrophe/Jump/Preview High Tuck B")]
    public static void PreviewHighTuck() => Preview(true);

    static void Preview(bool highTuck)
    {
        string Output = highTuck ? "Validation/HighTuckJump" : NaturalJumpSetup.Output;
        string ClipPath = highTuck ? "Assets/Art/SmoothKitten3D/HighTuckJump/Cat_Jump_HighTuck_B.anim" : NaturalJumpSetup.ClipPath;
        Directory.CreateDirectory(Output);
        var cat = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
        cat.hideFlags = HideFlags.HideAndDontSave; cat.transform.position = Vector3.one * 200;
        var anim = cat.GetComponentInChildren<Animator>(); anim.enabled = false;
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        var skin = cat.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = new Mesh(); var frozen = new GameObject("Natural jump pose");
        frozen.transform.SetParent(skin.transform, false); frozen.AddComponent<MeshFilter>().sharedMesh = mesh;
        frozen.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
        foreach (var t in cat.GetComponentsInChildren<Transform>()) t.gameObject.layer = 31;
        var cameraGO = new GameObject("Natural jump preview camera"); var cam = cameraGO.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = .57f; cam.cullingMask = 1 << 31;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.88f,.85f,.77f);
        var lightGO = new GameObject("Natural jump preview key"); var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.2f; light.cullingMask = 1 << 31;
        light.transform.rotation = Quaternion.Euler(35,-35,0);
        float[] phases = {0,.12f,.24f,.48f,.66f,.78f,.90f,1};
        var atlas = new Texture2D(2400,600,TextureFormat.RGB24,false);
        var lines = new List<string>(); var allBones = cat.GetComponentsInChildren<Transform>();
        Vector3[] neutral = null; float deformation = 0;
        try
        {
            for (int i=0;i<phases.Length;i++)
            {
                clip.SampleAnimation(anim.gameObject,clip.length*phases[i]); skin.BakeMesh(mesh); skin.enabled=false;
                if (i==0) neutral=mesh.vertices;
                else deformation=Mathf.Max(deformation,mesh.vertices.Zip(neutral,(a,b)=>Vector3.Distance(a,b)).Max());
                for (int view=0;view<2;view++)
                {
                    var center=cat.transform.position+new Vector3(0,-.05f,0);
                    cam.transform.position=center+(view==0?new Vector3(2,.03f,.12f):new Vector3(1.4f,.18f,1.5f));
                    cam.transform.LookAt(center);
                    var tex=Render(cam,600,600);
                    File.WriteAllBytes(Output+$"/pose-{i}-{view}.png",tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    var small=Render(cam,300,300);atlas.SetPixels(i*300,(1-view)*300,300,300,small.GetPixels());Object.DestroyImmediate(small);
                }
                lines.Add($"phase={phases[i]:F2} "+string.Join(" ",new[]{"Front_R_Paw","Front_L_Paw","Back_R_Paw","Back_L_Paw"}.Select(n=>n+"="+(allBones.First(t=>t.name==n).position-cat.transform.position).ToString("F4"))));
            }
            atlas.Apply();File.WriteAllBytes(Output+"/jump-phases.png",atlas.EncodeToPNG());
            if (deformation<.07f) throw new Exception("Insufficient actual mesh deformation: "+deformation);
            float neutralError=mesh.vertices.Zip(neutral,(a,b)=>Vector3.Distance(a,b)).Max();
            if (neutralError>.001f) throw new Exception("Clip endpoints do not match: "+neutralError);
            lines.Add($"PASS runtime skin deformation={deformation:F5}, endpoint error={neutralError:F6}; eight side/three-quarter poses; rootMotion={anim.applyRootMotion}");
            File.WriteAllLines(Output+"/poses.txt",lines);
        }
        finally { foreach(var obj in new Object[]{cat,cameraGO,lightGO,mesh,atlas})Object.DestroyImmediate(obj); }
    }

    public static Texture2D Render(Camera camera,int width,int height)
    {
        var rt=RenderTexture.GetTemporary(width,height,24);var previous=RenderTexture.active;var priorTarget=camera.targetTexture;
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        try { camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();return tex; }
        finally { camera.targetTexture=priorTarget;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt); }
    }
}
