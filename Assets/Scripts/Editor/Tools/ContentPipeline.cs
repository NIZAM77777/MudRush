using System.IO;
using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// One-shot content pipeline. Runs every generator and builder in dependency order so a fresh
    /// clone of the repository can be rebuilt into a playable project with a single menu command.
    /// Each step is also exposed on its own for the agent-driven pipeline.
    /// </summary>
    public static class ContentPipeline
    {
        private const string TmpEssentials = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        [MenuItem("MudRider/Build/Generate All Content", priority = 0)]
        public static void GenerateAll()
        {
            Step1_ProjectAndTextures();
            Step2_MaterialsAndModels();
            Step3_AudioAndPrefabs();
            Step4_DataAndScenes();
            EditorHelpers.Log("All content generated.");
        }

        public static void Step1_ProjectAndTextures()
        {
            ProjectSetupTool.Apply();
            EnsureTmpEssentials();
            TextureGenerator.GenerateAll();
        }

        public static void Step2_MaterialsAndModels()
        {
            MaterialGenerator.GenerateAll();
            // Re-import models so the material remap picks up the generated materials.
            foreach (var folder in new[] { "Assets/Art/Bikes", "Assets/Art/Obstacles", "Assets/Art/Environments" })
            {
                if (!Directory.Exists(folder)) continue;
                foreach (var file in Directory.GetFiles(folder, "*.fbx"))
                {
                    AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                }
            }
            AssetDatabase.SaveAssets();
        }

        public static void Step3_AudioAndPrefabs()
        {
            AudioGenerator.GenerateAll();
            EffectPrefabBuilder.BuildAll();
            BikePrefabBuilder.BuildAll();
            PropPrefabBuilder.BuildAll();
        }

        public static void Step4_DataAndScenes()
        {
            LevelDataGenerator.GenerateAll();
            CatalogGenerator.GenerateAll();
            SceneBuilder.BuildAll();
            ProjectSetupTool.ApplySceneList();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void EnsureTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<Object>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null) return;
            if (!File.Exists(TmpEssentials))
            {
                Debug.LogWarning("[ContentPipeline] TMP essentials package not found at " + TmpEssentials);
                return;
            }
            AssetDatabase.ImportPackage(TmpEssentials, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EditorHelpers.Log("Imported TextMesh Pro essentials.");
        }

        /// <summary>Returns a short status string used by the agent to verify the pipeline output.</summary>
        public static string Status()
        {
            int levels = EditorHelpers.FindAssets<MudRider.Level.LevelData>("Assets/ScriptableObjects").Length;
            int prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }).Length;
            int materials = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" }).Length;
            int clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }).Length;
            int textures = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }).Length;
            int scenes = EditorBuildSettings.scenes.Length;
            bool catalog = AssetDatabase.LoadAssetAtPath<Object>("Assets/Resources/Config/GameCatalog.asset") != null;
            bool tmp = AssetDatabase.LoadAssetAtPath<Object>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null;
            return $"levels={levels} prefabs={prefabs} materials={materials} clips={clips} textures={textures} scenes={scenes} catalog={catalog} tmp={tmp}";
        }
    }
}
