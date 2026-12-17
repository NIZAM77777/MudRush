using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Creates every material: terrain tops/sides per surface, prop materials matching the Blender
    /// material names (MR_*), water, sky and particle materials, and physics materials per surface.
    /// </summary>
    public static class MaterialGenerator
    {
        public const string TerrainFolder = "Assets/Materials/Terrain";
        public const string PropFolder = ModelImportProcessor.PropMaterialFolder;
        public const string FxFolder = "Assets/Materials/Effects";
        public const string PhysicsFolder = "Assets/Physics";

        private static readonly Dictionary<string, Color> PropColors = new Dictionary<string, Color>
        {
            { "MR_Body", new Color(0.90f, 0.35f, 0.05f) },
            { "MR_Accent", new Color(0.10f, 0.10f, 0.11f) },
            { "MR_Metal", new Color(0.55f, 0.57f, 0.60f) },
            { "MR_Chrome", new Color(0.80f, 0.82f, 0.85f) },
            { "MR_Dark", new Color(0.08f, 0.08f, 0.08f) },
            { "MR_Rubber", new Color(0.12f, 0.12f, 0.12f) },
            { "MR_Rider", new Color(0.20f, 0.40f, 0.90f) },
            { "MR_RiderDark", new Color(0.12f, 0.12f, 0.16f) },
            { "MR_Visor", new Color(0.15f, 0.25f, 0.35f) },
            { "MR_Light", new Color(1.0f, 0.95f, 0.70f) },
            { "MR_Rock", new Color(0.45f, 0.42f, 0.38f) },
            { "MR_RockDark", new Color(0.30f, 0.28f, 0.26f) },
            { "MR_SandRock", new Color(0.78f, 0.60f, 0.40f) },
            { "MR_Wood", new Color(0.52f, 0.34f, 0.18f) },
            { "MR_WoodDark", new Color(0.36f, 0.22f, 0.10f) },
            { "MR_Bark", new Color(0.35f, 0.24f, 0.14f) },
            { "MR_LeafDark", new Color(0.12f, 0.35f, 0.14f) },
            { "MR_Leaf", new Color(0.20f, 0.50f, 0.18f) },
            { "MR_LeafLight", new Color(0.40f, 0.65f, 0.25f) },
            { "MR_Cactus", new Color(0.30f, 0.55f, 0.28f) },
            { "MR_Snow", new Color(0.95f, 0.97f, 1.0f) },
            { "MR_Gold", new Color(1.0f, 0.78f, 0.15f) },
            { "MR_GoldDark", new Color(0.80f, 0.55f, 0.05f) },
            { "MR_Flag", new Color(0.95f, 0.25f, 0.15f) },
            { "MR_FlagWhite", new Color(0.95f, 0.95f, 0.95f) },
            { "MR_Banner", new Color(0.95f, 0.55f, 0.10f) },
            { "MR_Palm", new Color(0.25f, 0.55f, 0.20f) },
            { "MR_Danger", new Color(0.85f, 0.15f, 0.10f) },
        };

        private static readonly Dictionary<string, (float smooth, float metal)> PropSurface = new Dictionary<string, (float, float)>
        {
            { "MR_Chrome", (0.85f, 0.9f) }, { "MR_Metal", (0.6f, 0.7f) }, { "MR_Body", (0.55f, 0.1f) }, { "MR_Visor", (0.9f, 0.3f) },
            { "MR_Gold", (0.75f, 0.8f) }, { "MR_GoldDark", (0.7f, 0.8f) }, { "MR_Light", (0.9f, 0f) }, { "MR_Rider", (0.4f, 0f) },
            { "MR_Snow", (0.35f, 0f) }, { "MR_Rubber", (0.25f, 0f) },
        };

        [MenuItem("MudRider/Generate/Materials")]
        public static void GenerateAll()
        {
            GenerateTerrainMaterials();
            GeneratePropMaterials();
            GenerateEffectMaterials();
            GeneratePhysicsMaterials();
            AssetDatabase.SaveAssets();
            EditorHelpers.Log("Materials generated.");
        }

        private static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureGenerator.TextureFolder}/{name}.png");

        public static Material Terrain(string surfaceName, bool side = false)
        {
            string path = $"{TerrainFolder}/{(side ? "Side_" : "Top_")}{surfaceName}.mat";
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        public static void GenerateTerrainMaterials()
        {
            foreach (var style in TextureGenerator.SurfaceStyles)
            {
                var tex = Tex("Surface_" + style.name);
                var top = EditorHelpers.LoadOrCreateMaterial($"{TerrainFolder}/Top_{style.name}.mat", EditorHelpers.UrpLit);
                top.SetTexture("_BaseMap", tex);
                top.SetColor("_BaseColor", Color.white);
                top.SetFloat("_Smoothness", style.name == "Ice" ? 0.85f : (style.name == "Water" ? 0.9f : (style.name == "Mud" ? 0.45f : 0.12f)));
                top.SetFloat("_Metallic", 0f);
                top.SetTextureScale("_BaseMap", new Vector2(0.35f, 0.35f));
                top.enableInstancing = true;

                var sideTex = Tex(style.name == "Snow" || style.name == "Ice" ? "Surface_FrozenDirt" : (style.name == "Sand" || style.name == "DesertRock" ? "Surface_DesertRock" : "Surface_Dirt"));
                var side = EditorHelpers.LoadOrCreateMaterial($"{TerrainFolder}/Side_{style.name}.mat", EditorHelpers.UrpLit);
                side.SetTexture("_BaseMap", sideTex);
                side.SetColor("_BaseColor", new Color(0.75f, 0.72f, 0.70f));
                side.SetFloat("_Smoothness", 0.08f);
                side.SetTextureScale("_BaseMap", new Vector2(0.25f, 0.25f));
                side.enableInstancing = true;
            }

            // Water: transparent unlit tinted with ripple mask, slightly see-through.
            var water = EditorHelpers.LoadOrCreateMaterial($"{TerrainFolder}/Water_Surface.mat", EditorHelpers.UrpLit);
            water.SetTexture("_BaseMap", Tex("Water_Ripples"));
            water.SetColor("_BaseColor", new Color(0.18f, 0.45f, 0.60f, 0.78f));
            water.SetFloat("_Smoothness", 0.95f);
            water.SetTextureScale("_BaseMap", new Vector2(0.4f, 0.4f));
            EditorHelpers.MakeTransparent(water);

            var swamp = EditorHelpers.LoadOrCreateMaterial($"{TerrainFolder}/Water_Swamp.mat", EditorHelpers.UrpLit);
            swamp.SetTexture("_BaseMap", Tex("Water_Ripples"));
            swamp.SetColor("_BaseColor", new Color(0.25f, 0.38f, 0.22f, 0.85f));
            swamp.SetFloat("_Smoothness", 0.8f);
            swamp.SetTextureScale("_BaseMap", new Vector2(0.4f, 0.4f));
            EditorHelpers.MakeTransparent(swamp);

            var icy = EditorHelpers.LoadOrCreateMaterial($"{TerrainFolder}/Water_Icy.mat", EditorHelpers.UrpLit);
            icy.SetTexture("_BaseMap", Tex("Water_Ripples"));
            icy.SetColor("_BaseColor", new Color(0.45f, 0.65f, 0.85f, 0.8f));
            icy.SetFloat("_Smoothness", 0.95f);
            EditorHelpers.MakeTransparent(icy);
        }

        public static void GeneratePropMaterials()
        {
            foreach (var kv in PropColors)
            {
                var mat = EditorHelpers.LoadOrCreateMaterial($"{PropFolder}/{kv.Key}.mat", EditorHelpers.UrpLit);
                mat.SetColor("_BaseColor", kv.Value);
                mat.color = kv.Value;
                (float smooth, float metal) s = PropSurface.TryGetValue(kv.Key, out var v) ? v : (0.2f, 0f);
                mat.SetFloat("_Smoothness", s.smooth);
                mat.SetFloat("_Metallic", s.metal);
                mat.enableInstancing = true;
                if (kv.Key == "MR_Light")
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.6f) * 1.5f);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                if (kv.Key == "MR_Visor")
                {
                    mat.SetColor("_BaseColor", new Color(0.15f, 0.25f, 0.35f, 0.9f));
                }
            }
        }

        public static void GenerateEffectMaterials()
        {
            var shader = EditorHelpers.UrpParticle;
            Make("Particle_Soft", Tex("Particle_Soft"), shader);
            Make("Particle_Splat", Tex("Particle_Splat"), shader);
            Make("Particle_Streak", Tex("Particle_Streak"), shader);
            // Additive variant for sparkles.
            var add = Make("Particle_Additive", Tex("Particle_Soft"), shader);
            add.SetFloat("_Blend", 1f);
            add.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            add.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            add.EnableKeyword("_ALPHAPREMULTIPLY_ON");

            // Flat unlit used by sky/ridge fallbacks.
            var unlit = EditorHelpers.LoadOrCreateMaterial($"{FxFolder}/Unlit_White.mat", EditorHelpers.UrpUnlit);
            unlit.SetColor("_BaseColor", Color.white);
        }

        private static Material Make(string name, Texture2D tex, Shader shader)
        {
            var mat = EditorHelpers.LoadOrCreateMaterial($"{FxFolder}/{name}.mat", shader);
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetOverrideTag("RenderType", "Transparent");
            // Soft particles off for mobile.
            mat.DisableKeyword("_SOFTPARTICLES_ON");
            return mat;
        }

        public struct PhysicsSpec { public string name; public float friction; public float bounce; }

        public static readonly PhysicsSpec[] PhysicsSpecs =
        {
            new PhysicsSpec { name = "Dirt", friction = 1.0f, bounce = 0.02f },
            new PhysicsSpec { name = "Mud", friction = 0.7f, bounce = 0.0f },
            new PhysicsSpec { name = "Sand", friction = 0.8f, bounce = 0.0f },
            new PhysicsSpec { name = "Rock", friction = 1.05f, bounce = 0.08f },
            new PhysicsSpec { name = "Ice", friction = 0.15f, bounce = 0.02f },
            new PhysicsSpec { name = "Water", friction = 0.4f, bounce = 0.0f },
            new PhysicsSpec { name = "Wood", friction = 0.9f, bounce = 0.1f },
            new PhysicsSpec { name = "Snow", friction = 0.55f, bounce = 0.0f },
            new PhysicsSpec { name = "Grass", friction = 0.95f, bounce = 0.02f },
            new PhysicsSpec { name = "Wheel", friction = 1.0f, bounce = 0.0f },
            new PhysicsSpec { name = "Chassis", friction = 0.5f, bounce = 0.05f },
        };

        public static void GeneratePhysicsMaterials()
        {
            EditorHelpers.EnsureFolder(PhysicsFolder);
            foreach (var spec in PhysicsSpecs)
            {
                string path = $"{PhysicsFolder}/PM_{spec.name}.physicsMaterial2D";
                var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
                if (mat == null)
                {
                    mat = new PhysicsMaterial2D(spec.name);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.friction = spec.friction;
                mat.bounciness = spec.bounce;
                EditorUtility.SetDirty(mat);
            }
        }

        public static PhysicsMaterial2D Physics(string name) => AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>($"{PhysicsFolder}/PM_{name}.physicsMaterial2D");
        public static Material Prop(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{PropFolder}/{name}.mat");
        public static Material Effect(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{FxFolder}/{name}.mat");
    }
}
