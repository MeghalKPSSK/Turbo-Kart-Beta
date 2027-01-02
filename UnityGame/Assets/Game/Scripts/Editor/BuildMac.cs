using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

public static class BuildMac
{
    [MenuItem("NeverLift/Build Mac App")]
    public static void Build()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string log = Path.Combine(root, "build_result.txt");
        try
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            string scenePath = "Assets/Game/Boot.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            var gsObj = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset"); if (gsObj.Length > 0) { var so = new UnityEditor.SerializedObject(gsObj[0]); var arr = so.FindProperty("m_AlwaysIncludedShaders"); var sky = Shader.Find("Skybox/Panoramic"); bool has = false; for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sky) has = true; if (!has && sky) { arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sky; so.ApplyModifiedProperties(); } }
            // People, grass and the near trees are drawn in batches by materials made while the game runs: the build must keep the shader code for that.
            if (gsObj.Length > 0) { var keep = new SerializedObject(gsObj[0]); keep.FindProperty("m_InstancingStripping").intValue = 2; keep.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); Debug.Log("[BuildMac] instancing kept: " + keep.FindProperty("m_InstancingStripping").intValue); }
            AssetDatabase.ImportAsset("Assets/Game/NeverLiftRebelsIcon.png", ImportAssetOptions.ForceUpdate);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/NeverLiftRebelsIcon.png");
            if (icon) { var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application); var icons = new Texture2D[sizes.Length]; for (int i=0;i<sizes.Length;i++) icons[i]=icon; PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application); }
            PlayerSettings.gcIncremental = true; PlayerSettings.productName = "Never Lift Rebels";
            PlayerSettings.companyName = "Lunara Studios";
            string outDir = Path.Combine(root, "Builds");
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "Never Lift Rebels.app");
            var opts = new BuildPlayerOptions {
                scenes = new[] { scenePath },
                locationPathName = outPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.CompressWithLz4HC
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            File.WriteAllText(log, $"result={report.summary.result} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings} size={report.summary.totalSize} path={outPath} time={report.summary.totalTime}");
            Debug.Log("[BuildMac] " + File.ReadAllText(log));
        }
        catch (System.Exception e)
        {
            File.WriteAllText(log, "EXCEPTION " + e);
            Debug.LogError("[BuildMac] " + e);
        }
    }
}
