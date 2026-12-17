using System.Collections.Generic;
using MudRider.Level;
using MudRider.Terrain;
using MudRider.Utilities;
using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Builds prefabs for every obstacle and decoration model plus the coin, checkpoint and finish line.
    /// Obstacles receive 2D colliders derived from the mesh silhouette and an Obstacle component.
    /// </summary>
    public static class PropPrefabBuilder
    {
        public const string ObstacleFolder = "Assets/Prefabs/Obstacles";
        public const string TerrainFolder = "Assets/Prefabs/Terrain";
        public const string CollectibleFolder = "Assets/Prefabs/Collectibles";

        public enum ColliderKind { None, Hull, Circle, Box, Planks }

        public struct PropSpec
        {
            public string id;
            public string folder;    // Art subfolder
            public ColliderKind collider;
            public bool hazard;
            public SurfaceType surface;
            public bool dynamic;
            public float mass;
            public float scale;
        }

        public static readonly PropSpec[] Props =
        {
            // Rideable obstacles
            new PropSpec { id = "rock_small", folder = "Environments", collider = ColliderKind.Hull, surface = SurfaceType.Rock, scale = 1f },
            new PropSpec { id = "rock_medium", folder = "Environments", collider = ColliderKind.Hull, surface = SurfaceType.Rock, scale = 1f },
            new PropSpec { id = "rock_large", folder = "Environments", collider = ColliderKind.Hull, surface = SurfaceType.Rock, scale = 1f },
            new PropSpec { id = "rock_desert_small", folder = "Environments", collider = ColliderKind.Hull, surface = SurfaceType.Rock, scale = 1f },
            new PropSpec { id = "rock_desert_large", folder = "Environments", collider = ColliderKind.Hull, surface = SurfaceType.Rock, scale = 1f },
            new PropSpec { id = "rock_spiky", folder = "Obstacles", collider = ColliderKind.Hull, hazard = true, surface = SurfaceType.Rock, scale = 1f },
            new PropSpec { id = "log_small", folder = "Obstacles", collider = ColliderKind.Circle, surface = SurfaceType.Wood, dynamic = true, mass = 14f, scale = 1f },
            new PropSpec { id = "log_large", folder = "Obstacles", collider = ColliderKind.Circle, surface = SurfaceType.Wood, dynamic = true, mass = 32f, scale = 1f },
            new PropSpec { id = "ramp_small", folder = "Obstacles", collider = ColliderKind.Hull, surface = SurfaceType.Wood, scale = 1f },
            new PropSpec { id = "ramp_medium", folder = "Obstacles", collider = ColliderKind.Hull, surface = SurfaceType.Wood, scale = 1f },
            new PropSpec { id = "ramp_large", folder = "Obstacles", collider = ColliderKind.Hull, surface = SurfaceType.Wood, scale = 1f },
            new PropSpec { id = "bridge_segment", folder = "Obstacles", collider = ColliderKind.Planks, surface = SurfaceType.Wood, scale = 1f },
            new PropSpec { id = "bridge_post", folder = "Obstacles", collider = ColliderKind.None, surface = SurfaceType.Wood, scale = 1f },
            new PropSpec { id = "tire_stack", folder = "Obstacles", collider = ColliderKind.Box, surface = SurfaceType.Dirt, scale = 1f },
            new PropSpec { id = "barrel", folder = "Obstacles", collider = ColliderKind.Circle, surface = SurfaceType.Rock, dynamic = true, mass = 18f, scale = 1f },
            new PropSpec { id = "snow_rock", folder = "Environments", collider = ColliderKind.Hull, surface = SurfaceType.Snow, scale = 1f },
            // Decorations
            new PropSpec { id = "tree_pine", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "tree_pine_tall", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "tree_snow", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "tree_round", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "bush", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "cactus_tall", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "cactus_small", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "mesa_rock", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "mesa_rock_large", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "sign_arrow", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "palm_tree", folder = "Environments", collider = ColliderKind.None, scale = 1f },
            new PropSpec { id = "fern", folder = "Environments", collider = ColliderKind.None, scale = 1f },
        };

        [MenuItem("MudRider/Build/Prop Prefabs")]
        public static void BuildAll()
        {
            EditorHelpers.EnsureFolder(ObstacleFolder);
            EditorHelpers.EnsureFolder(TerrainFolder);
            EditorHelpers.EnsureFolder(CollectibleFolder);
            foreach (var spec in Props) BuildProp(spec);
            BuildCoin();
            BuildCheckpoint();
            BuildFinish();
            AssetDatabase.SaveAssets();
            EditorHelpers.Log("Prop prefabs built.");
        }

        private static GameObject LoadModel(string folder, string id)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/{folder}/{id}.fbx");
            if (model == null) Debug.LogError($"[PropPrefabBuilder] Missing model Assets/Art/{folder}/{id}.fbx");
            return model;
        }

        public static string PrefabPath(string id)
        {
            foreach (var p in Props)
            {
                if (p.id == id) return (p.collider == ColliderKind.None ? TerrainFolder : ObstacleFolder) + "/" + id + ".prefab";
            }
            return ObstacleFolder + "/" + id + ".prefab";
        }

        public static GameObject BuildProp(PropSpec spec)
        {
            var model = LoadModel(spec.folder, spec.id);
            if (model == null) return null;
            var root = new GameObject(spec.id);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.transform.SetParent(root.transform, false);
            instance.transform.localScale = Vector3.one * spec.scale;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            if (spec.collider == ColliderKind.None)
            {
                GameLayers.SetLayerRecursively(root, GameLayers.Props);
            }
            else
            {
                GameLayers.SetLayerRecursively(root, GameLayers.Obstacle);
                AddCollider(root, spec);
                var obstacle = root.AddComponent<Obstacle>();
                EditorHelpers.Set(obstacle, "isHazard", spec.hazard);
                var so = new SerializedObject(obstacle);
                so.FindProperty("surfaceBehaviour").enumValueIndex = (int)spec.surface;
                so.FindProperty("dynamic").boolValue = spec.dynamic;
                so.FindProperty("mass").floatValue = spec.mass > 0f ? spec.mass : 20f;
                so.ApplyModifiedPropertiesWithoutUndo();
                var surface = root.AddComponent<TerrainSurface>();
                var surfSo = new SerializedObject(surface);
                surfSo.FindProperty("surfaceType").enumValueIndex = EnumIndex(spec.surface);
                surfSo.ApplyModifiedPropertiesWithoutUndo();
                if (spec.dynamic)
                {
                    var body = root.AddComponent<Rigidbody2D>();
                    body.mass = spec.mass;
                    body.interpolation = RigidbodyInterpolation2D.Interpolate;
                    body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                }
            }

            string path = PrefabPath(spec.id);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static int EnumIndex(SurfaceType type)
        {
            var values = System.Enum.GetValues(typeof(SurfaceType));
            for (int i = 0; i < values.Length; i++) if ((SurfaceType)values.GetValue(i) == type) return i;
            return 0;
        }

        private static void AddCollider(GameObject root, PropSpec spec)
        {
            var points = CollectSilhouette(root);
            var material = MaterialGenerator.Physics(spec.surface.ToString());
            Bounds2D(points, out var min, out var max);
            switch (spec.collider)
            {
                case ColliderKind.Circle:
                {
                    var circle = root.AddComponent<CircleCollider2D>();
                    float radius = Mathf.Max(max.x - min.x, max.y - min.y) * 0.5f * 0.92f;
                    circle.radius = radius;
                    circle.offset = (min + max) * 0.5f;
                    circle.sharedMaterial = material;
                    break;
                }
                case ColliderKind.Box:
                {
                    var box = root.AddComponent<BoxCollider2D>();
                    box.size = (max - min) * 0.92f;
                    box.offset = (min + max) * 0.5f;
                    box.sharedMaterial = material;
                    break;
                }
                case ColliderKind.Planks:
                {
                    // Bridge deck only: thin box along the plank surface; railings have no collision.
                    var box = root.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(max.x - min.x, 0.22f);
                    box.offset = new Vector2((min.x + max.x) * 0.5f, -0.03f);
                    box.sharedMaterial = material;
                    break;
                }
                case ColliderKind.Hull:
                {
                    var hull = ConvexHull(points);
                    // Shrink slightly so the visual mesh overlaps the collider edge.
                    var centre = Vector2.zero;
                    foreach (var p in hull) centre += p;
                    centre /= hull.Count;
                    for (int i = 0; i < hull.Count; i++) hull[i] = centre + (hull[i] - centre) * 0.95f;
                    var poly = root.AddComponent<PolygonCollider2D>();
                    poly.pathCount = 1;
                    poly.SetPath(0, hull.ToArray());
                    poly.sharedMaterial = material;
                    break;
                }
            }
        }

        private static List<Vector2> CollectSilhouette(GameObject root)
        {
            var list = new List<Vector2>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                var verts = mesh.vertices;
                var toRoot = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                // Sub-sample big meshes.
                int step = Mathf.Max(1, verts.Length / 600);
                for (int i = 0; i < verts.Length; i += step)
                {
                    var p = toRoot.MultiplyPoint3x4(verts[i]);
                    if (Mathf.Abs(p.z) > 1.2f) continue; // ignore deep side detail
                    list.Add(new Vector2(p.x, p.y));
                }
            }
            if (list.Count < 3)
            {
                list.Add(new Vector2(-0.5f, 0f)); list.Add(new Vector2(0.5f, 0f)); list.Add(new Vector2(0f, 1f));
            }
            return list;
        }

        private static void Bounds2D(List<Vector2> points, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
        }

        /// <summary>Andrew's monotone chain convex hull, reduced to at most 16 points for the physics engine.</summary>
        private static List<Vector2> ConvexHull(List<Vector2> input)
        {
            var pts = new List<Vector2>(input);
            pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var lower = new List<Vector2>();
            foreach (var p in pts)
            {
                while (lower.Count >= 2 && Cross(lower[lower.Count - 2], lower[lower.Count - 1], p) <= 0f) lower.RemoveAt(lower.Count - 1);
                lower.Add(p);
            }
            var upper = new List<Vector2>();
            for (int i = pts.Count - 1; i >= 0; i--)
            {
                var p = pts[i];
                while (upper.Count >= 2 && Cross(upper[upper.Count - 2], upper[upper.Count - 1], p) <= 0f) upper.RemoveAt(upper.Count - 1);
                upper.Add(p);
            }
            lower.RemoveAt(lower.Count - 1);
            upper.RemoveAt(upper.Count - 1);
            lower.AddRange(upper);
            // Simplify: drop points that barely change direction until <= 16 remain.
            while (lower.Count > 16)
            {
                int best = -1; float bestArea = float.MaxValue;
                for (int i = 0; i < lower.Count; i++)
                {
                    var a = lower[(i - 1 + lower.Count) % lower.Count];
                    var b = lower[i];
                    var c = lower[(i + 1) % lower.Count];
                    float area = Mathf.Abs(Cross(a, b, c));
                    if (area < bestArea) { bestArea = area; best = i; }
                }
                lower.RemoveAt(best);
            }
            return lower;
        }

        private static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);

        public static GameObject BuildCoin()
        {
            var model = LoadModel("Environments", "coin");
            var root = new GameObject("Coin");
            root.layer = GameLayers.Collectible;
            root.tag = GameLayers.TagCoin;
            var circle = root.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.55f;
            var coin = root.AddComponent<Coin>();
            if (model != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * 0.85f;
                GameLayers.SetLayerRecursively(visual, GameLayers.Collectible);
                foreach (var r in visual.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                EditorHelpers.Set(coin, "visual", visual.transform);
            }
            var light = new GameObject("Glow");
            light.transform.SetParent(root.transform, false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, CollectibleFolder + "/Coin.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static GameObject BuildCheckpoint()
        {
            var model = LoadModel("Environments", "checkpoint_flag");
            var root = new GameObject("Checkpoint");
            root.layer = GameLayers.Trigger;
            var box = root.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1f, 8f);
            box.offset = new Vector2(0f, 3.5f);
            var checkpoint = root.AddComponent<Checkpoint>();
            if (model != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = new Vector3(0f, 0f, 1.2f);
                GameLayers.SetLayerRecursively(visual, GameLayers.Props);
                Renderer flag = null;
                foreach (var r in visual.GetComponentsInChildren<Renderer>())
                {
                    if (r.name == "Flag") flag = r;
                }
                if (flag != null) EditorHelpers.Set(checkpoint, "flagRenderer", flag);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, TerrainFolder + "/Checkpoint.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static GameObject BuildFinish()
        {
            var model = LoadModel("Environments", "finish_gate");
            var root = new GameObject("FinishLine");
            root.layer = GameLayers.Trigger;
            var box = root.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 10f);
            box.offset = new Vector2(0f, 4.5f);
            root.AddComponent<FinishLine>();
            if (model != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                visual.transform.SetParent(root.transform, false);
                // Gate spans the depth axis so the bike rides through it: rotate 90 degrees around Y.
                visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                visual.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                GameLayers.SetLayerRecursively(visual, GameLayers.Props);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, TerrainFolder + "/FinishLine.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static GameObject Load(string id) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(id));
        public static GameObject Coin => AssetDatabase.LoadAssetAtPath<GameObject>(CollectibleFolder + "/Coin.prefab");
        public static GameObject Checkpoint => AssetDatabase.LoadAssetAtPath<GameObject>(TerrainFolder + "/Checkpoint.prefab");
        public static GameObject Finish => AssetDatabase.LoadAssetAtPath<GameObject>(TerrainFolder + "/FinishLine.prefab");
    }
}
