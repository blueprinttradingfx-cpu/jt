using System;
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
        [SerializeField] private Color currentLevelColor = new Color(1f, 0.78f, 0.22f, 1f);
        [SerializeField] private Color upcomingLevelColor = new Color(0.18f, 0.23f, 0.56f, 1f);

        [Header("Actions")]
        [SerializeField] private Button noAdsButton;
        [SerializeField] private Button hintButton;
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
            currencyLabel = _raileyHud.CurrencyLabel;
            profileButton = null;
            pauseButton = _raileyHud.PauseButton;
            progressLevelLabels = _raileyHud.ProgressLabels;
            progressNodeImages = _raileyHud.ProgressNodes;
            rewardChestButton = _raileyHud.RewardChestButton;
            noAdsButton = _raileyHud.NoAdsButton;
            hintButton = _raileyHud.HintButton;
            hintCountLabel = _raileyHud.HintCountLabel;
            bannerReservation = _raileyHud.BannerReservation;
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
            if (currencyLabel != null) currencyLabel.text = displayedCurrency.ToString("N0");
            RefreshHintCount();
        }

        private void RefreshEconomy()
        {
            if (_progression == null) return;
            displayedCurrency = _progression.Coins;
            remainingHints = _progression.Hints;
            if (currencyLabel != null) currencyLabel.text = displayedCurrency.ToString("N0");
            RefreshHintCount();
        }

        private void RefreshLevel(int level)
        {
            if (levelLabel != null) levelLabel.text = gameFlow != null && gameFlow.IsDailyChallenge
                ? "DAILY CHALLENGE" : "LEVEL " + level;

            int labelCount = progressLevelLabels != null ? progressLevelLabels.Length : 0;
            int nodeCount = progressNodeImages != null ? progressNodeImages.Length : 0;
            int slotCount = Mathf.Max(labelCount, nodeCount);

            for (int i = 0; i < slotCount; i++)
            {
                int displayedLevel = level + i;
                if (i < labelCount && progressLevelLabels[i] != null)
                    progressLevelLabels[i].text = displayedLevel.ToString();
                if (i < nodeCount && progressNodeImages[i] != null)
                    progressNodeImages[i].color = i == 0 ? currentLevelColor : upcomingLevelColor;
            }
        }

        private void RefreshHintCount()
        {
            if (hintCountLabel != null) hintCountLabel.text = remainingHints.ToString();
            if (hintButton != null)
                hintButton.interactable = _progression != null
                    ? _progression.CanUseHint(GameProgression.DefaultHintCost)
                    : remainingHints > 0;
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

        private void HandleProfile() => ProfileRequested?.Invoke();
        private void HandleNoAds()
        {
            if (screenFlow != null) screenFlow.OpenRemoveAds();
            NoAdsRequested?.Invoke();
        }
        private void HandleRewardChest() => RewardChestRequested?.Invoke();

        /// <summary>Activation entry point for a future approved Swap control.
        /// The HUD layout intentionally does not add a control absent from the official mockup.</summary>
        public bool TryActivateSwap()
        {
            if (gameFlow == null || _progression == null || _progression.Swaps <= 0 ||
                !gameFlow.TryUseSwap())
            {
                PowerUpActivationFailed?.Invoke(PowerUpKind.Swap);
                return false;
            }

            PowerUpActivated?.Invoke(PowerUpKind.Swap);
            return true;
        }

        /// <summary>Runs the hint action before consuming its saved charge or coin cost.</summary>
        public bool TryActivateHint()
        {
            if (_progression != null && !_progression.CanUseHint(GameProgression.DefaultHintCost))
            {
                PowerUpActivationFailed?.Invoke(PowerUpKind.Hint);
                return false;
            }
            if (gameFlow == null || !gameFlow.TryShowHint())
            {
                PowerUpActivationFailed?.Invoke(PowerUpKind.Hint);
                return false;
            }

            if (_progression != null)
            {
                if (!_progression.TryConsumeHint(GameProgression.DefaultHintCost))
                {
                    PowerUpActivationFailed?.Invoke(PowerUpKind.Hint);
                    return false;
                }
            }
            else
            {
                if (remainingHints <= 0)
                {
                    PowerUpActivationFailed?.Invoke(PowerUpKind.Hint);
                    return false;
                }
                remainingHints--;
                RefreshHintCount();
            }

            HintRequested?.Invoke();
            PowerUpActivated?.Invoke(PowerUpKind.Hint);
            return true;
        }

        private void HandleHint() => TryActivateHint();

        private void HandleRestart()
        {
            if (screenFlow != null)
            {
                screenFlow.RestartLevel();
                return;
            }

            if (gameFlow != null) gameFlow.RestartLevel();
            HidePause();
        }

        private void HandleNextLevel()
        {
            if (screenFlow != null)
            {
                screenFlow.NextLevel();
                return;
            }

            if (gameFlow != null) gameFlow.GenerateNextLevel();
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
