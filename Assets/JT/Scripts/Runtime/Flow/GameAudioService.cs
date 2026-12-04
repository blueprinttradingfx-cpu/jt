using System.Collections.Generic;
using UnityEngine;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Applies persisted sound/music preferences to registered audio channels.
    /// Scene AudioSources opt in by carrying an AudioChannelSource component.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameAudioService : MonoBehaviour
    {
        private static GameAudioService _instance;
        private readonly List<AudioChannelSource> _sources = new List<AudioChannelSource>();
        private bool _soundEnabled = true;
        private bool _musicEnabled = true;

        public static GameAudioService Instance => _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            AudioChannelSource[] existing = FindObjectsOfType<AudioChannelSource>(true);
            for (int i = 0; i < existing.Length; i++)
                Register(existing[i]);
        }

        public void SetPreferences(bool soundEnabled, bool musicEnabled)
        {
            _soundEnabled = soundEnabled;
            _musicEnabled = musicEnabled;
            ApplyAll();
        }

        public void Register(AudioChannelSource source)
        {
            if (source == null || _sources.Contains(source)) return;
            _sources.Add(source);
            source.Apply(_soundEnabled, _musicEnabled);
        }

        public void Unregister(AudioChannelSource source)
        {
            if (source != null) _sources.Remove(source);
        }

        private void ApplyAll()
        {
            for (int i = _sources.Count - 1; i >= 0; i--)
            {
                if (_sources[i] == null)
                {
                    _sources.RemoveAt(i);
                    continue;
                }
                _sources[i].Apply(_soundEnabled, _musicEnabled);
            }
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
