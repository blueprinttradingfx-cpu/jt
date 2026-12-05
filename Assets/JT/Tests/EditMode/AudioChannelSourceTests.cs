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
        private GameObject _serviceHost;
        private GameAudioService _service;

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
            if (_serviceHost != null) Object.DestroyImmediate(_serviceHost);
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

        [Test]
        public void GameAudioService_SubsystemRegistrationClearsSingletonReference()
        {
            MethodInfo reset = typeof(GameAudioService).GetMethod(
                "ResetInstance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(reset);
            reset.Invoke(null, null);

            _serviceHost = new GameObject("GameAudioServiceStaticResetTests");
            _service = _serviceHost.AddComponent<GameAudioService>();
            if (GameAudioService.Instance == null)
            {
                MethodInfo awake = typeof(GameAudioService).GetMethod(
                    "Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(awake);
                awake.Invoke(_service, null);
            }
            Assert.AreSame(_service, GameAudioService.Instance);

            reset.Invoke(null, null);
            Assert.IsNull(GameAudioService.Instance);
        }

        [Test]
        public void GameAudioService_AppliesPreferencesToRegisteredChannels()
        {
            SetChannel(AudioChannel.SoundEffect);
            _serviceHost = new GameObject("GameAudioServiceTests");
            _service = _serviceHost.AddComponent<GameAudioService>();
            _service.Register(_channel);

            _service.SetPreferences(false, true);
            Assert.IsTrue(_audio.mute);

            _service.SetPreferences(true, false);
            Assert.IsFalse(_audio.mute);

            SetChannel(AudioChannel.Music);
            _service.SetPreferences(false, false);
            Assert.IsTrue(_audio.mute);
            _service.SetPreferences(false, true);
            Assert.IsFalse(_audio.mute);
        }

        [Test]
        public void GameAudioService_AppliesCurrentPreferencesToLateRegisteredChannel()
        {
            _serviceHost = new GameObject("GameAudioServiceLateRegistrationTests");
            _service = _serviceHost.AddComponent<GameAudioService>();
            _service.SetPreferences(false, true);

            var lateHost = new GameObject("LateAudioChannel");
            AudioSource lateAudio = lateHost.AddComponent<AudioSource>();
            AudioChannelSource lateChannel = lateHost.AddComponent<AudioChannelSource>();
            FieldInfo field = typeof(AudioChannelSource).GetField(
                "channel", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(lateChannel, AudioChannel.SoundEffect);
            _service.Register(lateChannel);

            Assert.IsTrue(lateAudio.mute);
            Object.DestroyImmediate(lateHost);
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
