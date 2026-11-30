using System.Reflection;
using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;

namespace JT.Domain.Tests
{
    public sealed class AudioChannelSourceTests
    {
        private GameObject _host;
        private AudioSource _audio;
        private AudioChannelSource _channel;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("AudioChannelSourceTests");
            _audio = _host.AddComponent<AudioSource>();
            _channel = _host.AddComponent<AudioChannelSource>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null) Object.DestroyImmediate(_host);
        }

        [Test]
        public void SoundEffectChannel_OnlyFollowsSoundPreference()
        {
            SetChannel(AudioChannel.SoundEffect);

            _channel.Apply(false, true);
            Assert.IsTrue(_audio.mute);

            _channel.Apply(true, false);
            Assert.IsFalse(_audio.mute);
        }

        [Test]
        public void MusicChannel_OnlyFollowsMusicPreference()
        {
            SetChannel(AudioChannel.Music);

            _channel.Apply(false, true);
            Assert.IsFalse(_audio.mute);

            _channel.Apply(true, false);
            Assert.IsTrue(_audio.mute);
        }

        [Test]
        public void BothChannels_AreEnabledWhenTheirOwnPreferenceIsEnabled()
        {
            SetChannel(AudioChannel.SoundEffect);
            _channel.Apply(true, true);
            Assert.IsFalse(_audio.mute);

            SetChannel(AudioChannel.Music);
            _channel.Apply(true, true);
            Assert.IsFalse(_audio.mute);
        }

        private void SetChannel(AudioChannel channel)
        {
            FieldInfo field = typeof(AudioChannelSource).GetField(
                "channel", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Audio channel serialized field was not found.");
            field.SetValue(_channel, channel);
        }
    }
}
