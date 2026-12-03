using System;
using JT.Runtime.Audio;
using NUnit.Framework;

namespace JT.Domain.Tests
{
    public sealed class ProceduralSynthTests
    {
        private static readonly SfxCue[] AllCues = (SfxCue[])Enum.GetValues(typeof(SfxCue));

        [Test]
        public void EveryCue_RendersAudibleFiniteSamplesWithinRange()
        {
            foreach (SfxCue cue in AllCues)
            {
                float[] samples = ProceduralSynth.RenderCue(cue);
                Assert.That(samples.Length, Is.GreaterThan(ProceduralSynth.SampleRate / 20), cue + " is too short.");

                float peak = 0f;
                for (int i = 0; i < samples.Length; i++)
                {
                    Assert.IsFalse(float.IsNaN(samples[i]) || float.IsInfinity(samples[i]), cue + " has a bad sample at " + i);
                    peak = Math.Max(peak, Math.Abs(samples[i]));
                }

                Assert.That(peak, Is.GreaterThan(0.05f), cue + " is silent.");
                Assert.That(peak, Is.LessThanOrEqualTo(1f), cue + " clips.");
            }
        }

        [Test]
        public void EveryCue_StartsAndEndsNearSilenceToAvoidClicks()
        {
            foreach (SfxCue cue in AllCues)
            {
                float[] samples = ProceduralSynth.RenderCue(cue);
                Assert.That(Math.Abs(samples[0]), Is.LessThan(0.01f), cue + " starts with a click.");
                Assert.That(Math.Abs(samples[samples.Length - 1]), Is.LessThan(0.01f), cue + " ends with a click.");
            }
        }

        [Test]
        public void RenderCue_IsDeterministic()
        {
            float[] a = ProceduralSynth.RenderCue(SfxCue.Win);
            float[] b = ProceduralSynth.RenderCue(SfxCue.Win);
            Assert.AreEqual(a.Length, b.Length);
            for (int i = 0; i < a.Length; i += 997)
                Assert.AreEqual(a[i], b[i]);
        }

        [Test]
        public void Music_IsAboutTwentyThreeSecondsAudibleAndWithinRange()
        {
            float[] music = ProceduralSynth.RenderMusic();
            float seconds = music.Length / (float)ProceduralSynth.SampleRate;
            Assert.That(seconds, Is.InRange(22f, 24f));

            float peak = 0f;
            double energy = 0.0;
            for (int i = 0; i < music.Length; i++)
            {
                Assert.IsFalse(float.IsNaN(music[i]) || float.IsInfinity(music[i]));
                peak = Math.Max(peak, Math.Abs(music[i]));
                energy += music[i] * music[i];
            }

            Assert.That(peak, Is.InRange(0.3f, 1f));
            Assert.That(Math.Sqrt(energy / music.Length), Is.GreaterThan(0.01f), "The loop is nearly silent.");
        }

        [Test]
        public void Music_LoopsWithoutAJumpAtTheSeam()
        {
            float[] music = ProceduralSynth.RenderMusic();
            float seam = Math.Abs(music[0] - music[music.Length - 1]);
            Assert.That(seam, Is.LessThan(0.2f), "The loop end and start should be close in level.");
        }
    }
}
