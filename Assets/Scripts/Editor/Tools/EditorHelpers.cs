using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Shared helpers for the content pipeline: folder creation, asset creation and setting private serialized fields.
    /// </summary>
    public static class EditorHelpers
    {
        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string name = Path.GetFileName(assetPath);
            if (string.IsNullOrEmpty(parent)) return;
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        public static void EnsureFolderOfFile(string assetPath)
        {
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        }

        /// <summary>Loads the asset at path or creates a new instance there. Existing assets are kept (so references survive).</summary>
        public static T LoadOrCreate<T>(string assetPath, Action<T> onCreate = null) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                EnsureFolderOfFile(assetPath);
                asset = ScriptableObject.CreateInstance<T>();
                onCreate?.Invoke(asset);
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            return asset;
        }

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogWarning($"[EditorHelpers] Field '{field}' not found on {target.GetType().Name}");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogWarning($"[EditorHelpers] Field '{field}' not found on {target.GetType().Name}"); return; }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogWarning($"[EditorHelpers] Field '{field}' not found on {target.GetType().Name}"); return; }
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, Color value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogWarning($"[EditorHelpers] Field '{field}' not found on {target.GetType().Name}"); return; }
            prop.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogWarning($"[EditorHelpers] Field '{field}' not found on {target.GetType().Name}"); return; }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static Shader UrpLit => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        public static Shader UrpUnlit => Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        public static Shader UrpParticle => Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? UrpUnlit;

        public static Material LoadOrCreateMaterial(string assetPath, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                EnsureFolderOfFile(assetPath);
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        public static void MakeTransparent(Material mat, bool premultiplied = false)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", premultiplied ? 1f : 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetOverrideTag("RenderType", "Transparent");
        }

        public static void SaveTexture(Texture2D tex, string assetPath, bool sprite, bool srgb = true, Vector4? border = null, bool repeat = true, bool mipmaps = true)
        {
            EnsureFolderOfFile(assetPath);
            string full = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), assetPath));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                importer.sRGBTexture = srgb;
                importer.alphaIsTransparency = sprite;
                importer.mipmapEnabled = mipmaps && !sprite;
                importer.wrapMode = repeat && !sprite ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = sprite ? 1 : 2;
                importer.maxTextureSize = Mathf.Max(tex.width, tex.height) > 512 ? 1024 : 512;
                importer.textureCompression = TextureImporterCompression.Compressed;
                if (sprite)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100f;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteBorder = border ?? Vector4.zero;
                    importer.SetTextureSettings(settings);
                }
                importer.SaveAndReimport();
            }
        }

        public static string[] FindAssets<T>(string folder) where T : Object
        {
            var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder });
            var paths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++) paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
            return paths;
        }

        public static void Log(string message)
        {
            Debug.Log("[MudRider Pipeline] " + message);
        }
    }
}
