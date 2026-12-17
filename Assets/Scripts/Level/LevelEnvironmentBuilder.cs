using MudRider.CameraSystem;
using MudRider.Terrain;
using MudRider.World;
using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// Builds the per-world atmosphere at runtime: sun, fog, ambient, a gradient sky and layered
    /// parallax silhouettes. Uses flat-colour unlit materials so it costs almost nothing on mobile.
    /// </summary>
    public static class LevelEnvironmentBuilder
    {
        public static ParallaxController Build(WorldData world, Camera camera, Transform parent, float trackMinX, float trackMaxX, float groundMinY, float groundMaxY)
        {
            var root = new GameObject("Environment").transform;
            root.SetParent(parent, false);

            BuildLighting(world, root);
            var parallax = root.gameObject.AddComponent<ParallaxController>();
            parallax.Initialize(camera.transform);

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = world != null ? world.skyBottomColor : new Color(0.7f, 0.8f, 0.9f);

            BuildSky(world, root, parallax);
            BuildRidges(world, root, parallax, groundMinY, groundMaxY);
            return parallax;
        }

        private static void BuildLighting(WorldData world, Transform root)
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = world != null ? world.sunColor : Color.white;
            sun.intensity = world != null ? world.sunIntensity : 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sunGo.transform.rotation = Quaternion.Euler(world != null ? world.sunRotation : new Vector3(45f, -35f, 0f));

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = world != null ? world.ambientColor : new Color(0.5f, 0.55f, 0.6f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = world != null ? world.fogColor : new Color(0.6f, 0.7f, 0.75f);
            RenderSettings.fogStartDistance = world != null ? world.fogStart : 25f;
            RenderSettings.fogEndDistance = world != null ? world.fogEnd : 90f;
        }

        private static Material MakeUnlit(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            return mat;
        }

        private static void BuildSky(WorldData world, Transform root, ParallaxController parallax)
        {
            Color top = world != null ? world.skyTopColor : new Color(0.35f, 0.55f, 0.8f);
            Color bottom = world != null ? world.skyBottomColor : new Color(0.75f, 0.85f, 0.9f);

            var skyGo = new GameObject("Sky");
            skyGo.transform.SetParent(root, false);
            var filter = skyGo.AddComponent<MeshFilter>();
            var mesh = new Mesh { name = "SkyGradient" };
            float w = 220f;
            float h = 120f;
            mesh.vertices = new[]
            {
                new Vector3(-w, -h * 0.35f, 0f), new Vector3(w, -h * 0.35f, 0f),
                new Vector3(w, h, 0f), new Vector3(-w, h, 0f)
            };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            filter.sharedMesh = mesh;

            var renderer = skyGo.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var mat = MakeUnlit(Color.white);
            mat.SetTexture("_BaseMap", MakeGradient(bottom, top));
            mat.mainTexture = mat.GetTexture("_BaseMap");
            renderer.sharedMaterial = mat;
            skyGo.transform.position = new Vector3(0f, 10f, 95f);

            parallax.AddLayer(skyGo.transform, 0f, 0f, 10f, 0.1f, null);
        }

        private static Texture2D MakeGradient(Color bottom, Color top)
        {
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
            {
                float t = Mathf.Pow(y / 63f, 0.8f);
                tex.SetPixel(0, y, Color.Lerp(bottom, top, t));
            }
            tex.Apply();
            return tex;
        }

        private static void BuildRidges(WorldData world, Transform root, ParallaxController parallax, float groundMinY, float groundMaxY)
        {
            Color fog = world != null ? world.fogColor : new Color(0.6f, 0.7f, 0.75f);
            Color primary = world != null ? world.primaryColor : new Color(0.25f, 0.4f, 0.2f);
            int seed = world != null ? world.id.GetHashCode() & 0xFFFF : 12;
            float baseY = groundMinY;

            // Far, mid, near silhouettes. Far layers are paler and move less.
            var layers = new[]
            {
                new { name = "RidgeFar", factor = 0.12f, z = 80f, height = 22f, amp = 14f, freq = 2.2f, color = Color.Lerp(primary, fog, 0.75f), width = 240f },
                new { name = "RidgeMid", factor = 0.3f, z = 55f, height = 12f, amp = 9f, freq = 3.6f, color = Color.Lerp(primary, fog, 0.5f), width = 180f },
                new { name = "RidgeNear", factor = 0.55f, z = 28f, height = 5f, amp = 5f, freq = 6f, color = Color.Lerp(primary, fog, 0.22f), width = 140f },
            };

            int index = 0;
            foreach (var l in layers)
            {
                var layerRoot = new GameObject(l.name).transform;
                layerRoot.SetParent(root, false);
                layerRoot.position = new Vector3(0f, baseY, l.z);

                var mesh = TerrainMeshBuilder.BuildRidge(l.width, l.height, l.amp, l.freq, seed + index * 7);
                var mat = MakeUnlit(l.color);
                var tiles = new Transform[3];
                for (int t = 0; t < 3; t++)
                {
                    var tile = new GameObject("Tile" + t);
                    tile.transform.SetParent(layerRoot, false);
                    tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = tile.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    tile.transform.localPosition = new Vector3((t - 1) * l.width - l.width * 0.5f, 0f, 0f);
                    tiles[t] = tile.transform;
                }

                parallax.AddLayer(layerRoot, l.factor, l.width, baseY - 2f + index * 1.5f, 0.35f, tiles);
                index++;
            }
        }
    }
}
