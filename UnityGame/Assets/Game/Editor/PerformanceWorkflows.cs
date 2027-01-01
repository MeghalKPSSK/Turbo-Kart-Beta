using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PMW.EditorTools
{
    public static class PerformanceWorkflows
    {
        [MenuItem("Tools/NEVER LIFT REBELS/Performance/Validate Bake Setup")]
        static void ValidateBakeSetup()
        {
            if (!InspectActiveScene(out var scene, out var occluders, out var occludees, out var areas, out var contributors, out var issue))
            {
                EditorUtility.DisplayDialog("Bake Setup", issue, "OK");
                return;
            }

            var runtimeNote = "Runtime-generated City/Island meshes are not present in an edit-time scene and cannot be included by these bake tools.";
            var summary = $"Scene: {scene.name}\nOccluders: {occluders}\nOccludees: {occludees}\nActive Occlusion Areas: {areas}\nStatic GI contributors: {contributors}\n\n{runtimeNote}";
            if (occluders == 0 || occludees == 0 || areas == 0 || contributors == 0)
                summary += "\n\nThe scene is not ready for both bake workflows. Add/configure authored static content and an Occlusion Area where appropriate.";
            EditorUtility.DisplayDialog("Bake Setup", summary, "OK");
            Debug.Log($"[performance] {summary}");
        }

        [MenuItem("Tools/NEVER LIFT REBELS/Performance/Bake Authored Scene Occlusion")]
        static void BakeOcclusion()
        {
            if (!InspectActiveScene(out var scene, out var occluders, out var occludees, out var areas, out _, out var issue))
            {
                EditorUtility.DisplayDialog("Occlusion Bake", issue, "OK");
                return;
            }
            if (StaticOcclusionCulling.isRunning)
            {
                EditorUtility.DisplayDialog("Occlusion Bake", "An occlusion bake is already running.", "OK");
                return;
            }
            if (occluders == 0 || occludees == 0 || areas == 0)
            {
                EditorUtility.DisplayDialog("Occlusion Bake", "Bake refused: the saved active scene needs enabled static occluders, static occludees, and an active Occlusion Area. This tool will not set static flags automatically.", "OK");
                return;
            }

            var message = $"Compute occlusion for saved scene '{scene.name}'?\n\nOnly authored objects already marked Occluder Static or Occludee Static are used. Runtime-generated world geometry is excluded.";
            if (!EditorUtility.DisplayDialog("Bake Occlusion", message, "Start Bake", "Cancel")) return;
            if (!StaticOcclusionCulling.Compute())
            {
                EditorUtility.DisplayDialog("Occlusion Bake", "Unity did not start the occlusion bake. Check the Occlusion Culling window and the scene's bake settings.", "OK");
                Debug.LogError($"[performance] Unity refused the occlusion bake for {scene.path}.");
                return;
            }
            Debug.Log($"[performance] Started authored-scene occlusion bake: {scene.path}");
        }

        [MenuItem("Tools/NEVER LIFT REBELS/Performance/Bake Authored Scene Lighting")]
        static void BakeLighting()
        {
            if (!InspectActiveScene(out var scene, out _, out _, out _, out var contributors, out var issue))
            {
                EditorUtility.DisplayDialog("Lighting Bake", issue, "OK");
                return;
            }
            if (Lightmapping.isRunning)
            {
                EditorUtility.DisplayDialog("Lighting Bake", "A lighting bake is already running.", "OK");
                return;
            }
            if (contributors == 0)
            {
                EditorUtility.DisplayDialog("Lighting Bake", "Bake refused: the saved active scene has no enabled renderers already marked Contribute GI. This tool will not set static flags automatically.", "OK");
                return;
            }

            var message = $"Bake lighting for saved scene '{scene.name}'?\n\nOnly authored objects already marked Contribute GI are included. Runtime-generated world geometry is excluded.";
            if (!EditorUtility.DisplayDialog("Bake Lighting", message, "Start Bake", "Cancel")) return;
            if (!Lightmapping.BakeAsync())
            {
                EditorUtility.DisplayDialog("Lighting Bake", "Unity did not start the bake. In Unity 6, use an On Demand lighting workflow and check the Lighting window settings.", "OK");
                Debug.LogError($"[performance] Unity refused the lighting bake for {scene.path}; verify the Lighting window is configured for On Demand baking.");
                return;
            }
            Debug.Log($"[performance] Started authored-scene lighting bake: {scene.path}");
        }

        [MenuItem("Tools/NEVER LIFT REBELS/Performance/Trim Sheet Workflow Notes")]
        static void ShowTrimSheetNotes()
        {
            EditorUtility.DisplayDialog(
                "Trim Sheet Authoring Notes",
                "Trim sheets require authored textures and UVs; this C# workflow does not generate either.\n\n" +
                "1. In a DCC tool, author a shared trim texture/material and unwrap compatible building surfaces into it.\n" +
                "2. Keep UV islands inside their intended trim bands with mip-safe padding; reserve unique UV space for labels and one-off details.\n" +
                "3. Keep lightmap UV2 separate from the trim UV0 and verify the material, mipmaps, normal map, and lighting on representative assets.\n" +
                "4. Compare texture memory and draw calls before consolidating materials. Do not merge unique materials when it changes appearance or batching behavior.\n\n" +
                "The current Unity project can assign/import authored assets, but making the texture and UV layouts requires Blender or another DCC tool.",
                "OK");
        }

        [MenuItem("Tools/NEVER LIFT REBELS/Performance/LOD and Pooling Notes")]
        static void ShowLodAndPoolingNotes()
        {
            EditorUtility.DisplayDialog(
                "LOD and Pooling Review",
                "Existing systems to keep using:\n" +
                "- Unity renderers already perform frustum culling; Traffic's separate camera test only gates spawn placement.\n" +
                "- Traffic pre-creates 52 cars and switches near/far representations; City trees use LODGroup; Island uses near/far terrain tiles and tree cards.\n" +
                "- City geometry is combined per generated region, so adding per-building LODs there requires changing the generator and validating the extra renderer cost.\n\n" +
                "Remaining authored-asset work:\n" +
                "- Add and tune LODGroups on authored vehicle/building/environment prefabs in Unity, then profile transition thresholds and culling.\n" +
                "- Police pursuit cars still use Instantiate/Destroy. Pooling is intentionally deferred until Vehicle, siren, hit callbacks, lights, and pursuit state have a verified full reset path.\n" +
                "- Runtime-generated Island/City objects cannot be included in edit-time occlusion or lightmap bakes.",
                "OK");
        }

        static bool InspectActiveScene(out Scene scene, out int occluders, out int occludees, out int areas, out int contributors, out string issue)
        {
            scene = SceneManager.GetActiveScene();
            occluders = 0;
            occludees = 0;
            areas = 0;
            contributors = 0;
            issue = null;

            if (EditorApplication.isPlayingOrWillChangePlaymode)
                issue = "Bake workflows are disabled during Play mode. Stop Play mode and open a saved authored scene.";
            else if (!scene.IsValid() || !scene.isLoaded || string.IsNullOrEmpty(scene.path))
                issue = "Open a saved authored scene before running a bake workflow.";
            else if (scene.isDirty)
                issue = "Save the active scene before baking. This tool never saves or changes scene content automatically.";
            if (issue != null) return false;

            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.gameObject.scene != scene) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                if ((flags & StaticEditorFlags.OccluderStatic) != 0) occluders++;
                if ((flags & StaticEditorFlags.OccludeeStatic) != 0) occludees++;
                if ((flags & StaticEditorFlags.ContributeGI) != 0) contributors++;
            }

            foreach (var area in UnityEngine.Object.FindObjectsByType<OcclusionArea>(FindObjectsSortMode.None))
            {
                if (!area || !area.gameObject.activeInHierarchy || area.gameObject.scene != scene) continue;
                var size = area.size;
                if (size.x > 0 && size.y > 0 && size.z > 0) areas++;
            }
            return true;
        }
    }

    public sealed class MeshQuantizationWindow : EditorWindow
    {
        Mesh source;
        float maximumAllowedError = .001f;

        [MenuItem("Tools/NEVER LIFT REBELS/Performance/Quantize Mesh Positions")]
        static void Open()
        {
            GetWindow<MeshQuantizationWindow>("Mesh Quantizer");
        }

        void OnGUI()
        {
            source = (Mesh)EditorGUILayout.ObjectField("Source Mesh", source, typeof(Mesh), false);
            maximumAllowedError = EditorGUILayout.FloatField("Max Local-Space Error", maximumAllowedError);
            EditorGUILayout.HelpBox(
                "Creates a separate asset with Float16 positions. Supports only Float32 position, normal, tangent, and UV0 data; rejects skinning, blend shapes, extra attributes, unreadable meshes, and layouts without a smaller vertex buffer. Review the result on a copy before assigning it.",
                MessageType.Info);

            using (new EditorGUI.DisabledScope(!source || maximumAllowedError < 0 || float.IsNaN(maximumAllowedError) || float.IsInfinity(maximumAllowedError)))
            {
                if (GUILayout.Button("Create Quantized Mesh Asset")) CreateAsset();
            }
        }

        void CreateAsset()
        {
            var path = EditorUtility.SaveFilePanelInProject("Save Quantized Mesh", source.name + "_HalfPosition", "asset", "Choose a separate mesh asset path.");
            if (string.IsNullOrEmpty(path)) return;

            Mesh copy = null;
            try
            {
                copy = MeshQuantization.CreateHalfPositionCopy(source, maximumAllowedError, out var info);
                AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(path));
                AssetDatabase.SaveAssets();
                EditorGUIUtility.PingObject(copy);
                EditorUtility.DisplayDialog(
                    "Mesh Quantized",
                    $"Created a separate mesh asset.\n\nVertices: {info.vertexCount:N0}\nVertex-buffer stride: {info.sourceBytesPerVertex} -> {info.quantizedBytesPerVertex} bytes/vertex\nEstimated vertex-buffer savings: {info.estimatedVertexBufferBytesSaved:N0} bytes\nMaximum position error: {info.maximumPositionError:G6} local units\n\nThis estimate excludes index buffers and asset overhead.",
                    "OK");
            }
            catch (ArgumentException exception)
            {
                EditorUtility.DisplayDialog("Mesh Not Quantized", exception.Message, "OK");
            }
            catch (InvalidOperationException exception)
            {
                EditorUtility.DisplayDialog("Mesh Not Quantized", exception.Message, "OK");
            }
            finally
            {
                if (copy && !AssetDatabase.Contains(copy)) DestroyImmediate(copy);
            }
        }
    }
}
