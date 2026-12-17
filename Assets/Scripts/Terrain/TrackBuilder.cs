using System.Collections.Generic;
using MudRider.CameraSystem;
using MudRider.Core;
using MudRider.Level;
using MudRider.Utilities;
using MudRider.World;
using UnityEngine;

namespace MudRider.Terrain
{
    /// <summary>
    /// Everything built from a LevelData: ground colliders and meshes, water, props, decorations,
    /// coins, checkpoint, finish and camera bounds.
    /// </summary>
    public class TrackBuilder
    {
        public class Result
        {
            public TrackProfile profile;
            public Transform root;
            public Vector2 startPosition;
            public Vector2 checkpointPosition;
            public bool hasCheckpoint;
            public Vector2 finishPosition;
            public CameraBounds cameraBounds;
            public float killY;
            public List<Coin> coins = new List<Coin>();
            public Checkpoint checkpoint;
            public FinishLine finishLine;
            public List<WaterZone> waterZones = new List<WaterZone>();
        }

        private const float WaterDepth = 0.5f;
        private const float FloorDepth = 16f;

        private readonly GameCatalog _catalog;
        private readonly TerrainEffectController _effects;

        public TrackBuilder(GameCatalog catalog, TerrainEffectController effects)
        {
            _catalog = catalog;
            _effects = effects;
        }

        public Result Build(LevelData level, WorldData world, Transform parent)
        {
            var result = new Result();
            var root = new GameObject("Track_" + level.id).transform;
            root.SetParent(parent, false);
            result.root = root;

            var profile = new TrackProfile(level.terrain);
            result.profile = profile;
            float floorY = profile.MinY - FloorDepth;
            int seed = level.id.GetHashCode();

            BuildGround(profile, world, root, floorY, seed, result);
            BuildBoundaryWalls(profile, root);
            BuildProps(level, profile, root);
            BuildDecorations(world, profile, root, seed);
            BuildCollectibles(level, profile, root, result);
            BuildMarkers(level, profile, root, result);

            result.startPosition = new Vector2(level.startX, profile.GetHeight(level.startX) + 1.1f);
            result.killY = profile.MinY - GameConfig.Instance.killZoneDepth;

            var boundsGo = new GameObject("CameraBounds");
            boundsGo.transform.SetParent(root, false);
            var bounds = boundsGo.AddComponent<CameraBounds>();
            bounds.Set(profile.MinX - 1f, profile.MaxX + 1f, profile.MinY - 7f, profile.MaxY + 45f);
            result.cameraBounds = bounds;

            return result;
        }

        // ---------------- Ground ----------------

        private void BuildGround(TrackProfile profile, WorldData world, Transform root, float floorY, int seed, Result result)
        {
            var samples = profile.Samples;
            var runs = profile.GetRuns();
            int runIndex = 0;

            foreach (var run in runs)
            {
                if (run.surface == SurfaceType.Gap)
                {
                    continue;
                }

                var def = _catalog.GetSurface(run.surface);
                var go = new GameObject($"Ground_{run.surface}_{runIndex++}");
                go.transform.SetParent(root, false);
                go.layer = GameLayers.Ground;
                go.tag = GameLayers.TagGround;

                // Collider follows the profile; water sits lower so the wheels dip under the surface.
                // Water sits lower so the wheels dip under the surface. The dip eases in and out over the first and
                // last two metres of the run, otherwise the exit is a vertical step the bike cannot climb.
                bool isWater = run.surface == SurfaceType.Water;
                var collider = go.AddComponent<EdgeCollider2D>();
                var points = new Vector2[run.end - run.start + 1];
                float runStartX = samples[run.start].x, runEndX = samples[run.end].x;
                for (int i = run.start; i <= run.end; i++)
                {
                    float yOffset = 0f;
                    if (isWater)
                    {
                        float edge = Mathf.Min(samples[i].x - runStartX, runEndX - samples[i].x);
                        yOffset = -WaterDepth * Mathf.Clamp01(edge / 2f);
                    }
                    points[i - run.start] = new Vector2(samples[i].x, samples[i].y + yOffset);
                }
                collider.points = points;
                collider.edgeRadius = 0.02f;

                var surface = go.AddComponent<TerrainSurface>();
                surface.Configure(def);

                // Visual mesh.
                var mesh = TerrainMeshBuilder.Build(samples, run.start, run.end, floorY, isWater ? -WaterDepth : 0f, 0.18f, seed + runIndex);
                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.sharedMaterials = new[] { ResolveTop(world, def, run.surface), ResolveSide(world, def, run.surface) };

                if (run.surface == SurfaceType.Water)
                {
                    BuildWater(samples, run.start, run.end, world, go.transform, result);
                }
            }
        }

        private Material ResolveTop(WorldData world, TerrainSurfaceDefinition def, SurfaceType type)
        {
            if (world != null)
            {
                foreach (var o in world.surfaceMaterials)
                {
                    if (o.surface == type && o.topMaterial != null) return o.topMaterial;
                }
            }
            return def != null && def.topMaterial != null ? def.topMaterial : FallbackMaterial(type);
        }

        private Material ResolveSide(WorldData world, TerrainSurfaceDefinition def, SurfaceType type)
        {
            if (world != null)
            {
                foreach (var o in world.surfaceMaterials)
                {
                    if (o.surface == type && o.sideMaterial != null) return o.sideMaterial;
                }
            }
            if (def != null && def.sideMaterial != null) return def.sideMaterial;
            var dirt = _catalog.GetSurface(SurfaceType.Dirt);
            return dirt != null && dirt.sideMaterial != null ? dirt.sideMaterial : FallbackMaterial(type);
        }

        private static Material _fallback;
        private static Material FallbackMaterial(SurfaceType type)
        {
            if (_fallback == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                _fallback = new Material(shader != null ? shader : Shader.Find("Standard")) { color = new Color(0.45f, 0.32f, 0.2f) };
            }
            return _fallback;
        }

        private void BuildWater(IReadOnlyList<TrackProfile.Sample> samples, int start, int end, WorldData world, Transform parent, Result result)
        {
            float x0 = samples[start].x;
            float x1 = samples[end].x;
            float surfaceY = 0f;
            for (int i = start; i <= end; i++) surfaceY += samples[i].y;
            surfaceY /= (end - start + 1);
            surfaceY -= 0.08f;

            var go = new GameObject("WaterSurface");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x0, surfaceY, 0f);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = TerrainMeshBuilder.BuildQuad(x1 - x0, TerrainMeshBuilder.BackZ - TerrainMeshBuilder.FrontZ);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var waterMat = world != null && world.waterMaterial != null ? world.waterMaterial : (_catalog.GetSurface(SurfaceType.Water)?.topMaterial);
            if (waterMat != null) renderer.sharedMaterial = waterMat;

            var zone = go.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.offset = new Vector2((x1 - x0) * 0.5f, -WaterDepth * 0.5f);
            zone.size = new Vector2(x1 - x0, WaterDepth + 0.3f);
            var water = go.AddComponent<WaterZone>();
            water.Configure(_effects, surfaceY);
            result.waterZones.Add(water);
        }

        private void BuildBoundaryWalls(TrackProfile profile, Transform root)
        {
            CreateWall(root, "WallStart", profile.MinX - 0.5f, profile.GetHeight(profile.MinX));
            CreateWall(root, "WallEnd", profile.MaxX + 0.5f, profile.GetHeight(profile.MaxX));
        }

        private static void CreateWall(Transform root, string name, float x, float groundY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.layer = GameLayers.Ground;
            go.tag = GameLayers.TagGround;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 30f);
            go.transform.position = new Vector3(x, groundY + 8f, 0f);
            go.AddComponent<TerrainSurface>().Configure(GameCatalog.Instance.GetSurface(SurfaceType.Rock));
        }

        // ---------------- Props ----------------

        private void BuildProps(LevelData level, TrackProfile profile, Transform root)
        {
            var propsRoot = new GameObject("Props").transform;
            propsRoot.SetParent(root, false);

            foreach (var placement in level.props)
            {
                if (placement == null || string.IsNullOrEmpty(placement.propId)) continue;
                var prefab = _catalog.GetProp(placement.propId);
                if (prefab == null)
                {
                    Debug.LogWarning($"[TrackBuilder] Unknown prop id '{placement.propId}' in level {level.id}");
                    continue;
                }

                float y = placement.snapToGround ? profile.GetHeight(placement.x) + placement.yOffset : placement.yOffset;
                float rot = placement.rotation;
                if (placement.alignToSlope) rot += profile.GetSlopeAngle(placement.x);

                var instance = Object.Instantiate(prefab, propsRoot);
                instance.name = placement.propId;
                instance.transform.position = new Vector3(placement.x, y, placement.z);
                instance.transform.rotation = Quaternion.Euler(0f, 0f, rot);
                instance.transform.localScale = Vector3.one * Mathf.Max(0.05f, placement.scale);

                if (placement.decorative || Mathf.Abs(placement.z) > 1.5f)
                {
                    MakeDecorative(instance);
                }
            }
        }

        private static void MakeDecorative(GameObject instance)
        {
            foreach (var col in instance.GetComponentsInChildren<Collider2D>())
            {
                Object.Destroy(col);
            }
            foreach (var body in instance.GetComponentsInChildren<Rigidbody2D>())
            {
                Object.Destroy(body);
            }
            foreach (var obstacle in instance.GetComponentsInChildren<Obstacle>())
            {
                Object.Destroy(obstacle);
            }
            foreach (var surface in instance.GetComponentsInChildren<TerrainSurface>())
            {
                Object.Destroy(surface);
            }
            GameLayers.SetLayerRecursively(instance, GameLayers.Props);
            instance.tag = "Untagged";
        }

        private void BuildDecorations(WorldData world, TrackProfile profile, Transform root, int seed)
        {
            if (world == null || world.decorations.Count == 0) return;

            var decoRoot = new GameObject("Decorations").transform;
            decoRoot.SetParent(root, false);
            var rng = new System.Random(seed);

            foreach (var rule in world.decorations)
            {
                var prefab = _catalog.GetProp(rule.propId);
                if (prefab == null || rule.spacing <= 0.5f) continue;

                float x = profile.MinX + (float)rng.NextDouble() * rule.spacing;
                int safety = 0;
                while (x < profile.MaxX && safety++ < 2000)
                {
                    float slope = Mathf.Abs(profile.GetSlopeAngle(x));
                    var surface = profile.GetSurface(x);
                    bool surfaceOk = rule.allowedSurfaces.Count == 0 || rule.allowedSurfaces.Contains(surface);
                    if (surface != SurfaceType.Gap && surface != SurfaceType.Water && surfaceOk && slope <= rule.maxSlope)
                    {
                        float z = rule.foreground
                            ? -Mathf.Lerp(rule.zMin, rule.zMax, (float)rng.NextDouble())
                            : Mathf.Lerp(rule.zMin, rule.zMax, (float)rng.NextDouble());
                        float scale = Mathf.Lerp(rule.scaleMin, rule.scaleMax, (float)rng.NextDouble());
                        // Behind the gameplay plane the ground mesh rises slightly with the back wobble; sink a little.
                        float y = profile.GetHeight(x) - 0.1f;
                        var instance = Object.Instantiate(prefab, decoRoot);
                        instance.name = rule.propId;
                        instance.transform.position = new Vector3(x, y, z);
                        instance.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                        instance.transform.localScale = Vector3.one * scale;
                        MakeDecorative(instance);
                    }

                    x += rule.spacing * (0.6f + 0.8f * (float)rng.NextDouble());
                }
            }
        }

        // ---------------- Collectibles & markers ----------------

        private void BuildCollectibles(LevelData level, TrackProfile profile, Transform root, Result result)
        {
            if (_catalog.coinPrefab == null) return;
            var coinsRoot = new GameObject("Coins").transform;
            coinsRoot.SetParent(root, false);

            int index = 0;
            foreach (var placement in level.coins)
            {
                if (placement == null) continue;
                float y = profile.GetHeight(placement.x) + placement.height;
                var instance = Object.Instantiate(_catalog.coinPrefab, coinsRoot);
                instance.name = "Coin_" + index++;
                instance.transform.position = new Vector3(placement.x, y, 0f);
                var coin = instance.GetComponent<Coin>();
                if (coin == null) coin = instance.AddComponent<Coin>();
                result.coins.Add(coin);
            }
        }

        private void BuildMarkers(LevelData level, TrackProfile profile, Transform root, Result result)
        {
            if (level.checkpointX >= 0f)
            {
                float y = profile.GetHeight(level.checkpointX);
                result.hasCheckpoint = true;
                result.checkpointPosition = new Vector2(level.checkpointX, y + 1.1f);
                var go = _catalog.checkpointPrefab != null
                    ? Object.Instantiate(_catalog.checkpointPrefab, root)
                    : new GameObject("Checkpoint");
                go.name = "Checkpoint";
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(level.checkpointX, y, 0f);
                var checkpoint = go.GetComponent<Checkpoint>();
                if (checkpoint == null) checkpoint = go.AddComponent<Checkpoint>();
                checkpoint.Configure(result.checkpointPosition);
                result.checkpoint = checkpoint;
            }

            {
                float y = profile.GetHeight(level.finishX);
                result.finishPosition = new Vector2(level.finishX, y);
                var go = _catalog.finishLinePrefab != null
                    ? Object.Instantiate(_catalog.finishLinePrefab, root)
                    : new GameObject("FinishLine");
                go.name = "FinishLine";
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(level.finishX, y, 0f);
                var finish = go.GetComponent<FinishLine>();
                if (finish == null) finish = go.AddComponent<FinishLine>();
                finish.Configure();
                result.finishLine = finish;
            }
        }
    }
}
