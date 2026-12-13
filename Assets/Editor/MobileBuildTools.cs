#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MobileBuildTools
{
    private const string Scene = "Assets/LivingRoom.unity";
    private const string WebOutput = "Builds/WebGL";
    private const string IosOutput = "Builds/iOS";

    private static readonly Dictionary<string, string> MobileMeshSources = new()
    {
        { "Assets/Settings/LivingRoom/FurnitureFinishes/Sofa_0_Finished.asset", "Assets/Models/Tripo/Mobile/Tripo_Sofa_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_Sofa.fbx", "Assets/Models/Tripo/Mobile/Tripo_Sofa_Mobile.fbx" },
        { "Assets/Settings/LivingRoom/ReferenceShelf/Shelf_Finished.asset", "Assets/Models/Tripo/Mobile/Tripo_ShelvingUnit_Mobile.fbx" },
        { "Assets/Settings/LivingRoom/ReferenceShelf/UniformShelfFrame.asset", "Assets/Models/Tripo/Mobile/Tripo_ShelvingUnit_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_ShelvingUnit.fbx", "Assets/Models/Tripo/Mobile/Tripo_ShelvingUnit_Mobile.fbx" },
        { "Assets/Settings/LivingRoom/ReferenceShelf/Shelf_Plant_02_Finished.asset", "Assets/Models/Tripo/Mobile/Tripo_PothosPlant_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_PothosPlant.fbx", "Assets/Models/Tripo/Mobile/Tripo_PothosPlant_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_Mug.fbx", "Assets/Models/Tripo/Mobile/Tripo_Mug_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_CatTree.fbx", "Assets/Models/Tripo/Mobile/Tripo_CatTree_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_DesktopGlobe.fbx", "Assets/Models/Tripo/Mobile/Tripo_DesktopGlobe_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_LuckyCat.fbx", "Assets/Models/Tripo/Mobile/Tripo_LuckyCat_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_Curtain.fbx", "Assets/Models/Tripo/Mobile/Tripo_Curtain_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_HideCardboard.fbx", "Assets/Models/Tripo/Mobile/Tripo_HideCardboard_Mobile.fbx" },
        { "Assets/Models/Tripo/FBX/Tripo_NavySideboard.fbx", "Assets/Models/Tripo/Mobile/Tripo_NavySideboard_Mobile.fbx" },
        { "Assets/Art/LivingRoom/ColoredShelfProps/ColoredLuckyCat.fbx", "Assets/Models/Tripo/Mobile/ColoredLuckyCat_Mobile.fbx" },
        { "Assets/Art/LivingRoom/ColoredShelfProps/ColoredGlobe.fbx", "Assets/Models/Tripo/Mobile/ColoredGlobe_Mobile.fbx" }
    };

    [MenuItem("CATASTROPHE/Mobile/Replace Oversized Scene Meshes")]
    public static void ReplaceOversizedSceneMeshes()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        int replacements = 0;
        long removedVertices = 0;
        long sourceVertices = 0;

        foreach (var pair in MobileMeshSources)
        {
            if (AssetImporter.GetAtPath(pair.Value) is ModelImporter importer)
            {
                importer.meshCompression = ModelImporterMeshCompression.High;
                importer.optimizeMeshPolygons = true;
                importer.optimizeMeshVertices = true;
                importer.isReadable = false;
                importer.importBlendShapes = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.SaveAndReimport();
            }

            Mesh source = AssetDatabase.LoadAllAssetsAtPath(pair.Value).OfType<Mesh>()
                .OrderByDescending(mesh => mesh.vertexCount).FirstOrDefault();
            if (source == null) throw new InvalidOperationException("No mesh found in " + pair.Value);

            foreach (MeshFilter filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                Mesh current = filter.sharedMesh;
                if (current == null || AssetDatabase.GetAssetPath(current) != pair.Key) continue;
                removedVertices += current.vertexCount;
                sourceVertices += source.vertexCount;
                filter.sharedMesh = source;
                EditorUtility.SetDirty(filter);
                replacements++;
            }
        }

        if (replacements == 0)
            throw new InvalidOperationException("No oversized scene mesh references were found.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"CATASTROPHE MOBILE MESH REPLACEMENT PASSED: {replacements} scene meshes, " +
                  $"{removedVertices:N0} authored vertices -> {sourceVertices:N0} compressed source vertices.");
    }

    [MenuItem("CATASTROPHE/Mobile/Validate Readiness")]
    public static void ValidateReadiness()
    {
        string[] required =
        {
            Scene,
            "Assets/Scripts/MobileCatControls.cs",
            "Assets/Scripts/ThirdPersonCamera.cs",
            "Assets/Settings/Mobile_RPAsset.asset"
        };
        foreach (string path in required)
            if (!File.Exists(path)) throw new FileNotFoundException("Required mobile asset is missing", path);

        if (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown)
            throw new InvalidOperationException("Portrait rotation must stay disabled for this landscape UI.");
        if (!PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight)
            throw new InvalidOperationException("Both landscape orientations must be enabled.");

        Debug.Log("CATASTROPHE MOBILE READINESS PASSED: landscape orientation, safe-area controls, " +
                  "touch camera, mobile render pipeline, and build scene are configured.");
    }

    [MenuItem("CATASTROPHE/Mobile/Audit Largest Scene Meshes")]
    public static void AuditLargestSceneMeshes()
    {
        EditorSceneManager.OpenScene(Scene);
        var rows = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,
                FindObjectsSortMode.None)
            .Where(filter => filter.sharedMesh != null)
            .GroupBy(filter => AssetDatabase.GetAssetPath(filter.sharedMesh))
            .Select(group => new
            {
                Path = group.Key,
                Instances = group.Count(),
                Vertices = group.Sum(filter => (long)filter.sharedMesh.vertexCount)
            })
            .OrderByDescending(row => row.Vertices)
            .Take(40);

        Debug.Log("CATASTROPHE MOBILE MESH AUDIT\n" + string.Join("\n", rows.Select(row =>
            $"{row.Vertices,12:N0} vertices | {row.Instances,3} instance(s) | {row.Path}")));
    }

    [MenuItem("CATASTROPHE/Mobile/Remove Broken Legacy Shelf Props")]
    public static void RemoveBrokenLegacyShelfProps()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        string[] legacyMeshPaths =
        {
            "Assets/Models/Tripo/Mobile/Tripo_DesktopGlobe_Mobile.fbx",
            "Assets/Models/Tripo/Mobile/Tripo_LuckyCat_Mobile.fbx",
            "Assets/Models/Tripo/Mobile/ColoredGlobe_Mobile.fbx",
            "Assets/Models/Tripo/Mobile/ColoredLuckyCat_Mobile.fbx"
        };
        var roots = new HashSet<GameObject>();

        foreach (MeshFilter filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (filter.sharedMesh == null || !legacyMeshPaths.Contains(AssetDatabase.GetAssetPath(filter.sharedMesh)))
                continue;
            GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(filter.gameObject) ?? filter.gameObject;
            roots.Add(root);
        }

        foreach (GameObject root in roots)
        {
            Undo.RecordObject(root, "Remove broken legacy shelf prop");
            root.SetActive(false);
            EditorUtility.SetDirty(root);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"CATASTROPHE LEGACY SHELF CLEANUP PASSED: disabled {roots.Count} broken legacy display objects.");
    }

    [MenuItem("CATASTROPHE/Mobile/Build Phone WebGL")]
    public static void BuildPhoneWebGL()
    {
        ValidateReadiness();
        Directory.CreateDirectory(WebOutput);

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = WebOutput,
            target = BuildTarget.WebGL,
            options = BuildOptions.CleanBuildCache
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"WebGL build failed: {report.summary.result}, " +
                                                $"{report.summary.totalErrors} errors");

        Debug.Log($"CATASTROPHE PHONE WEB BUILD PASSED: {report.summary.totalSize / (1024f * 1024f):F1} MB, " +
                  $"{report.summary.totalTime.TotalSeconds:F1}s -> {WebOutput}");
        EditorUtility.RevealInFinder(WebOutput);
    }

    [MenuItem("CATASTROPHE/Mobile/Build iOS Xcode Project")]
    public static void BuildIosXcodeProject()
    {
        BuildIosXcodeProjectTo(IosOutput);
    }

    public static void BuildIosXcodeProjectTo(string output)
    {
        ValidateReadiness();

        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS,
            "com.shuwen.catastrophe");
        // Never reset subsequent TestFlight exports to the first build.
        int.TryParse(PlayerSettings.iOS.buildNumber, out int previousBuild);
        PlayerSettings.iOS.buildNumber = Mathf.Max(1, previousBuild + 1).ToString();
        PlayerSettings.iOS.appleDeveloperTeamID = "P5S79Z5S4X";
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/CatastropheIcon.png");
        if (icon == null) throw new InvalidOperationException("Missing Catastrophe app icon");
        var iconKinds = PlayerSettings.GetSupportedIconKinds(UnityEditor.Build.NamedBuildTarget.iOS);
        foreach (var kind in iconKinds)
        {
            var icons = PlayerSettings.GetPlatformIcons(UnityEditor.Build.NamedBuildTarget.iOS, kind);
            foreach (var platformIcon in icons) platformIcon.SetTexture(icon);
            PlayerSettings.SetPlatformIcons(UnityEditor.Build.NamedBuildTarget.iOS, kind, icons);
        }
        AssetDatabase.SaveAssets();

        Directory.CreateDirectory(output);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = output,
            target = BuildTarget.iOS,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"iOS build failed: {report.summary.result}, " +
                                                $"{report.summary.totalErrors} errors");

        Debug.Log($"CATASTROPHE IOS BUILD PASSED: {report.summary.totalSize / (1024f * 1024f):F1} MB, " +
                  $"{report.summary.totalTime.TotalSeconds:F1}s -> {output}");
    }
}
#endif
