using UnityEngine;

namespace JT.Runtime.Flow
{
    public enum AudioChannel
    {
        SoundEffect,
        Music
    }

    /// <summary>
    /// Opt-in routing for a scene AudioSource so Settings can mute sound effects
    /// and music independently without requiring a third-party audio package.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioChannelSource : MonoBehaviour
    {
        [SerializeField] private AudioChannel channel;
        private AudioSource _source;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (GameAudioService.Instance != null)
                GameAudioService.Instance.Register(this);
        }

        private void OnDisable()
        {
            if (GameAudioService.Instance != null)
                GameAudioService.Instance.Unregister(this);
        }

        /// <summary>Selects which preference mutes this source. Call before the component is enabled.</summary>
        public void SetChannel(AudioChannel value)
        {
            channel = value;
        }

        public void Apply(bool soundEnabled, bool musicEnabled)
        {
            if (_source == null) _source = GetComponent<AudioSource>();
            if (_source == null) return;
            _source.mute = channel == AudioChannel.Music
                ? !musicEnabled
                : !soundEnabled;
        }
    }
}
