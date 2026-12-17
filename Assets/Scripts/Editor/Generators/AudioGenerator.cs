using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Synthesises every sound effect and both music loops as WAV files. All audio is generated
    /// here from oscillators and noise, so it is original and licence-free.
    /// </summary>
    public static class AudioGenerator
    {
        public const int SampleRate = 44100;
        public const string BikeFolder = "Assets/Audio/Bike";
        public const string EnvFolder = "Assets/Audio/Environment";
        public const string UIFolder = "Assets/Audio/UI";
        public const string MusicFolder = "Assets/Audio/Music";

        private static Random _rng = new Random(1337);

        // ------------------------------------------------------------------ primitives

        private static float Noise() => (float)(_rng.NextDouble() * 2.0 - 1.0);
        private static float Env(float t, float attack, float decay, float total) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay) * (t < total ? 1f : 0f);
        private static float Saw(float phase) => 2f * (phase - Mathf.Floor(phase + 0.5f));
        private static float Square(float phase, float duty = 0.5f) => Mathf.Repeat(phase, 1f) < duty ? 1f : -1f;
        private static float Tri(float phase) => 1f - 4f * Mathf.Abs(Mathf.Repeat(phase, 1f) - 0.5f);
        private static float Sine(float phase) => Mathf.Sin(phase * Mathf.PI * 2f);

        private sealed class OnePole
        {
            private float _y;
            public float Process(float x, float cutoffHz)
            {
                float a = Mathf.Clamp01(1f - Mathf.Exp(-2f * Mathf.PI * cutoffHz / SampleRate));
                _y += a * (x - _y);
                return _y;
            }
        }

        private static float[] Render(float seconds, Func<float, int, float> fn)
        {
            int n = Mathf.RoundToInt(seconds * SampleRate);
            var buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                buf[i] = fn(i / (float)SampleRate, i);
            }
            return buf;
        }

        private static void Normalize(float[] buf, float peak = 0.9f)
        {
            float max = 0.0001f;
            foreach (var s in buf) max = Mathf.Max(max, Mathf.Abs(s));
            float g = peak / max;
            for (int i = 0; i < buf.Length; i++) buf[i] = Mathf.Clamp(buf[i] * g, -1f, 1f);
        }

        private static void FadeEdges(float[] buf, int samples)
        {
            for (int i = 0; i < samples && i < buf.Length; i++)
            {
                float k = i / (float)samples;
                buf[i] *= k;
                buf[buf.Length - 1 - i] *= k;
            }
        }

        private static void WriteWav(string assetPath, float[] mono, float[] right = null)
        {
            EditorHelpers.EnsureFolderOfFile(assetPath);
            int channels = right == null ? 1 : 2;
            int n = mono.Length;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                int dataBytes = n * channels * 2;
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)channels);
                bw.Write(SampleRate);
                bw.Write(SampleRate * channels * 2);
                bw.Write((short)(channels * 2));
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);
                for (int i = 0; i < n; i++)
                {
                    bw.Write((short)Mathf.RoundToInt(Mathf.Clamp(mono[i], -1f, 1f) * 32767f));
                    if (right != null) bw.Write((short)Mathf.RoundToInt(Mathf.Clamp(right[i], -1f, 1f) * 32767f));
                }
                File.WriteAllBytes(Path.GetFullPath(assetPath), ms.ToArray());
            }
        }

        private static void Import(string assetPath, bool music, bool loop)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return;
            importer.forceToMono = !music;
            importer.loadInBackground = music;
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = music ? 0.6f : 1f;
            settings.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            settings.preloadAudioData = !music;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        private static void Sfx(string folder, string name, float[] data, bool loop = false)
        {
            string path = $"{folder}/{name}.wav";
            WriteWav(path, data);
            Import(path, false, loop);
        }

        // ------------------------------------------------------------------ SFX

        public static void GenerateSfx()
        {
            _rng = new Random(1337);

            // Engine loop: exactly 60 cycles of a 60 Hz pulse train in 1s so the loop is seamless.
            {
                var lp = new OnePole();
                float f = 60f;
                var buf = Render(1f, (t, i) =>
                {
                    float ph = t * f;
                    float pulse = Mathf.Pow(Mathf.Max(0f, Sine(ph)), 6f) * 1.2f + Saw(ph) * 0.35f + Square(ph * 0.5f, 0.3f) * 0.25f;
                    pulse += Noise() * 0.12f;
                    return lp.Process(pulse, 1800f);
                });
                Normalize(buf, 0.8f);
                Sfx(BikeFolder, "EngineLoop", buf, true);
            }
            {
                var lp = new OnePole();
                float f = 30f;
                var buf = Render(1f, (t, i) =>
                {
                    float ph = t * f;
                    float pulse = Mathf.Pow(Mathf.Max(0f, Sine(ph)), 4f) + Saw(ph) * 0.3f + Noise() * 0.08f;
                    return lp.Process(pulse, 900f);
                });
                Normalize(buf, 0.7f);
                Sfx(BikeFolder, "EngineIdleLoop", buf, true);
            }
            {
                var lp = new OnePole();
                var buf = Render(1f, (t, i) =>
                {
                    float n = lp.Process(Noise(), 700f);
                    float rumble = Sine(t * 24f) * 0.3f;
                    return n * (0.8f + 0.2f * Sine(t * 7f)) + rumble * n;
                });
                FadeEdges(buf, 400);
                Normalize(buf, 0.6f);
                Sfx(BikeFolder, "WheelRollLoop", buf, true);
            }
            {
                var buf = Render(0.7f, (t, i) =>
                {
                    float f = 2400f + Sine(t * 9f) * 180f;
                    return (Sine(t * f) * 0.6f + Sine(t * f * 1.5f) * 0.25f + Noise() * 0.15f) * Env(t, 0.03f, 0.25f, 0.7f);
                });
                Normalize(buf, 0.55f);
                Sfx(BikeFolder, "BrakeSqueal", buf);
            }
            {
                var lp = new OnePole();
                var buf = Render(0.45f, (t, i) =>
                {
                    float cutoff = Mathf.Lerp(600f, 5000f, t / 0.45f);
                    return lp.Process(Noise(), cutoff) * Env(t, 0.05f, 0.18f, 0.45f);
                });
                Normalize(buf, 0.6f);
                Sfx(BikeFolder, "Jump", buf);
            }
            {
                var lp = new OnePole();
                var buf = Render(0.5f, (t, i) =>
                {
                    float thump = Sine(t * Mathf.Lerp(140f, 50f, Mathf.Clamp01(t * 6f))) * Env(t, 0.004f, 0.12f, 0.5f);
                    float grit = lp.Process(Noise(), 1200f) * Env(t, 0.002f, 0.08f, 0.5f);
                    return thump * 1.1f + grit * 0.6f;
                });
                Normalize(buf, 0.85f);
                Sfx(BikeFolder, "Landing", buf);
            }
            {
                var lp = new OnePole();
                var buf = Render(1.2f, (t, i) =>
                {
                    float crunch = lp.Process(Noise(), Mathf.Lerp(4000f, 400f, t)) * Env(t, 0.003f, 0.35f, 1.2f);
                    float boom = Sine(t * Mathf.Lerp(90f, 35f, Mathf.Clamp01(t * 2f))) * Env(t, 0.005f, 0.3f, 1.2f);
                    float clank = Sine(t * 1900f) * Env(t, 0.001f, 0.05f, 1.2f) * 0.4f + Sine(t * 2600f) * Env(t - 0.06f, 0.001f, 0.06f, 1.2f) * 0.3f;
                    return crunch + boom * 0.9f + clank;
                });
                Normalize(buf, 0.95f);
                Sfx(BikeFolder, "Crash", buf);
            }
            {
                var buf = Render(0.25f, (t, i) => Sine(t * Mathf.Lerp(120f, 70f, t * 4f)) * Env(t, 0.002f, 0.06f, 0.25f) + Noise() * 0.2f * Env(t, 0.001f, 0.02f, 0.25f));
                Normalize(buf, 0.6f);
                Sfx(BikeFolder, "SuspensionThud", buf);
            }
            {
                var lp = new OnePole();
                var buf = Render(0.6f, (t, i) =>
                {
                    float n = lp.Process(Noise(), Mathf.Lerp(900f, 300f, t / 0.6f)) * Env(t, 0.01f, 0.2f, 0.6f);
                    float glug = Sine(t * (180f + Sine(t * 6f) * 40f)) * Env(t, 0.02f, 0.15f, 0.6f) * 0.5f;
                    return n * 1.2f + glug;
                });
                Normalize(buf, 0.7f);
                Sfx(EnvFolder, "MudSplash", buf);
            }
            {
                var lp = new OnePole();
                var hp = new OnePole();
                var buf = Render(0.8f, (t, i) =>
                {
                    float raw = Noise();
                    float low = lp.Process(raw, 2500f);
                    float band = low - hp.Process(low, 500f);
                    float bubbles = Sine(t * (600f + Sine(t * 13f) * 300f)) * Env(t - 0.1f, 0.02f, 0.2f, 0.8f) * 0.25f;
                    return band * Env(t, 0.01f, 0.25f, 0.8f) * 1.3f + bubbles;
                });
                Normalize(buf, 0.75f);
                Sfx(EnvFolder, "WaterSplash", buf);
            }
            {
                var buf = Render(0.7f, (t, i) =>
                {
                    float f = 90f + Sine(t * 3f) * 25f;
                    float creak = Saw(t * f) * 0.5f + Square(t * f * 1.01f, 0.2f) * 0.2f;
                    return creak * Env(t, 0.05f, 0.3f, 0.7f) * (0.6f + 0.4f * Sine(t * 28f));
                });
                Normalize(buf, 0.5f);
                Sfx(EnvFolder, "WoodCreak", buf);
            }
            {
                var buf = Render(0.3f, (t, i) => (Sine(t * 1500f) * 0.5f + Sine(t * 2300f) * 0.3f + Noise() * 0.6f) * Env(t, 0.001f, 0.04f, 0.3f));
                Normalize(buf, 0.7f);
                Sfx(EnvFolder, "RockHit", buf);
            }
            // UI & feedback
            {
                var buf = Render(0.45f, (t, i) =>
                {
                    float a = Sine(t * 1046.5f) * Env(t, 0.002f, 0.12f, 0.45f);
                    float b = Sine(t * 1568f) * Env(t - 0.07f, 0.002f, 0.18f, 0.45f);
                    return a + b * 0.9f;
                });
                Normalize(buf, 0.65f);
                Sfx(UIFolder, "CoinCollect", buf);
            }
            {
                float[] notes = { 659.25f, 830.6f, 987.8f };
                var buf = Render(0.7f, (t, i) =>
                {
                    float s = 0f;
                    for (int k = 0; k < notes.Length; k++) s += Tri(t * notes[k]) * Env(t - k * 0.08f, 0.005f, 0.22f, 0.7f);
                    return s;
                });
                Normalize(buf, 0.7f);
                Sfx(UIFolder, "Checkpoint", buf);
            }
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                var buf = Render(1.8f, (t, i) =>
                {
                    float s = 0f;
                    for (int k = 0; k < notes.Length; k++)
                    {
                        float start = k * 0.14f;
                        float dur = k == notes.Length - 1 ? 0.9f : 0.3f;
                        s += (Saw(t * notes[k]) * 0.35f + Sine(t * notes[k]) * 0.6f + Sine(t * notes[k] * 2f) * 0.15f) * Env(t - start, 0.01f, dur, 1.8f);
                    }
                    return s;
                });
                Normalize(buf, 0.8f);
                Sfx(UIFolder, "LevelComplete", buf);
            }
            {
                var buf = Render(0.6f, (t, i) => (Sine(t * 1760f) + Sine(t * 2637f) * 0.5f) * Env(t, 0.003f, 0.2f, 0.6f));
                Normalize(buf, 0.65f);
                Sfx(UIFolder, "StarEarned", buf);
            }
            {
                var buf = Render(0.18f, (t, i) => Square(t * 880f, 0.5f) * 0.4f * Env(t, 0.002f, 0.05f, 0.18f) + Sine(t * 880f) * Env(t, 0.002f, 0.06f, 0.18f));
                Normalize(buf, 0.6f);
                Sfx(UIFolder, "CountdownTick", buf);
            }
            {
                var buf = Render(0.7f, (t, i) => (Sine(t * 1318.5f) + Square(t * 1318.5f) * 0.3f + Sine(t * 1975f) * 0.3f) * Env(t, 0.003f, 0.25f, 0.7f));
                Normalize(buf, 0.7f);
                Sfx(UIFolder, "CountdownGo", buf);
            }
            {
                var buf = Render(0.12f, (t, i) => Sine(t * Mathf.Lerp(1200f, 700f, t / 0.12f)) * Env(t, 0.002f, 0.03f, 0.12f));
                Normalize(buf, 0.6f);
                Sfx(UIFolder, "ButtonClick", buf);
            }
            {
                var buf = Render(0.14f, (t, i) => Sine(t * Mathf.Lerp(700f, 420f, t / 0.14f)) * Env(t, 0.002f, 0.04f, 0.14f));
                Normalize(buf, 0.55f);
                Sfx(UIFolder, "ButtonBack", buf);
            }
            {
                float[] notes = { 1046.5f, 1318.5f, 1568f, 2093f };
                var buf = Render(0.9f, (t, i) =>
                {
                    float s = 0f;
                    for (int k = 0; k < notes.Length; k++) s += Sine(t * notes[k]) * Env(t - k * 0.06f, 0.003f, 0.2f, 0.9f);
                    s += Noise() * 0.1f * Env(t, 0.001f, 0.03f, 0.9f);
                    return s;
                });
                Normalize(buf, 0.65f);
                Sfx(UIFolder, "Purchase", buf);
            }
            {
                float[] notes = { 392f, 493.88f, 587.33f, 783.99f };
                var buf = Render(1.4f, (t, i) =>
                {
                    float s = 0f;
                    for (int k = 0; k < notes.Length; k++) s += (Sine(t * notes[k]) + Tri(t * notes[k] * 2f) * 0.25f) * Env(t - k * 0.1f, 0.01f, 0.5f, 1.4f);
                    return s;
                });
                Normalize(buf, 0.7f);
                Sfx(UIFolder, "Unlock", buf);
            }
            {
                var buf = Render(0.4f, (t, i) =>
                {
                    float f = t < 0.18f ? 220f : 174.6f;
                    return Square(t * f, 0.4f) * 0.5f * (t < 0.15f || t > 0.2f ? 1f : 0f) * Env(t < 0.2f ? t : t - 0.2f, 0.005f, 0.12f, 0.4f);
                });
                Normalize(buf, 0.5f);
                Sfx(UIFolder, "Error", buf);
            }
            {
                var buf = Render(1.2f, (t, i) =>
                {
                    float s = 0f;
                    for (int k = 0; k < 7; k++)
                    {
                        float f = 1046.5f * Mathf.Pow(2f, (k % 4) * 3f / 12f) * (k >= 4 ? 1.5f : 1f);
                        s += Sine(t * f) * Env(t - k * 0.09f, 0.003f, 0.14f, 1.2f) * 0.7f;
                    }
                    return s;
                });
                Normalize(buf, 0.7f);
                Sfx(UIFolder, "RewardCoins", buf);
            }
        }

        // ------------------------------------------------------------------ music

        private static float NoteHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        /// <summary>
        /// Renders a loopable track: chord pads (detuned saws through a low-pass), a bass line,
        /// a simple drum kit and a lead arpeggio. Stereo with slight spread.
        /// </summary>
        private static void Music(string name, float bpm, int bars, int[][] chords, int[] bassPattern, int[] leadScale, bool energetic, int seed)
        {
            _rng = new Random(seed);
            float beat = 60f / bpm;
            float barLen = beat * 4f;
            float total = barLen * bars;
            int n = Mathf.RoundToInt(total * SampleRate);
            var left = new float[n];
            var right = new float[n];
            var padLp = new OnePole();
            var padLp2 = new OnePole();
            var bassLp = new OnePole();
            var hatHp = new OnePole();
            var rng = new Random(seed);
            // Pre-roll lead notes per 8th.
            int steps = bars * 8;
            var lead = new int[steps];
            for (int s = 0; s < steps; s++)
            {
                lead[s] = rng.NextDouble() < (energetic ? 0.7 : 0.35) ? leadScale[rng.Next(leadScale.Length)] : -1;
            }
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                int bar = Mathf.FloorToInt(t / barLen) % bars;
                float tb = Mathf.Clamp(t - Mathf.Floor(t / barLen) * barLen, 0f, barLen - 1e-5f); // time in bar
                int beatIndex = Mathf.Clamp(Mathf.FloorToInt(tb / beat), 0, 3);
                float tBeat = tb - beatIndex * beat;
                int[] chord = chords[bar % chords.Length];

                // Pad
                float pad = 0f;
                foreach (var midi in chord)
                {
                    float f = NoteHz(midi);
                    pad += Saw(t * f * 1.003f) + Saw(t * f * 0.997f) + Sine(t * f) * 0.5f;
                }
                pad /= chord.Length * 2.5f;
                float cutoff = energetic ? 1400f + 600f * Sine(t / barLen) : 700f + 250f * Sine(t / (barLen * 2f));
                pad = padLp2.Process(padLp.Process(pad, cutoff), cutoff);
                float padEnv = 0.75f + 0.25f * Mathf.Sin(tb / barLen * Mathf.PI);

                // Bass: root note pattern per 8th.
                int eighth = Mathf.Clamp(Mathf.FloorToInt(tb / (beat * 0.5f)), 0, 7);
                int bassNote = chord[0] - 24 + bassPattern[eighth % bassPattern.Length];
                float tEighth = tb - eighth * beat * 0.5f;
                float bass = (Saw(t * NoteHz(bassNote)) * 0.6f + Sine(t * NoteHz(bassNote)) * 0.8f) * Env(tEighth, 0.005f, energetic ? 0.14f : 0.3f, 10f);
                bass = bassLp.Process(bass, 320f);

                // Drums
                float kick = 0f, snare = 0f, hat = 0f;
                bool kickHit = energetic ? (beatIndex == 0 || beatIndex == 2 || (beatIndex == 3 && tBeat > beat * 0.5f)) : (beatIndex == 0 || beatIndex == 2);
                float tKick = (beatIndex == 3 && tBeat > beat * 0.5f && energetic) ? tBeat - beat * 0.5f : tBeat;
                if (kickHit) kick = Sine(tKick * Mathf.Lerp(150f, 45f, Mathf.Clamp01(tKick * 12f))) * Env(tKick, 0.002f, 0.12f, 10f);
                if (beatIndex == 1 || beatIndex == 3)
                {
                    float sn = Noise() * 0.7f + Sine(tBeat * 190f) * 0.4f;
                    snare = sn * Env(tBeat, 0.002f, 0.09f, 10f) * (energetic ? 1f : 0.6f);
                }
                {
                    float tHat = tb - Mathf.Floor(tb / (beat * 0.5f)) * beat * 0.5f;
                    float raw = Noise();
                    float hp = raw - hatHp.Process(raw, 6000f);
                    hat = hp * Env(tHat, 0.001f, energetic ? 0.03f : 0.05f, 10f) * (energetic ? 0.35f : 0.18f);
                }

                // Lead
                int step = Mathf.Clamp(Mathf.FloorToInt(t / (beat * 0.5f)), 0, steps - 1);
                float ld = 0f;
                if (lead[step] >= 0)
                {
                    float tStep = t - Mathf.Floor(t / (beat * 0.5f)) * beat * 0.5f;
                    float f = NoteHz(lead[step] + (energetic ? 12 : 0));
                    ld = (Square(t * f, 0.35f) * 0.3f + Sine(t * f) * 0.5f + Sine(t * f * 2f) * 0.1f) * Env(tStep, 0.01f, 0.18f, 10f);
                }

                float mixL = pad * padEnv * 0.55f + bass * 0.7f + kick * 0.9f + snare * 0.5f + hat * 0.6f + ld * 0.28f;
                float mixR = pad * padEnv * 0.55f + bass * 0.7f + kick * 0.9f + snare * 0.5f + hat * 0.8f + ld * 0.22f;
                // Stereo widen the pad a touch.
                float wide = Sine(t * 0.25f) * 0.1f;
                left[i] = mixL * (1f - wide);
                right[i] = mixR * (1f + wide);
            }
            // Soft clip & normalise.
            for (int i = 0; i < n; i++)
            {
                left[i] = (float)Math.Tanh(left[i] * 1.4f);
                right[i] = (float)Math.Tanh(right[i] * 1.4f);
            }
            Normalize(left, 0.85f);
            Normalize(right, 0.85f);
            FadeEdges(left, 300);
            FadeEdges(right, 300);
            string path = $"{MusicFolder}/{name}.wav";
            WriteWav(path, left, right);
            Import(path, true, true);
        }

        public static void GenerateMusic()
        {
            // Menu: relaxed 96 BPM, Am - F - C - G with a pentatonic lead.
            int[][] menuChords =
            {
                new[] { 57, 60, 64, 67 }, new[] { 53, 57, 60, 64 }, new[] { 48, 52, 55, 60 }, new[] { 55, 59, 62, 67 },
                new[] { 57, 60, 64, 67 }, new[] { 53, 57, 60, 64 }, new[] { 48, 52, 55, 60 }, new[] { 55, 59, 62, 67 },
            };
            Music("MenuTheme", 96f, 8, menuChords, new[] { 0, 0, 7, 0, 0, 12, 7, 0 }, new[] { 69, 72, 74, 76, 79, 81, 84 }, false, 101);

            // Gameplay: driving 140 BPM, Em - C - G - D.
            int[][] playChords =
            {
                new[] { 52, 55, 59, 64 }, new[] { 48, 52, 55, 60 }, new[] { 55, 59, 62, 67 }, new[] { 50, 54, 57, 62 },
                new[] { 52, 55, 59, 64 }, new[] { 48, 52, 55, 60 }, new[] { 55, 59, 62, 67 }, new[] { 50, 54, 57, 62 },
            };
            Music("OffroadDrive", 140f, 8, playChords, new[] { 0, 0, 0, 12, 0, 0, 7, 12 }, new[] { 64, 67, 69, 71, 74, 76, 79 }, true, 202);
        }

        [MenuItem("MudRider/Generate/Audio")]
        public static void GenerateAll()
        {
            GenerateSfx();
            GenerateMusic();
            AssetDatabase.SaveAssets();
            EditorHelpers.Log("Audio generated.");
        }

        public static AudioClip Clip(string folder, string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/{name}.wav");
    }
}
