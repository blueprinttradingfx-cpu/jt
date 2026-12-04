using System;
using System.Threading.Tasks;
using JT.Runtime.Flow;
using UnityEngine;

namespace JT.Runtime.Audio
{
    /// <summary>
    /// Plays the procedural sound effects and music loop. Samples are rendered once on a worker
    /// thread at startup, so the build ships no audio files. Both AudioSources carry an
    /// <see cref="AudioChannelSource"/>, so the Sound and Music settings mute them independently.
    /// Presentation only: it listens to <see cref="GameplayFeedback"/> and never changes game state.
    /// Not verified in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SoundDirector : MonoBehaviour
    {
        private const float MusicVolume = 0.5f;
        private const float SfxVolume = 1f;
        private const int CueCount = 11;

        private static SoundDirector _instance;

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private AudioClip _musicClip;
        private readonly AudioClip[] _clips = new AudioClip[CueCount];
        private float[][] _pendingCues;
        private float[] _pendingMusic;
        private volatile bool _rendered;
        private volatile bool _renderFailed;
        private Exception _renderException;
        private bool _renderFailureLogged;
        private bool _clipsBuilt;
        private bool _subscribed;

        public static SoundDirector Instance => _instance;
        public bool IsReady => _clipsBuilt;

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
            _sfxSource = CreateSource("SfxSource", AudioChannel.SoundEffect, false, SfxVolume);
            _musicSource = CreateSource("MusicSource", AudioChannel.Music, true, MusicVolume);
            EnsureAudioListener();
        }

        // The scene may have no AudioListener (the game was silent before), and Unity plays nothing
        // without one. Prefer the main camera; otherwise put one on this object.
        private void EnsureAudioListener()
        {
            if (FindFirstObjectByType<AudioListener>() != null) return;
            Camera main = Camera.main;
            GameObject host = main != null ? main.gameObject : gameObject;
            host.AddComponent<AudioListener>();
        }

        private void Start()
        {
            if (_instance != this) return;
            // Rendering uses no Unity APIs, so it is safe off the main thread.
            Task.Run(RenderAll);
        }

        private void OnEnable()
        {
            if (_instance != this || _subscribed) return;
            _subscribed = true;
            GameplayFeedback.PiecePicked += HandlePicked;
            GameplayFeedback.PlacementHover += HandleHover;
            GameplayFeedback.PiecePlotted += HandlePlotted;
            GameplayFeedback.PieceRejected += HandleRejected;
            GameplayFeedback.HintShown += HandleHint;
            GameplayFeedback.LevelRestarted += HandleRestarted;
            GameplayFeedback.PlacementUndone += HandleUndone;
            GameplayFeedback.ScreenChanged += HandleScreenChanged;
            GameplayFeedback.GameOverShown += HandleGameOver;
            GameplayFeedback.UiTapped += HandleTap;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            GameplayFeedback.PiecePicked -= HandlePicked;
            GameplayFeedback.PlacementHover -= HandleHover;
            GameplayFeedback.PiecePlotted -= HandlePlotted;
            GameplayFeedback.PieceRejected -= HandleRejected;
            GameplayFeedback.HintShown -= HandleHint;
            GameplayFeedback.LevelRestarted -= HandleRestarted;
            GameplayFeedback.PlacementUndone -= HandleUndone;
            GameplayFeedback.ScreenChanged -= HandleScreenChanged;
            GameplayFeedback.GameOverShown -= HandleGameOver;
            GameplayFeedback.UiTapped -= HandleTap;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;

            if (_sfxSource != null) _sfxSource.Stop();
            if (_musicSource != null)
            {
                _musicSource.Stop();
                _musicSource.clip = null;
            }

            for (int i = 0; i < _clips.Length; i++)
            {
                if (_clips[i] == null) continue;
                Destroy(_clips[i]);
                _clips[i] = null;
            }

            if (_musicClip != null)
            {
                Destroy(_musicClip);
                _musicClip = null;
            }
        }

        private void Update()
        {
            if (_renderFailed && !_renderFailureLogged)
            {
                _renderFailureLogged = true;
                Debug.LogException(_renderException, this);
                return;
            }

            if (_rendered && !_clipsBuilt) BuildClips();
        }

        /// <summary>Plays one cue now. Safe to call before the clips are ready (it is skipped).</summary>
        public void Play(SfxCue cue, float volume = 1f)
        {
            if (!_clipsBuilt || _sfxSource == null) return;
            AudioClip clip = _clips[(int)cue];
            if (clip != null) _sfxSource.PlayOneShot(clip, volume);
        }

        // ---- event handlers ----------------------------------------------------

        private void HandlePicked() => Play(SfxCue.Pick);
        private void HandleHover(bool valid) => Play(valid ? SfxCue.TickUp : SfxCue.TickDown);
        private void HandleRejected() => Play(SfxCue.Nope);
        private void HandleHint() => Play(SfxCue.Hint);
        private void HandleRestarted() => Play(SfxCue.Swish);
        private void HandleScreenChanged() => Play(SfxCue.Swish, 0.45f);
        private void HandleGameOver() => Play(SfxCue.Nope);
        private void HandleUndone() => Play(SfxCue.Swish, 0.6f);
        private void HandleTap() => Play(SfxCue.Tap);

        private void HandlePlotted(Vector3 worldPosition, bool completesLevel)
        {
            Play(SfxCue.Plot);
            if (completesLevel)
            {
                Play(SfxCue.Win);
                return;
            }
            Play(SfxCue.Purr, 0.8f);
            Play(SfxCue.Cheer, 0.7f);
        }

        // ---- setup -------------------------------------------------------------

        private void RenderAll()
        {
            try
            {
                var cues = new float[CueCount][];
                for (int i = 0; i < CueCount; i++)
                    cues[i] = ProceduralSynth.RenderCue((SfxCue)i);
                _pendingMusic = ProceduralSynth.RenderMusic();
                _pendingCues = cues;
                _rendered = true;
            }
            catch (System.Exception exception)
            {
                // Keep Unity API calls on the main thread; Update logs this failure once.
                _renderException = exception;
                _renderFailed = true;
            }
        }

        private void BuildClips()
        {
            _clipsBuilt = true;
            for (int i = 0; i < CueCount; i++)
            {
                float[] data = _pendingCues[i];
                AudioClip clip = AudioClip.Create("Cue_" + (SfxCue)i, data.Length, 1, ProceduralSynth.SampleRate, false);
                clip.SetData(data, 0);
                _clips[i] = clip;
            }

            _musicClip = AudioClip.Create(
                "CozyLoop", _pendingMusic.Length, 1, ProceduralSynth.SampleRate, false);
            _musicClip.SetData(_pendingMusic, 0);
            _pendingCues = null;
            _pendingMusic = null;

            if (_musicSource != null)
            {
                _musicSource.clip = _musicClip;
                _musicSource.Play();
            }
        }

        private AudioSource CreateSource(string objectName, AudioChannel channel, bool loop, float volume)
        {
            // Build inactive so the channel is set before AudioChannelSource registers with the service.
            var go = new GameObject(objectName);
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = 0f;
            AudioChannelSource routing = go.AddComponent<AudioChannelSource>();
            routing.SetChannel(channel);
            go.SetActive(true);
            return source;
        }
    }
}
