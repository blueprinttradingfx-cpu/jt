using System;
using JT.Runtime.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Wires the official Level 11 mockup's HUD controls to the level lifecycle.
    /// Purchase, profile, and hint actions are exposed as events; no monetization
    /// or account SDK is introduced by this presentation component.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MockupHudController : MonoBehaviour
    {
        [Header("Game flow")]
        [SerializeField] private PuzzleGameFlow gameFlow;
        [SerializeField] private ScreenFlowController screenFlow;

        [Header("Header")]
        [SerializeField] private Text levelLabel;
        [SerializeField] private Text currencyLabel;
        [SerializeField, Min(0)] private int displayedCurrency = 655;
        [SerializeField] private Button profileButton;
        [SerializeField] private Button pauseButton;

        [Header("Progress strip")]
        [SerializeField] private Text[] progressLevelLabels = new Text[4];
        [SerializeField] private Image[] progressNodeImages = new Image[4];
        [SerializeField] private Button rewardChestButton;
        [SerializeField] private Color currentLevelColor = new Color(1f, 0.56f, 0.23f, 1f);
        [SerializeField] private Color upcomingLevelColor = new Color(0.06f, 0.34f, 0.40f, 1f);

        [Header("Actions")]
        [SerializeField] private Button noAdsButton;
        [SerializeField] private Button hintButton;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private Button autoPlayButton;
#endif
        [SerializeField] private Text hintCountLabel;
        [SerializeField, Min(0)] private int remainingHints = 1;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button nextLevelButton;

        [Header("Look")]
        [Tooltip("Replace the plain HUD controls with the Railey Games HUD built at runtime. " +
            "The plain controls are hidden, not deleted, so the scene needs no regeneration.")]
        [SerializeField] private bool useRaileyHud = true;

        [Header("Pause and reserved ad area")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private GameObject bannerReservation;

        public event Action ProfileRequested;
        public event Action NoAdsRequested;
        public event Action HintRequested;
        public event Action RewardChestRequested;
        public event Action<PowerUpKind> PowerUpActivated;
        public event Action<PowerUpKind> PowerUpActivationFailed;

        private void OnEnable()
        {
            if (screenFlow == null) screenFlow = ScreenFlowController.Instance;
            if (gameFlow == null) gameFlow = FindObjectOfType<PuzzleGameFlow>();
            _progression = gameFlow != null ? gameFlow.Progression : FindObjectOfType<GameProgression>();
            if (_progression != null) _progression.Changed += RefreshEconomy;
            AdoptRaileyHud();
            BindButtons();
            if (gameFlow != null)
            {
                gameFlow.LevelChanged += RefreshLevel;
                RefreshLevel(gameFlow.CurrentLevelNumber);
            }
            RefreshStaticHud();
        }

        private void Start()
        {
            if (_progression == null)
            {
                if (gameFlow == null) gameFlow = FindObjectOfType<PuzzleGameFlow>();
                _progression = gameFlow != null ? gameFlow.Progression : FindObjectOfType<GameProgression>();
                if (_progression != null) _progression.Changed += RefreshEconomy;
            }
            if (gameFlow != null)
            {
                gameFlow.LevelChanged -= RefreshLevel;
                gameFlow.LevelChanged += RefreshLevel;
                RefreshLevel(gameFlow.CurrentLevelNumber);
            }
            RefreshStaticHud();
        }

        private void OnDisable()
        {
            UnbindButtons();
            if (gameFlow != null) gameFlow.LevelChanged -= RefreshLevel;
            if (_progression != null) _progression.Changed -= RefreshEconomy;
        }

        private GameplayHudLayout _raileyHud;
        private GameObject _hardBadge;
        private GameProgression _progression;

        // Builds the Railey HUD beside the plain controls, hides those, and takes over their roles.
        private void AdoptRaileyHud()
        {
            if (!useRaileyHud || _raileyHud != null) return;
            RectTransform parent = pauseButton != null ? pauseButton.transform.parent as RectTransform : null;
            if (parent == null) return;

            var go = new GameObject("RaileyHud", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            _raileyHud = go.AddComponent<GameplayHudLayout>();
            _raileyHud.Build();

            Hide(levelLabel);
            Hide(currencyLabel);
            Hide(profileButton);
            Hide(pauseButton);
            Hide(rewardChestButton);
            Hide(noAdsButton);
            Hide(hintButton);
            Hide(bannerReservation);
            if (progressNodeImages != null && progressNodeImages.Length > 0 && progressNodeImages[0] != null &&
                progressNodeImages[0].transform.parent != null)
                progressNodeImages[0].transform.parent.gameObject.SetActive(false);

            levelLabel = _raileyHud.LevelLabel;
            _hardBadge = _raileyHud.HardBadge;
            currencyLabel = _raileyHud.CurrencyLabel;
            profileButton = null;
            pauseButton = _raileyHud.PauseButton;
            progressLevelLabels = _raileyHud.ProgressLabels;
            progressNodeImages = _raileyHud.ProgressNodes;
            rewardChestButton = _raileyHud.RewardChestButton;
            noAdsButton = _raileyHud.NoAdsButton;
            hintButton = _raileyHud.HintButton;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            autoPlayButton = _raileyHud.AutoPlayButton;
#endif
            hintCountLabel = _raileyHud.HintCountLabel;
            _hintBadge = _raileyHud.HintBadge;
            bannerReservation = _raileyHud.BannerReservation;

            // Cozy cat palette for the progress nodes (overrides any older serialized colours).
            currentLevelColor = JT.Runtime.Presentation.CozyPalette.Orange;
            upcomingLevelColor = JT.Runtime.Presentation.CozyPalette.Brown;

            if (_raileyHud.UndoButton != null)
                _raileyHud.UndoButton.onClick.AddListener(HandleUndo);
            if (_raileyHud.SoundButton != null)
                _raileyHud.SoundButton.onClick.AddListener(ToggleSound);
            RefreshSoundIcon();
        }

        // Undo: takes the last placed cat back to its tile. Dimmed when there is nothing to take back.
        private void HandleUndo()
        {
            if (gameFlow != null) gameFlow.UndoLastMove();
            RefreshUndoState();
        }

        private void RefreshUndoState()
        {
            if (_raileyHud == null || _raileyHud.UndoButton == null) return;
            bool can = gameFlow != null && gameFlow.CanUndo;
            if (_raileyHud.UndoButton.interactable != can)
            {
                _raileyHud.UndoButton.interactable = can;
                var group = _raileyHud.UndoIcon != null ? _raileyHud.UndoIcon.GetComponent<CanvasGroup>() : null;
                if (group == null && _raileyHud.UndoIcon != null)
                    group = _raileyHud.UndoIcon.AddComponent<CanvasGroup>();
                if (group != null) group.alpha = can ? 1f : 0.4f;
            }
        }

        private void Update()
        {
            RefreshUndoState();
        }

        // Speaker button: mutes or restores both sound effects and music. Vibration is left alone.
        private void ToggleSound()
        {
            if (_progression == null) return;
            bool anyOn = _progression.SoundEnabled || _progression.MusicEnabled;
            _progression.SetAudioSettings(!anyOn, !anyOn, _progression.VibrationEnabled);
            RefreshSoundIcon();
        }

        private void RefreshSoundIcon()
        {
            if (_raileyHud == null) return;
            bool on = _progression == null || _progression.SoundEnabled || _progression.MusicEnabled;
            _raileyHud.SetSoundIcon(on);
        }

        private static void Hide(Component component)
        {
            if (component != null) component.gameObject.SetActive(false);
        }

        private static void Hide(GameObject target)
        {
            if (target != null) target.SetActive(false);
        }

        public void SetRemainingHints(int count)
        {
            remainingHints = Mathf.Max(0, count);
            RefreshHintCount();
        }

        public void SetBannerReservationVisible(bool visible)
        {
            if (bannerReservation != null) bannerReservation.SetActive(visible);
        }

        private void BindButtons()
        {
            Add(profileButton, HandleProfile);
            Add(pauseButton, ShowPause);
            Add(resumeButton, HidePause);
            Add(noAdsButton, HandleNoAds);
            Add(hintButton, HandleHint);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Add(autoPlayButton, HandleAutoPlay);
#endif
            Add(rewardChestButton, HandleRewardChest);
            Add(restartButton, HandleRestart);
            Add(nextLevelButton, HandleNextLevel);
        }

        private void UnbindButtons()
        {
            Remove(profileButton, HandleProfile);
            Remove(pauseButton, ShowPause);
            Remove(resumeButton, HidePause);
            Remove(noAdsButton, HandleNoAds);
            Remove(hintButton, HandleHint);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Remove(autoPlayButton, HandleAutoPlay);
#endif
            Remove(rewardChestButton, HandleRewardChest);
            Remove(restartButton, HandleRestart);
            Remove(nextLevelButton, HandleNextLevel);
        }

        private void RefreshStaticHud()
        {
            if (_progression == null)
            {
                if (gameFlow == null) gameFlow = FindObjectOfType<PuzzleGameFlow>();
                _progression = gameFlow != null ? gameFlow.Progression : FindObjectOfType<GameProgression>();
                if (_progression != null) _progression.Changed += RefreshEconomy;
            }
            if (_progression != null)
            {
                displayedCurrency = _progression.Coins;
                remainingHints = _progression.Hints;
            }
            if (currencyLabel != null) LocalizedUiText.BindFormat(currencyLabel, "{0:N0}", displayedCurrency);
            RefreshHintCount();
        }

        private void RefreshEconomy()
        {
            if (_progression == null) return;
            displayedCurrency = _progression.Coins;
            remainingHints = _progression.Hints;
            if (currencyLabel != null) LocalizedUiText.BindFormat(currencyLabel, "{0:N0}", displayedCurrency);
            RefreshHintCount();
            RefreshSoundIcon();
        }

        private void RefreshLevel(int level)
        {
            bool hardMode = gameFlow != null && gameFlow.IsHardMode;
            if (levelLabel != null)
            {
                if (gameFlow != null && gameFlow.IsDailyChallenge)
                    LocalizedUiText.Bind(levelLabel, "DAILY CHALLENGE");
                else
                    LocalizedUiText.BindFormat(levelLabel, "LEVEL {0}", level);
            }
            if (_hardBadge != null) _hardBadge.SetActive(hardMode);

            int labelCount = progressLevelLabels != null ? progressLevelLabels.Length : 0;
            int nodeCount = progressNodeImages != null ? progressNodeImages.Length : 0;
            int slotCount = Mathf.Max(labelCount, nodeCount);

            for (int i = 0; i < slotCount; i++)
            {
                int displayedLevel = level + i;
                if (i < labelCount && progressLevelLabels[i] != null)
                    LocalizedUiText.BindFormat(progressLevelLabels[i], "{0}", displayedLevel);
                if (i < nodeCount && progressNodeImages[i] != null)
                    progressNodeImages[i].color = i == 0 ? currentLevelColor : upcomingLevelColor;
            }
        }

        private Image _hintBadge;

        private void RefreshHintCount()
        {
            // Free hints: red badge, white count. None left: gold badge showing the coin price.
            bool free = remainingHints > 0;
            if (hintCountLabel != null)
            {
                if (free) LocalizedUiText.BindFormat(hintCountLabel, "{0}", remainingHints);
                else LocalizedUiText.BindFormat(hintCountLabel, "{0}", GameProgression.DefaultHintCost);
                hintCountLabel.color = free ? Color.white : new Color(0.29f, 0.16f, 0.1f, 1f);
                hintCountLabel.fontSize = free ? 14 : 13;
            }
            if (_hintBadge != null)
                _hintBadge.color = free ? new Color(1f, 0.353f, 0.373f, 1f) : new Color(1f, 0.82f, 0.25f, 1f);
            if (hintButton != null)
                // Stays tappable at zero hints so it can take the player to the Shop to get more.
                hintButton.interactable = _progression != null;
        }

        private void ShowPause()
        {
            if (screenFlow != null)
            {
                screenFlow.OpenPause();
                return;
            }

            if (pausePanel != null) pausePanel.SetActive(true);
            if (gameFlow != null) gameFlow.SetPaused(true);
        }

        private void HidePause()
        {
            if (screenFlow != null)
            {
                screenFlow.ResumeGameplay();
                return;
            }

            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameFlow != null) gameFlow.SetPaused(false);
        }

        private void Raise(Action listeners)
        {
            if (listeners == null) return;
            foreach (Action listener in listeners.GetInvocationList())
            {
                try { listener(); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }

        private void Raise(Action<PowerUpKind> listeners, PowerUpKind kind)
        {
            if (listeners == null) return;
            foreach (Action<PowerUpKind> listener in listeners.GetInvocationList())
            {
                try { listener(kind); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }
        private void HandleProfile() => Raise(ProfileRequested);
        private void HandleNoAds()
        {
            if (screenFlow != null) screenFlow.OpenRemoveAds();
            Raise(NoAdsRequested);
        }
        private void HandleRewardChest() => Raise(RewardChestRequested);

        /// <summary>Persists the Hint charge before presenting a prevalidated move.</summary>
        public bool TryActivateHint()
        {
            // Saved inventory is mandatory; an inspector-only count must never bypass persistence.
            if (_progression != null && !_progression.CanUseHint(GameProgression.DefaultHintCost))
            {
                // Out of hints: send the player to the Shop, where a hint pack can be bought.
                Raise(PowerUpActivationFailed, PowerUpKind.Hint);
                if (screenFlow != null) screenFlow.ShowShop();
                return false;
            }

            if (_progression == null || gameFlow == null)
            {
                Raise(PowerUpActivationFailed, PowerUpKind.Hint);
                return false;
            }

            if (!gameFlow.TryGetHint(out JT.Domain.PiecePlacement hint))
            {
                // A wrong piece is blocking every witness spot: point at the piece in the way.
                if (gameFlow.TryGetMisplacedHint(out JT.Domain.PiecePlacement misplaced) &&
                    ConsumeHint())
                {
                    if (gameFlow.PresentMisplacedHint(misplaced))
                    {
                        Raise(HintRequested);
                        Raise(PowerUpActivated, PowerUpKind.Hint);
                        return true;
                    }
                }

                Raise(PowerUpActivationFailed, PowerUpKind.Hint);
                return false;
            }

            // TryGetHint verifies the active session, witness placement, and matching presenter piece.
            if (!ConsumeHint())
            {
                Raise(PowerUpActivationFailed, PowerUpKind.Hint);
                return false;
            }

            if (!gameFlow.PresentHint(hint))
            {
                Raise(PowerUpActivationFailed, PowerUpKind.Hint);
                return false;
            }

            Raise(HintRequested);
            Raise(PowerUpActivated, PowerUpKind.Hint);
            return true;
        }

        // Spends a free hint or the coin price; a coin payment flashes a gold "-50" beside the coin counter.
        private bool ConsumeHint()
        {
            int coinsBefore = _progression.Coins;
            if (!_progression.TryConsumeHint(GameProgression.DefaultHintCost)) return false;
            int spent = coinsBefore - _progression.Coins;
            if (spent > 0 && currencyLabel != null)
                FloatingText.Spawn(currencyLabel.rectTransform, "-" + spent, new Color(1f, 0.82f, 0.25f, 1f), 20,
                    new Vector2(46f, 2f));
            return true;
        }

        private void HandleHint() => TryActivateHint();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void HandleAutoPlay()
        {
            if (gameFlow == null || !gameFlow.AutoPlayCurrentLevel())
                Debug.LogWarning("[AUTO PLAY] Current level was not completed. See preceding diagnostics for the cause.", this);
        }
#endif

        private void HandleRestart()
        {
            if (screenFlow != null)
            {
                screenFlow.RestartLevel();
                return;
            }

            if (gameFlow == null || !gameFlow.RestartLevel()) return;
            HidePause();
        }

        private void HandleNextLevel()
        {
            if (screenFlow != null)
            {
                screenFlow.NextLevel();
                return;
            }

            if (gameFlow == null || !gameFlow.GenerateNextLevel()) return;
            HidePause();
        }

        private static void Add(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }

        private static void Remove(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.RemoveListener(action);
        }
    }
}
