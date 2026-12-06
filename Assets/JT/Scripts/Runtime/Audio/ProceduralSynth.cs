using System;

namespace JT.Runtime.Audio
{
    /// <summary>
    /// Pure C# sample synthesizer for the cozy cat sound palette (plops, meows, purrs, chimes)
    /// and a lo-fi music loop. It has no Unity dependency, so it can run on a worker thread and
    /// be tested in EditMode. Output is mono float PCM in the range [-1, 1].
    /// </summary>
    public static class ProceduralSynth
    {
        public const int SampleRate = 32000;
        public const float MusicBpm = 84f;
        public const int MusicSteps = 64; // two passes through the four-chord cycle, eighth-note steps

        private enum Wave { Sine, Triangle, Saw }
        private enum NoiseFilter { Lowpass, Bandpass, Highpass }

        // Mix target. When Wrap is true, writes past the end continue at the start so a loop is seamless.
        private sealed class Mix
        {
            public readonly float[] Dry;
            public readonly float[] Send;
            public readonly bool Wrap;
            public readonly Random Rng;

            public Mix(int length, bool wrap, int seed)
            {
                Dry = new float[length];
                Send = new float[length];
                Wrap = wrap;
                Rng = new Random(seed);
            }

            public int Length => Dry.Length;

            public bool TryIndex(int i, out int index)
            {
                if (Wrap)
                {
                    index = ((i % Dry.Length) + Dry.Length) % Dry.Length;
                    return true;
                }
                index = i;
                return i >= 0 && i < Dry.Length;
            }

            public void Add(int i, float value, bool send)
            {
                if (!TryIndex(i, out int index)) return;
                Dry[index] += value;
                if (send) Send[index] += value;
            }
        }

        /// <summary>Duration in seconds of the rendered clip for a cue (includes reverb/delay tail).</summary>
        public static float DurationOf(SfxCue cue)
        {
            switch (cue)
            {
                case SfxCue.Tap: return 0.2f;
                case SfxCue.Pick: return 0.5f;
                case SfxCue.TickUp: return 0.18f;
                case SfxCue.TickDown: return 0.18f;
                case SfxCue.Plot: return 0.35f;
                case SfxCue.Purr: return 1.4f;
                case SfxCue.Cheer: return 1.9f;
                case SfxCue.Nope: return 0.65f;
                case SfxCue.Hint: return 1.9f;
                case SfxCue.Swish: return 0.4f;
                case SfxCue.Win: return 3.6f;
                case SfxCue.Star1:
                case SfxCue.Star2:
                case SfxCue.Star3: return 0.8f;
                case SfxCue.Coin: return 0.55f;
                case SfxCue.Purchase: return 0.9f;
                case SfxCue.ToggleOn:
                case SfxCue.ToggleOff: return 0.22f;
                case SfxCue.Undo: return 0.45f;
                case SfxCue.Aww: return 1.1f;
                case SfxCue.HardWarn: return 0.8f;
                default: return 0.3f;
            }
        }

        /// <summary>Per-cue peak target so cues sit at consistent loudness without clipping.</summary>
        public static float LevelOf(SfxCue cue)
        {
            switch (cue)
            {
                case SfxCue.Tap: return 0.45f;
                case SfxCue.TickUp: return 0.4f;
                case SfxCue.TickDown: return 0.5f;
                case SfxCue.Plot: return 0.9f;
                case SfxCue.Purr: return 0.5f;
                case SfxCue.Swish: return 0.45f;
                case SfxCue.Hint: return 0.55f;
                case SfxCue.ToggleOn:
                case SfxCue.ToggleOff: return 0.4f;
                case SfxCue.Undo: return 0.4f;
                case SfxCue.Aww: return 0.55f;
                case SfxCue.HardWarn: return 0.6f;
                default: return 0.75f;
            }
        }

        public static float[] RenderCue(SfxCue cue)
        {
            int length = Math.Max(1, (int)(DurationOf(cue) * SampleRate));
            var m = new Mix(length, false, 1000 + (int)cue);
            switch (cue)
            {
                case SfxCue.Tap:
                    Tone(m, 0f, 0.07f, 620f, 900f, 0.16f, Wave.Sine);
                    break;
                case SfxCue.Pick:
                    Meow(m, 0f, 700f, false);
                    break;
                case SfxCue.TickUp:
                    Tone(m, 0f, 0.08f, 880f, 1180f, 0.09f, Wave.Triangle);
                    break;
                case SfxCue.TickDown:
                    Tone(m, 0f, 0.09f, 220f, 160f, 0.12f, Wave.Sine);
                    break;
                case SfxCue.Plot:
                    Tone(m, 0f, 0.18f, 210f, 70f, 0.42f, Wave.Sine);
                    Noise(m, 0f, 0.09f, 700f, 700f, 1f, 0.2f, NoiseFilter.Lowpass);
                    break;
                case SfxCue.Purr:
                    Purr(m, 0.12f);
                    break;
                case SfxCue.Cheer:
                    ChordArp(m, 0.1f, 0.07f, 0.4f, 0.15f, 72, 76, 79);
                    break;
                case SfxCue.Nope:
                    Tone(m, 0f, 0.22f, 300f, 170f, 0.13f, Wave.Saw, 0.01f, 700f);
                    Meow(m, 0.08f, 520f, true);
                    break;
                case SfxCue.Hint:
                    Tone(m, 0f, 0.28f, 1318.5f, 0f, 0.12f, Wave.Sine, 0.01f, 0f, false, true);
                    Tone(m, 0.09f, 0.34f, 1760f, 0f, 0.1f, Wave.Sine, 0.01f, 0f, false, true);
                    break;
                case SfxCue.Swish:
                    Noise(m, 0f, 0.26f, 400f, 2600f, 1.2f, 0.14f, NoiseFilter.Bandpass);
                    break;
                case SfxCue.Star1:
                    StarChime(m, 79); // G5
                    break;
                case SfxCue.Star2:
                    StarChime(m, 83); // B5
                    break;
                case SfxCue.Star3:
                    StarChime(m, 86); // D6
                    Tone(m, 0.05f, 0.5f, Hz(98), 0f, 0.05f, Wave.Sine, 0.01f, 0f, false, true);
                    break;
                case SfxCue.Coin:
                    Tone(m, 0f, 0.07f, 1568f, 0f, 0.14f, Wave.Sine, 0.003f, 0f, false, true);
                    Tone(m, 0.06f, 0.3f, 2093f, 0f, 0.14f, Wave.Sine, 0.003f, 0f, false, true);
                    break;
                case SfxCue.Purchase:
                    Tone(m, 0f, 0.07f, 1568f, 0f, 0.12f, Wave.Sine, 0.003f, 0f, false, true);
                    Tone(m, 0.06f, 0.3f, 2093f, 0f, 0.12f, Wave.Sine, 0.003f, 0f, false, true);
                    ChordArp(m, 0.2f, 0.07f, 0.4f, 0.1f, 76, 79, 84);
                    break;
                case SfxCue.ToggleOn:
                    Tone(m, 0f, 0.09f, 520f, 780f, 0.16f, Wave.Triangle);
                    break;
                case SfxCue.ToggleOff:
                    Tone(m, 0f, 0.09f, 520f, 340f, 0.16f, Wave.Triangle);
                    break;
                case SfxCue.Undo:
                    Noise(m, 0f, 0.24f, 2600f, 450f, 1.2f, 0.14f, NoiseFilter.Bandpass);
                    break;
                case SfxCue.Aww:
                    // Soft, sympathetic two-note sigh: never harsh or punishing.
                    Tone(m, 0f, 0.4f, 392f, 330f, 0.12f, Wave.Triangle, 0.02f, 900f);
                    Tone(m, 0.22f, 0.5f, 330f, 247f, 0.12f, Wave.Triangle, 0.02f, 800f);
                    break;
                case SfxCue.HardWarn:
                    Tone(m, 0f, 0.2f, 196f, 0f, 0.14f, Wave.Saw, 0.01f, 600f);
                    Tone(m, 0.16f, 0.34f, 165f, 0f, 0.14f, Wave.Saw, 0.01f, 520f);
                    break;
                case SfxCue.Win:
                    ChordArp(m, 0.12f, 0.09f, 0.7f, 0.17f, 72, 76, 79, 84, 88);
                    Meow(m, 0.6f, 800f, false);
                    Purr(m, 0.9f);
                    break;
            }

            float[] result = Finish(m, 0.36f, 0.3f, 0.35f);
            Normalize(result, LevelOf(cue));
            FadeEnds(result, 0.004f, 0.012f);
            return result;
        }

        /// <summary>Renders the seamless lo-fi loop (about 23 seconds at 84 BPM).</summary>
        public static float[] RenderMusic()
        {
            float eighth = 60f / MusicBpm / 2f;
            int length = (int)Math.Round(MusicSteps * eighth * SampleRate);
            var m = new Mix(length, true, 4242);

            int[][] pads = { new[] { 64, 67, 71 }, new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 59, 62, 64 } };
            int[] roots = { 48, 45, 41, 43 };
            int[][] melody =
            {
                new[] { 76, 0, 0, 79, 0, 76, 0, 74 },
                new[] { 72, 0, 76, 0, 0, 74, 0, 0 },
                new[] { 69, 0, 72, 0, 76, 0, 74, 0 },
                new[] { 79, 0, 74, 0, 71, 0, 0, 0 }
            };

            for (int step = 0; step < MusicSteps; step++)
            {
                float t = step * eighth;
                int s = step % 8;
                int bar = (step / 8) % 4;

                if (s == 0)
                {
                    for (int p = 0; p < pads[bar].Length; p++)
                        Tone(m, t, eighth * 8f * 0.98f, Hz(pads[bar][p]), 0f, 0.035f, Wave.Triangle, 0.7f, 1100f, true, true);
                }
                if (s == 0 || s == 4)
                {
                    Tone(m, t, eighth * 2.2f, Hz(roots[bar]), 0f, 0.2f, Wave.Sine, 0.02f);
                    Tone(m, t, 0.16f, 120f, 48f, 0.13f, Wave.Sine);
                }
                if (s == 2 || s == 6)
                    Noise(m, t, 0.09f, 1800f, 1800f, 0.8f, 0.04f, NoiseFilter.Bandpass);
                if (s % 2 == 1)
                    Noise(m, t, 0.035f, 6500f, 6500f, 1f, 0.022f, NoiseFilter.Highpass);

                int note = melody[bar][s];
                if (note != 0 && m.Rng.NextDouble() > 0.12)
                    Tone(m, t, 0.55f, Hz(note), 0f, 0.075f, Wave.Triangle, 0.005f, 0f, false, true);
            }

            float[] result = Finish(m, 0.36f, 0.3f, 0.35f);
            Normalize(result, 0.6f);
            return result;
        }

        // A bell-like star chime: a bright fundamental plus a quiet octave shimmer, both through the reverb send.
        private static void StarChime(Mix m, int midi)
        {
            Tone(m, 0f, 0.5f, Hz(midi), 0f, 0.16f, Wave.Sine, 0.004f, 0f, false, true);
            Tone(m, 0f, 0.35f, Hz(midi + 12), 0f, 0.06f, Wave.Sine, 0.004f, 0f, false, true);
        }

        private static float Hz(int midi)
        {
            return 440f * (float)Math.Pow(2.0, (midi - 69) / 12.0);
        }

        // ---- voices ------------------------------------------------------------

        private static void ChordArp(Mix m, float start, float spacing, float dur, float vol, params int[] notes)
        {
            for (int i = 0; i < notes.Length; i++)
                Tone(m, start + (i * spacing), dur, Hz(notes[i]), 0f, vol, Wave.Triangle, 0.01f, 0f, false, true);
        }

        private static void Tone(Mix m, float t, float dur, float f0, float f1, float vol, Wave wave,
            float attack = 0.01f, float lowpassHz = 0f, bool hold = false, bool send = false)
        {
            int start = (int)(t * SampleRate);
            int count = (int)(dur * SampleRate);
            if (count <= 0) return;

            double phase = 0.0;
            float lp = 0f;
            float lpA = lowpassHz > 0f ? OnePoleCoefficient(lowpassHz) : 1f;
            bool sweep = f1 > 0f && Math.Abs(f1 - f0) > 0.001f;
            float ratio = sweep ? f1 / f0 : 1f;

            for (int n = 0; n < count; n++)
            {
                float x = (float)n / SampleRate;
                float frac = (float)n / count;
                float f = sweep ? f0 * (float)Math.Pow(ratio, frac) : f0;
                phase += f / SampleRate;
                phase -= Math.Floor(phase);

                float s = WaveAt(wave, (float)phase);
                if (lowpassHz > 0f)
                {
                    lp += lpA * (s - lp);
                    s = lp;
                }
                m.Add(start + n, s * Envelope(x, dur, vol, attack, hold), send);
            }
        }

        // Mirrors the attack/hold/exponential-release shape used by the original WebAudio prototype.
        private static float Envelope(float x, float dur, float vol, float attack, bool hold)
        {
            const float floor = 0.0001f;
            if (attack > 0f && x < attack)
                return floor + ((vol - floor) * (x / attack));
            float releaseStart = hold ? dur * 0.7f : attack;
            if (x < releaseStart) return vol;
            float span = Math.Max(0.0001f, dur - releaseStart);
            float u = Math.Min(1f, (x - releaseStart) / span);
            return vol * (float)Math.Pow(floor / vol, u);
        }

        private static float WaveAt(Wave wave, float phase)
        {
            switch (wave)
            {
                case Wave.Triangle: return 1f - (4f * Math.Abs(phase - 0.5f)) ;
                case Wave.Saw: return (2f * phase) - 1f;
                default: return (float)Math.Sin(phase * Math.PI * 2.0);
            }
        }

        private static void Noise(Mix m, float t, float dur, float f0, float f1, float q, float vol, NoiseFilter type)
        {
            int start = (int)(t * SampleRate);
            int count = (int)(dur * SampleRate);
            if (count <= 0) return;

            float low = 0f, band = 0f, hp = 0f;
            bool sweep = Math.Abs(f1 - f0) > 0.001f;
            float ratio = sweep ? f1 / f0 : 1f;

            for (int n = 0; n < count; n++)
            {
                float x = (float)n / SampleRate;
                float frac = (float)n / count;
                float fc = sweep ? f0 * (float)Math.Pow(ratio, frac) : f0;
                float white = (float)((m.Rng.NextDouble() * 2.0) - 1.0);
                float y;
                switch (type)
                {
                    case NoiseFilter.Bandpass:
                    {
                        // Chamberlin state-variable filter; keep fc below sampleRate / 6 for stability.
                        float f = 2f * (float)Math.Sin(Math.PI * Math.Min(fc, SampleRate / 6.5f) / SampleRate);
                        float q1 = 1f / Math.Max(0.3f, q);
                        low += f * band;
                        float high = white - low - (q1 * band);
                        band += f * high;
                        y = band * q1;
                        break;
                    }
                    case NoiseFilter.Highpass:
                    {
                        float a = OnePoleCoefficient(fc);
                        hp += a * (white - hp);
                        y = white - hp;
                        break;
                    }
                    default:
                    {
                        float a = OnePoleCoefficient(fc);
                        low += a * (white - low);
                        y = low;
                        break;
                    }
                }
                m.Add(start + n, y * Envelope(x, dur, vol, 0.005f, false), false);
            }
        }

        // A cat meow: a vibrato sawtooth shaped by a sweeping band-pass formant.
        private static void Meow(Mix m, float t, float baseHz, bool sad)
        {
            const float dur = 0.4f;
            int start = (int)(t * SampleRate);
            int count = (int)(dur * SampleRate);
            double phase = 0.0;
            float low = 0f, band = 0f;

            for (int n = 0; n < count; n++)
            {
                float x = (float)n / SampleRate;
                float f;
                if (x < 0.12f) f = Lerp(baseHz * 0.8f, sad ? baseHz * 0.7f : baseHz * 1.25f, x / 0.12f);
                else if (x < 0.32f) f = Lerp(sad ? baseHz * 0.7f : baseHz * 1.25f, sad ? baseHz * 0.5f : baseHz * 0.85f, (x - 0.12f) / 0.2f);
                else f = sad ? baseHz * 0.5f : baseHz * 0.85f;
                f += 14f * (float)Math.Sin(2.0 * Math.PI * 6.5 * x);

                phase += f / SampleRate;
                phase -= Math.Floor(phase);
                float saw = (2f * (float)phase) - 1f;

                float formant;
                if (x < 0.14f) formant = Lerp(900f, 1800f, x / 0.14f);
                else if (x < 0.32f) formant = Lerp(1800f, 1000f, (x - 0.14f) / 0.18f);
                else formant = 1000f;

                const float q = 4f;
                float fc = 2f * (float)Math.Sin(Math.PI * formant / SampleRate);
                low += fc * band;
                float high = saw - low - ((1f / q) * band);
                band += fc * high;
                float voiced = band * (1f / q) * 2.4f;

                float env;
                if (x < 0.05f) env = 0.0001f + (0.2999f * (x / 0.05f));
                else if (x < 0.2f) env = 0.3f;
                else env = 0.3f * (float)Math.Pow(0.0001f / 0.3f, Math.Min(1f, (x - 0.2f) / 0.16f));
                m.Add(start + n, voiced * env, false);
            }
        }

        // Soft purr: low-passed noise amplitude-modulated at about 24 Hz.
        private static void Purr(Mix m, float t)
        {
            const float dur = 1.1f;
            int start = (int)(t * SampleRate);
            int count = (int)(dur * SampleRate);
            float lp = 0f;
            float a = OnePoleCoefficient(260f);

            for (int n = 0; n < count; n++)
            {
                float x = (float)n / SampleRate;
                float white = (float)((m.Rng.NextDouble() * 2.0) - 1.0);
                lp += a * (white - lp);
                float mod = 0.5f + (0.5f * (float)Math.Sin(2.0 * Math.PI * 24.0 * x));

                float env;
                if (x < 0.15f) env = 0.0001f + (0.4999f * (x / 0.15f));
                else if (x < 0.6f) env = 0.5f;
                else env = 0.5f * (float)Math.Pow(0.0001f / 0.5f, Math.Min(1f, (x - 0.6f) / 0.4f));
                m.Add(start + n, lp * 5f * mod * env, false);
            }
        }

        // ---- mix-down ----------------------------------------------------------

        // Feedback delay on the send bus, then the sum of dry and wet.
        private static float[] Finish(Mix m, float delaySeconds, float feedback, float wet)
        {
            int length = m.Length;
            int delay = Math.Max(1, (int)(delaySeconds * SampleRate));
            var echo = new float[length];
            int passes = m.Wrap ? 2 : 1;

            for (int pass = 0; pass < passes; pass++)
            {
                for (int i = 0; i < length; i++)
                {
                    int src = i - delay;
                    float delayed = 0f;
                    float delayedEcho = 0f;
                    if (src >= 0)
                    {
                        delayed = m.Send[src];
                        delayedEcho = echo[src];
                    }
                    else if (m.Wrap)
                    {
                        int wrapped = src + length;
                        delayed = m.Send[wrapped];
                        delayedEcho = echo[wrapped];
                    }
                    echo[i] = delayed + (feedback * delayedEcho);
                }
            }

            var output = new float[length];
            for (int i = 0; i < length; i++)
                output[i] = m.Dry[i] + (wet * echo[i]);
            return output;
        }

        private static void Normalize(float[] data, float peakTarget)
        {
            float peak = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float v = Math.Abs(data[i]);
                if (v > peak) peak = v;
            }
            if (peak < 0.0001f) return;
            float gain = peakTarget / peak;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
        }

        private static void FadeEnds(float[] data, float fadeInSeconds, float fadeOutSeconds)
        {
            int fadeIn = Math.Min(data.Length / 2, (int)(fadeInSeconds * SampleRate));
            int fadeOut = Math.Min(data.Length / 2, (int)(fadeOutSeconds * SampleRate));
            for (int i = 0; i < fadeIn; i++) data[i] *= (float)i / fadeIn;
            for (int i = 0; i < fadeOut; i++) data[data.Length - 1 - i] *= (float)i / fadeOut;
        }

        private static float OnePoleCoefficient(float hz)
        {
            return 1f - (float)Math.Exp(-2.0 * Math.PI * hz / SampleRate);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + ((b - a) * Math.Max(0f, Math.Min(1f, t)));
        }
    }
}
