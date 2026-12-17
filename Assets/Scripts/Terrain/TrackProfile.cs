using System.Collections.Generic;
using MudRider.Level;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Terrain
{
    /// <summary>
    /// Densely sampled version of a level's control points. Smooth (Catmull-Rom) between normal points,
    /// straight through points flagged sharp. Provides height and slope queries for placement.
    /// </summary>
    public class TrackProfile
    {
        public struct Sample
        {
            public float x;
            public float y;
            public SurfaceType surface; // surface of the segment that starts at this sample
        }

        private readonly List<Sample> _samples = new List<Sample>();

        public IReadOnlyList<Sample> Samples => _samples;
        public float MinX { get; private set; }
        public float MaxX { get; private set; }
        public float MinY { get; private set; }
        public float MaxY { get; private set; }

        public TrackProfile(IReadOnlyList<TerrainPoint> points, float sampleSpacing = 0.5f)
        {
            Build(points, sampleSpacing);
        }

        private void Build(IReadOnlyList<TerrainPoint> points, float spacing)
        {
            _samples.Clear();
            if (points == null || points.Count < 2)
            {
                _samples.Add(new Sample { x = 0f, y = 0f, surface = SurfaceType.Dirt });
                _samples.Add(new Sample { x = 50f, y = 0f, surface = SurfaceType.Dirt });
                Finish();
                return;
            }

            for (int i = 0; i < points.Count - 1; i++)
            {
                var p1 = points[i];
                var p2 = points[i + 1];
                var p0 = i > 0 ? points[i - 1] : new TerrainPoint(p1.x - (p2.x - p1.x), p1.y - (p2.y - p1.y));
                var p3 = i + 2 < points.Count ? points[i + 2] : new TerrainPoint(p2.x + (p2.x - p1.x), p2.y + (p2.y - p1.y));

                float length = Mathf.Max(0.01f, p2.x - p1.x);
                int steps = Mathf.Max(1, Mathf.CeilToInt(length / spacing));
                bool linear = p1.sharp || p2.sharp || p1.surface == SurfaceType.Gap;

                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    Vector2 pos;
                    if (linear)
                    {
                        pos = Vector2.Lerp(new Vector2(p1.x, p1.y), new Vector2(p2.x, p2.y), t);
                    }
                    else
                    {
                        // Tangent control: when a neighbour is sharp, mirror to avoid overshoot into it.
                        Vector2 c0 = p0.sharp ? new Vector2(p1.x - (p2.x - p1.x), p1.y - (p2.y - p1.y)) : new Vector2(p0.x, p0.y);
                        Vector2 c3 = p3.sharp ? new Vector2(p2.x + (p2.x - p1.x), p2.y + (p2.y - p1.y)) : new Vector2(p3.x, p3.y);
                        pos = MathUtil.CatmullRom(c0, new Vector2(p1.x, p1.y), new Vector2(p2.x, p2.y), c3, t);
                        // Keep x monotonic so height lookups stay valid.
                        pos.x = Mathf.Lerp(p1.x, p2.x, t);
                    }

                    _samples.Add(new Sample { x = pos.x, y = pos.y, surface = p1.surface });
                }
            }

            var last = points[points.Count - 1];
            _samples.Add(new Sample { x = last.x, y = last.y, surface = last.surface == SurfaceType.Gap ? SurfaceType.Dirt : last.surface });
            Finish();
        }

        private void Finish()
        {
            MinX = _samples[0].x;
            MaxX = _samples[_samples.Count - 1].x;
            MinY = float.MaxValue;
            MaxY = float.MinValue;
            foreach (var s in _samples)
            {
                if (s.surface == SurfaceType.Gap) continue;
                MinY = Mathf.Min(MinY, s.y);
                MaxY = Mathf.Max(MaxY, s.y);
            }
            if (MinY == float.MaxValue) { MinY = 0f; MaxY = 0f; }
        }

        private int FindSegment(float x)
        {
            int lo = 0;
            int hi = _samples.Count - 2;
            if (x <= _samples[0].x) return 0;
            if (x >= _samples[hi + 1].x) return hi;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (_samples[mid].x <= x) lo = mid; else hi = mid - 1;
            }
            return lo;
        }

        public float GetHeight(float x)
        {
            int i = FindSegment(x);
            var a = _samples[i];
            var b = _samples[i + 1];
            float t = Mathf.InverseLerp(a.x, b.x, x);
            return Mathf.Lerp(a.y, b.y, t);
        }

        /// <summary>Slope angle in degrees at x (positive = uphill when moving right).</summary>
        public float GetSlopeAngle(float x)
        {
            int i = FindSegment(x);
            var a = _samples[i];
            var b = _samples[i + 1];
            return Mathf.Atan2(b.y - a.y, Mathf.Max(0.0001f, b.x - a.x)) * Mathf.Rad2Deg;
        }

        public SurfaceType GetSurface(float x)
        {
            int i = FindSegment(x);
            return _samples[i].surface;
        }

        public bool IsGap(float x) => GetSurface(x) == SurfaceType.Gap;

        /// <summary>Contiguous runs of the same surface, as index ranges [start, end] inclusive of samples.</summary>
        public List<(int start, int end, SurfaceType surface)> GetRuns()
        {
            var runs = new List<(int, int, SurfaceType)>();
            int runStart = 0;
            for (int i = 1; i < _samples.Count; i++)
            {
                bool lastSample = i == _samples.Count - 1;
                if (_samples[i].surface != _samples[runStart].surface || lastSample)
                {
                    int end = lastSample && _samples[i].surface == _samples[runStart].surface ? i : i;
                    runs.Add((runStart, end, _samples[runStart].surface));
                    runStart = i;
                }
            }
            return runs;
        }
    }
}
