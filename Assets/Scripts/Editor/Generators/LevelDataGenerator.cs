using System;
using System.Collections.Generic;
using MudRider.Level;
using MudRider.Terrain;
using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Authors all 40 levels as ScriptableObjects. Levels 1-20 (Muddy Forest, Desert Hills) are playable,
    /// 21-40 (Snow Mountain, Jungle Challenge) are prepared as data but flagged unavailable.
    /// Each level is hand-sequenced from track segments so every layout is distinct.
    /// </summary>
    public static class LevelDataGenerator
    {
        public const string Folder = "Assets/ScriptableObjects/Levels";

        /// <summary>Fluent track author. x always increases.</summary>
        private sealed class Track
        {
            public readonly List<TerrainPoint> Points = new List<TerrainPoint>();
            public readonly List<PropPlacement> Props = new List<PropPlacement>();
            public readonly List<CoinPlacement> Coins = new List<CoinPlacement>();
            public float X, Y;
            public SurfaceType Surface = SurfaceType.Dirt;
            private readonly System.Random _rng;

            public Track(int seed, float startLength = 14f)
            {
                _rng = new System.Random(seed);
                Points.Add(new TerrainPoint(0f, 0f, SurfaceType.Dirt));
                X = startLength; Y = 0f;
                Points.Add(new TerrainPoint(X, Y, SurfaceType.Dirt));
            }

            private float Rand(float min, float max) => Mathf.Lerp(min, max, (float)_rng.NextDouble());

            private void Add(float dx, float dy, bool sharp = false, SurfaceType? surface = null)
            {
                X += dx; Y += dy;
                Points.Add(new TerrainPoint(X, Y, surface ?? Surface, sharp));
            }

            public Track Set(SurfaceType s) { Surface = s; if (Points.Count > 0) { var p = Points[Points.Count - 1]; p.surface = s; Points[Points.Count - 1] = p; } return this; }

            public Track Flat(float length, float wobble = 0.15f)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(length / 6f));
                for (int i = 0; i < n; i++) Add(length / n, i == n - 1 ? 0f : Rand(-wobble, wobble));
                // return to the base height so following segments start level
                return this;
            }

            public Track Hill(float length, float height)
            {
                Add(length * 0.5f, height);
                Add(length * 0.5f, -height);
                return this;
            }

            public Track Climb(float length, float rise)
            {
                Add(length * 0.3f, rise * 0.25f);
                Add(length * 0.4f, rise * 0.5f);
                Add(length * 0.3f, rise * 0.25f);
                return this;
            }

            public Track Drop(float length, float fall) => Climb(length, -fall);

            public Track Bumps(int count, float spacing, float height)
            {
                for (int i = 0; i < count; i++)
                {
                    Add(spacing * 0.5f, height);
                    Add(spacing * 0.5f, -height);
                }
                return this;
            }

            /// <summary>A take-off lip followed by a gap in the ground and a landing slope.</summary>
            /// <summary>Base-bike take-off speed used to size gaps so every level is clearable without upgrades.</summary>
            public const float JumpSpeed = 9.5f, JumpGravity = 20f, JumpSafety = 0.7f;

            /// <summary>
            /// Ramp with a steeper kicker in its last third, then a gap. The gap is clamped to what the base bike
            /// can clear at <see cref="JumpSpeed"/> so designers can ask for a long gap and still get a fair one.
            /// </summary>
            public Track Jump(float runUp, float lipHeight, float gapLength, float landingDrop = 0f)
            {
                Add(runUp * 0.7f, lipHeight * 0.5f);
                Add(runUp * 0.3f, lipHeight * 0.5f, true);
                float angle = Mathf.Atan2(lipHeight * 0.5f, runUp * 0.3f);
                float vx = JumpSpeed * Mathf.Cos(angle), vy = JumpSpeed * Mathf.Sin(angle);
                float h = lipHeight + landingDrop;
                float t = (vy + Mathf.Sqrt(vy * vy + 2f * JumpGravity * h)) / JumpGravity;
                float reach = vx * t * JumpSafety;
                // The profile is resampled every 0.5 m, which widens the hole by up to one sample; keep a sane minimum.
                float gap = Mathf.Max(2.5f, Mathf.Min(gapLength, reach - 0.5f));
                // Low lips are bridge crossings (planks and posts placed over the hole), not jumps: keep the designed span.
                if (lipHeight <= 0.35f) gap = gapLength;
                // Gap: the segment starting here has no ground.
                Add(0.01f, 0f, true, SurfaceType.Gap);
                Add(gap, -lipHeight - landingDrop, true, Surface);
                Add(4f, -0.3f);
                return this;
            }

            /// <summary>Mud or water pit: lowered basin with the given surface in the middle.</summary>
            public Track Pit(SurfaceType pitSurface, float length, float depth)
            {
                var original = Surface;
                Add(3f, -depth * 0.6f);
                Set(pitSurface);
                Add(length, 0f);
                Add(0.5f, -depth * 0.1f, false, original);
                Set(original);
                Add(3f, depth * 0.7f);
                return this;
            }

            public Track Patch(SurfaceType s, float length)
            {
                var original = Surface;
                Set(s);
                Flat(length, 0.1f);
                Set(original);
                return this;
            }

            public Track Plateau(float climbLength, float height, float plateauLength, float dropLength)
            {
                Climb(climbLength, height);
                Flat(plateauLength, 0.05f);
                Drop(dropLength, height);
                return this;
            }

            public Track Ledge(float height)
            {
                Add(0.6f, height, true);
                Add(1.5f, 0f, true);
                return this;
            }

            public Track Finish(float runOut = 18f)
            {
                Flat(runOut, 0.05f);
                return this;
            }

            // ----- props & coins (relative to the current X unless absolute) -----

            // Spiked rocks are instant-crash hazards. Keep them short enough that a careful, level pass rolls the
            // wheel over while the chassis (bottom ~0.73 m) clears the top; they still crash a nose-first hit.
            // Taller spikes on flat ground were unclearable because the chassis struck them before any ramp.
            private static float CapHazard(string id, float scale) => id == "rock_spiky" ? Mathf.Min(scale, 0.5f) : scale;

            public Track Prop(string id, float backOffset, float yOffset = 0f, float rotation = 0f, float scale = 1f, float z = 0f, bool decorative = false)
            {
                Props.Add(new PropPlacement { propId = id, x = X - backOffset, yOffset = yOffset, snapToGround = true, rotation = rotation, scale = CapHazard(id, scale), z = z, decorative = decorative });
                return this;
            }

            public Track PropAt(string id, float x, float yOffset = 0f, float rotation = 0f, float scale = 1f, bool snap = true, float z = 0f)
            {
                Props.Add(new PropPlacement { propId = id, x = x, yOffset = yOffset, snapToGround = snap, rotation = rotation, scale = CapHazard(id, scale), z = z });
                return this;
            }

            public Track CoinRow(float startX, float spacing, int count, float height = 1.2f)
            {
                for (int i = 0; i < count; i++) Coins.Add(new CoinPlacement(startX + i * spacing, height));
                return this;
            }

            public Track CoinArc(float startX, float length, int count, float peak)
            {
                for (int i = 0; i < count; i++)
                {
                    float t = (i + 0.5f) / count;
                    Coins.Add(new CoinPlacement(startX + t * length, 1.0f + Mathf.Sin(t * Mathf.PI) * peak));
                }
                return this;
            }

            /// <summary>Coins along the last N metres of the track built so far.</summary>
            public Track CoinsBehind(float back, int count, float height = 1.2f)
            {
                float spacing = back / Mathf.Max(1, count - 1);
                for (int i = 0; i < count; i++) Coins.Add(new CoinPlacement(X - back + i * spacing, height));
                return this;
            }
        }

        private struct LevelDef
        {
            public string id, name, description, worldId;
            public int number;
            public LevelDifficulty difficulty;
            public bool available;
            public float targetTime;
            public int threeStarCoins; // 0 = all
            public int bonus;
            public Track track;
            public bool checkpoint;
        }

        private static readonly List<LevelDef> Defs = new List<LevelDef>();

        [MenuItem("MudRider/Generate/Levels")]
        public static void GenerateAll()
        {
            Defs.Clear();
            BuildForest();
            BuildDesert();
            BuildSnow();
            BuildJungle();
            EditorHelpers.EnsureFolder(Folder);
            foreach (var worldFolder in new[] { "MuddyForest", "DesertHills", "SnowMountain", "JungleChallenge" }) EditorHelpers.EnsureFolder($"{Folder}/{worldFolder}");
            int count = 0;
            foreach (var def in Defs)
            {
                string folder = def.worldId switch
                {
                    "muddy_forest" => "MuddyForest",
                    "desert_hills" => "DesertHills",
                    "snow_mountain" => "SnowMountain",
                    _ => "JungleChallenge"
                };
                string path = $"{Folder}/{folder}/Level_{def.number:00}_{def.id}.asset";
                var asset = EditorHelpers.LoadOrCreate<LevelData>(path);
                asset.id = def.id;
                asset.levelNumber = def.number;
                asset.displayName = def.name;
                asset.description = def.description;
                asset.worldId = def.worldId;
                asset.difficulty = def.difficulty;
                asset.isAvailable = def.available;
                asset.targetTime = def.targetTime;
                asset.threeStarCoinRequirement = def.threeStarCoins;
                asset.startX = 4f;
                asset.finishX = def.track.X - 8f;
                asset.checkpointX = def.checkpoint ? FindCheckpointX(def.track) : -1f;
                asset.terrain = new List<TerrainPoint>(def.track.Points);
                asset.props = new List<PropPlacement>(def.track.Props);
                asset.coins = new List<CoinPlacement>(def.track.Coins);
                asset.bonusFirstCompletionCoins = def.bonus;
                EditorUtility.SetDirty(asset);
                count++;
            }
            AssetDatabase.SaveAssets();
            EditorHelpers.Log($"Generated {count} levels.");
        }

        /// <summary>Checkpoint roughly half-way, snapped to a flat non-gap, non-water point.</summary>
        private static float FindCheckpointX(Track track)
        {
            float target = track.X * 0.52f;
            float best = target;
            float bestScore = float.MaxValue;
            var pts = track.Points;
            for (int i = 1; i < pts.Count - 1; i++)
            {
                if (pts[i].surface == SurfaceType.Gap || pts[i].surface == SurfaceType.Water || pts[i - 1].surface == SurfaceType.Gap) continue;
                float slope = Mathf.Abs(pts[i + 1].y - pts[i].y) / Mathf.Max(0.1f, pts[i + 1].x - pts[i].x);
                if (slope > 0.12f) continue;
                float score = Mathf.Abs(pts[i].x - target);
                if (score < bestScore) { bestScore = score; best = pts[i].x + 1.5f; }
            }
            return best;
        }

        private static void Def(string worldId, int number, string id, string name, string desc, LevelDifficulty diff, float targetTime, Track track, bool available = true, int threeStarCoins = 0, int bonus = 0, bool checkpoint = true)
        {
            Defs.Add(new LevelDef
            {
                worldId = worldId, number = number, id = id, name = name, description = desc, difficulty = diff, targetTime = targetTime,
                track = track, available = available, threeStarCoins = threeStarCoins, bonus = bonus, checkpoint = checkpoint
            });
        }

        // ------------------------------------------------------------------ Muddy Forest

        private static void BuildForest()
        {
            const string W = "muddy_forest";

            // 1 Training Ground: gentle hills, no hazards. Teaches throttle, brake and balance.
            {
                var t = new Track(101);
                t.Flat(20).CoinRow(t.X - 14, 3f, 4);
                t.Hill(22, 2.2f).CoinArc(t.X - 22, 22, 5, 1.6f);
                t.Flat(14).Prop("bush", 6, 0, 0, 1.1f, 3f, true);
                t.Hill(26, 3f).CoinArc(t.X - 26, 26, 6, 1.8f);
                t.Flat(12).Hill(18, 1.6f).CoinRow(t.X - 12, 3f, 4);
                t.Flat(10).Finish();
                Def(W, 1, "forest_01", "Training Ground", "Learn to accelerate, brake and keep the bike level over gentle hills.", LevelDifficulty.Beginner, 25f, t, checkpoint: false);
            }
            // 2 First Mud: a mud patch and two small logs.
            {
                var t = new Track(102);
                t.Flat(16).CoinRow(t.X - 10, 3f, 3);
                t.Hill(20, 2.4f).CoinArc(t.X - 20, 20, 5, 1.5f);
                t.Flat(8).Patch(SurfaceType.Mud, 18).CoinRow(t.X - 15, 3.5f, 4, 1.0f);
                t.Flat(10).Prop("log_small", 3f);
                t.Hill(18, 2f).Flat(12).Prop("log_small", 4f).CoinRow(t.X - 10, 2.5f, 4, 1.6f);
                t.Climb(16, 3f).Flat(8).CoinRow(t.X - 6, 2.5f, 3).Drop(16, 3f);
                t.Flat(8).Finish();
                Def(W, 2, "forest_02", "First Mud", "Mud slows you down and spins the rear wheel. Keep the throttle steady.", LevelDifficulty.Beginner, 30f, t, checkpoint: false);
            }
            // 3 Rolling Roots: whoops and rocks.
            {
                var t = new Track(103);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Bumps(5, 6f, 0.7f).CoinRow(t.X - 27, 6f, 5, 1.4f);
                t.Flat(10).Prop("rock_small", 4f);
                t.Hill(22, 3.2f).CoinArc(t.X - 22, 22, 6, 2f);
                t.Flat(12).Prop("rock_medium", 5f, 0f, 0f, 0.9f);
                t.Bumps(4, 7f, 1.0f).CoinRow(t.X - 24, 7f, 4, 1.8f);
                t.Patch(SurfaceType.Mud, 12);
                t.Climb(14, 2.5f).Flat(10).Prop("rock_small", 5f).Drop(14, 2.5f);
                t.Flat(10).Finish();
                Def(W, 3, "forest_03", "Rolling Roots", "Whoops and loose rocks. Stay light on the front wheel over the bumps.", LevelDifficulty.Beginner, 42f, t);
            }
            // 4 Creek Crossing: water, wooden bridge over a gap.
            {
                var t = new Track(104);
                t.Flat(16).CoinRow(t.X - 10, 3f, 3);
                t.Hill(18, 2f).Flat(6);
                t.Pit(SurfaceType.Water, 14, 1.0f).CoinRow(t.X - 16, 3.5f, 4, 1.4f);
                t.Flat(10).Prop("log_small", 4f);
                t.Climb(18, 3f).Flat(4);
                // Bridge: planks over a gap, posts underneath.
                float bridgeStart = t.X;
                t.Jump(4f, 0.2f, 8f, 0.2f);
                t.PropAt("bridge_segment", bridgeStart + 6f, 0.2f, 0f, 1.0f, true).PropAt("bridge_post", bridgeStart + 4.8f, 0.15f, 0f, 1f, true).PropAt("bridge_post", bridgeStart + 7.2f, 0.15f, 0f, 1f, true);
                t.CoinRow(bridgeStart + 3f, 2f, 4, 1.4f);
                t.Flat(10).Drop(16, 3f).CoinArc(t.X - 16, 16, 4, 1.2f);
                t.Pit(SurfaceType.Water, 10, 0.8f);
                t.Flat(8).Hill(16, 2f).Finish();
                Def(W, 4, "forest_04", "Creek Crossing", "Shallow water drags the wheels. Cross the old plank bridge without stopping.", LevelDifficulty.Easy, 40f, t);
            }
            // 5 Timber Yard: logs and the first real jump.
            {
                var t = new Track(105);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Flat(10).Prop("log_large", 3f);
                t.Hill(20, 2.6f).CoinArc(t.X - 20, 20, 5, 1.8f);
                t.Flat(12).Prop("tire_stack", 4f);
                float j = t.X;
                t.Jump(10f, 1.6f, 7f).CoinArc(j + 8f, 10f, 4, 3f);
                t.Flat(10).Prop("log_small", 3f).Prop("log_small", 7f);
                t.Climb(16, 3.5f).Flat(8).CoinRow(t.X - 7, 2.5f, 3).Drop(10, 2f);
                t.Patch(SurfaceType.Mud, 14).CoinRow(t.X - 12, 4f, 3, 1.0f);
                t.Flat(8).Prop("log_large", 3f);
                t.Hill(18, 2.2f).Finish();
                Def(W, 5, "forest_05", "Timber Yard", "Rolling logs and your first gap jump. Lean back on take-off, level out in the air.", LevelDifficulty.Easy, 45f, t);
            }
            // 6 Swamp Run: long mud with water pools and slick hills.
            {
                var t = new Track(106);
                t.Flat(12).CoinRow(t.X - 8, 3f, 3);
                t.Patch(SurfaceType.Mud, 22).CoinRow(t.X - 18, 4f, 4, 1.0f);
                t.Hill(16, 2.4f).Pit(SurfaceType.Water, 12, 1.0f);
                t.Set(SurfaceType.Mud).Flat(10).Hill(20, 3.4f).CoinArc(t.X - 20, 20, 6, 2.2f).Set(SurfaceType.Dirt);
                t.Flat(6).Prop("rock_small", 2f);
                t.Pit(SurfaceType.Water, 16, 1.2f).CoinRow(t.X - 16, 4f, 4, 1.6f);
                t.Patch(SurfaceType.Mud, 18).Prop("log_small", 6f);
                t.Climb(18, 4f).Flat(6).CoinRow(t.X - 5, 2.5f, 3).Drop(14, 3f);
                t.Patch(SurfaceType.Mud, 10).Flat(8).Finish();
                Def(W, 6, "forest_06", "Swamp Run", "Mud, pools and more mud. Momentum is everything out here.", LevelDifficulty.Medium, 40f, t);
            }
            // 7 Ridge Climb: steep climbs, descents and rock steps.
            {
                var t = new Track(107);
                t.Flat(12).CoinRow(t.X - 8, 3f, 3);
                t.Climb(22, 6f).CoinArc(t.X - 22, 22, 5, 1.5f);
                t.Flat(6).Prop("rock_medium", 2f);
                t.Climb(18, 5f).Set(SurfaceType.Rock).Flat(10).CoinRow(t.X - 8, 2.5f, 4).Set(SurfaceType.Dirt);
                t.Drop(20, 6f).CoinArc(t.X - 20, 20, 5, 1.6f);
                t.Flat(6).Ledge(0.9f).Flat(6).Ledge(0.9f).CoinRow(t.X - 10, 3f, 4, 1.4f);
                t.Climb(16, 5f).Flat(6).Prop("rock_small", 3f);
                t.Drop(26, 10f).CoinArc(t.X - 26, 26, 7, 2f);
                t.Flat(8).Hill(14, 1.8f).Finish();
                Def(W, 7, "forest_07", "Ridge Climb", "Steep grades both ways. Lean forward on the climbs so the front stays down.", LevelDifficulty.Medium, 35f, t);
            }
            // 8 Broken Bridge: two gaps with ramps and bridge remains.
            {
                var t = new Track(108);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Hill(18, 2.4f);
                float j1 = t.X;
                t.Jump(10f, 1.8f, 8f).CoinArc(j1 + 8f, 12f, 5, 3.2f);
                t.Flat(8).Prop("bridge_post", 4f, 0f, 0f, 1f).Prop("log_small", 2f);
                t.Patch(SurfaceType.Mud, 12);
                t.Climb(14, 3f);
                float b = t.X;
                t.Jump(6f, 0.3f, 10f, 0.3f);
                t.PropAt("bridge_segment", b + 4f, 0.25f).PropAt("bridge_segment", b + 8f, 0.25f).PropAt("bridge_post", b + 3f, 0.2f).PropAt("bridge_post", b + 9f, 0.2f);
                t.CoinRow(b + 2f, 2f, 5, 1.5f);
                t.Flat(10).Drop(14, 3f);
                float j2 = t.X;
                t.Jump(12f, 2.4f, 11f, 0.5f).CoinArc(j2 + 10f, 14f, 6, 4f);
                t.Flat(10).Prop("rock_medium", 4f).Hill(16, 2f).Finish();
                Def(W, 8, "forest_08", "Broken Bridge", "Half the bridge is gone. Hit the ramps with speed and commit.", LevelDifficulty.Hard, 35f, t);
            }
            // 9 Boulder Field: hazards and dynamic logs.
            {
                var t = new Track(109);
                t.Flat(12).CoinRow(t.X - 8, 3f, 3);
                t.Flat(8).Prop("rock_large", 3f, 0f, 0f, 0.8f);
                t.Hill(18, 2.6f).CoinArc(t.X - 18, 18, 5, 1.8f);
                t.Flat(10).Prop("rock_spiky", 4f, 0f, 0f, 0.9f);
                t.Bumps(4, 7f, 1.1f).CoinRow(t.X - 24, 7f, 4, 2f);
                t.Flat(8).Prop("log_large", 3f);
                t.Climb(16, 4f).Flat(8).Prop("rock_spiky", 4f, 0f, 0f, 0.8f).CoinRow(t.X - 7, 2f, 3, 1.8f);
                float j = t.X;
                t.Jump(10f, 1.6f, 8f).CoinArc(j + 8f, 11f, 5, 3f);
                t.Flat(8).Prop("rock_medium", 3f).Prop("rock_small", 6f);
                t.Pit(SurfaceType.Mud, 12, 0.6f);
                t.Flat(6).Prop("rock_spiky", 2f, 0f, 0f, 1f);
                t.Hill(20, 3f).CoinArc(t.X - 20, 20, 5, 2f).Finish();
                Def(W, 9, "forest_09", "Boulder Field", "Sharp rocks end your run instantly. Pick your line and hop the boulders.", LevelDifficulty.Hard, 45f, t);
            }
            // 10 Forest Finale.
            {
                var t = new Track(110);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Bumps(5, 6f, 0.8f).CoinRow(t.X - 27, 6f, 5, 1.5f);
                t.Patch(SurfaceType.Mud, 16).Prop("log_small", 6f);
                t.Climb(20, 5f).CoinArc(t.X - 20, 20, 5, 1.5f);
                float j1 = t.X;
                t.Jump(10f, 2f, 9f).CoinArc(j1 + 8f, 12f, 5, 3.5f);
                t.Flat(8).Prop("rock_spiky", 3f, 0f, 0f, 0.9f);
                t.Pit(SurfaceType.Water, 14, 1.1f).CoinRow(t.X - 14, 3.5f, 4, 1.6f);
                t.Hill(18, 3f).Flat(6).Prop("log_large", 2f);
                t.Climb(18, 5f).Set(SurfaceType.Rock).Flat(8).CoinRow(t.X - 7, 2.5f, 3).Set(SurfaceType.Dirt);
                t.Drop(24, 9f).CoinArc(t.X - 24, 24, 6, 2f);
                float b = t.X;
                t.Jump(6f, 0.3f, 12f, 0.3f);
                t.PropAt("bridge_segment", b + 4f, 0.25f).PropAt("bridge_segment", b + 8f, 0.25f).PropAt("bridge_segment", b + 12f, 0.25f).PropAt("bridge_post", b + 3f, 0.2f).PropAt("bridge_post", b + 11f, 0.2f);
                t.CoinRow(b + 2f, 2.5f, 5, 1.5f);
                t.Flat(8).Prop("rock_large", 3f, 0f, 0f, 0.85f);
                float j2 = t.X;
                t.Jump(12f, 2.6f, 12f, 0.5f).CoinArc(j2 + 10f, 15f, 6, 4.2f);
                t.Patch(SurfaceType.Mud, 12).Hill(16, 2f).Finish();
                Def(W, 10, "forest_10", "Forest Finale", "Everything the forest has thrown at you, back to back. Finish to unlock the desert.", LevelDifficulty.Extreme, 60f, t, bonus: 150);
            }
        }

        // ------------------------------------------------------------------ Desert Hills

        private static void BuildDesert()
        {
            const string W = "desert_hills";
            const SurfaceType S = SurfaceType.Sand;

            // 11 Dusty Trail
            {
                var t = new Track(201);
                t.Set(S);
                t.Flat(18).CoinRow(t.X - 12, 3f, 4);
                t.Hill(22, 2.4f).CoinArc(t.X - 22, 22, 5, 1.6f);
                t.Flat(12).Prop("cactus_small", 5f, 0f, 0f, 1f, 2.5f, true);
                t.Hill(24, 3f).CoinArc(t.X - 24, 24, 6, 1.8f);
                t.Set(SurfaceType.Rock).Flat(12).CoinRow(t.X - 10, 3f, 4).Set(S);
                t.Hill(18, 2f).Flat(10).Finish();
                Def(W, 11, "desert_01", "Dusty Trail", "Sand steals acceleration. Keep the revs up and ride the dunes.", LevelDifficulty.Beginner, 25f, t, checkpoint: false);
            }
            // 12 Dune Hopper
            {
                var t = new Track(202);
                t.Set(S);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Bumps(3, 12f, 2.2f).CoinArc(t.X - 36, 36, 8, 2.4f);
                t.Flat(10).Prop("rock_desert_small", 4f);
                t.Bumps(4, 10f, 1.8f).CoinRow(t.X - 35, 10f, 4, 2.6f);
                t.Set(SurfaceType.Rock).Flat(10).Set(S);
                t.Hill(26, 4f).CoinArc(t.X - 26, 26, 6, 2.2f);
                t.Flat(10).Finish();
                Def(W, 12, "desert_02", "Dune Hopper", "A rhythm section of dunes. Time your throttle to float over the crests.", LevelDifficulty.Beginner, 40f, t, checkpoint: false);
            }
            // 13 Rock Garden
            {
                var t = new Track(203);
                t.Set(S);
                t.Flat(12).CoinRow(t.X - 8, 3f, 3);
                t.Flat(10).Prop("rock_desert_small", 4f);
                t.Hill(18, 2.4f).CoinArc(t.X - 18, 18, 5, 1.6f);
                t.Set(SurfaceType.Rock).Flat(12).Prop("rock_desert_small", 6f).Prop("rock_desert_small", 2f, 0f, 0f, 0.8f).Set(S);
                t.Hill(20, 3f).Flat(8).Prop("rock_desert_large", 3f, 0f, 0f, 0.75f);
                t.Bumps(3, 8f, 1.2f).CoinRow(t.X - 20, 8f, 3, 1.9f);
                t.Climb(16, 3.5f).Set(SurfaceType.Rock).Flat(10).CoinRow(t.X - 8, 2.5f, 4).Prop("rock_desert_small", 4f).Drop(16, 3.5f).Set(S);
                t.Flat(10).Finish();
                Def(W, 13, "desert_03", "Rock Garden", "Boulders dot the trail. Small ones can be hopped; big ones need a wheelie.", LevelDifficulty.Easy, 40f, t);
            }
            // 14 Canyon Drop
            {
                var t = new Track(204);
                t.Set(SurfaceType.Rock);
                t.Flat(12).CoinRow(t.X - 8, 3f, 3);
                t.Climb(20, 6f).CoinArc(t.X - 20, 20, 5, 1.5f);
                t.Flat(6).Drop(26, 11f).CoinArc(t.X - 26, 26, 7, 2.2f);
                t.Set(S).Flat(10).Prop("rock_desert_small", 3f).Set(SurfaceType.Rock);
                t.Ledge(1.0f).Flat(6).Ledge(1.0f).Flat(6).CoinRow(t.X - 10, 3f, 4, 1.4f);
                t.Climb(22, 8f).Flat(6).CoinRow(t.X - 5, 2.5f, 3);
                t.Drop(30, 14f).CoinArc(t.X - 30, 30, 8, 2.5f);
                t.Set(S).Flat(8).Hill(14, 1.8f).Finish();
                Def(W, 14, "desert_04", "Canyon Drop", "Big climbs and long drops on bare rock. Brake before the edge, not after.", LevelDifficulty.Easy, 40f, t);
            }
            // 15 Oasis
            {
                var t = new Track(205);
                t.Set(S);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Hill(18, 2.2f).Flat(6).Prop("palm_tree", 4f, 0f, 0f, 1f, 3f, true);
                t.Pit(SurfaceType.Water, 14, 1.0f).CoinRow(t.X - 14, 3.5f, 4, 1.4f);
                t.Flat(8).Prop("palm_tree", 3f, 0f, 0f, 1.1f, -2.5f, true);
                t.Set(SurfaceType.Grass).Flat(12).CoinRow(t.X - 10, 3f, 4).Set(S);
                t.Hill(22, 3.4f).CoinArc(t.X - 22, 22, 6, 2f);
                t.Pit(SurfaceType.Water, 18, 1.2f).CoinRow(t.X - 18, 4.5f, 4, 1.6f);
                t.Flat(8).Prop("rock_desert_small", 3f);
                float j = t.X;
                t.Jump(10f, 1.6f, 7f).CoinArc(j + 8f, 10f, 4, 3f);
                t.Flat(10).Hill(14, 1.8f).Finish();
                Def(W, 15, "desert_05", "Oasis", "Palm shade and cool water. Keep speed through the pools or you will sink.", LevelDifficulty.Medium, 35f, t);
            }
            // 16 Barrel Run
            {
                var t = new Track(206);
                t.Set(S);
                t.Flat(12).CoinRow(t.X - 8, 3f, 3);
                t.Flat(8).Prop("barrel", 3f);
                t.Hill(18, 2.4f).CoinArc(t.X - 18, 18, 5, 1.6f);
                t.Flat(10).Prop("tire_stack", 4f).Prop("barrel", 8f);
                t.Set(SurfaceType.Rock).Flat(10).Set(S);
                t.Bumps(3, 8f, 1.3f).CoinRow(t.X - 20, 8f, 3, 2f);
                t.Flat(8).Prop("barrel", 3f).Prop("barrel", 5.5f);
                t.Climb(16, 4f).Flat(8).Prop("tire_stack", 4f).CoinRow(t.X - 6, 2.5f, 3, 1.8f);
                float j = t.X;
                t.Jump(10f, 1.8f, 8f).CoinArc(j + 8f, 11f, 5, 3.2f);
                t.Flat(8).Prop("barrel", 2f);
                t.Hill(16, 2f).Finish();
                Def(W, 16, "desert_06", "Barrel Run", "Loose barrels roll when you hit them. Push through or bunny-hop over.", LevelDifficulty.Medium, 40f, t);
            }
            // 17 Mesa Jump
            {
                var t = new Track(207);
                t.Set(S);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Hill(20, 2.6f).CoinArc(t.X - 20, 20, 5, 1.8f);
                t.Set(SurfaceType.Rock);
                t.Climb(24, 7f).Flat(8).CoinRow(t.X - 7, 2.5f, 3);
                float j1 = t.X;
                t.Jump(12f, 2.2f, 11f, 1f).CoinArc(j1 + 10f, 14f, 6, 4f);
                t.Flat(10).Prop("rock_desert_small", 4f);
                t.Set(S).Drop(20, 6f).CoinArc(t.X - 20, 20, 5, 1.8f).Set(SurfaceType.Rock);
                t.Climb(18, 5f).Flat(6);
                float j2 = t.X;
                t.Jump(14f, 3f, 14f, 2f).CoinArc(j2 + 12f, 17f, 7, 5f);
                t.Set(S).Flat(10).Hill(16, 2f).Finish();
                Def(W, 17, "desert_07", "Mesa Jump", "Two huge gaps off the mesa. Full throttle on the ramp, then hold it level.", LevelDifficulty.Hard, 40f, t);
            }
            // 18 Sandstorm Slide
            {
                var t = new Track(208);
                t.Set(S);
                t.Flat(12).CoinRow(t.X - 8, 3f, 3);
                t.Bumps(6, 5f, 0.7f).CoinRow(t.X - 28, 5.5f, 6, 1.3f);
                t.Climb(20, 6f).CoinArc(t.X - 20, 20, 5, 1.5f);
                t.Drop(16, 7f).Flat(6).Prop("rock_desert_small", 2f);
                t.Bumps(4, 9f, 1.6f).CoinRow(t.X - 32, 9f, 4, 2.3f);
                t.Set(SurfaceType.Rock).Ledge(0.8f).Flat(6).Ledge(0.8f).Set(S);
                t.Climb(24, 9f).Flat(6).CoinRow(t.X - 5, 2.5f, 3);
                t.Drop(28, 12f).CoinArc(t.X - 28, 28, 7, 2.4f);
                t.Patch(SurfaceType.Rock, 10).Prop("rock_desert_large", 4f, 0f, 0f, 0.7f);
                t.Hill(18, 2.4f).Finish();
                Def(W, 18, "desert_08", "Sandstorm Slide", "Long sandy slides and ledges. Feather the brake on the descents.", LevelDifficulty.Hard, 64f, t);
            }
            // 19 Scorpion Ridge
            {
                var t = new Track(209);
                t.Set(SurfaceType.Rock);
                t.Flat(12).CoinRow(t.X - 8, 3f, 3);
                t.Flat(8).Prop("rock_spiky", 3f, 0f, 0f, 0.9f);
                t.Hill(18, 2.6f).CoinArc(t.X - 18, 18, 5, 1.8f);
                float j1 = t.X;
                t.Jump(10f, 1.8f, 9f).CoinArc(j1 + 8f, 12f, 5, 3.4f);
                t.Flat(6).Prop("rock_spiky", 2f, 0f, 0f, 0.8f);
                t.Set(S).Bumps(3, 8f, 1.4f).Set(SurfaceType.Rock);
                t.Climb(20, 7f).Flat(8).Prop("rock_spiky", 4f, 0f, 0f, 0.9f).CoinRow(t.X - 7, 2.5f, 3, 1.8f);
                float j2 = t.X;
                t.Jump(12f, 2.4f, 12f, 1f).CoinArc(j2 + 10f, 15f, 6, 4f);
                t.Flat(6).Prop("barrel", 2f);
                t.Drop(22, 9f).CoinArc(t.X - 22, 22, 6, 2f);
                // Runway after the big drop so the landing is survivable, then two spaced spikes to hop in turn
                // (two spikes jammed into the landing zone was an unavoidable crash).
                t.Flat(15).Prop("rock_spiky", 11f, 0f, 0f, 0.9f);
                t.Flat(13).Prop("rock_spiky", 9f, 0f, 0f, 0.85f);
                t.Set(S).Hill(16, 2f).Finish();
                Def(W, 19, "desert_09", "Scorpion Ridge", "Spiked rocks guard every landing. Precision beats speed.", LevelDifficulty.Hard, 50f, t);
            }
            // 20 Desert Finale
            {
                var t = new Track(210);
                t.Set(S);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Bumps(4, 10f, 1.4f).CoinArc(t.X - 40, 40, 8, 2.2f);
                t.Flat(6).Prop("barrel", 2f);
                t.Pit(SurfaceType.Water, 14, 1.0f).CoinRow(t.X - 14, 3.5f, 4, 1.5f);
                t.Set(SurfaceType.Rock).Climb(24, 8f).Flat(6).Prop("rock_spiky", 3f, 0f, 0f, 0.9f);
                float j1 = t.X;
                t.Jump(12f, 2.4f, 12f, 1f).CoinArc(j1 + 10f, 15f, 6, 4f);
                t.Set(S).Flat(8).Prop("tire_stack", 3f);
                t.Drop(24, 10f).CoinArc(t.X - 24, 24, 6, 2.2f);
                t.Set(SurfaceType.Rock).Ledge(1f).Flat(6).Ledge(1f).CoinRow(t.X - 8, 2.5f, 3, 1.5f);
                t.Climb(20, 6f).Flat(6).Prop("barrel", 2f);
                float j2 = t.X;
                t.Jump(14f, 3f, 15f, 2f).CoinArc(j2 + 12f, 18f, 7, 5f);
                t.Set(S).Flat(6).Prop("rock_spiky", 2f, 0f, 0f, 0.9f);
                t.Bumps(3, 8f, 1.4f).CoinRow(t.X - 20, 8f, 3, 2f);
                t.Hill(18, 2.4f).Finish();
                Def(W, 20, "desert_10", "Desert Finale", "The ultimate desert gauntlet. Master it to claim the champion's purse.", LevelDifficulty.Extreme, 70f, t, bonus: 200);
            }
        }

        // ------------------------------------------------------------------ Coming soon worlds (data only)

        private static void BuildSnow()
        {
            const string W = "snow_mountain";
            string[] names = { "Frozen Trail", "Powder Fields", "Ice Bridge", "Avalanche Run", "Glacier Gap", "Black Ice", "Summit Push", "Frostbite Ridge", "Whiteout", "Mountain Finale" };
            for (int i = 0; i < 10; i++)
            {
                var t = new Track(300 + i);
                t.Set(SurfaceType.Snow);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Hill(20 + i, 2.4f + i * 0.2f).CoinArc(t.X - 20 - i, 20 + i, 5, 1.8f);
                if (i >= 2) t.Patch(SurfaceType.Ice, 12 + i * 2);
                t.Flat(8).Prop("snow_rock", 3f);
                t.Climb(16 + i, 3f + i * 0.6f).Flat(6).CoinRow(t.X - 5, 2.5f, 3).Drop(16, 3f + i * 0.5f);
                if (i >= 4) { float j = t.X; t.Jump(10f, 1.6f + i * 0.1f, 7f + i * 0.5f).CoinArc(j + 8f, 10f, 4, 3f); }
                if (i >= 6) t.Patch(SurfaceType.Ice, 16).Prop("snow_rock", 4f, 0f, 0f, 0.8f);
                t.Hill(16, 2f).Finish();
                Def(W, 21 + i, $"snow_{i + 1:00}", names[i], "Coming soon in the next update.", (LevelDifficulty)Mathf.Clamp(1 + i / 2, 1, 5), 45f + i * 5f, t, available: false, bonus: i == 9 ? 250 : 0);
            }
        }

        private static void BuildJungle()
        {
            const string W = "jungle_challenge";
            string[] names = { "Canopy Path", "Vine Valley", "River Rapids", "Temple Steps", "Root Maze", "Monsoon", "Lost Bridge", "Jaguar Leap", "Tribal Trial", "Jungle Finale" };
            for (int i = 0; i < 10; i++)
            {
                var t = new Track(400 + i);
                t.Set(SurfaceType.Grass);
                t.Flat(14).CoinRow(t.X - 8, 3f, 3);
                t.Bumps(3 + i / 3, 6f, 0.8f + i * 0.1f).CoinRow(t.X - 18, 6f, 3, 1.5f);
                t.Patch(SurfaceType.Mud, 12 + i * 2);
                if (i >= 2) t.Pit(SurfaceType.Water, 12 + i, 1.0f);
                t.Flat(6).Prop("log_large", 3f);
                t.Climb(16 + i, 3f + i * 0.5f).Set(SurfaceType.Rock).Flat(8).CoinRow(t.X - 6, 2.5f, 3).Set(SurfaceType.Grass).Drop(16, 3f + i * 0.4f);
                if (i >= 4) { float j = t.X; t.Jump(10f, 1.8f, 8f + i * 0.4f).CoinArc(j + 8f, 11f, 5, 3.2f); }
                if (i >= 7) t.Prop("rock_spiky", 3f, 0f, 0f, 0.9f);
                t.Hill(16, 2f).Finish();
                Def(W, 31 + i, $"jungle_{i + 1:00}", names[i], "Coming soon in the next update.", (LevelDifficulty)Mathf.Clamp(1 + i / 2, 1, 5), 48f + i * 5f, t, available: false, bonus: i == 9 ? 300 : 0);
            }
        }

        public static LevelData Load(string worldFolder, int number, string id) => AssetDatabase.LoadAssetAtPath<LevelData>($"{Folder}/{worldFolder}/Level_{number:00}_{id}.asset");
    }
}
