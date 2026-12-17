using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Import settings for every FBX under Assets/Art: no animation or cameras, readable meshes
    /// (prop colliders are generated from them) and Blender material names remapped to the
    /// generated URP materials in Assets/Materials/Props.
    /// </summary>
    public class ModelImportProcessor : AssetPostprocessor
    {
        public const string PropMaterialFolder = "Assets/Materials/Props";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.isReadable = true;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.addCollider = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
            importer.bakeAxisConversion = true;
        }

        private Material OnAssignMaterialModel(Material material, Renderer renderer)
        {
            if (!assetPath.StartsWith("Assets/Art/")) return null;
            string path = $"{PropMaterialFolder}/{material.name}.mat";
            string fallbackPath = $"{PropMaterialFolder}/MR_Rock.mat";
            // Register the dependency so the import is re-run (and stays deterministic) when the materials appear.
            context.DependsOnSourceAsset(path);
            context.DependsOnSourceAsset(fallbackPath);
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            // Fall back to a generic prop material so nothing renders magenta before generation runs.
            return AssetDatabase.LoadAssetAtPath<Material>(fallbackPath);
        }
    }
}
