using System.Collections.Generic;
using UnityEngine;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Centralized primary-screen and modal navigation. Screens remain in one
    /// persistent Canvas; CanvasGroups control visibility and input ownership.
    /// PuzzleGameFlow remains the sole owner of puzzle/session state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScreenFlowController : MonoBehaviour
    {
        public enum PrimaryScreen
        {
            Home,
            Gameplay,
            Daily,
            Ranks,
            Shop
        }

        public enum ModalScreen
        {
            None,
            Pause,
            LevelComplete,
            GameOver,
            HardDialog,
            Settings,
            RemoveAds
        }

        [Header("Flow")]
        [SerializeField] private PuzzleGameFlow gameFlow;
        [SerializeField] private GooglePlayGamesLeaderboardService leaderboardService;
        [SerializeField] private PrimaryScreen initialScreen = PrimaryScreen.Home;

        [Header("Primary screen CanvasGroups")]
        [SerializeField] private CanvasGroup homeScreen;
        [SerializeField] private CanvasGroup gameplayScreen;
        [SerializeField] private CanvasGroup dailyScreen;
        [SerializeField] private CanvasGroup ranksScreen;
        [SerializeField] private CanvasGroup shopScreen;

        [Header("Modal CanvasGroups")]
        [SerializeField] private CanvasGroup pauseModal;
        [SerializeField] private CanvasGroup completeModal;
        [SerializeField] private CanvasGroup gameOverModal;
        [SerializeField] private CanvasGroup hardDialogModal;
        [SerializeField] private CanvasGroup settingsModal;
        [SerializeField] private CanvasGroup removeAdsModal;

        private static ScreenFlowController _instance;
        private bool _isDuplicate;

        public static ScreenFlowController Instance => _instance;

        private PrimaryScreen _currentScreen;
        private ModalScreen _currentModal;
        private readonly Stack<ModalScreen> _modalStack = new Stack<ModalScreen>();
        private bool _initialized;
        private bool _transitioning;
        private bool _buttonFeedbackInstalled;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool _accessibilityAuditPending;
#endif
        private HomeScreenLayout _homeLayout;
        private LevelCompleteLayout _completeLayout;
        private PauseScreenLayout _pauseLayout;
        private GameOverLayout _gameOverLayout;
        private HardDialogLayout _hardLayout;
        private SecondaryScreenLayout _dailyLayout;
        private SecondaryScreenLayout _ranksLayout;
        private SecondaryScreenLayout _shopLayout;
        private SecondaryScreenLayout _settingsLayout;
        private RemoveAdsLayout _removeAdsLayout;
        private GameProgression _progression;
        private string _lastDailyRefreshDateKey = string.Empty;

        public PrimaryScreen CurrentScreen => _currentScreen;
        public ModalScreen CurrentModal => _currentModal;
        public bool IsTransitioning => _transitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            _instance = null;
        }

        // The scene has only overlay canvases; without a camera the Game view shows "No cameras rendering"
        private static void EnsureCamera()
        {
            if (Camera.allCamerasCount > 0) return;
            var go = new GameObject("UiBackdropCamera");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.54f, 0.35f, 0.21f, 1f);
            cam.cullingMask = 0;
            cam.orthographic = true;
            cam.depth = -100f;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                _isDuplicate = true;
                Destroy(this);
                return;
            }

            _instance = this;
            EnsureCamera();
            if (leaderboardService == null)
                leaderboardService = FindObjectOfType<GooglePlayGamesLeaderboardService>();
            _removeAdsLayout = AttachRemoveAdsLayout(removeAdsModal);
            if (_removeAdsLayout != null)
                _removeAdsLayout.ClosePressed += CloseModal;
            _dailyLayout = AttachSecondaryScreen(dailyScreen, SecondaryScreenLayout.ScreenKind.Daily);
            _ranksLayout = AttachSecondaryScreen(ranksScreen, SecondaryScreenLayout.ScreenKind.Ranks);
            _shopLayout = AttachSecondaryScreen(shopScreen, SecondaryScreenLayout.ScreenKind.Shop);
            _settingsLayout = AttachSecondaryScreen(settingsModal, SecondaryScreenLayout.ScreenKind.Settings);
            BindSecondaryScreen(_dailyLayout);
            BindSecondaryScreen(_ranksLayout);
            BindSecondaryScreen(_shopLayout);
            BindSecondaryScreen(_settingsLayout, true);
            if (homeScreen != null)
            {
                _homeLayout = homeScreen.GetComponent<HomeScreenLayout>();
                if (_homeLayout == null)
                    _homeLayout = homeScreen.GetComponentInChildren<HomeScreenLayout>(true);
                if (_homeLayout == null && homeScreen.GetComponent<RectTransform>() != null)
                    _homeLayout = homeScreen.gameObject.AddComponent<HomeScreenLayout>();
            }

            if (pauseModal != null)
            {
                _pauseLayout = pauseModal.GetComponent<PauseScreenLayout>();
                if (_pauseLayout == null)
                    _pauseLayout = pauseModal.GetComponentInChildren<PauseScreenLayout>(true);
                if (_pauseLayout == null && pauseModal.GetComponent<RectTransform>() != null)
                    _pauseLayout = pauseModal.gameObject.AddComponent<PauseScreenLayout>();
            }

            if (_pauseLayout != null)
            {
                _pauseLayout.ResumePressed += ResumeGameplay;
                _pauseLayout.RestartPressed += RestartLevel;
                _pauseLayout.HomePressed += ShowHome;
            }

            if (completeModal != null)
            {
                _completeLayout = completeModal.GetComponent<LevelCompleteLayout>();
                if (_completeLayout == null)
                    _completeLayout = completeModal.GetComponentInChildren<LevelCompleteLayout>(true);
                if (_completeLayout == null && completeModal.GetComponent<RectTransform>() != null)
                    _completeLayout = completeModal.gameObject.AddComponent<LevelCompleteLayout>();
            }

            if (_completeLayout != null)
                _completeLayout.NextLevelPressed += NextLevel;

            if (gameOverModal != null)
            {
                _gameOverLayout = gameOverModal.GetComponent<GameOverLayout>();
                if (_gameOverLayout == null)
                    _gameOverLayout = gameOverModal.GetComponentInChildren<GameOverLayout>(true);
                if (_gameOverLayout == null && gameOverModal.GetComponent<RectTransform>() != null)
                    _gameOverLayout = gameOverModal.gameObject.AddComponent<GameOverLayout>();
            }

            if (hardDialogModal != null)
            {
                _hardLayout = hardDialogModal.GetComponent<HardDialogLayout>();
                if (_hardLayout == null)
                    _hardLayout = hardDialogModal.GetComponentInChildren<HardDialogLayout>(true);
                if (_hardLayout == null && hardDialogModal.GetComponent<RectTransform>() != null)
                    _hardLayout = hardDialogModal.gameObject.AddComponent<HardDialogLayout>();
            }

            if (_hardLayout != null)
                _hardLayout.ConfirmPressed += StartHardModeFromDialog;

            if (_gameOverLayout != null)
            {
                _gameOverLayout.RetryPressed += RetryAfterGameOver;
                _gameOverLayout.HomePressed += ShowHome;
            }

            if (_homeLayout != null)
            {
                _homeLayout.PlayPressed += ShowGameplay;
                _homeLayout.DailyPressed += ShowDaily;
                _homeLayout.RanksPressed += ShowRanks;
                _homeLayout.ShopPressed += ShowShop;
                _homeLayout.SettingsPressed += ShowSettings;
            }

            if (gameFlow == null)
                gameFlow = FindObjectOfType<PuzzleGameFlow>();

            if (gameFlow != null)
                gameFlow.LevelCompleted += HandleLevelCompleted;
        }

        private void Start()
        {
            if (_isDuplicate) return;
            BindProgression();
            Initialize(initialScreen);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _accessibilityAuditPending = true;
#endif
        }

        private void LateUpdate()
        {
            // Refresh once when the UTC date changes, including after the app resumes
            // from background. This keeps an already-open Daily screen in sync without
            // rebuilding its calendar every frame.
            if (_progression != null)
            {
                if (DailyCalendarDateUtility.HasUtcDateChanged(
                    _lastDailyRefreshDateKey, System.DateTime.UtcNow))
                    RefreshDailyChallenge();
            }

            // Start-built layouts (including Remove Ads) are complete before the first LateUpdate.
            // Install once here so every generated Button receives feedback in all build types.
            if (!_buttonFeedbackInstalled)
            {
                UiButtonFeedback.AttachToAllButtons();
                _buttonFeedbackInstalled = true;
            }

            // Keep navigation input locked until every CanvasGroup fade has settled.
            if (_transitioning && !HasActiveTransitions())
                _transitioning = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_accessibilityAuditPending) return;
            _accessibilityAuditPending = false;
            // Some secondary screens and modal controls are created lazily after the
            // initial layout pass. Re-scan immediately before the audit so those late
            // buttons also receive their transparent minimum hit areas.
            UiButtonFeedback.AttachToAllButtons();

            // The controller lives on GameRoot, while the UI Canvas is a separate
            // scene hierarchy. Auditing transform.root here can therefore inspect GameRoot
            // and report zero controls. Audit each root Canvas instead.
            Canvas[] canvases = FindObjectsOfType<Canvas>(true);
            bool auditedCanvas = false;
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas == null || !canvas.isRootCanvas) continue;
                UiAccessibilityAudit.LogReport(canvas.transform);
                auditedCanvas = true;
            }

            // Keep diagnostics useful in test scenes or non-UI bootstrap scenes.
            if (!auditedCanvas)
                UiAccessibilityAudit.LogReport(transform.root);
#endif
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;

            if (gameFlow != null)
                gameFlow.LevelCompleted -= HandleLevelCompleted;
            if (_progression != null)
                _progression.Changed -= RefreshCurrency;

            if (_completeLayout != null)
                _completeLayout.NextLevelPressed -= NextLevel;
            if (_hardLayout != null)
                _hardLayout.ConfirmPressed -= StartHardModeFromDialog;
            if (_gameOverLayout != null)
            {
                _gameOverLayout.RetryPressed -= RetryAfterGameOver;
                _gameOverLayout.HomePressed -= ShowHome;
            }
            UnbindSecondaryScreen(_dailyLayout);
            UnbindSecondaryScreen(_ranksLayout);
            UnbindSecondaryScreen(_shopLayout);
            UnbindSecondaryScreen(_settingsLayout, true);
            if (_removeAdsLayout != null)
                _removeAdsLayout.ClosePressed -= CloseModal;

            if (_pauseLayout != null)
            {
                _pauseLayout.ResumePressed -= ResumeGameplay;
                _pauseLayout.RestartPressed -= RestartLevel;
                _pauseLayout.HomePressed -= ShowHome;
            }

            if (_homeLayout != null)
            {
                _homeLayout.PlayPressed -= ShowGameplay;
                _homeLayout.DailyPressed -= ShowDaily;
                _homeLayout.RanksPressed -= ShowRanks;
                _homeLayout.ShopPressed -= ShowShop;
                _homeLayout.SettingsPressed -= ShowSettings;
            }
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                HandleBackNavigation();
        }
#endif

        /// <summary>May be called by a platform-specific input adapter for Android Back.</summary>
        public void HandleBackNavigation()
        {
            if (_transitioning)
                return;

            // The Shop purchase confirmation is a transient overlay inside the Shop
            // screen, so dismiss it before handling the owning screen or modal stack.
            if (_shopLayout != null && _shopLayout.TryCloseShopConfirmation())
                return;

            if (_currentModal != ModalScreen.None)
            {
                // Result screens are deliberate terminal states; Back must not
                // dismiss them and leave a completed session hidden underneath.
                if (_currentModal == ModalScreen.LevelComplete ||
                    _currentModal == ModalScreen.GameOver)
                    return;

                CloseModal();
                return;
            }

            if (_currentScreen == PrimaryScreen.Gameplay)
            {
                if (gameFlow != null && gameFlow.IsCompletionPersisted)
                    return;

                OpenModal(ModalScreen.Pause);
                return;
            }

            if (_currentScreen != PrimaryScreen.Home)
                ShowHome();
            // Home is the navigation root; Back does not quit implicitly.
        }

        public void ShowHome()
        {
            if (_transitioning) return;
            CloseAllModalsInternal();
            SetPrimaryScreen(PrimaryScreen.Home);
        }

        public void ShowGameplay()
        {
            if (_transitioning) return;
            if (gameFlow != null && !gameFlow.ResumeEndlessProgression())
                return;
            CloseAllModalsInternal();
            SetPrimaryScreen(PrimaryScreen.Gameplay);

            if (gameFlow != null && gameFlow.IsCompletionPersisted)
            {
                ConfigureCompletionModal();
                // This result modal is part of the same coordinated navigation to Gameplay.
                // Allow it to begin while the primary-screen fade lock remains active.
                OpenModal(ModalScreen.LevelComplete, allowDuringPrimaryTransition: true);
            }
            else if (gameFlow != null)
                gameFlow.SetPaused(false);
        }

        public void ShowDaily()
        {
            RefreshDailyChallenge();
            NavigateTo(PrimaryScreen.Daily);
        }

        public void StartDailyChallenge()
        {
            if (_transitioning || gameFlow == null || _progression == null) return;
            // Repair history before the UI short-circuits on a completed-today record.
            // PuzzleGameFlow repeats this preflight for callers outside this controller.
            if (!_progression.TryRepairDailyMetadata())
            {
                RefreshDailyChallenge();
                return;
            }

            string today = GameProgression.GetUtcDateKey(System.DateTime.UtcNow);
            if (_progression.HasCompletedDailyChallenge(today))
            {
                RefreshDailyChallenge();
                return;
            }

            if (!gameFlow.StartDailyChallenge()) return;
            CloseAllModalsInternal();
            SetPrimaryScreen(PrimaryScreen.Gameplay);
            gameFlow.SetPaused(false);
        }
        private void HandleLeaderboardSelected(LeaderboardPeriod period)
        {
            if (_ranksLayout == null) return;
            if (leaderboardService == null)
            {
                _ranksLayout.SetLeaderboardStatus(
                    "Add GooglePlayGamesLeaderboardService to GameRoot and configure the leaderboard ID.");
                return;
            }

            leaderboardService.ShowLeaderboard(period, _ranksLayout.SetLeaderboardStatus);
        }

        public void ShowRanks() => NavigateTo(PrimaryScreen.Ranks);
        public void ShowShop() => NavigateTo(PrimaryScreen.Shop);
        public void ShowSettings() => OpenModal(ModalScreen.Settings);

        public void OpenPause()
        {
            if (_currentScreen == PrimaryScreen.Gameplay &&
                (gameFlow == null || !gameFlow.IsCompletionPersisted))
                OpenModal(ModalScreen.Pause);
        }

        public void ResumeGameplay()
        {
            if (_transitioning || _currentModal != ModalScreen.Pause) return;
            // A full board whose completion could not be saved is not resumable.
            // Keep Pause open so Restart/Home remain available for recovery.
            if (gameFlow != null && gameFlow.IsCurrentLevelComplete &&
                !gameFlow.IsCompletionPersisted)
                return;

            CloseTopModalInternal();
            if (gameFlow != null) gameFlow.SetPaused(false);
        }

        public void RestartLevel()
        {
            if (_transitioning || gameFlow == null || !gameFlow.RestartLevel()) return;
            CloseAllModalsInternal();
            SetPrimaryScreen(PrimaryScreen.Gameplay);
            gameFlow.SetPaused(false);
        }

        public static bool ShouldReturnToDailyCalendar(bool isDailyChallenge, bool completionPersisted)
        {
            return isDailyChallenge && completionPersisted;
        }

        public void NextLevel()
        {
            if (_transitioning || gameFlow == null || _currentModal != ModalScreen.LevelComplete ||
                !gameFlow.IsCompletionPersisted)
                return;

            if (ShouldReturnToDailyCalendar(gameFlow.IsDailyChallenge, gameFlow.IsCompletionPersisted))
            {
                CloseAllModalsInternal();
                RefreshDailyChallenge();
                SetPrimaryScreen(PrimaryScreen.Daily);
                return;
            }

            // Every tenth progression level is a Hard level. Keep the completed
            // normal level beneath the intro dialog until the player confirms.
            if (gameFlow.IsNextLevelHard)
            {
                OpenModal(ModalScreen.HardDialog);
                return;
            }

            if (!gameFlow.GenerateNextLevel())
                return; // Generation or durable transition failed; keep completion visible.

            CloseAllModalsInternal();
            SetPrimaryScreen(PrimaryScreen.Gameplay);
            gameFlow.SetPaused(false);
        }

        public void RetryAfterGameOver()
        {
            if (_transitioning || gameFlow == null || _currentModal != ModalScreen.GameOver)
                return;

            if (!gameFlow.RetryCurrentSeed()) return;
            CloseAllModalsInternal();
            SetPrimaryScreen(PrimaryScreen.Gameplay);
            gameFlow.SetPaused(false);
        }

        /// <summary>Reserved for a future mode that defines a real terminal failure condition.</summary>
        public void ShowGameOver() => OpenModal(ModalScreen.GameOver);

        /// <summary>Opens the Hard introduction dialog. Also exposed in the Inspector for Editor QA.</summary>
        [ContextMenu("Debug/Open Hard Mode Dialog")]
        public void OpenHardDialog() => OpenModal(ModalScreen.HardDialog);
        public void OpenRemoveAds() => OpenModal(ModalScreen.RemoveAds);

        private void StartHardModeFromDialog()
        {
            if (_transitioning || gameFlow == null) return;
            if (!gameFlow.StartHardMode()) return;
            CloseAllModalsInternal();
            SetPrimaryScreen(PrimaryScreen.Gameplay);
            gameFlow.SetPaused(false);
        }

        public void CloseModal()
        {
            if (_transitioning || _currentModal == ModalScreen.None ||
                _currentModal == ModalScreen.LevelComplete ||
                _currentModal == ModalScreen.GameOver)
                return;

            CloseTopModalInternal();

            // Keep gameplay paused while a nested modal remains on the stack.
            // Resume only after the final blocking modal has closed.
            if (_currentModal == ModalScreen.None && gameFlow != null &&
                _currentScreen == PrimaryScreen.Gameplay &&
                !gameFlow.IsCurrentLevelComplete)
                gameFlow.SetPaused(false);
        }

        private void Initialize(PrimaryScreen screen)
        {
            if (_initialized) return;
            _initialized = true;

            SetGroup(homeScreen, false);
            SetGroup(gameplayScreen, false);
            SetGroup(dailyScreen, false);
            SetGroup(ranksScreen, false);
            SetGroup(shopScreen, false);
            CloseAllModalsInternal();

            _currentScreen = screen;
            SetGroup(GetPrimaryGroup(screen), true);
            if (gameFlow != null)
                gameFlow.SetPaused(screen != PrimaryScreen.Gameplay);

            if (screen == PrimaryScreen.Gameplay && gameFlow != null &&
                gameFlow.IsCompletionPersisted)
            {
                ConfigureCompletionModal();
                OpenModal(ModalScreen.LevelComplete);
            }
        }

        private void NavigateTo(PrimaryScreen screen)
        {
            if (_transitioning) return;
            CloseAllModalsInternal();
            SetPrimaryScreen(screen);
            GameplayFeedback.RaiseScreenChanged();
        }

        private void SetPrimaryScreen(PrimaryScreen screen)
        {
            if (!_initialized)
            {
                Initialize(screen);
                return;
            }

            if (_currentScreen == screen)
                return;

            if (_currentScreen == PrimaryScreen.Shop && screen != PrimaryScreen.Shop &&
                _shopLayout != null)
                _shopLayout.TryCloseShopConfirmation();

            _transitioning = true;
            if (_currentScreen == PrimaryScreen.Gameplay && gameFlow != null)
                gameFlow.SetPaused(true);

            SetGroup(homeScreen, false);
            SetGroup(gameplayScreen, false);
            SetGroup(dailyScreen, false);
            SetGroup(ranksScreen, false);
            SetGroup(shopScreen, false);

            _currentScreen = screen;
            SetGroup(GetPrimaryGroup(screen), true);

            if (screen == PrimaryScreen.Gameplay && gameFlow != null &&
                !gameFlow.IsCurrentLevelComplete)
                gameFlow.SetPaused(false);

            // Keep navigation locked until LateUpdate observes that all CanvasGroup
            // fades have settled. With reduced motion, the next LateUpdate clears it.
        }

        private void OpenModal(ModalScreen modal, bool allowDuringPrimaryTransition = false)
        {
            if ((_transitioning && !allowDuringPrimaryTransition) || modal == ModalScreen.None)
                return;

            if (_currentModal == modal)
                return;

            // Game Over is terminal. Level Complete may be covered only by the
            // scheduled Hard intro so Back can return to the result screen.
            if (_currentModal == ModalScreen.GameOver ||
                (_currentModal == ModalScreen.LevelComplete && modal != ModalScreen.HardDialog))
                return;

            if (_currentModal != ModalScreen.None)
            {
                CanvasGroup previous = GetModalGroup(_currentModal);
                if (previous != null)
                {
                    previous.interactable = false;
                    previous.blocksRaycasts = false;
                }
            }

            _transitioning = true;
            _modalStack.Push(modal);
            _currentModal = modal;
            SetGroup(GetModalGroup(modal), true);
            BringToFront(GetModalGroup(modal));
            GameplayFeedback.RaiseScreenChanged();
            if (modal == ModalScreen.GameOver) GameplayFeedback.RaiseGameOverShown();

            if ((modal == ModalScreen.Pause || modal == ModalScreen.LevelComplete ||
                 modal == ModalScreen.GameOver || modal == ModalScreen.HardDialog ||
                 modal == ModalScreen.Settings || modal == ModalScreen.RemoveAds) && gameFlow != null)
                gameFlow.SetPaused(true);
        }

        private void CloseTopModalInternal()
        {
            if (_modalStack.Count == 0)
            {
                _currentModal = ModalScreen.None;
                return;
            }

            _transitioning = true;
            ModalScreen closing = _modalStack.Pop();
            SetGroup(GetModalGroup(closing), false);
            _currentModal = _modalStack.Count > 0 ? _modalStack.Peek() : ModalScreen.None;

            if (_currentModal != ModalScreen.None)
            {
                SetGroup(GetModalGroup(_currentModal), true);
                BringToFront(GetModalGroup(_currentModal));
            }
        }

        private void CloseAllModalsInternal()
        {
            if (_modalStack.Count > 0)
                _transitioning = true;
            SetGroup(pauseModal, false);
            SetGroup(completeModal, false);
            SetGroup(gameOverModal, false);
            SetGroup(hardDialogModal, false);
            SetGroup(settingsModal, false);
            SetGroup(removeAdsModal, false);
            _modalStack.Clear();
            _currentModal = ModalScreen.None;
        }

        private void HandleLevelCompleted()
        {
            if (_currentScreen != PrimaryScreen.Gameplay || gameFlow == null ||
                !gameFlow.IsCompletionPersisted)
                return;

            ConfigureCompletionModal();
            if (_completeLayout != null)
                _completeLayout.PlayCelebration();
            OpenModal(ModalScreen.LevelComplete);
        }

        private void ConfigureCompletionModal()
        {
            if (_completeLayout == null || gameFlow == null) return;
            if (gameFlow.IsHardMode && gameFlow.CurrentHardSession != null)
                _completeLayout.SetHardModeReward(gameFlow.CurrentHardSession.PendingBonusCoins);
            else
                _completeLayout.SetDailyChallengeMode(gameFlow.IsDailyChallenge);
        }



        private void BindProgression()
        {
            if (gameFlow == null) gameFlow = FindObjectOfType<PuzzleGameFlow>();
            _progression = gameFlow != null ? gameFlow.Progression : FindObjectOfType<GameProgression>();
            if (_progression == null) return;
            _progression.Changed += RefreshCurrency;
            if (_settingsLayout != null)
                _settingsLayout.SetAudioSettings(_progression.SoundEnabled,
                    _progression.MusicEnabled, _progression.VibrationEnabled);
            RefreshCurrency();
            RefreshDailyChallenge();
        }

        private void HandleAudioSettingsChanged(bool sound, bool music, bool vibration)
        {
            if (_progression == null) return;
            if (!_progression.SetAudioSettings(sound, music, vibration) &&
                _settingsLayout != null)
            {
                // A failed write rolls back the model; immediately restore the
                // visible toggles so they continue to represent durable preferences.
                _settingsLayout.SetAudioSettings(_progression.SoundEnabled,
                    _progression.MusicEnabled, _progression.VibrationEnabled);
            }
        }

        private void RefreshCurrency()
        {
            if (_progression == null) return;
            int coins = _progression.Coins;
            if (_homeLayout != null) _homeLayout.SetCurrency(coins);
            if (_dailyLayout != null) _dailyLayout.SetCurrency(coins);
            if (_ranksLayout != null) _ranksLayout.SetCurrency(coins);
            if (_shopLayout != null) _shopLayout.SetCurrency(coins);
            RefreshShop();
            if (_settingsLayout != null) _settingsLayout.SetCurrency(coins);
            RefreshDailyChallenge();
        }

        private void HandleShopPurchaseRequest(PowerUpKind kind)
        {
            if (_progression == null || _shopLayout == null) return;
            int cost;
            int quantity = 1;
            switch (kind)
            {
                case PowerUpKind.Hint:
                    cost = GameProgression.HintPackCost;
                    quantity = GameProgression.HintPackQuantity;
                    break;
                default: return;
            }
            _shopLayout.ShowShopConfirmation(kind, cost, quantity);
        }

        private void HandleShopPurchase(PowerUpKind kind)
        {
            if (_progression == null || _shopLayout == null) return;

            int cost;
            int quantity = 1;
            string itemName;
            switch (kind)
            {
                case PowerUpKind.Hint:
                    cost = GameProgression.HintPackCost;
                    quantity = GameProgression.HintPackQuantity;
                    itemName = "5 hints";
                    break;
                default:
                    return;
            }

            if (!_progression.TryPurchasePowerUp(kind, cost, quantity))
            {
                _shopLayout.SetShopState(_progression.Hints, "Purchase could not be completed. Check your balance and try again.");
                return;
            }

            _shopLayout.SetShopState(_progression.Hints, itemName + " added to your inventory.");
        }

        private void RefreshShop()
        {
            if (_progression == null || _shopLayout == null) return;
            _shopLayout.SetShopState(_progression.Hints);
        }

        private void RefreshDailyChallenge()
        {
            if (_progression == null) return;
            System.DateTime today = System.DateTime.UtcNow.Date;
            string todayKey = GameProgression.GetUtcDateKey(today);
            _lastDailyRefreshDateKey = todayKey;
            bool completedToday = _progression.HasCompletedDailyChallenge(todayKey);

            // Home's compact card shares the Daily screen's UTC completion state.
            if (_homeLayout != null)
                _homeLayout.SetDailyProgress(today, completedToday ? 40 : 0, 40);

            if (_dailyLayout != null)
                _dailyLayout.SetDailyChallengeState(today, _progression.DailyStreak,
                    _progression.GetCompletedDailyDates(today.Year, today.Month),
                    completedToday);
        }

        private RemoveAdsLayout AttachRemoveAdsLayout(CanvasGroup group)
        {
            if (group == null) return null;
            RemoveAdsLayout layout = group.GetComponent<RemoveAdsLayout>();
            if (layout == null) layout = group.GetComponentInChildren<RemoveAdsLayout>(true);
            if (layout == null && group.GetComponent<RectTransform>() != null)
                layout = group.gameObject.AddComponent<RemoveAdsLayout>();
            return layout;
        }

        private SecondaryScreenLayout AttachSecondaryScreen(CanvasGroup group, SecondaryScreenLayout.ScreenKind kind)
        {
            if (group == null) return null;
            SecondaryScreenLayout layout = group.GetComponent<SecondaryScreenLayout>();
            if (layout == null) layout = group.GetComponentInChildren<SecondaryScreenLayout>(true);
            if (layout == null && group.GetComponent<RectTransform>() != null)
                layout = group.gameObject.AddComponent<SecondaryScreenLayout>();
            if (layout != null) layout.Configure(kind);
            return layout;
        }

        private void BindSecondaryScreen(SecondaryScreenLayout layout, bool closeModalOnBack = false)
        {
            if (layout == null) return;
            if (closeModalOnBack) layout.BackPressed += CloseModal;
            else layout.BackPressed += ShowHome;
            layout.RemoveAdsPressed += OpenRemoveAds;
            layout.HomePressed += ShowHome;
            layout.DailyPressed += ShowDaily;
            layout.PlayDailyPressed += StartDailyChallenge;
            layout.RanksPressed += ShowRanks;
            layout.LeaderboardSelected += HandleLeaderboardSelected;
            layout.ShopPressed += ShowShop;
            layout.ShopPurchasePressed += HandleShopPurchaseRequest;
            layout.ShopPurchaseConfirmed += HandleShopPurchase;
            if (closeModalOnBack)
                layout.AudioSettingsChanged += HandleAudioSettingsChanged;
        }

        private void UnbindSecondaryScreen(SecondaryScreenLayout layout, bool closeModalOnBack = false)
        {
            if (layout == null) return;
            if (closeModalOnBack) layout.BackPressed -= CloseModal;
            else layout.BackPressed -= ShowHome;
            layout.RemoveAdsPressed -= OpenRemoveAds;
            layout.HomePressed -= ShowHome;
            layout.DailyPressed -= ShowDaily;
            layout.PlayDailyPressed -= StartDailyChallenge;
            layout.RanksPressed -= ShowRanks;
            layout.LeaderboardSelected -= HandleLeaderboardSelected;
            layout.ShopPressed -= ShowShop;
            layout.ShopPurchasePressed -= HandleShopPurchaseRequest;
            layout.ShopPurchaseConfirmed -= HandleShopPurchase;
            if (closeModalOnBack)
                layout.AudioSettingsChanged -= HandleAudioSettingsChanged;
        }

        private CanvasGroup GetPrimaryGroup(PrimaryScreen screen)
        {
            switch (screen)
            {
                case PrimaryScreen.Home: return homeScreen;
                case PrimaryScreen.Gameplay: return gameplayScreen;
                case PrimaryScreen.Daily: return dailyScreen;
                case PrimaryScreen.Ranks: return ranksScreen;
                case PrimaryScreen.Shop: return shopScreen;
                default: return null;
            }
        }

        private CanvasGroup GetModalGroup(ModalScreen modal)
        {
            switch (modal)
            {
                case ModalScreen.Pause: return pauseModal;
                case ModalScreen.LevelComplete: return completeModal;
                case ModalScreen.GameOver: return gameOverModal;
                case ModalScreen.HardDialog: return hardDialogModal;
                case ModalScreen.Settings: return settingsModal;
                case ModalScreen.RemoveAds: return removeAdsModal;
                default: return null;
            }
        }

        private bool HasActiveTransitions()
        {
            return IsGroupTransitioning(homeScreen) ||
                   IsGroupTransitioning(gameplayScreen) ||
                   IsGroupTransitioning(dailyScreen) ||
                   IsGroupTransitioning(ranksScreen) ||
                   IsGroupTransitioning(shopScreen) ||
                   IsGroupTransitioning(pauseModal) ||
                   IsGroupTransitioning(completeModal) ||
                   IsGroupTransitioning(gameOverModal) ||
                   IsGroupTransitioning(hardDialogModal) ||
                   IsGroupTransitioning(settingsModal) ||
                   IsGroupTransitioning(removeAdsModal);
        }

        private static bool IsGroupTransitioning(CanvasGroup group)
        {
            if (group == null) return false;
            CanvasGroupTransition transition = group.GetComponent<CanvasGroupTransition>();
            return transition != null && transition.IsTransitioning;
        }

        private static void BringToFront(CanvasGroup group)
        {
            if (group != null)
                group.transform.SetAsLastSibling();
        }

        private static void SetGroup(CanvasGroup group, bool visible)
        {
            if (group == null) return;
            CanvasGroupTransition transition = group.GetComponent<CanvasGroupTransition>();
            if (transition == null)
                transition = group.gameObject.AddComponent<CanvasGroupTransition>();
            transition.SetVisible(visible);
        }
    }
}
