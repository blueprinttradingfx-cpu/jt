using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using JT.Domain;
using JT.Runtime.Board;
using JT.Runtime.Flow;
using JT.Runtime.Pieces;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JT.Domain.Tests
{
    public sealed class GameProgressionTests
    {
        private GameObject _host;
        private GameProgression _progression;
        private object _profile;
        private string _temporaryDirectory;

        [SetUp]
        public void SetUp()
        {
            _temporaryDirectory = Path.Combine(Path.GetTempPath(),
                "jt-progression-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_temporaryDirectory);

            _host = new GameObject("GameProgressionTests");
            _progression = _host.AddComponent<GameProgression>();

            Type profileType = typeof(GameProgression).GetNestedType(
                "SaveData", BindingFlags.NonPublic);
            Assert.IsNotNull(profileType, "SaveData type must remain available to the service.");
            _profile = Activator.CreateInstance(profileType, true);
            SetPrivateField(_progression, "_data", _profile);
            SetPrivateField(_progression, "_initialized", true);
            SetPrivateField(_progression, "_saveBlocked", false);
            SetPrivateField(_progression, "_loadedFromBackup", false);
            SetPrivateField(_progression, "_savePath",
                Path.Combine(_temporaryDirectory, "profile.json"));
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
            if (!string.IsNullOrEmpty(_temporaryDirectory) &&
                Directory.Exists(_temporaryDirectory))
                Directory.Delete(_temporaryDirectory, true);
        }

        [Test]
        public void OnApplicationPause_WhenPaused_PersistsCurrentProfile()
        {
            SetProfileValue("coins", 275);
            SetProfileValue("hints", 3);

            MethodInfo callback = typeof(GameProgression).GetMethod("OnApplicationPause",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(callback);

            callback.Invoke(_progression, new object[] { true });

            Assert.IsTrue(File.Exists(GetSavePath()));
            object persisted = ReadProfile(GetSavePath());
            Assert.AreEqual(275, GetProfileValue<int>(persisted, "coins"));
            Assert.AreEqual(3, GetProfileValue<int>(persisted, "hints"));
        }

        [Test]
        public void OnApplicationPause_WhenResuming_DoesNotRewriteProfile()
        {
            string savePath = GetSavePath();
            MethodInfo callback = typeof(GameProgression).GetMethod("OnApplicationPause",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(callback);

            callback.Invoke(_progression, new object[] { false });

            Assert.IsFalse(File.Exists(savePath));
        }

        [Test]
        public void PieceDragController_FocusLossRestoresPreviouslyCommittedPlacement()
        {
            AssertCommittedDragRestoredAfterLifecycle("OnApplicationFocus", false);
        }

        [Test]
        public void PieceDragController_ApplicationPauseRestoresPreviouslyCommittedPlacement()
        {
            AssertCommittedDragRestoredAfterLifecycle("OnApplicationPause", true);
        }

        [Test]
        public void SetAudioSettings_WhenSaveSucceeds_PersistsAllPreferences()
        {
            SetPrivateField(_progression, "_persistenceReady", true);

            Assert.IsTrue(_progression.SetAudioSettings(false, false, false));

            Assert.IsFalse(_progression.SoundEnabled);
            Assert.IsFalse(_progression.MusicEnabled);
            Assert.IsFalse(_progression.VibrationEnabled);
            Assert.IsTrue(File.Exists(GetSavePath()));
            object persisted = ReadProfile(GetSavePath());
            Assert.IsFalse(GetProfileValue<bool>(persisted, "soundEnabled"));
            Assert.IsFalse(GetProfileValue<bool>(persisted, "musicEnabled"));
            Assert.IsFalse(GetProfileValue<bool>(persisted, "vibrationEnabled"));

            var reloadHost = new GameObject("SettingsReloadTests");
            try
            {
                GameProgression reloaded = reloadHost.AddComponent<GameProgression>();
                SetPrivateField(reloaded, "_initialized", false);
                SetPrivateField(reloaded, "_data", null);
                SetPrivateField(reloaded, "_savePath", GetSavePath());
                typeof(GameProgression).GetMethod("Load",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(reloaded, null);

                Assert.IsFalse(reloaded.SoundEnabled);
                Assert.IsFalse(reloaded.MusicEnabled);
                Assert.IsFalse(reloaded.VibrationEnabled);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(reloadHost);
            }
        }

        [Test]
        public void SetAudioSettings_WhenSaveFails_RollsBackAllPreferences()
        {
            SetPrivateField(_progression, "_persistenceReady", true);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.SetAudioSettings(false, false, false));

            Assert.IsTrue(_progression.SoundEnabled);
            Assert.IsTrue(_progression.MusicEnabled);
            Assert.IsTrue(_progression.VibrationEnabled);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void SetAudioSettings_WhenPersistenceIsNotReady_RejectsChange()
        {
            SetPrivateField(_progression, "_persistenceReady", false);

            Assert.IsFalse(_progression.SetAudioSettings(false, false, false));

            Assert.IsTrue(_progression.SoundEnabled);
            Assert.IsTrue(_progression.MusicEnabled);
            Assert.IsTrue(_progression.VibrationEnabled);
        }

        [Test]
        public void PuzzleGameFlow_PlacementRemovedPersistsCurrentSessionSnapshot()
        {
            SetProfileValue("currentLevelNumber", 1);
            SetProfileValue("currentSeed", 11011);
            SetProfileValue("activePlacements", CreateSavedPlacements("stale-piece", 1, 0));

            var pieceA = new PieceDefinition("piece-a",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var pieceB = new PieceDefinition("piece-b",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(11011, 1,
                new[] { new CellCoord(0, 0), new CellCoord(1, 0) },
                new[] { pieceA, pieceB });
            var session = new PuzzleSession(level);
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("piece-a", new CellCoord(0, 0)));

            PuzzleGameFlow flow = _host.AddComponent<PuzzleGameFlow>();
            SetPrivateField(flow, "_progression", _progression);
            SetPrivateField(flow, "_session", session);
            SetPrivateField(flow, "_currentLevelNumber", 1);
            SetPrivateField(flow, "_currentSeed", 11011);

            MethodInfo handler = typeof(PuzzleGameFlow).GetMethod("HandlePlacementRemoved",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handler);
            handler.Invoke(flow, null);

            object persisted = ReadProfile(GetSavePath());
            Array placements = GetProfileValue<Array>(persisted, "activePlacements");
            Assert.AreEqual(1, placements.Length);
            Assert.AreEqual("piece-a",
                GetSavedPlacementValue(placements.GetValue(0), "pieceId"));
            Assert.AreEqual(0, GetSavedPlacementValue(placements.GetValue(0), "x"));
            Assert.AreEqual(0, GetSavedPlacementValue(placements.GetValue(0), "y"));
        }

        [Test]
        public void PuzzleGameFlow_InitialDailySnapshotFailureAfterUtcRolloverPausesRun()
        {
            PuzzleGameFlow flow = _host.AddComponent<PuzzleGameFlow>();
            SetPrivateField(flow, "_isDailyChallenge", true);
            SetPrivateField(flow, "_dailyDateKey",
                GameProgression.GetUtcDateKey(DateTime.UtcNow.AddDays(-1)));

            MethodInfo handler = typeof(PuzzleGameFlow).GetMethod(
                "HandleDailySnapshotSaveFailure", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handler);
            handler.Invoke(flow, null);

            Assert.IsTrue((bool)GetPrivateField(flow, "_isPaused"),
                "A failed initial snapshot for an expired Daily date must pause the run.");
        }

        [Test]
        public void PuzzleGameFlow_InitialDailySnapshotFailureOnCurrentDateDoesNotPauseRun()
        {
            PuzzleGameFlow flow = _host.AddComponent<PuzzleGameFlow>();
            SetPrivateField(flow, "_isDailyChallenge", true);
            SetPrivateField(flow, "_dailyDateKey", GameProgression.GetUtcDateKey(DateTime.UtcNow));

            MethodInfo handler = typeof(PuzzleGameFlow).GetMethod(
                "HandleDailySnapshotSaveFailure", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handler);
            handler.Invoke(flow, null);

            Assert.IsFalse((bool)GetPrivateField(flow, "_isPaused"),
                "A same-day persistence failure should remain retryable rather than expire the run.");
        }

        [Test]
        public void PuzzleGameFlow_ExpiredDailyPlacementSavePausesRun()
        {
            string expiredDate = GameProgression.GetUtcDateKey(DateTime.UtcNow.AddDays(-1));
            int expiredSeed = GameProgression.GetDailySeed(expiredDate);
            SetProfileValue("dailyActiveDateKey", expiredDate);
            SetProfileValue("dailyActiveSeed", expiredSeed);
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("durable-daily-piece", 1, 2));

            var piece = new PieceDefinition("expired-daily-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0), new CellCoord(1, 0) }));
            var level = new PuzzleLevel(expiredSeed, 1,
                new[] { new CellCoord(0, 0), new CellCoord(1, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("expired-daily-piece", new CellCoord(0, 0)));

            PuzzleGameFlow flow = _host.AddComponent<PuzzleGameFlow>();
            SetPrivateField(flow, "_progression", _progression);
            SetPrivateField(flow, "_session", session);
            SetPrivateField(flow, "_isDailyChallenge", true);
            SetPrivateField(flow, "_dailyDateKey", expiredDate);

            MethodInfo persist = typeof(PuzzleGameFlow).GetMethod("PersistProgress",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(persist);
            Assert.IsFalse((bool)persist.Invoke(flow, null));

            Assert.IsTrue((bool)GetPrivateField(flow, "_isPaused"),
                "An expired Daily run must stop accepting further placements.");
            Assert.AreEqual(expiredDate,
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual("durable-daily-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "dailyActivePlacements")).GetValue(0), "pieceId"));
            Assert.IsFalse(File.Exists(GetSavePath()),
                "The rejected stale placement must not write the profile.");
        }

        [Test]
        public void PuzzleGameFlow_RestartExpiredDailyRunKeepsSnapshotAndPauses()
        {
            string expiredDate = GameProgression.GetUtcDateKey(DateTime.UtcNow.AddDays(-1));
            int expiredSeed = GameProgression.GetDailySeed(expiredDate);
            SetProfileValue("dailyActiveDateKey", expiredDate);
            SetProfileValue("dailyActiveSeed", expiredSeed);
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("durable-daily-piece", 1, 2));

            var piece = new PieceDefinition("expired-daily-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0), new CellCoord(1, 0) }));
            var level = new PuzzleLevel(expiredSeed, 1,
                new[] { new CellCoord(0, 0), new CellCoord(1, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("expired-daily-piece", new CellCoord(0, 0)));

            PuzzleGameFlow flow = _host.AddComponent<PuzzleGameFlow>();
            SetPrivateField(flow, "_progression", _progression);
            SetPrivateField(flow, "_session", session);
            SetPrivateField(flow, "_isDailyChallenge", true);
            SetPrivateField(flow, "_dailyDateKey", expiredDate);
            SetPrivateField(flow, "_isPaused", false);

            Assert.IsFalse(flow.RestartLevel());

            Assert.IsTrue((bool)GetPrivateField(flow, "_isPaused"));
            Assert.IsTrue(session.IsPiecePlaced("expired-daily-piece"),
                "An expired restart request must not mutate the in-memory board.");
            Assert.AreEqual(expiredDate,
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual("durable-daily-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "dailyActivePlacements")).GetValue(0), "pieceId"));
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void PuzzleGameFlow_PublicEventListenerExceptionsDoNotInterruptOtherSubscribers()
        {
            PuzzleGameFlow flow = _host.AddComponent<PuzzleGameFlow>();
            int levelChangedCalls = 0;
            int levelCompletedCalls = 0;

            flow.LevelChanged += level =>
                throw new InvalidOperationException("level changed listener failed");
            flow.LevelChanged += level => levelChangedCalls++;
            flow.LevelCompleted += () =>
                throw new InvalidOperationException("level completed listener failed");
            flow.LevelCompleted += () => levelCompletedCalls++;

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: level changed listener failed"));
            typeof(PuzzleGameFlow).GetMethod("RaiseLevelChanged",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(flow, new object[] { 7 });

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: level completed listener failed"));
            typeof(PuzzleGameFlow).GetMethod("RaiseLevelCompleted",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(flow, null);

            Assert.AreEqual(1, levelChangedCalls,
                "A throwing level-change subscriber must not block later subscribers.");
            Assert.AreEqual(1, levelCompletedCalls,
                "A throwing completion subscriber must not block later subscribers.");
        }

        [Test]
        public void PuzzleLevelPresenter_EventListenerExceptionsDoNotBlockOtherSubscribers()
        {
            PuzzleLevelPresenter presenter = _host.AddComponent<PuzzleLevelPresenter>();
            int committedCalls = 0;
            int removedCalls = 0;
            int completedCalls = 0;

            presenter.PlacementCommitted += () =>
                throw new InvalidOperationException("placement committed listener failed");
            presenter.PlacementCommitted += () => committedCalls++;
            presenter.PlacementRemoved += () =>
                throw new InvalidOperationException("placement removed listener failed");
            presenter.PlacementRemoved += () => removedCalls++;
            presenter.LevelCompleted += () =>
                throw new InvalidOperationException("presenter completion listener failed");
            presenter.LevelCompleted += () => completedCalls++;

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: placement committed listener failed"));
            typeof(PuzzleLevelPresenter).GetMethod("RaisePlacementCommitted",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(presenter, null);

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: placement removed listener failed"));
            typeof(PuzzleLevelPresenter).GetMethod("RaisePlacementRemoved",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(presenter, null);

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: presenter completion listener failed"));
            typeof(PuzzleLevelPresenter).GetMethod("RaiseLevelCompleted",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(presenter, null);

            Assert.AreEqual(1, committedCalls);
            Assert.AreEqual(1, removedCalls);
            Assert.AreEqual(1, completedCalls);
        }

        [Test]
        public void PieceDragController_EventListenerExceptionsDoNotBlockOtherSubscribers()
        {
            PieceDragController drag = _host.AddComponent<PieceDragController>();
            int committedCalls = 0;
            int removedCalls = 0;
            int identifiedCommitCalls = 0;

            drag.PlacementCommitted += () =>
                throw new InvalidOperationException("drag committed listener failed");
            drag.PlacementCommitted += () => committedCalls++;
            drag.PlacementRemoved += () =>
                throw new InvalidOperationException("drag removed listener failed");
            drag.PlacementRemoved += () => removedCalls++;
            drag.Committed += piece =>
                throw new InvalidOperationException("drag identified listener failed");
            drag.Committed += piece => identifiedCommitCalls++;

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: drag committed listener failed"));
            typeof(PieceDragController).GetMethod("RaisePlacementCommitted",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(drag, null);

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: drag removed listener failed"));
            typeof(PieceDragController).GetMethod("RaisePlacementRemoved",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(drag, null);

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: drag identified listener failed"));
            typeof(PieceDragController).GetMethod("RaiseCommitted",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(drag, null);

            Assert.AreEqual(1, committedCalls);
            Assert.AreEqual(1, removedCalls);
            Assert.AreEqual(1, identifiedCommitCalls);
        }

        [Test]
        public void MockupHudController_ActionEventListenerExceptionsDoNotBlockOtherSubscribers()
        {
            MockupHudController hud = _host.AddComponent<MockupHudController>();
            int profileCalls = 0;
            int hintCalls = 0;
            int failedPowerUpCalls = 0;

            hud.ProfileRequested += () =>
                throw new InvalidOperationException("profile listener failed");
            hud.ProfileRequested += () => profileCalls++;
            hud.HintRequested += () =>
                throw new InvalidOperationException("hint listener failed");
            hud.HintRequested += () => hintCalls++;
            hud.PowerUpActivationFailed += kind =>
                throw new InvalidOperationException("power-up failure listener failed");
            hud.PowerUpActivationFailed += kind => failedPowerUpCalls++;

            MethodInfo raiseAction = typeof(MockupHudController).GetMethod("Raise",
                BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(Action) }, null);
            MethodInfo raisePowerUp = typeof(MockupHudController).GetMethod("Raise",
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(Action<PowerUpKind>), typeof(PowerUpKind) }, null);
            Assert.IsNotNull(raiseAction);
            Assert.IsNotNull(raisePowerUp);

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: profile listener failed"));
            raiseAction.Invoke(hud, new object[] { GetEventDelegate(hud, nameof(MockupHudController.ProfileRequested)) });

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: hint listener failed"));
            raiseAction.Invoke(hud, new object[] { GetEventDelegate(hud, nameof(MockupHudController.HintRequested)) });

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: power-up failure listener failed"));
            raisePowerUp.Invoke(hud, new object[] { GetEventDelegate(hud, nameof(MockupHudController.PowerUpActivationFailed)), PowerUpKind.Hint });

            Assert.AreEqual(1, profileCalls);
            Assert.AreEqual(1, hintCalls);
            Assert.AreEqual(1, failedPowerUpCalls);
        }

        [Test]
        public void UiTextCatalog_LanguageChangedListenerExceptionDoesNotBlockOtherSubscribers()
        {
            int laterListenerCalls = 0;
            Action throwing = () =>
                throw new InvalidOperationException("language changed listener failed");
            Action later = () => laterListenerCalls++;
            UiTextCatalog.LanguageChanged += throwing;
            UiTextCatalog.LanguageChanged += later;
            try
            {
                LogAssert.Expect(LogType.Exception,
                    new Regex("^(System\\.)?InvalidOperationException: language changed listener failed"));
                UiTextCatalog.SetTranslations(null);
                Assert.AreEqual(1, laterListenerCalls,
                    "A failing localization observer must not block later refresh subscribers.");
            }
            finally
            {
                UiTextCatalog.LanguageChanged -= throwing;
                UiTextCatalog.LanguageChanged -= later;
                UiTextCatalog.Reset();
            }
        }

        [Test]
        public void SecondaryScreenLayout_EventListenerExceptionsDoNotBlockOtherSubscribers()
        {
            GameObject screenHost = new GameObject("SecondaryScreenLayoutTests", typeof(RectTransform));
            screenHost.transform.SetParent(_host.transform, false);
            SecondaryScreenLayout screen = screenHost.AddComponent<SecondaryScreenLayout>();
            int backCalls = 0;
            int purchaseCalls = 0;
            int audioCalls = 0;
            screen.BackPressed += () =>
                throw new InvalidOperationException("secondary back listener failed");
            screen.BackPressed += () => backCalls++;
            screen.ShopPurchasePressed += kind =>
                throw new InvalidOperationException("secondary purchase listener failed");
            screen.ShopPurchasePressed += kind => purchaseCalls++;
            screen.AudioSettingsChanged += (sound, music, vibration) =>
                throw new InvalidOperationException("secondary audio listener failed");
            screen.AudioSettingsChanged += (sound, music, vibration) => audioCalls++;

            MethodInfo raiseAction = typeof(SecondaryScreenLayout).GetMethod("Raise",
                BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(Action) }, null);
            MethodInfo raisePowerUp = typeof(SecondaryScreenLayout).GetMethod("Raise",
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(Action<PowerUpKind>), typeof(PowerUpKind) }, null);
            MethodInfo raiseAudio = typeof(SecondaryScreenLayout).GetMethod("Raise",
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(Action<bool, bool, bool>), typeof(bool), typeof(bool), typeof(bool) }, null);
            Assert.IsNotNull(raiseAction);
            Assert.IsNotNull(raisePowerUp);
            Assert.IsNotNull(raiseAudio);

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: secondary back listener failed"));
            raiseAction.Invoke(screen, new object[] { GetEventDelegate(screen, nameof(SecondaryScreenLayout.BackPressed)) });
            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: secondary purchase listener failed"));
            raisePowerUp.Invoke(screen, new object[] { GetEventDelegate(screen, nameof(SecondaryScreenLayout.ShopPurchasePressed)), PowerUpKind.Hint });
            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: secondary audio listener failed"));
            raiseAudio.Invoke(screen, new object[] { GetEventDelegate(screen, nameof(SecondaryScreenLayout.AudioSettingsChanged)), true, false, true });

            Assert.AreEqual(1, backCalls);
            Assert.AreEqual(1, purchaseCalls);
            Assert.AreEqual(1, audioCalls);
        }

        [Test]
        public void NormalLevelCompleted_EventFiresOnlyAfterCompletionIsDurable()
        {
            int completedLevel = 0;
            bool durableAtCallback = false;
            _progression.NormalLevelCompleted += level =>
            {
                completedLevel = level;
                object persisted = ReadProfile(GetSavePath());
                durableAtCallback = File.Exists(GetSavePath()) &&
                    GetProfileValue<int>(persisted, "lastRewardedLevelNumber") == level;
            };

            Assert.IsTrue(_progression.RecordLevelCompletionForSession(1, 11011));

            Assert.AreEqual(1, completedLevel);
            Assert.IsTrue(durableAtCallback);
        }

        [Test]
        public void Changed_ListenerExceptionDoesNotInterruptDurableMutationOrOtherListeners()
        {
            int laterListenerCalls = 0;
            _progression.Changed += () =>
                throw new InvalidOperationException("progression listener failed");
            _progression.Changed += () => laterListenerCalls++;

            LogAssert.Expect(LogType.Exception,
                new Regex("^(System\\.)?InvalidOperationException: progression listener failed"));

            Assert.DoesNotThrow(() => _progression.GrantCoins(1));

            Assert.AreEqual(656, _progression.Coins);
            Assert.AreEqual(1, laterListenerCalls,
                "A failing listener must not prevent subsequent listeners from receiving the change.");
            Assert.IsTrue(File.Exists(GetSavePath()),
                "The profile mutation must remain durable despite a presentation listener failure.");
            Assert.AreEqual(656, GetProfileValue<int>(ReadProfile(GetSavePath()), "coins"));
        }


        [Test]
        public void GrantCoins_WhenSaveFails_RollsBackInMemoryMutation()
        {
            SetProfileValue("coins", 100);
            int changedNotifications = 0;
            _progression.Changed += () => changedNotifications++;
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            _progression.GrantCoins(25);

            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(0, changedNotifications);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void GrantHints_WhenSaveFails_RollsBackInMemoryMutation()
        {
            SetProfileValue("hints", 2);
            int changedNotifications = 0;
            _progression.Changed += () => changedNotifications++;
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            _progression.GrantHints(3);

            Assert.AreEqual(2, _progression.Hints);
            Assert.AreEqual(0, changedNotifications);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void NormalLevelCompleted_EventDoesNotFireWhenCompletionSaveFails()
        {
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));
            bool raised = false;
            _progression.NormalLevelCompleted += level => raised = true;

            Assert.IsFalse(_progression.RecordLevelCompletionForSession(1, 11011));

            Assert.IsFalse(raised);
            Assert.IsFalse(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
        }

        [Test]
        public void HardLevelCompletion_DoesNotRaiseNormalLeaderboardEvent()
        {
            SetProfileValue("currentLevelNumber", 10);
            SetProfileValue("currentSeed", 101010);
            SetProfileValue("currentLevelIsHard", true);
            bool raised = false;
            _progression.NormalLevelCompleted += level => raised = true;

            Assert.IsTrue(_progression.RecordHardLevelCompletionForSession(10, 101010, 0));

            Assert.IsFalse(raised);
        }

        [Test]
        public void DailyCompletion_DoesNotRaiseNormalLeaderboardEvent()
        {
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            Type placementType = typeof(GameProgression).GetNestedType(
                "SavedPlacement", BindingFlags.NonPublic);
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements", Array.CreateInstance(placementType, 0));
            bool raised = false;
            _progression.NormalLevelCompleted += level => raised = true;

            Assert.IsTrue(_progression.RecordDailyCompletion(dateKey, GameProgression.DefaultDailyReward, utcNow));

            Assert.IsFalse(raised);
        }

        [Test]
        public void RecordLevelCompletion_RejectsMismatchedActiveLevelWithoutMutation()
        {
            SetProfileValue("currentLevelNumber", 4);
            SetProfileValue("currentSeed", 40404);
            SetProfileValue("coins", 100);
            SetProfileValue("completedLevels", 3);

            Assert.IsFalse(_progression.RecordLevelCompletion(5));

            Assert.AreEqual(4, _progression.CurrentLevelNumber);
            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(3, _progression.CompletedLevels);
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "lastRewardedLevelNumber"));
        }

        [Test]
        public void RecordLevelCompletionForSession_RejectsStaleSeed()
        {
            SetProfileValue("currentLevelNumber", 4);
            SetProfileValue("currentSeed", 40404);
            SetProfileValue("coins", 100);

            Assert.IsFalse(_progression.RecordLevelCompletionForSession(4, 99999));

            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "lastRewardedLevelNumber"));
        }

        [Test]
        public void RecordHardLevelCompletionForSession_RejectsStaleSeed()
        {
            SetProfileValue("currentLevelNumber", 30);
            SetProfileValue("currentSeed", 303030);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("coins", 100);

            Assert.IsFalse(_progression.RecordHardLevelCompletionForSession(30, 303031, 0));

            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "lastRewardedHardLevelNumber"));
        }

        [Test]
        public void Initialize_PreservesInvalidCatchUpIdentityForRecoveryGate()
        {
            SetProfileValue("currentLevelNumber", 0);
            SetProfileValue("currentSeed", 0);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("isHardCatchUp", true);
            SetProfileValue("hasSuspendedNormalProgression", true);
            SetProfileValue("suspendedLevelNumber", 31);
            SetProfileValue("suspendedSeed", 313131);

            _progression.Initialize(1, 11011);

            Assert.AreEqual(0, _progression.CurrentLevelNumber);
            Assert.AreEqual(0, _progression.CurrentSeed);
            Assert.IsFalse(_progression.HasCoherentProgressionMetadata);
        }

        [Test]
        public void TryBeginHardCatchUp_RejectsOrphanCatchUpFlagWithoutMutation()
        {
            SetProfileValue("currentLevelNumber", 45);
            SetProfileValue("currentSeed", 454545);
            SetProfileValue("isHardCatchUp", true);

            Assert.IsFalse(_progression.TryBeginHardCatchUp(30, 303030));

            Assert.AreEqual(45, _progression.CurrentLevelNumber);
            Assert.IsFalse(_progression.CurrentLevelIsHard);
            Assert.IsTrue(GetProfileValue<bool>(_profile, "isHardCatchUp"));
            Assert.IsFalse(GetProfileValue<bool>(_profile, "hasSuspendedNormalProgression"));
            Assert.IsFalse(_progression.HasCoherentProgressionMetadata);
        }

        [Test]
        public void SetActiveLevel_RejectsOrphanSuspendedMetadataWithoutClearingIt()
        {
            SetProfileValue("currentLevelNumber", 45);
            SetProfileValue("currentSeed", 454545);
            SetProfileValue("hasSuspendedNormalProgression", true);
            SetProfileValue("suspendedLevelNumber", 46);
            SetProfileValue("suspendedSeed", 464646);
            Array suspended = CreateSavedPlacements("suspended-piece", 2, 3);
            SetProfileValue("suspendedPlacements", suspended);

            Assert.IsFalse(_progression.SetActiveLevel(46, 464647, true));

            Assert.AreEqual(45, _progression.CurrentLevelNumber);
            Assert.AreEqual(454545, _progression.CurrentSeed);
            Assert.IsTrue(GetProfileValue<bool>(_profile, "hasSuspendedNormalProgression"));
            Assert.AreEqual(46, GetProfileValue<int>(_profile, "suspendedLevelNumber"));
            Assert.AreEqual(464646, GetProfileValue<int>(_profile, "suspendedSeed"));
            Assert.AreSame(suspended, GetProfileValue<object>(_profile, "suspendedPlacements"));
        }

        [Test]
        public void TryRestoreSuspendedProgression_RejectsInvalidSuspendedIdentityWithoutMutation()
        {
            SetProfileValue("currentLevelNumber", 30);
            SetProfileValue("currentSeed", 303030);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("isHardCatchUp", true);
            SetProfileValue("hasSuspendedNormalProgression", true);
            SetProfileValue("suspendedLevelNumber", 29);
            SetProfileValue("suspendedSeed", 292929);
            Array saved = CreateSavedPlacements("suspended", 1, 2);
            SetProfileValue("suspendedPlacements", saved);

            Assert.IsFalse(_progression.TryRestoreSuspendedNormalProgression(
                out int level, out int seed));

            Assert.AreEqual(0, level);
            Assert.AreEqual(0, seed);
            Assert.AreEqual(30, _progression.CurrentLevelNumber);
            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Assert.IsTrue(_progression.CurrentHardIsCatchUp);
            Assert.IsFalse(_progression.HasCoherentProgressionMetadata);
            Assert.AreEqual(29, GetProfileValue<int>(_profile, "suspendedLevelNumber"));
            Assert.AreSame(saved, GetProfileValue<object>(_profile, "suspendedPlacements"));
        }

        [Test]
        public void HasCoherentProgressionMetadata_RejectsCompletionWithoutMatchingRewardWatermark()
        {
            SetProfileValue("currentLevelNumber", 5);
            SetProfileValue("currentSeed", 50505);
            SetProfileValue("currentLevelCompleted", true);
            SetProfileValue("lastRewardedLevelNumber", 4);

            Assert.IsFalse(_progression.HasCoherentProgressionMetadata);
        }

        [Test]
        public void RecordHardLevelCompletion_RejectsMalformedHardRewardWatermark()
        {
            SetProfileValue("currentLevelNumber", 10);
            SetProfileValue("currentSeed", 101010);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("lastRewardedHardLevelNumber", 11);
            SetProfileValue("coins", 100);

            Assert.IsFalse(_progression.RecordHardLevelCompletion(10, 0));

            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
            Assert.IsFalse(_progression.HasCoherentProgressionMetadata);
        }

        [Test]
        public void PlacementSnapshotValidation_RejectsMalformedEntryShapes()
        {
            MethodInfo validate = typeof(GameProgression).GetMethod(
                "IsValidPlacementSnapshot", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(validate);

            Assert.IsFalse((bool)validate.Invoke(null, new object[] { null }));
            Assert.IsFalse((bool)validate.Invoke(null, new object[] {
                CreatePlacementArray(new object[][] { null })
            }));
            Assert.IsFalse((bool)validate.Invoke(null, new object[] {
                CreatePlacementArray(new object[][] { new object[] { "", 0, 0 } })
            }));
            Assert.IsFalse((bool)validate.Invoke(null, new object[] {
                CreatePlacementArray(new object[][] { new object[] { "negative", -1, 0 } })
            }));

            var excessive = new object[65][];
            for (int i = 0; i < excessive.Length; i++)
                excessive[i] = new object[] { "piece-" + i, 0, 0 };
            Assert.IsFalse((bool)validate.Invoke(null, new object[] {
                CreatePlacementArray(excessive)
            }));
        }

        [Test]
        public void ResetInvalidNormalPlacements_WhenSaveFails_PreservesMalformedSnapshot()
        {
            Array malformed = CreateMalformedDuplicatePlacements();
            SetProfileValue("activePlacements", malformed);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.ResetInvalidNormalPlacements(
                _progression.CurrentLevelNumber, _progression.CurrentSeed));

            Assert.AreSame(malformed, GetProfileValue<object>(_profile, "activePlacements"));
        }

        [Test]
        public void ResetInvalidNormalPlacements_ClearsOnlyNormalSnapshot()
        {
            const int level = 7;
            const int seed = 70707;
            SetProfileValue("currentLevelNumber", level);
            SetProfileValue("currentSeed", seed);
            Array malformed = CreateMalformedDuplicatePlacements();
            Array hard = CreateSavedPlacements("hard-piece", 3, 4);
            Array daily = CreateSavedPlacements("daily-piece", 5, 6);
            Array suspended = CreateSavedPlacements("suspended-piece", 7, 8);
            SetProfileValue("activePlacements", malformed);
            SetProfileValue("hardActivePlacements", hard);
            SetProfileValue("dailyActivePlacements", daily);
            SetProfileValue("suspendedPlacements", suspended);

            Assert.IsTrue(_progression.ResetInvalidNormalPlacements(level, seed));

            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "activePlacements")).Length);
            Assert.AreSame(hard, GetProfileValue<object>(_profile, "hardActivePlacements"));
            Assert.AreSame(daily, GetProfileValue<object>(_profile, "dailyActivePlacements"));
            Assert.AreSame(suspended, GetProfileValue<object>(_profile, "suspendedPlacements"));
        }

        [Test]
        public void SaveActiveDailyPuzzle_WhenReplacementSaveFails_PreservesInvalidDailySnapshot()
        {
            const string dateKey = "2026-12-01";
            int seed = GameProgression.GetDailySeed(dateKey);
            Array malformed = CreateMalformedDuplicatePlacements();
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", seed);
            SetProfileValue("dailyActivePlacements", malformed);

            var piece = new PieceDefinition("daily-empty-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(seed, 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.SaveActiveDailyPuzzle(dateKey, seed, session, UtcDate(dateKey)));
            Assert.AreSame(malformed, GetProfileValue<object>(_profile, "dailyActivePlacements"));
        }

        [Test]
        public void Normalize_PreservesMalformedSnapshotsUntilModeRecoveryCanPersist()
        {
            Array malformed = CreateMalformedDuplicatePlacements();
            SetProfileValue("activePlacements", malformed);

            NormalizeProfile();

            Assert.AreSame(malformed, GetProfileValue<object>(_profile, "activePlacements"));
            Assert.IsTrue(_progression.HasInvalidSavedPlacements(
                _progression.CurrentLevelNumber, _progression.CurrentSeed));
            Assert.IsFalse(_progression.TryGetSavedPlacements(
                _progression.CurrentLevelNumber, _progression.CurrentSeed, out var placements));
            Assert.AreEqual(0, placements.Count);
        }

        [Test]
        public void Normalize_PreservesNullSnapshotForExplicitRecovery()
        {
            SetProfileValue("activePlacements", null);

            NormalizeProfile();

            Assert.IsNull(GetProfileValue<object>(_profile, "activePlacements"));
            Assert.IsTrue(_progression.HasInvalidSavedPlacements(
                _progression.CurrentLevelNumber, _progression.CurrentSeed));
            Assert.IsFalse(_progression.TryGetSavedPlacements(
                _progression.CurrentLevelNumber, _progression.CurrentSeed, out _));
        }

        [Test]
        public void ResetInvalidHardPlacements_ClearsOnlyHardSnapshot()
        {
            const int level = 10;
            const int seed = 101010;
            SetProfileValue("currentLevelNumber", level);
            SetProfileValue("currentSeed", seed);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("hardActivePlacements", CreateMalformedDuplicatePlacements());
            Array normal = CreateSavedPlacements("normal-piece", 2, 3);
            Array daily = CreateSavedPlacements("daily-piece", 4, 5);
            SetProfileValue("activePlacements", normal);
            SetProfileValue("dailyActiveDateKey", "2026-12-01");
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed("2026-12-01"));
            SetProfileValue("dailyActivePlacements", daily);

            Assert.IsTrue(_progression.ResetInvalidHardPlacements(level, seed));

            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "hardActivePlacements")).Length);
            Assert.AreSame(normal, GetProfileValue<object>(_profile, "activePlacements"));
            Assert.AreSame(daily, GetProfileValue<object>(_profile, "dailyActivePlacements"));
        }

        [Test]
        public void ResetInvalidHardPlacements_AlsoClearsStructurallyValidButIncompatibleSnapshot()
        {
            const int level = 10;
            const int seed = 101010;
            SetProfileValue("currentLevelNumber", level);
            SetProfileValue("currentSeed", seed);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("hardActivePlacements", CreateSavedPlacements("piece-from-old-level", 0, 0));

            Assert.IsTrue(_progression.ResetInvalidHardPlacements(level, seed));

            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "hardActivePlacements")).Length);
        }

        [Test]
        public void ResetInvalidHardPlacements_WhenSaveFails_PreservesCorruptAndOtherModeSnapshots()
        {
            const int level = 10;
            const int seed = 101010;
            SetProfileValue("currentLevelNumber", level);
            SetProfileValue("currentSeed", seed);
            SetProfileValue("currentLevelIsHard", true);
            Array hard = CreateMalformedDuplicatePlacements();
            Array normal = CreateSavedPlacements("normal-piece", 2, 3);
            SetProfileValue("hardActivePlacements", hard);
            SetProfileValue("activePlacements", normal);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.ResetInvalidHardPlacements(level, seed));

            Assert.AreSame(hard, GetProfileValue<object>(_profile, "hardActivePlacements"));
            Assert.AreSame(normal, GetProfileValue<object>(_profile, "activePlacements"));
        }

        [Test]
        public void RestoreSuspendedProgression_WhenRepairSaveFails_PreservesHardAndSuspendedState()
        {
            SetProfileValue("currentLevelNumber", 30);
            SetProfileValue("currentSeed", 303030);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("isHardCatchUp", true);
            SetProfileValue("hasSuspendedNormalProgression", true);
            SetProfileValue("suspendedLevelNumber", 31);
            SetProfileValue("suspendedSeed", 313131);
            Array malformed = CreateMalformedDuplicatePlacements();
            SetProfileValue("suspendedPlacements", malformed);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.TryRestoreSuspendedNormalProgression(
                out int restoredLevel, out int restoredSeed));

            Assert.AreEqual(0, restoredLevel);
            Assert.AreEqual(0, restoredSeed);
            Assert.AreEqual(30, _progression.CurrentLevelNumber);
            Assert.AreEqual(303030, _progression.CurrentSeed);
            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Assert.IsTrue(_progression.CurrentHardIsCatchUp);
            Assert.IsTrue(GetProfileValue<bool>(_profile, "hasSuspendedNormalProgression"));
            Assert.AreSame(malformed, GetProfileValue<object>(_profile, "suspendedPlacements"));
        }

        [Test]
        public void PurchaseHintPack_DeductsExactCostAndPersistsExactQuantity()
        {
            SetProfileValue("coins", 200);
            SetProfileValue("hints", 1);

            bool purchased = _progression.TryPurchasePowerUp(
                PowerUpKind.Hint, GameProgression.HintPackCost,
                GameProgression.HintPackQuantity);

            Assert.IsTrue(purchased);
            Assert.AreEqual(50, _progression.Coins);
            Assert.AreEqual(6, _progression.Hints);
            Assert.IsTrue(File.Exists(GetSavePath()));

            object saved = ReadProfile(GetSavePath());
            Assert.AreEqual(50, GetProfileValue<int>(saved, "coins"));
            Assert.AreEqual(6, GetProfileValue<int>(saved, "hints"));
        }

        [Test]
        public void PurchaseHintPack_WhenFundsAreInsufficient_DoesNotMutateProfile()
        {
            SetProfileValue("coins", GameProgression.HintPackCost - 1);
            SetProfileValue("hints", 2);

            bool purchased = _progression.TryPurchasePowerUp(
                PowerUpKind.Hint, GameProgression.HintPackCost,
                GameProgression.HintPackQuantity);

            Assert.IsFalse(purchased);
            Assert.AreEqual(GameProgression.HintPackCost - 1, _progression.Coins);
            Assert.AreEqual(2, _progression.Hints);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void PurchaseHintPack_WhenInventoryWouldOverflow_DoesNotChargeCoins()
        {
            SetProfileValue("coins", 500);
            SetProfileValue("hints", int.MaxValue - 4);

            bool purchased = _progression.TryPurchasePowerUp(
                PowerUpKind.Hint, GameProgression.HintPackCost,
                GameProgression.HintPackQuantity);

            Assert.IsFalse(purchased);
            Assert.AreEqual(500, _progression.Coins);
            Assert.AreEqual(int.MaxValue - 4, _progression.Hints);
        }

        [Test]
        public void PurchaseHintPack_WhenSaveFails_RollsBackCoinsAndInventory()
        {
            SetProfileValue("coins", 500);
            SetProfileValue("hints", 3);
            string blockingFile = Path.Combine(_temporaryDirectory, "not-a-directory");
            File.WriteAllText(blockingFile, "block directory creation");
            SetPrivateField(_progression, "_savePath",
                Path.Combine(blockingFile, "profile.json"));
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            bool purchased = _progression.TryPurchasePowerUp(
                PowerUpKind.Hint, GameProgression.HintPackCost,
                GameProgression.HintPackQuantity);

            Assert.IsFalse(purchased);
            Assert.AreEqual(500, _progression.Coins);
            Assert.AreEqual(3, _progression.Hints);
        }

        [Test]
        public void ConsumeHint_UsesFreeInventoryBeforeCoins()
        {
            int cost = GameProgression.DefaultHintCost;
            SetProfileValue("coins", cost * 2);
            SetProfileValue("hints", 1);

            Assert.IsTrue(_progression.TryConsumeHint(cost));
            Assert.AreEqual(cost * 2, _progression.Coins);
            Assert.AreEqual(0, _progression.Hints);

            Assert.IsTrue(_progression.TryConsumeHint(cost));
            Assert.AreEqual(cost, _progression.Coins);
            Assert.AreEqual(0, _progression.Hints);
        }

        [Test]
        public void ConsumeHint_WhenFundsAndInventoryAreInsufficient_DoesNotMutateProfile()
        {
            SetProfileValue("coins", GameProgression.DefaultHintCost - 1);
            SetProfileValue("hints", 0);

            Assert.IsFalse(_progression.TryConsumeHint(GameProgression.DefaultHintCost));
            Assert.AreEqual(GameProgression.DefaultHintCost - 1, _progression.Coins);
            Assert.AreEqual(0, _progression.Hints);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void ConsumeHint_WhenSaveFails_RollsBackFreeHint()
        {
            SetProfileValue("coins", 100);
            SetProfileValue("hints", 1);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.TryConsumeHint(GameProgression.DefaultHintCost));
            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(1, _progression.Hints);
        }

        [Test]
        public void ConsumeHint_WhenSaveFails_RollsBackCoinCost()
        {
            SetProfileValue("coins", 100);
            SetProfileValue("hints", 0);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.TryConsumeHint(GameProgression.DefaultHintCost));
            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(0, _progression.Hints);
        }

        [Test]
        public void HudHintActivation_WhenNoActiveGameFlow_DoesNotConsumeSavedHint()
        {
            SetProfileValue("coins", 100);
            SetProfileValue("hints", 1);
            MockupHudController hud = _host.AddComponent<MockupHudController>();
            int failed = 0;
            int activated = 0;
            hud.PowerUpActivationFailed += kind => failed++;
            hud.PowerUpActivated += kind => activated++;

            Assert.IsFalse(hud.TryActivateHint());
            Assert.AreEqual(1, _progression.Hints);
            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(1, failed);
            Assert.AreEqual(0, activated);
        }

        [Test]
        public void HudHintActivation_WhenUnaffordable_DoesNotConsumeOrCharge()
        {
            SetProfileValue("coins", GameProgression.DefaultHintCost - 1);
            SetProfileValue("hints", 0);
            MockupHudController hud = _host.AddComponent<MockupHudController>();
            int failed = 0;
            int activated = 0;
            hud.PowerUpActivationFailed += kind => failed++;
            hud.PowerUpActivated += kind => activated++;

            Assert.IsFalse(hud.TryActivateHint());
            Assert.AreEqual(0, _progression.Hints);
            Assert.AreEqual(GameProgression.DefaultHintCost - 1, _progression.Coins);
            Assert.AreEqual(1, failed);
            Assert.AreEqual(0, activated);
        }

        [Test]
        public void HudHintActivation_WithoutProgressionService_FailsClosed()
        {
            MockupHudController hud = _host.AddComponent<MockupHudController>();
            SetPrivateField(hud, "_progression", null);
            SetPrivateField(hud, "remainingHints", 1);
            int failed = 0;
            hud.PowerUpActivationFailed += kind => failed++;

            Assert.IsFalse(hud.TryActivateHint());
            Assert.AreEqual(1, failed);
            Assert.AreEqual(1, GetProfileValue<int>(_profile, "hints"));
        }

        [Test]
        public void SaveAfterBackupRecovery_DoesNotReplaceGoodBackupWithCorruptPrimary()
        {
            string primaryPath = Path.Combine(_temporaryDirectory, "profile.json");
            string backupPath = Path.Combine(_temporaryDirectory, "jt-profile-v1.backup.json");

            SetProfileValue("coins", 100);
            File.WriteAllText(primaryPath, "{ invalid primary json");
            File.WriteAllText(backupPath, JsonUtility.ToJson(_profile));

            SetPrivateField(_progression, "_initialized", false);
            SetPrivateField(_progression, "_data", null);
            SetPrivateField(_progression, "_savePath", primaryPath);

            MethodInfo load = typeof(GameProgression).GetMethod("Load",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(load);
            load.Invoke(_progression, null);

            Assert.AreEqual(100, _progression.Coins);
            _progression.GrantCoins(1);

            Assert.AreEqual(101, _progression.Coins);
            Assert.IsTrue(File.Exists(primaryPath));
            Assert.IsTrue(File.Exists(backupPath));

            object recoveredBackup = ReadProfile(backupPath);
            object updatedPrimary = ReadProfile(primaryPath);
            Assert.IsNotNull(recoveredBackup, "The last known-good backup must remain readable.");
            Assert.IsNotNull(updatedPrimary);
            Assert.AreEqual(100, GetProfileValue<int>(recoveredBackup, "coins"));
            Assert.AreEqual(101, GetProfileValue<int>(updatedPrimary, "coins"));
        }


        [Test]
        public void Initialize_WhenExistingProfileIsUnsupported_BlocksGameplayReadinessAndPreservesFile()
        {
            string primaryPath = Path.Combine(_temporaryDirectory, "profile.json");
            string unsupportedJson = "{\\\"schemaVersion\\\":99,\\\"coins\\\":12345}";
            File.WriteAllText(primaryPath, unsupportedJson);
            SetPrivateField(_progression, "_initialized", false);
            SetPrivateField(_progression, "_data", null);
            SetPrivateField(_progression, "_savePath", primaryPath);

            LogAssert.Expect(LogType.Error, new Regex("^JT save blocked: .*"));
            _progression.Initialize(1, 11011);

            Assert.IsFalse(_progression.IsPersistenceReady);
            Assert.AreEqual(unsupportedJson, File.ReadAllText(primaryPath));
        }

        [Test]
        public void Initialize_WhenFirstProfileWriteFails_DoesNotReportPersistenceReady()
        {
            SetPrivateField(_progression, "_initialized", false);
            SetPrivateField(_progression, "_data", null);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            _progression.Initialize(1, 11011);

            Assert.IsFalse(_progression.IsPersistenceReady);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void RestartingNormalLevel_KeepsIdentityAndDurablyClearsPlacements()
        {
            SetProfileValue("currentLevelNumber", 8);
            SetProfileValue("currentSeed", 80808);
            SetProfileValue("currentLevelCompleted", true);
            SetProfileValue("activePlacements", CreateSavedPlacements("piece-before-restart", 4, 5));

            Assert.IsTrue(_progression.SetActiveLevel(8, 80808, true));

            Assert.AreEqual(8, _progression.CurrentLevelNumber);
            Assert.AreEqual(80808, _progression.CurrentSeed);
            Assert.IsFalse(_progression.IsCurrentLevelCompleted(8, 80808));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                GetPrivateField(_progression, "_data"), "activePlacements")).Length);
            Assert.IsTrue(File.Exists(GetSavePath()));
            object persisted = ReadProfile(GetSavePath());
            Assert.AreEqual(8, GetProfileValue<int>(persisted, "currentLevelNumber"));
            Assert.AreEqual(80808, GetProfileValue<int>(persisted, "currentSeed"));
            Assert.IsFalse(GetProfileValue<bool>(persisted, "currentLevelCompleted"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(persisted, "activePlacements")).Length);
        }

        [Test]
        public void CompletedNormalLevel_ReloadRestoresResultWithoutPayingRewardTwice()
        {
            const int levelNumber = 9;
            const int seed = 90909;
            Assert.IsTrue(_progression.SetActiveLevel(levelNumber, seed, true));
            Assert.IsTrue(_progression.RecordLevelCompletion(levelNumber, 25));
            int rewardedCoins = _progression.Coins;
            int completedLevels = _progression.CompletedLevels;
            int experience = _progression.Experience;

            var reloadHost = new GameObject("NormalCompletionReloadTests");
            try
            {
                GameProgression reloaded = reloadHost.AddComponent<GameProgression>();
                SetPrivateField(reloaded, "_initialized", false);
                SetPrivateField(reloaded, "_data", null);
                SetPrivateField(reloaded, "_savePath", GetSavePath());
                typeof(GameProgression).GetMethod("Load",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(reloaded, null);

                Assert.IsTrue(reloaded.HasCoherentProgressionMetadata);
                Assert.IsTrue(reloaded.IsCurrentLevelCompleted(levelNumber, seed));
                Assert.AreEqual(rewardedCoins, reloaded.Coins);
                Assert.AreEqual(completedLevels, reloaded.CompletedLevels);
                Assert.AreEqual(experience, reloaded.Experience);
                Assert.IsTrue(reloaded.RecordLevelCompletion(levelNumber, 25));
                Assert.AreEqual(rewardedCoins, reloaded.Coins);
                Assert.AreEqual(completedLevels, reloaded.CompletedLevels);
                Assert.AreEqual(experience, reloaded.Experience);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(reloadHost);
            }
        }

        [Test]
        public void NormalPuzzleSnapshot_ReloadRestoresLevelSeedAndExactPlacements()
        {
            SetProfileValue("currentLevelNumber", 7);
            SetProfileValue("currentSeed", 70707);
            SetProfileValue("activePlacements", CreateSavedPlacements("piece-alpha", 2, 3));
            MethodInfo save = typeof(GameProgression).GetMethod("Save",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(save);
            Assert.IsTrue((bool)save.Invoke(_progression, null));

            var reloadHost = new GameObject("NormalPuzzleSnapshotReloadTests");
            try
            {
                GameProgression reloaded = reloadHost.AddComponent<GameProgression>();
                SetPrivateField(reloaded, "_initialized", false);
                SetPrivateField(reloaded, "_data", null);
                SetPrivateField(reloaded, "_savePath", GetSavePath());
                typeof(GameProgression).GetMethod("Load",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(reloaded, null);

                Assert.AreEqual(7, reloaded.CurrentLevelNumber);
                Assert.AreEqual(70707, reloaded.CurrentSeed);
                Assert.IsTrue(reloaded.TryGetSavedPlacements(7, 70707, out var placements));
                Assert.AreEqual(1, placements.Count);
                Assert.AreEqual("piece-alpha", placements[0].PieceId);
                Assert.AreEqual(2, placements[0].Translation.X);
                Assert.AreEqual(3, placements[0].Translation.Y);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(reloadHost);
            }
        }

        [Test]
        public void Load_UnsupportedSchemaWithoutBackup_PreservesOriginalAndBlocksWrites()
        {
            string primaryPath = Path.Combine(_temporaryDirectory, "profile.json");
            string unsupportedJson = "{\"schemaVersion\":99,\"coins\":12345}";
            File.WriteAllText(primaryPath, unsupportedJson);
            SetPrivateField(_progression, "_initialized", false);
            SetPrivateField(_progression, "_data", null);
            SetPrivateField(_progression, "_savePath", primaryPath);

            MethodInfo load = typeof(GameProgression).GetMethod("Load",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(load);
            load.Invoke(_progression, null);

            Assert.IsTrue((bool)GetPrivateField(_progression, "_saveBlocked"));
            LogAssert.Expect(LogType.Error, new Regex("^JT save blocked: .*"));
            _progression.SaveNow();

            Assert.AreEqual(unsupportedJson, File.ReadAllText(primaryPath));
            Assert.IsFalse(File.Exists(Path.Combine(
                _temporaryDirectory, "jt-profile-v1.backup.json")));
        }

        [Test]
        public void Load_UnsupportedPrimaryWithValidBackup_UsesBackupReadOnlyAndPreservesBothFiles()
        {
            string primaryPath = Path.Combine(_temporaryDirectory, "profile.json");
            string backupPath = Path.Combine(_temporaryDirectory, "jt-profile-v1.backup.json");
            string unsupportedJson = "{\"schemaVersion\":99,\"coins\":99999}";
            File.WriteAllText(primaryPath, unsupportedJson);
            SetProfileValue("coins", 80);
            File.WriteAllText(backupPath, JsonUtility.ToJson(_profile));
            SetPrivateField(_progression, "_initialized", false);
            SetPrivateField(_progression, "_data", null);
            SetPrivateField(_progression, "_savePath", primaryPath);

            MethodInfo load = typeof(GameProgression).GetMethod("Load",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(load);
            load.Invoke(_progression, null);

            Assert.AreEqual(80, _progression.Coins,
                "A valid backup may be inspected, but the unsupported primary makes writes unsafe.");
            Assert.IsTrue((bool)GetPrivateField(_progression, "_loadedFromBackup"));
            Assert.IsTrue((bool)GetPrivateField(_progression, "_saveBlocked"));

            LogAssert.Expect(LogType.Error, new Regex("^JT save blocked: .*"));
            _progression.Initialize(1, 11011);

            Assert.IsFalse(_progression.IsPersistenceReady);
            Assert.AreEqual(unsupportedJson, File.ReadAllText(primaryPath));
            Assert.AreEqual(80, GetProfileValue<int>(ReadProfile(backupPath), "coins"));
        }

        [Test]
        public void TryRead_LegacyVersionOneMissingFieldsRetainsDeclaredDefaults()
        {
            string legacyPath = Path.Combine(_temporaryDirectory, "missing-fields.json");
            File.WriteAllText(legacyPath, "{\"schemaVersion\":1,\"coins\":321}");

            object loaded = ReadProfile(legacyPath);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(321, GetProfileValue<int>(loaded, "coins"));
            Assert.AreEqual(1, GetProfileValue<int>(loaded, "currentLevelNumber"));
            Assert.IsTrue(GetProfileValue<bool>(loaded, "soundEnabled"));
            Assert.IsTrue(GetProfileValue<bool>(loaded, "musicEnabled"));
            Assert.IsTrue(GetProfileValue<bool>(loaded, "vibrationEnabled"));
            Assert.IsNotNull(GetProfileValue<object>(loaded, "activePlacements"));
            Assert.IsNotNull(GetProfileValue<object>(loaded, "hardActivePlacements"));
            Assert.IsNotNull(GetProfileValue<object>(loaded, "dailyActivePlacements"));
        }

        [Test]
        public void LegacyVersionOneProfileWithRemovedPowerUpFields_RemainsReadable()
        {
            string legacyPath = Path.Combine(_temporaryDirectory, "legacy.json");
            File.WriteAllText(legacyPath,
                "{\"schemaVersion\":1,\"coins\":321,\"hints\":4,\"bombs\":2,\"swaps\":7}");

            object loaded = ReadProfile(legacyPath);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(1, GetProfileValue<int>(loaded, "schemaVersion"));
            Assert.AreEqual(321, GetProfileValue<int>(loaded, "coins"));
            Assert.AreEqual(4, GetProfileValue<int>(loaded, "hints"));
            Assert.IsNull(loaded.GetType().GetField("bombs",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
            Assert.IsNull(loaded.GetType().GetField("swaps",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
        }

        [Test]
        public void RecordHardCompletion_AwardsBaseAndCoinBonusOnlyOnce()
        {
            SetProfileValue("coins", 100);
            SetProfileValue("completedLevels", 2);
            SetProfileValue("experience", 20);
            Assert.IsTrue(_progression.SetActiveHardLevel(10, 12345));

            Assert.IsTrue(_progression.RecordHardLevelCompletion(10, 15));
            Assert.AreEqual(140, _progression.Coins);
            Assert.AreEqual(3, _progression.CompletedLevels);
            Assert.AreEqual(30, _progression.Experience);
            Assert.AreEqual(11, _progression.NextHardLevelNumber);

            Assert.IsTrue(_progression.RecordHardLevelCompletion(10, 15),
                "Reprocessing an already-persisted completion must be idempotently successful.");
            Assert.AreEqual(140, _progression.Coins);
            Assert.AreEqual(3, _progression.CompletedLevels);
            Assert.AreEqual(30, _progression.Experience);

            Assert.IsTrue(_progression.ResetActiveHardLevel(10, 12345));
            Assert.IsTrue(_progression.RecordHardLevelCompletion(10, 0),
                "A replayed Hard level must complete without awarding its reward again.");
            Assert.AreEqual(140, _progression.Coins);
            Assert.AreEqual(3, _progression.CompletedLevels);
            Assert.AreEqual(30, _progression.Experience);
        }

        [Test]
        public void RecordLevelCompletion_ReapplyingSameLevelIdentityDoesNotDuplicateReward()
        {
            const int levelNumber = 5;
            const int seed = 51515;
            Assert.IsTrue(_progression.SetActiveLevel(levelNumber, seed, true));
            Assert.IsTrue(_progression.RecordLevelCompletion(levelNumber, 25));
            Assert.AreEqual(680, _progression.Coins);
            Assert.AreEqual(1, _progression.CompletedLevels);
            Assert.AreEqual(10, _progression.Experience);

            Assert.IsTrue(_progression.SetActiveLevel(levelNumber, seed, true));
            Assert.IsFalse(_progression.IsCurrentLevelCompleted(levelNumber, seed));
            Assert.IsTrue(_progression.RecordLevelCompletion(levelNumber, 25));

            Assert.IsTrue(_progression.IsCurrentLevelCompleted(levelNumber, seed));
            Assert.AreEqual(680, _progression.Coins);
            Assert.AreEqual(1, _progression.CompletedLevels);
            Assert.AreEqual(10, _progression.Experience);
        }

        [Test]
        public void RecordHardCompletion_WhenSaveFails_RollsBackRewardAndLevelGuard()
        {
            SetProfileValue("coins", 100);
            SetProfileValue("completedLevels", 2);
            SetProfileValue("experience", 20);
            SetProfileValue("lastRewardedHardLevelNumber", 0);
            Assert.IsTrue(_progression.SetActiveHardLevel(10, 101010));
            SetProfileValue("hardActivePlacements", CreateSavedPlacements("hard-piece", 3, 4));
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.RecordHardLevelCompletion(10, 15));
            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(2, _progression.CompletedLevels);
            Assert.AreEqual(20, _progression.Experience);
            Assert.AreEqual(10, _progression.NextHardLevelNumber);
            Array placements = (Array)GetProfileValue<object>(_profile, "hardActivePlacements");
            Assert.AreEqual(1, placements.Length);
            Assert.AreEqual("hard-piece", GetSavedPlacementValue(placements.GetValue(0), "pieceId"));
            Assert.AreEqual(3, GetSavedPlacementValue(placements.GetValue(0), "x"));
            Assert.AreEqual(4, GetSavedPlacementValue(placements.GetValue(0), "y"));
        }

        [Test]
        public void RecordHardCompletion_WhenSaveSucceeds_ReturnsSuccess()
        {
            _progression.SetActiveHardLevel(10, 12345);
            Assert.IsTrue(_progression.RecordHardLevelCompletion(10, 0));
        }

        [Test]
        public void SetActiveLevel_RejectsNormalTransitionWhileHardModeOwnsEndlessProgression()
        {
            SetProfileValue("currentLevelNumber", 30);
            SetProfileValue("currentSeed", 303030);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("isHardCatchUp", false);
            SetProfileValue("activePlacements", CreateSavedPlacements("normal-piece", 1, 2));
            SetProfileValue("hardActivePlacements", CreateSavedPlacements("hard-piece", 3, 4));

            Assert.IsFalse(_progression.SetActiveLevel(31, 313131, true));

            Assert.AreEqual(30, _progression.CurrentLevelNumber);
            Assert.AreEqual(303030, _progression.CurrentSeed);
            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Array normal = (Array)GetProfileValue<object>(_profile, "activePlacements");
            Array hard = (Array)GetProfileValue<object>(_profile, "hardActivePlacements");
            Assert.AreEqual("normal-piece", GetSavedPlacementValue(normal.GetValue(0), "pieceId"));
            Assert.AreEqual("hard-piece", GetSavedPlacementValue(hard.GetValue(0), "pieceId"));
        }

        [Test]
        public void SetActiveLevel_AllowsNextNormalLevelAfterHardCompletion()
        {
            SetProfileValue("currentLevelNumber", 30);
            SetProfileValue("currentSeed", 303030);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("currentLevelCompleted", true);
            SetProfileValue("lastRewardedHardLevelNumber", 30);
            SetProfileValue("hardActivePlacements", CreateSavedPlacements("stale-hard-piece", 3, 4));

            Assert.IsTrue(_progression.SetActiveLevel(31, 313131, true));

            Assert.AreEqual(31, _progression.CurrentLevelNumber);
            Assert.AreEqual(313131, _progression.CurrentSeed);
            Assert.IsFalse(_progression.CurrentLevelIsHard);
            Assert.IsFalse(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "hardActivePlacements")).Length);
        }

        [Test]
        public void SaveActivePuzzle_RejectsWriteWhileHardModeOwnsEndlessProgression()
        {
            SetProfileValue("currentLevelNumber", 30);
            SetProfileValue("currentSeed", 303030);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("isHardCatchUp", false);
            SetProfileValue("activePlacements", CreateSavedPlacements("normal-piece", 1, 2));
            SetProfileValue("hardActivePlacements", CreateSavedPlacements("hard-piece", 3, 4));

            var piece = new JT.Domain.PieceDefinition("misrouted-normal-piece",
                new JT.Domain.PolyominoShape(new[] { new JT.Domain.CellCoord(0, 0) }));
            var level = new JT.Domain.PuzzleLevel(303030, 1,
                new[] { new JT.Domain.CellCoord(0, 0) }, new[] { piece });
            var session = new JT.Domain.PuzzleSession(level);
            Assert.AreEqual(JT.Domain.PlacementValidity.Valid,
                session.TryPlace("misrouted-normal-piece", new JT.Domain.CellCoord(0, 0)));

            Assert.IsFalse(_progression.SaveActivePuzzle(31, 313131, session));

            Assert.AreEqual(30, _progression.CurrentLevelNumber);
            Assert.AreEqual(303030, _progression.CurrentSeed);
            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Array normal = (Array)GetProfileValue<object>(_profile, "activePlacements");
            Array hard = (Array)GetProfileValue<object>(_profile, "hardActivePlacements");
            Assert.AreEqual("normal-piece", GetSavedPlacementValue(normal.GetValue(0), "pieceId"));
            Assert.AreEqual("hard-piece", GetSavedPlacementValue(hard.GetValue(0), "pieceId"));
        }


        [Test]
        public void SaveActivePuzzle_RejectsLatePlacementWriteAfterLevelCompletion()
        {
            SetProfileValue("currentLevelNumber", 5);
            SetProfileValue("currentSeed", 55555);
            SetProfileValue("currentLevelCompleted", true);
            Type placementType = typeof(GameProgression).GetNestedType(
                "SavedPlacement", BindingFlags.NonPublic);
            SetProfileValue("activePlacements", Array.CreateInstance(placementType, 0));

            var piece = new JT.Domain.PieceDefinition("late-piece",
                new JT.Domain.PolyominoShape(new[] { new JT.Domain.CellCoord(0, 0) }));
            var level = new JT.Domain.PuzzleLevel(55555, 1,
                new[] { new JT.Domain.CellCoord(0, 0) }, new[] { piece });
            var session = new JT.Domain.PuzzleSession(level);
            Assert.AreEqual(JT.Domain.PlacementValidity.Valid,
                session.TryPlace("late-piece", new JT.Domain.CellCoord(0, 0)));

            Assert.IsFalse(_progression.SaveActivePuzzle(5, 55555, session));
            Assert.IsTrue(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "activePlacements")).Length);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void SaveActivePuzzle_WhenSaveFails_RestoresLastDurableLevelAndPlacements()
        {
            SetProfileValue("currentLevelNumber", 4);
            SetProfileValue("currentSeed", 44444);
            SetProfileValue("activePlacements", CreateSavedPlacements("old-piece", 1, 1));

            var piece = new JT.Domain.PieceDefinition("new-piece",
                new JT.Domain.PolyominoShape(new[] { new JT.Domain.CellCoord(0, 0) }));
            var level = new JT.Domain.PuzzleLevel(1, 1,
                new[] { new JT.Domain.CellCoord(0, 0) }, new[] { piece });
            var session = new JT.Domain.PuzzleSession(level);
            Assert.AreEqual(JT.Domain.PlacementValidity.Valid,
                session.TryPlace("new-piece", new JT.Domain.CellCoord(0, 0)));

            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.SaveActivePuzzle(5, 55555, session));
            Assert.AreEqual(4, _progression.CurrentLevelNumber);
            Assert.AreEqual(44444, _progression.CurrentSeed);
            Array placements = (Array)GetProfileValue<object>(_profile, "activePlacements");
            Assert.AreEqual(1, placements.Length);
            Assert.AreEqual("old-piece", GetSavedPlacementValue(placements.GetValue(0), "pieceId"));

            Assert.IsTrue(_progression.TryGetSavedPlacements(4, 44444, out var durablePlacements));
            Assert.AreEqual(1, durablePlacements.Count);
            Assert.AreEqual("old-piece", durablePlacements[0].PieceId);
            Assert.AreEqual(new JT.Domain.CellCoord(1, 1), durablePlacements[0].Translation);
        }

        [Test]
        public void RecordLevelCompletion_WhenSaveFails_RollsBackRewardAndCompletionState()
        {
            SetProfileValue("currentLevelNumber", 5);
            SetProfileValue("currentSeed", 51515);
            SetProfileValue("lastRewardedLevelNumber", 4);
            SetProfileValue("currentLevelIsHard", false);
            SetProfileValue("currentLevelCompleted", false);
            SetProfileValue("coins", 100);
            SetProfileValue("completedLevels", 4);
            SetProfileValue("experience", 40);
            SetProfileValue("activePlacements", CreateSavedPlacements("piece-a", 1, 2));
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.RecordLevelCompletion(5, 25));

            Assert.AreEqual(4, GetProfileValue<int>(_profile, "lastRewardedLevelNumber"));
            Assert.IsFalse(GetProfileValue<bool>(_profile, "currentLevelIsHard"));
            Assert.IsFalse(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(4, _progression.CompletedLevels);
            Assert.AreEqual(40, _progression.Experience);
            Assert.AreEqual(1, ((Array)GetProfileValue<object>(_profile, "activePlacements")).Length);
        }

        [Test]
        public void DailyCalendarDateUtility_UsesSundayFirstGridAndHandlesLeapMonths()
        {
            Assert.AreEqual(2, DailyCalendarDateUtility.GetCellIndex(2026, 12, 1),
                "December 1, 2026 is a Tuesday in a Sunday-first grid.");
            Assert.AreEqual(4, DailyCalendarDateUtility.GetCellIndex(2024, 2, 1),
                "February 1, 2024 is a Thursday.");
            Assert.AreEqual(32, DailyCalendarDateUtility.GetCellIndex(2024, 2, 29),
                "Leap day occupies the expected fifth calendar row.");
            Assert.AreEqual(36, DailyCalendarDateUtility.GetCellIndex(2026, 8, 31),
                "A six-row month remains within the 42-cell calendar.");

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                DailyCalendarDateUtility.GetCellIndex(2025, 2, 29));
        }

        [Test]
        public void DailyCalendarDateUtility_DetectsUtcDateRolloverOnlyOncePerDateKey()
        {
            DateTime beforeMidnight = new DateTime(
                2026, 12, 31, 23, 59, 59, DateTimeKind.Utc);
            DateTime afterMidnight = beforeMidnight.AddSeconds(1);

            Assert.IsTrue(DailyCalendarDateUtility.HasUtcDateChanged(string.Empty, beforeMidnight));
            Assert.IsFalse(DailyCalendarDateUtility.HasUtcDateChanged(
                "2026-12-31", beforeMidnight.AddMinutes(-5)));
            Assert.IsTrue(DailyCalendarDateUtility.HasUtcDateChanged(
                "2026-12-31", afterMidnight));
            Assert.IsFalse(DailyCalendarDateUtility.HasUtcDateChanged(
                "2027-01-01", afterMidnight.AddHours(12)));
        }

        [Test]
        public void DailyCalendarDateUtility_NormalizesDateWithoutChangingItsCalendarDay()
        {
            DateTime unspecified = new DateTime(2026, 12, 1, 23, 30, 0, DateTimeKind.Unspecified);
            DateTime normalized = DailyCalendarDateUtility.NormalizeUtcDate(unspecified);

            Assert.AreEqual(new DateTime(2026, 12, 1), normalized);
            Assert.AreEqual(DateTimeKind.Utc, normalized.Kind);
            CultureInfo previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
                Assert.AreEqual("December 2026 · UTC",
                    DailyCalendarDateUtility.FormatUtcMonthLabel(normalized));
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        [Test]
        public void GetUtcDateKey_ChangesOnlyAtUtcMidnightAcrossYearBoundary()
        {
            DateTime beforeMidnight = new DateTime(
                2026, 12, 31, 23, 59, 59, DateTimeKind.Utc);

            Assert.AreEqual("2026-12-31", GameProgression.GetUtcDateKey(beforeMidnight));
            Assert.AreEqual("2027-01-01",
                GameProgression.GetUtcDateKey(beforeMidnight.AddSeconds(1)));
        }

        [Test]
        public void GetDailySeed_IsStableAcrossLeapDayAndAdjacentDates()
        {
            int leapDaySeed = GameProgression.GetDailySeed("2024-02-29");

            Assert.AreEqual(leapDaySeed, GameProgression.GetDailySeed("2024-02-29"));
            Assert.AreEqual(1934183236, GameProgression.GetDailySeed("2026-12-01"),
                "The Daily seed namespace/hash is a versioned cross-device contract.");
            Assert.AreNotEqual(leapDaySeed, GameProgression.GetDailySeed("2024-02-28"));
            Assert.AreNotEqual(leapDaySeed, GameProgression.GetDailySeed("2024-03-01"));
            Assert.Greater(leapDaySeed, 0);
            Assert.Throws<ArgumentException>(() => GameProgression.GetDailySeed("2024-02-30"));
        }

        [Test]
        public void GetDailySeed_IsInvariantAcrossCurrentCulturesAndRejectsNonCanonicalDates()
        {
            CultureInfo previousCulture = CultureInfo.CurrentCulture;
            try
            {
                int invariantSeed;
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                invariantSeed = GameProgression.GetDailySeed("2026-12-01");

                CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
                Assert.AreEqual(invariantSeed, GameProgression.GetDailySeed("2026-12-01"));
                Assert.Throws<ArgumentException>(() => GameProgression.GetDailySeed("01/12/2026"));
                Assert.Throws<ArgumentException>(() => GameProgression.GetDailySeed("2026-2-01"));
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        [Test]
        public void DailyGenerationSettings_AreFixedAndIndependentOfInspectorTuning()
        {
            FieldInfo settingsField = typeof(PuzzleGameFlow).GetField(
                "DailyGenerationSettings", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(settingsField, "Daily generation settings must remain an explicit shared contract.");
            var settings = settingsField.GetValue(null) as PuzzleGenerationSettings;
            Assert.IsNotNull(settings);
            Assert.AreEqual(3, settings.MinimumPieces);
            Assert.AreEqual(5, settings.MaximumPieces);
            Assert.AreEqual(2, settings.MinimumCellsPerPiece);
            Assert.AreEqual(4, settings.MaximumCellsPerPiece);
            Assert.AreEqual(8, settings.BoardWidth);
            Assert.AreEqual(8, settings.BoardHeight);
            Assert.AreEqual(40, settings.GenerationAttemptBudget);
            Assert.AreEqual(100000, settings.SolverNodeBudget);
        }

        [Test]
        public void DailyStreak_UsesUtcCalendarDaysAndExpiresAfterOneMissedDay()
        {
            SetProfileValue("completedDailyDates",
                new[] { "2024-02-28", "2024-02-29", "2024-03-01" });
            SetProfileValue("lastDailyCompletedDate", "2024-03-01");
            MethodInfo calculate = typeof(GameProgression).GetMethod(
                "CalculateDailyStreak", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(calculate);

            int onCompletionDay = (int)calculate.Invoke(_progression,
                new object[] { new DateTime(2024, 3, 1, 23, 59, 0, DateTimeKind.Utc) });
            int followingDay = (int)calculate.Invoke(_progression,
                new object[] { new DateTime(2024, 3, 2, 0, 1, 0, DateTimeKind.Utc) });
            int afterMissedDay = (int)calculate.Invoke(_progression,
                new object[] { new DateTime(2024, 3, 3, 0, 1, 0, DateTimeKind.Utc) });

            Assert.AreEqual(3, onCompletionDay);
            Assert.AreEqual(3, followingDay);
            Assert.AreEqual(0, afterMissedDay);
        }

        [Test]
        public void DailySnapshotRollover_ReplacesPreviousDateOnlyAfterNewSnapshotSaves()
        {
            const string previousDate = "2026-12-31";
            const string currentDate = "2027-01-01";
            int previousSeed = GameProgression.GetDailySeed(previousDate);
            int currentSeed = GameProgression.GetDailySeed(currentDate);
            SetProfileValue("dailyActiveDateKey", previousDate);
            SetProfileValue("dailyActiveSeed", previousSeed);
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("previous-day-piece", 1, 2));

            Assert.IsFalse(_progression.TryGetSavedDailyPlacements(
                currentDate, currentSeed, out var beforeRollover));
            Assert.AreEqual(0, beforeRollover.Count);

            var piece = new PieceDefinition("current-day-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(currentSeed, 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            Assert.IsTrue(_progression.SaveActiveDailyPuzzle(
                currentDate, currentSeed, session, UtcDate(currentDate)));

            Assert.AreEqual(currentDate,
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.IsFalse(_progression.TryGetSavedDailyPlacements(
                previousDate, previousSeed, out var previousRun));
            Assert.AreEqual(0, previousRun.Count);
            Assert.IsTrue(_progression.TryGetSavedDailyPlacements(
                currentDate, currentSeed, out var currentRun));
            Assert.AreEqual(0, currentRun.Count);

            SetProfileValue("coins", 100);
            Assert.IsFalse(_progression.RecordDailyCompletion(previousDate, 25));
            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(_progression.HasCompletedDailyChallenge(previousDate));
        }

        [Test]
        public void SaveActiveDailyPuzzle_RejectsExpiredDateWithoutOverwritingCurrentSnapshot()
        {
            DateTime utcNow = DateTime.UtcNow;
            string currentDate = GameProgression.GetUtcDateKey(utcNow);
            string expiredDate = GameProgression.GetUtcDateKey(utcNow.AddDays(-1));
            int currentSeed = GameProgression.GetDailySeed(currentDate);
            int expiredSeed = GameProgression.GetDailySeed(expiredDate);
            SetProfileValue("dailyActiveDateKey", currentDate);
            SetProfileValue("dailyActiveSeed", currentSeed);
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("current-day-piece", 2, 3));

            var piece = new PieceDefinition("expired-day-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(expiredSeed, 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("expired-day-piece", new CellCoord(0, 0)));

            Assert.IsFalse(_progression.SaveActiveDailyPuzzle(
                expiredDate, expiredSeed, session));
            Assert.AreEqual(currentDate,
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(currentSeed,
                GetProfileValue<int>(_profile, "dailyActiveSeed"));
            Assert.AreEqual("current-day-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "dailyActivePlacements")).GetValue(0), "pieceId"));
            Assert.IsFalse(File.Exists(GetSavePath()),
                "A rejected expired snapshot must not write or rotate the profile.");
        }

        [Test]
        public void SaveActiveDailyPuzzle_PersistsSeparatelyFromEndlessProgression()
        {
            const string dateKey = "2026-12-01";
            int seed = GameProgression.GetDailySeed(dateKey);
            SetProfileValue("currentLevelNumber", 8);
            SetProfileValue("currentSeed", 80808);
            SetProfileValue("activePlacements", CreateSavedPlacements("endless-piece", 2, 3));

            var piece = new PieceDefinition("daily-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(seed, 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("daily-piece", new CellCoord(0, 0)));

            Assert.IsTrue(_progression.SaveActiveDailyPuzzle(dateKey, seed, session, UtcDate(dateKey)));
            Assert.IsTrue(_progression.TryGetSavedDailyPlacements(dateKey, seed, out var saved));
            Assert.AreEqual(1, saved.Count);
            Assert.AreEqual("daily-piece", saved[0].PieceId);

            Assert.AreEqual(8, _progression.CurrentLevelNumber);
            Assert.AreEqual(80808, _progression.CurrentSeed);
            Assert.AreEqual("endless-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "activePlacements")).GetValue(0), "pieceId"));
            object persisted = ReadProfile(GetSavePath());
            Assert.AreEqual(dateKey, GetProfileValue<string>(persisted, "dailyActiveDateKey"));
            Assert.AreEqual(seed, GetProfileValue<int>(persisted, "dailyActiveSeed"));
        }

        [Test]
        public void DailyRunSaveAndCompletion_PreserveHardAndSuspendedEndlessState()
        {
            SetProfileValue("coins", 0);
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            int dailySeed = GameProgression.GetDailySeed(dateKey);
            SetProfileValue("currentLevelNumber", 30);
            SetProfileValue("currentSeed", 303030);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("isHardCatchUp", true);
            SetProfileValue("hasSuspendedNormalProgression", true);
            SetProfileValue("suspendedLevelNumber", 31);
            SetProfileValue("suspendedSeed", 313131);
            SetProfileValue("suspendedLevelCompleted", true);
            SetProfileValue("suspendedPlacements",
                CreateSavedPlacements("suspended-normal-piece", 5, 6));
            SetProfileValue("hardActivePlacements",
                CreateSavedPlacements("hard-piece", 2, 3));

            var piece = new PieceDefinition("daily-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(dailySeed, 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("daily-piece", new CellCoord(0, 0)));

            Assert.IsTrue(_progression.SaveActiveDailyPuzzle(dateKey, dailySeed, session, utcNow));
            Assert.IsTrue(_progression.RecordDailyCompletion(dateKey, 25, utcNow));

            Assert.AreEqual(30, _progression.CurrentLevelNumber);
            Assert.AreEqual(303030, _progression.CurrentSeed);
            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Assert.IsTrue(_progression.CurrentHardIsCatchUp);
            Assert.IsTrue(GetProfileValue<bool>(_profile, "hasSuspendedNormalProgression"));
            Assert.AreEqual(31, GetProfileValue<int>(_profile, "suspendedLevelNumber"));
            Assert.AreEqual(313131, GetProfileValue<int>(_profile, "suspendedSeed"));
            Assert.IsTrue(GetProfileValue<bool>(_profile, "suspendedLevelCompleted"));
            Assert.AreEqual("suspended-normal-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "suspendedPlacements")).GetValue(0), "pieceId"));
            Assert.AreEqual("hard-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "hardActivePlacements")).GetValue(0), "pieceId"));
            Assert.IsTrue(_progression.HasCompletedDailyChallenge(dateKey));
            Assert.AreEqual(25, _progression.Coins);
        }

        [Test]
        public void TryGetSavedDailyPlacements_ReturnsTrueForPersistedEmptyRun()
        {
            const string dateKey = "2026-12-04";
            int seed = GameProgression.GetDailySeed(dateKey);
            var piece = new PieceDefinition("daily-empty-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(seed, 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);

            Assert.IsTrue(_progression.SaveActiveDailyPuzzle(dateKey, seed, session, UtcDate(dateKey)));
            Assert.IsTrue(_progression.TryGetSavedDailyPlacements(dateKey, seed, out var saved));
            Assert.AreEqual(0, saved.Count);
        }

        [Test]
        public void SaveActiveDailyPuzzle_RejectsIncoherentCompletionHistoryWithoutMutation()
        {
            const string dateKey = "2026-12-04";
            int seed = GameProgression.GetDailySeed(dateKey);
            SetProfileValue("completedDailyDates", new[] { "invalid-date" });
            SetProfileValue("lastDailyCompletedDate", "invalid-date");

            var piece = new PieceDefinition("daily-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(seed, 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);

            Assert.IsFalse(_progression.SaveActiveDailyPuzzle(dateKey, seed, session, UtcDate(dateKey)));
            Assert.AreEqual(string.Empty, GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "dailyActivePlacements")).Length);
        }

        [Test]
        public void TryGetSavedDailyPlacements_RejectsMismatchedSeed()
        {
            const string dateKey = "2026-12-04";
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements", CreatePlacementArray());

            Assert.IsFalse(_progression.TryGetSavedDailyPlacements(
                dateKey, GameProgression.GetDailySeed(dateKey) + 1, out var saved));
            Assert.AreEqual(0, saved.Count);
        }

        [Test]
        public void SaveActiveDailyPuzzle_WhenSaveFails_RestoresPreviousDailySnapshot()
        {
            const string previousDate = "2026-11-30";
            const string nextDate = "2026-12-01";
            SetProfileValue("dailyActiveDateKey", previousDate);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(previousDate));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("durable-daily-piece", 4, 5));

            var piece = new PieceDefinition("new-daily-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(GameProgression.GetDailySeed(nextDate), 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("new-daily-piece", new CellCoord(0, 0)));

            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.SaveActiveDailyPuzzle(
                nextDate, GameProgression.GetDailySeed(nextDate), session, UtcDate(nextDate)));
            Assert.AreEqual(previousDate, GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(GameProgression.GetDailySeed(previousDate),
                GetProfileValue<int>(_profile, "dailyActiveSeed"));
            Assert.AreEqual("durable-daily-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "dailyActivePlacements")).GetValue(0), "pieceId"));
        }

        [Test]
        public void ResetActiveDailyPuzzle_RejectsExpiredDateWithoutClearingSnapshot()
        {
            DateTime utcNow = DateTime.UtcNow;
            string expiredDate = GameProgression.GetUtcDateKey(utcNow.AddDays(-1));
            int expiredSeed = GameProgression.GetDailySeed(expiredDate);
            SetProfileValue("dailyActiveDateKey", expiredDate);
            SetProfileValue("dailyActiveSeed", expiredSeed);
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("expired-daily-piece", 4, 5));

            Assert.IsFalse(_progression.ResetActiveDailyPuzzle(
                expiredDate, expiredSeed, utcNow));

            Assert.AreEqual(expiredDate,
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(expiredSeed,
                GetProfileValue<int>(_profile, "dailyActiveSeed"));
            Assert.AreEqual("expired-daily-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "dailyActivePlacements")).GetValue(0), "pieceId"));
            Assert.IsFalse(File.Exists(GetSavePath()),
                "A rejected expired reset must not write or rotate the profile.");
        }

        [Test]
        public void ResetActiveDailyPuzzle_ClearsOnlyTheDailySnapshot()
        {
            const string dateKey = "2026-12-01";
            SetProfileValue("currentLevelNumber", 12);
            SetProfileValue("currentSeed", 121212);
            SetProfileValue("activePlacements", CreateSavedPlacements("endless-piece", 2, 3));
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 4, 5));

            Assert.IsTrue(_progression.ResetActiveDailyPuzzle(
                dateKey, GameProgression.GetDailySeed(dateKey), UtcDate(dateKey)));

            Assert.AreEqual(string.Empty, GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "dailyActivePlacements")).Length);
            Assert.AreEqual(12, _progression.CurrentLevelNumber);
            Assert.AreEqual(121212, _progression.CurrentSeed);
            Assert.AreEqual("endless-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "activePlacements")).GetValue(0), "pieceId"));
        }

        [Test]
        public void ResetActiveDailyPuzzle_WhenSaveFails_RestoresDailySnapshot()
        {
            const string dateKey = "2026-12-01";
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 4, 5));
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.ResetActiveDailyPuzzle(
                dateKey, GameProgression.GetDailySeed(dateKey), UtcDate(dateKey)));

            Assert.AreEqual(dateKey, GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(GameProgression.GetDailySeed(dateKey),
                GetProfileValue<int>(_profile, "dailyActiveSeed"));
            Assert.AreEqual("daily-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "dailyActivePlacements")).GetValue(0), "pieceId"));
        }

        [Test]
        public void Normalize_PreservesMalformedDailyHistoryAndSnapshotUntilRepair()
        {
            string[] dates = { "2026-12-02", "not-a-date", "2026-12-02" };
            Array malformedPlacements = CreateMalformedDuplicatePlacements();
            SetProfileValue("completedDailyDates", dates);
            SetProfileValue("lastDailyCompletedDate", "not-a-date");
            SetProfileValue("dailyActiveDateKey", "2026-12-02");
            SetProfileValue("dailyActiveSeed", 123);
            SetProfileValue("dailyActivePlacements", malformedPlacements);

            NormalizeProfile();

            Assert.AreSame(dates, GetProfileValue<object>(_profile, "completedDailyDates"));
            Assert.AreEqual("not-a-date",
                GetProfileValue<string>(_profile, "lastDailyCompletedDate"));
            Assert.AreSame(malformedPlacements,
                GetProfileValue<object>(_profile, "dailyActivePlacements"));
            Assert.IsFalse(_progression.HasCoherentDailyMetadata);
            Assert.AreEqual(0, _progression.DailyStreak);
        }

        [Test]
        public void TryRepairDailyMetadata_CanonicalizesHistoryAndClearsOnlyInvalidDailySnapshot()
        {
            string[] dates = { "2026-12-02", "invalid", "2026-12-01", "2026-12-02" };
            Array normalPlacements = CreateSavedPlacements("normal-preserved", 2, 3);
            SetProfileValue("completedDailyDates", dates);
            SetProfileValue("lastDailyCompletedDate", "2026-11-30");
            SetProfileValue("dailyActiveDateKey", "2026-12-03");
            SetProfileValue("dailyActiveSeed", 123);
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-stale", 4, 5));
            SetProfileValue("activePlacements", normalPlacements);

            Assert.IsTrue(_progression.TryRepairDailyMetadata());

            CollectionAssert.AreEqual(new[] { "2026-12-01", "2026-12-02" },
                GetProfileValue<string[]>(_profile, "completedDailyDates"));
            Assert.AreEqual("2026-12-02",
                GetProfileValue<string>(_profile, "lastDailyCompletedDate"));
            Assert.AreEqual(string.Empty,
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "dailyActiveSeed"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "dailyActivePlacements")).Length);
            Assert.AreSame(normalPlacements,
                GetProfileValue<object>(_profile, "activePlacements"));
            Assert.IsTrue(_progression.HasCoherentDailyMetadata);
        }

        [Test]
        public void TryRepairDailyMetadata_PreservesValidActiveDailySnapshot()
        {
            const string dateKey = "2026-12-03";
            int seed = GameProgression.GetDailySeed(dateKey);
            string[] dates = { "2026-12-02", "invalid", "2026-12-02" };
            Array dailyPlacements = CreateSavedPlacements("daily-valid", 4, 5);
            SetProfileValue("completedDailyDates", dates);
            SetProfileValue("lastDailyCompletedDate", "invalid");
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", seed);
            SetProfileValue("dailyActivePlacements", dailyPlacements);

            Assert.IsTrue(_progression.TryRepairDailyMetadata());

            Assert.AreEqual(dateKey,
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(seed, GetProfileValue<int>(_profile, "dailyActiveSeed"));
            Assert.AreSame(dailyPlacements,
                GetProfileValue<object>(_profile, "dailyActivePlacements"));
            Assert.IsTrue(_progression.HasCoherentDailyMetadata);
        }

        [Test]
        public void TryRepairDailyMetadata_WhenSaveFails_RestoresHistoryAndDailySnapshot()
        {
            string[] dates = { "2026-12-02", "invalid", "2026-12-02" };
            Array dailyPlacements = CreateSavedPlacements("daily-preserved", 4, 5);
            SetProfileValue("completedDailyDates", dates);
            SetProfileValue("lastDailyCompletedDate", "invalid");
            SetProfileValue("dailyActiveDateKey", "2026-12-03");
            SetProfileValue("dailyActiveSeed", 123);
            SetProfileValue("dailyActivePlacements", dailyPlacements);
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.TryRepairDailyMetadata());

            Assert.AreSame(dates, GetProfileValue<object>(_profile, "completedDailyDates"));
            Assert.AreEqual("invalid",
                GetProfileValue<string>(_profile, "lastDailyCompletedDate"));
            Assert.AreEqual("2026-12-03",
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(123, GetProfileValue<int>(_profile, "dailyActiveSeed"));
            Assert.AreSame(dailyPlacements,
                GetProfileValue<object>(_profile, "dailyActivePlacements"));
            Assert.IsFalse(_progression.HasCoherentDailyMetadata);
        }

        [Test]
        public void GetCompletedDailyDates_FiltersInvalidAndDuplicateHistoryWithoutMutation()
        {
            string[] dates =
            {
                "2026-12-02", "invalid", "2026-12-01", "2026-12-02", "2026-11-30"
            };
            SetProfileValue("completedDailyDates", dates);

            CollectionAssert.AreEqual(new[] { "2026-12-01", "2026-12-02" },
                _progression.GetCompletedDailyDates(2026, 12));

            Assert.AreSame(dates, GetProfileValue<object>(_profile, "completedDailyDates"));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void RecordDailyCompletion_RejectsNonCurrentUtcDateAtPersistenceBoundary(int dayOffset)
        {
            DateTime utcNow = new DateTime(2026, 12, 5, 0, 1, 0, DateTimeKind.Utc);
            string dateKey = GameProgression.GetUtcDateKey(utcNow.AddDays(dayOffset));
            SetProfileValue("coins", 100);
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 1, 2));

            Assert.IsFalse(_progression.RecordDailyCompletion(dateKey, 25, utcNow));

            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(_progression.HasCompletedDailyChallenge(dateKey));
            Assert.AreEqual(dateKey, GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(1, ((Array)GetProfileValue<object>(
                _profile, "dailyActivePlacements")).Length);
        }

        [Test]
        public void RecordDailyCompletion_RejectsIncoherentDailyMetadataWithoutReward()
        {
            SetProfileValue("coins", 100);
            SetProfileValue("completedDailyDates", new[] { "invalid" });
            SetProfileValue("lastDailyCompletedDate", "invalid");
            SetProfileValue("dailyActiveDateKey", "2026-12-01");
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed("2026-12-01"));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 1, 2));

            Assert.IsFalse(_progression.RecordDailyCompletion("2026-12-01", 25));

            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(_progression.HasCompletedDailyChallenge("2026-12-01"));
            Assert.AreEqual("2026-12-01",
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
        }

        [Test]
        public void RecordDailyCompletion_RejectsDateWithoutMatchingActiveRun()
        {
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            SetProfileValue("coins", 100);

            Assert.IsFalse(_progression.RecordDailyCompletion(dateKey, 25, utcNow));
            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(_progression.HasCompletedDailyChallenge(dateKey));
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void RecordDailyCompletion_ClearsActiveDailySnapshotWithReward()
        {
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            SetProfileValue("coins", 100);
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 1, 2));

            Assert.IsTrue(_progression.RecordDailyCompletion(dateKey, 25, utcNow));

            Assert.AreEqual(125, _progression.Coins);
            Assert.IsTrue(_progression.HasCompletedDailyChallenge(dateKey));
            Assert.AreEqual(string.Empty, GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "dailyActiveSeed"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "dailyActivePlacements")).Length);
        }

        [Test]
        public void RecordDailyCompletion_WhenSaveFails_RollsBackRewardAndDateGuard()
        {
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            string previousDateKey = GameProgression.GetUtcDateKey(DateTime.UtcNow.AddDays(-1));
            SetProfileValue("coins", 100);
            SetProfileValue("completedDailyDates", new[] { previousDateKey });
            SetProfileValue("lastDailyCompletedDate", previousDateKey);
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 7, 8));
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            bool recorded = _progression.RecordDailyCompletion(dateKey, 25, utcNow);

            Assert.IsFalse(recorded);
            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(_progression.HasCompletedDailyChallenge(dateKey));
            Assert.AreEqual(previousDateKey, GetProfileValue<string>(_profile, "lastDailyCompletedDate"));
            CollectionAssert.AreEqual(new[] { previousDateKey },
                GetProfileValue<string[]>(_profile, "completedDailyDates"));
            Assert.AreEqual(dateKey, GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(1, ((Array)GetProfileValue<object>(
                _profile, "dailyActivePlacements")).Length);
        }

        [Test]
        public void RecordDailyCompletion_CanRetryAfterPersistenceFailureWithoutLosingSnapshot()
        {
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            int seed = GameProgression.GetDailySeed(dateKey);
            SetProfileValue("coins", 100);
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", seed);
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 1, 2));
            int changedNotifications = 0;
            object persistedAtNotification = null;
            Action changedHandler = delegate
            {
                changedNotifications++;
                persistedAtNotification = ReadProfile(GetSavePath());
            };
            _progression.Changed += changedHandler;

            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.RecordDailyCompletion(dateKey, 25, utcNow));
            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(_progression.HasCompletedDailyChallenge(dateKey));
            Assert.AreEqual(0, changedNotifications,
                "A failed completion save must not notify calendar/UI listeners.");

            SetPrivateField(_progression, "_savePath",
                Path.Combine(_temporaryDirectory, "daily-retry-profile.json"));
            Assert.IsTrue(_progression.RecordDailyCompletion(dateKey, 25, utcNow));
            Assert.AreEqual(125, _progression.Coins);
            Assert.IsTrue(_progression.HasCompletedDailyChallenge(dateKey));
            Assert.AreEqual(string.Empty,
                GetProfileValue<string>(_profile, "dailyActiveDateKey"));
            Assert.AreEqual(1, changedNotifications,
                "The successful retry should notify listeners exactly once.");
            Assert.IsNotNull(persistedAtNotification);
            Assert.IsTrue(Array.Exists(
                GetProfileValue<string[]>(persistedAtNotification, "completedDailyDates"),
                value => value == dateKey),
                "The completion date must already be durable when Changed is raised.");
            Assert.AreEqual(125, GetProfileValue<int>(persistedAtNotification, "coins"));
            _progression.Changed -= changedHandler;
        }

        [Test]
        public void RecordDailyCompletion_ReloadRestoresDurableHistoryAndClearedSnapshot()
        {
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            SetProfileValue("coins", 100);
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 1, 2));

            Assert.IsTrue(_progression.RecordDailyCompletion(dateKey, 25, utcNow));
            Assert.IsTrue(File.Exists(GetSavePath()),
                "A successful completion must have a durable profile file.");

            var reloadHost = new GameObject("DailyCompletionReloadTests");
            try
            {
                GameProgression reloaded = reloadHost.AddComponent<GameProgression>();
                SetPrivateField(reloaded, "_initialized", false);
                SetPrivateField(reloaded, "_savePath", GetSavePath());
                typeof(GameProgression).GetMethod("Load",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(reloaded, null);

                Assert.AreEqual(125, reloaded.Coins);
                Assert.IsTrue(reloaded.HasCompletedDailyChallenge(dateKey));
                Assert.IsTrue(reloaded.HasCoherentDailyMetadata);
                object reloadedProfile = GetPrivateField(reloaded, "_data");
                Assert.AreEqual(string.Empty,
                    GetProfileValue<string>(reloadedProfile, "dailyActiveDateKey"));
                Assert.AreEqual(0, GetProfileValue<int>(reloadedProfile, "dailyActiveSeed"));
                Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                    reloadedProfile, "dailyActivePlacements")).Length);
                CollectionAssert.AreEqual(new[] { dateKey },
                    reloaded.GetCompletedDailyDates(DateTime.UtcNow.Year, DateTime.UtcNow.Month));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(reloadHost);
            }
        }

        [Test]
        public void ActiveDailySnapshot_ReloadPreservesDateSeedAndPlacements()
        {
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            int seed = GameProgression.GetDailySeed(dateKey);
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", seed);
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 3, 4));

            bool saved = (bool)typeof(GameProgression).GetMethod("Save",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_progression, null);
            Assert.IsTrue(saved);

            var reloadHost = new GameObject("ActiveDailySnapshotReloadTests");
            try
            {
                GameProgression reloaded = reloadHost.AddComponent<GameProgression>();
                SetPrivateField(reloaded, "_initialized", false);
                SetPrivateField(reloaded, "_savePath", GetSavePath());
                typeof(GameProgression).GetMethod("Load",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(reloaded, null);

                Assert.IsTrue(reloaded.HasCoherentDailyMetadata);
                object reloadedProfile = GetPrivateField(reloaded, "_data");
                Assert.AreEqual(dateKey,
                    GetProfileValue<string>(reloadedProfile, "dailyActiveDateKey"));
                Assert.AreEqual(seed,
                    GetProfileValue<int>(reloadedProfile, "dailyActiveSeed"));
                Array placements = (Array)GetProfileValue<object>(
                    reloadedProfile, "dailyActivePlacements");
                Assert.AreEqual(1, placements.Length);
                Assert.AreEqual("daily-piece",
                    GetSavedPlacementValue(placements.GetValue(0), "pieceId"));
                Assert.AreEqual(3, GetSavedPlacementValue(placements.GetValue(0), "x"));
                Assert.AreEqual(4, GetSavedPlacementValue(placements.GetValue(0), "y"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(reloadHost);
            }
        }

        [Test]
        public void RecordDailyCompletion_DuplicateRetryDoesNotAwardCoinsTwice()
        {
            DateTime utcNow = DateTime.UtcNow;
            string dateKey = GameProgression.GetUtcDateKey(utcNow);
            SetProfileValue("coins", 100);
            SetProfileValue("dailyActiveDateKey", dateKey);
            SetProfileValue("dailyActiveSeed", GameProgression.GetDailySeed(dateKey));
            SetProfileValue("dailyActivePlacements",
                CreateSavedPlacements("daily-piece", 1, 2));

            int changedNotifications = 0;
            _progression.Changed += () => changedNotifications++;

            Assert.IsTrue(_progression.RecordDailyCompletion(dateKey, 25, utcNow));
            Assert.IsFalse(_progression.RecordDailyCompletion(dateKey, 25, utcNow));
            Assert.AreEqual(1, changedNotifications,
                "A duplicate completion retry must not trigger another calendar refresh.");
            Assert.AreEqual(125, _progression.Coins);
            CollectionAssert.AreEqual(new[] { dateKey },
                GetProfileValue<string[]>(_profile, "completedDailyDates"));
        }

        [Test]
        public void SetActiveHardLevel_PersistsScheduledLevelAndMode()
        {
            const int levelNumber = 20;
            const int seed = 158380;

            _progression.SetActiveHardLevel(levelNumber, seed);

            Assert.AreEqual(levelNumber, _progression.CurrentLevelNumber);
            Assert.AreEqual(seed, _progression.CurrentSeed);
            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Assert.IsFalse(_progression.IsCurrentLevelCompleted(levelNumber, seed));
            object saved = ReadProfile(GetSavePath());
            Assert.AreEqual(levelNumber, GetProfileValue<int>(saved, "currentLevelNumber"));
            Assert.AreEqual(seed, GetProfileValue<int>(saved, "currentSeed"));
            Assert.IsTrue(GetProfileValue<bool>(saved, "currentLevelIsHard"));
        }

        [Test]
        public void SaveActiveHardPuzzle_PersistsPlacementsWithoutTouchingNormalSnapshot()
        {
            const int levelNumber = 10;
            const int seed = 73129;
            Assert.IsTrue(_progression.SetActiveHardLevel(levelNumber, seed));

            HardGenerationResult generated = new HardPuzzleGenerator().Generate(
                seed, CreateHardGenerationSettings());
            Assert.IsTrue(generated.Success, generated.FailureReason);
            var session = new HardModeSession(generated.Level);
            PiecePlacement placement = generated.Witness[0];
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace(placement.PieceId, placement.Translation));

            Assert.IsTrue(_progression.SaveActiveHardPuzzle(levelNumber, seed, session));
            Assert.IsTrue(_progression.TryGetSavedHardPlacements(
                levelNumber, seed, out var saved));
            Assert.AreEqual(1, saved.Count);
            Assert.AreEqual(placement.PieceId, saved[0].PieceId);
            Assert.AreEqual(placement.Translation, saved[0].Translation);

            object persisted = ReadProfile(GetSavePath());
            Assert.AreEqual(1, ((Array)GetProfileValue<object>(
                persisted, "hardActivePlacements")).Length);
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                persisted, "activePlacements")).Length);
        }

        [Test]
        public void SaveActiveHardPuzzle_WhenSaveFails_RestoresLastDurableHardPlacements()
        {
            const int levelNumber = 20;
            const int seed = 73129;
            Assert.IsTrue(_progression.SetActiveHardLevel(levelNumber, seed));
            SetProfileValue("hardActivePlacements",
                CreateSavedPlacements("durable-hard-piece", 4, 5));

            HardGenerationResult generated = new HardPuzzleGenerator().Generate(
                seed, CreateHardGenerationSettings());
            Assert.IsTrue(generated.Success, generated.FailureReason);
            var session = new HardModeSession(generated.Level);
            PiecePlacement placement = generated.Witness[0];
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace(placement.PieceId, placement.Translation));

            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.SaveActiveHardPuzzle(levelNumber, seed, session));
            Assert.IsTrue(_progression.TryGetSavedHardPlacements(
                levelNumber, seed, out var durable));
            Assert.AreEqual(1, durable.Count);
            Assert.AreEqual("durable-hard-piece", durable[0].PieceId);
            Assert.AreEqual(new CellCoord(4, 5), durable[0].Translation);
        }

        [Test]
        public void ResetActiveHardLevel_PreservesCatchUpSuspension()
        {
            const int levelNumber = 30;
            const int seed = 303030;
            SetProfileValue("currentLevelNumber", levelNumber);
            SetProfileValue("currentSeed", seed);
            SetProfileValue("currentLevelIsHard", true);
            SetProfileValue("isHardCatchUp", true);
            SetProfileValue("hasSuspendedNormalProgression", true);
            SetProfileValue("suspendedLevelNumber", 31);
            SetProfileValue("suspendedSeed", 313131);
            SetProfileValue("suspendedLevelCompleted", false);
            SetProfileValue("currentLevelCompleted", true);
            SetProfileValue("activePlacements", CreateSavedPlacements("hard-piece", 1, 2));
            SetProfileValue("hardActivePlacements", CreateSavedPlacements("hard-session-piece", 5, 6));
            SetProfileValue("suspendedPlacements", CreateSavedPlacements("normal-piece", 3, 4));

            Assert.IsTrue(_progression.ResetActiveHardLevel(levelNumber, seed));

            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Assert.IsTrue(_progression.CurrentHardIsCatchUp);
            Assert.IsFalse(_progression.IsCurrentLevelCompleted(levelNumber, seed));
            Assert.IsTrue(GetProfileValue<bool>(_profile, "hasSuspendedNormalProgression"));
            Assert.AreEqual(31, GetProfileValue<int>(_profile, "suspendedLevelNumber"));
            Assert.AreEqual(313131, GetProfileValue<int>(_profile, "suspendedSeed"));
            Assert.AreEqual(1, ((Array)GetProfileValue<object>(_profile, "suspendedPlacements")).Length);
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(_profile, "activePlacements")).Length);
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(_profile, "hardActivePlacements")).Length);
        }

        [Test]
        public void RecordHardCompletion_MarksScheduledHardLevelCompleted()
        {
            const int levelNumber = 20;
            const int seed = 158380;
            _progression.SetActiveHardLevel(levelNumber, seed);

            Assert.IsTrue(_progression.RecordHardLevelCompletion(levelNumber, 5));

            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Assert.IsTrue(_progression.IsCurrentLevelCompleted(levelNumber, seed));
        }

        [Test]
        public void SetActiveLevel_WhenSaveFails_RestoresPreviousProgressionState()
        {
            SetProfileValue("currentLevelNumber", 7);
            SetProfileValue("currentSeed", 77777);
            SetProfileValue("currentLevelIsHard", false);
            SetProfileValue("isHardCatchUp", false);
            SetProfileValue("hasSuspendedNormalProgression", false);
            SetProfileValue("suspendedLevelNumber", 0);
            SetProfileValue("suspendedSeed", 0);
            SetProfileValue("suspendedLevelCompleted", false);
            SetProfileValue("currentLevelCompleted", true);
            SetProfileValue("activePlacements", CreateSavedPlacements("hard-piece", 2, 3));
            SetProfileValue("suspendedPlacements", CreatePlacementArray());
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.SetActiveLevel(8, 88888, true));

            Assert.AreEqual(7, _progression.CurrentLevelNumber);
            Assert.AreEqual(77777, _progression.CurrentSeed);
            Assert.IsFalse(_progression.CurrentLevelIsHard);
            Assert.IsFalse(_progression.CurrentHardIsCatchUp);
            Assert.IsFalse(GetProfileValue<bool>(_profile, "hasSuspendedNormalProgression"));
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "suspendedLevelNumber"));
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "suspendedSeed"));
            Assert.IsFalse(GetProfileValue<bool>(_profile, "suspendedLevelCompleted"));
            Assert.IsTrue(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
            Assert.AreEqual("hard-piece", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "activePlacements")).GetValue(0), "pieceId"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(_profile, "suspendedPlacements")).Length);
        }

        [Test]
        public void SetActiveHardLevel_WhenSaveFails_RestoresPreviousProgressionState()
        {
            SetProfileValue("currentLevelNumber", 9);
            SetProfileValue("currentSeed", 99999);
            SetProfileValue("currentLevelIsHard", false);
            SetProfileValue("currentLevelCompleted", true);
            SetProfileValue("activePlacements", CreateSavedPlacements("normal-piece", 6, 7));
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.SetActiveHardLevel(10, 101010));

            Assert.AreEqual(9, _progression.CurrentLevelNumber);
            Assert.AreEqual(99999, _progression.CurrentSeed);
            Assert.IsFalse(_progression.CurrentLevelIsHard);
            Assert.IsTrue(GetProfileValue<bool>(_profile, "currentLevelCompleted"));
            Array placements = (Array)GetProfileValue<object>(_profile, "activePlacements");
            Assert.AreEqual(1, placements.Length);
            Assert.AreEqual("normal-piece", GetSavedPlacementValue(placements.GetValue(0), "pieceId"));
            Assert.AreEqual(6, GetSavedPlacementValue(placements.GetValue(0), "x"));
            Assert.AreEqual(7, GetSavedPlacementValue(placements.GetValue(0), "y"));
        }

        [Test]
        public void FreshProfile_DefaultsToChapterOne()
        {
            Assert.AreEqual(1, _progression.CurrentLevelNumber);
        }

        [Test]
        public void Normalize_MigratesUntouchedLegacyDefaultToChapterOne()
        {
            SetProfileValue("currentLevelNumber", 11);
            SetProfileValue("currentSeed", 11011);
            SetProfileValue("lastRewardedLevelNumber", 0);

            MethodInfo normalize = typeof(GameProgression).GetMethod("Normalize",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(normalize);
            normalize.Invoke(_progression, null);

            Assert.AreEqual(1, _progression.CurrentLevelNumber);
        }

        [Test]
        public void Normalize_DoesNotRewindLegacyProfileWithProgress()
        {
            SetProfileValue("currentLevelNumber", 11);
            SetProfileValue("currentSeed", 11011);
            SetProfileValue("lastRewardedLevelNumber", 10);

            MethodInfo normalize = typeof(GameProgression).GetMethod("Normalize",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(normalize);
            normalize.Invoke(_progression, null);

            Assert.AreEqual(11, _progression.CurrentLevelNumber);
        }

        [Test]
        public void Normalize_DoesNotRewindLegacyProfileWithRewardsButMissingLevelGuard()
        {
            SetProfileValue("currentLevelNumber", 11);
            SetProfileValue("currentSeed", 11011);
            SetProfileValue("lastRewardedLevelNumber", 0);
            SetProfileValue("completedLevels", 1);
            SetProfileValue("experience", 10);

            MethodInfo normalize = typeof(GameProgression).GetMethod("Normalize",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(normalize);
            normalize.Invoke(_progression, null);

            Assert.AreEqual(11, _progression.CurrentLevelNumber);
        }

        [Test]
        public void HardThirtyCatchUp_WhenSaveFails_RestoresAllPriorSnapshotFields()
        {
            SetProfileValue("currentLevelNumber", 31);
            SetProfileValue("currentSeed", 313131);
            SetProfileValue("currentLevelIsHard", false);
            SetProfileValue("isHardCatchUp", false);
            SetProfileValue("hasSuspendedNormalProgression", false);
            SetProfileValue("suspendedLevelNumber", 0);
            SetProfileValue("suspendedSeed", 0);
            SetProfileValue("suspendedLevelCompleted", false);
            SetProfileValue("activePlacements", CreateSavedPlacements("normal-active", 1, 2));
            SetProfileValue("hardActivePlacements", CreateSavedPlacements("stale-hard", 3, 4));
            SetProfileValue("suspendedPlacements", Array.CreateInstance(
                typeof(GameProgression).GetNestedType("SavedPlacement", BindingFlags.NonPublic), 0));
            MakeSavePathUnwritable();
            LogAssert.Expect(LogType.Error, new Regex("^JT save failed: .*"));

            Assert.IsFalse(_progression.TryBeginHardCatchUp(30, 303030));

            Assert.AreEqual(31, _progression.CurrentLevelNumber);
            Assert.AreEqual(313131, _progression.CurrentSeed);
            Assert.IsFalse(_progression.CurrentLevelIsHard);
            Assert.IsFalse(_progression.CurrentHardIsCatchUp);
            Assert.IsFalse(GetProfileValue<bool>(_profile, "hasSuspendedNormalProgression"));
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "suspendedLevelNumber"));
            Assert.AreEqual(0, GetProfileValue<int>(_profile, "suspendedSeed"));
            Assert.IsFalse(GetProfileValue<bool>(_profile, "suspendedLevelCompleted"));
            Assert.AreEqual("normal-active", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "activePlacements")).GetValue(0), "pieceId"));
            Assert.AreEqual("stale-hard", GetSavedPlacementValue(
                ((Array)GetProfileValue<object>(_profile, "hardActivePlacements")).GetValue(0), "pieceId"));
            Assert.AreEqual(0, ((Array)GetProfileValue<object>(
                _profile, "suspendedPlacements")).Length);
        }

        [Test]
        public void HardThirtyCatchUp_PreservesAndRestoresExistingChapterProgress()
        {
            const int normalLevel = 31;
            const int normalSeed = 314159;
            const int hardSeed = 271828;
            SetProfileValue("currentLevelNumber", normalLevel);
            SetProfileValue("currentSeed", normalSeed);
            SetProfileValue("lastRewardedLevelNumber", 30);
            SetProfileValue("activePlacements", CreateSavedPlacements("piece-a", 2, 3));

            Assert.IsTrue(_progression.TryBeginHardCatchUp(30, hardSeed));
            Assert.AreEqual(30, _progression.CurrentLevelNumber);
            Assert.AreEqual(hardSeed, _progression.CurrentSeed);
            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Assert.IsTrue(_progression.CurrentHardIsCatchUp);
            Assert.IsTrue(_progression.HasCoherentProgressionMetadata);

            object suspended = GetProfileValue<object>(_profile, "suspendedPlacements");
            Assert.AreEqual(1, ((Array)suspended).Length);

            object persistedCatchUp = ReadProfile(GetSavePath());
            Assert.IsNotNull(persistedCatchUp);
            Assert.IsTrue(GetProfileValue<bool>(persistedCatchUp, "currentLevelIsHard"));
            Assert.IsTrue(GetProfileValue<bool>(persistedCatchUp, "isHardCatchUp"));
            Assert.IsTrue(GetProfileValue<bool>(persistedCatchUp, "hasSuspendedNormalProgression"));
            Assert.AreEqual(normalLevel, GetProfileValue<int>(persistedCatchUp, "suspendedLevelNumber"));
            Assert.AreEqual(normalSeed, GetProfileValue<int>(persistedCatchUp, "suspendedSeed"));
            Assert.AreEqual(1, ((Array)GetProfileValue<object>(
                persistedCatchUp, "suspendedPlacements")).Length);

            Assert.IsTrue(_progression.TryRestoreSuspendedNormalProgression(
                out int restoredLevel, out int restoredSeed));
            Assert.AreEqual(normalLevel, restoredLevel);
            Assert.AreEqual(normalSeed, restoredSeed);
            Assert.AreEqual(normalLevel, _progression.CurrentLevelNumber);
            Assert.AreEqual(normalSeed, _progression.CurrentSeed);
            Assert.IsFalse(_progression.CurrentLevelIsHard);
            Assert.IsFalse(_progression.CurrentHardIsCatchUp);
            Assert.IsTrue(_progression.HasCoherentProgressionMetadata);

            Array placements = (Array)GetProfileValue<object>(_profile, "activePlacements");
            Assert.AreEqual(1, placements.Length);
            Assert.AreEqual("piece-a", GetSavedPlacementValue(placements.GetValue(0), "pieceId"));
            Assert.AreEqual(2, GetSavedPlacementValue(placements.GetValue(0), "x"));
            Assert.AreEqual(3, GetSavedPlacementValue(placements.GetValue(0), "y"));
        }

        [Test]
        public void HardThirtyCatchUp_CanReadSuspendedTargetWithoutMutatingActiveHardState()
        {
            const int normalLevel = 47;
            const int normalSeed = 470047;
            const int hardSeed = 303030;
            SetProfileValue("currentLevelNumber", normalLevel);
            SetProfileValue("currentSeed", normalSeed);
            SetProfileValue("activePlacements", CreateSavedPlacements("normal-piece", 2, 4));

            Assert.IsTrue(_progression.TryBeginHardCatchUp(30, hardSeed));

            Assert.IsTrue(_progression.TryGetSuspendedNormalProgression(
                out int suspendedLevel, out int suspendedSeed));
            Assert.AreEqual(normalLevel, suspendedLevel);
            Assert.AreEqual(normalSeed, suspendedSeed);
            Assert.AreEqual(30, _progression.CurrentLevelNumber);
            Assert.AreEqual(hardSeed, _progression.CurrentSeed);
            Assert.IsTrue(_progression.CurrentLevelIsHard);
            Assert.IsTrue(_progression.CurrentHardIsCatchUp);
            Assert.IsTrue(GetProfileValue<bool>(_profile, "hasSuspendedNormalProgression"));
        }

        [Test]
        public void HardThirtyCatchUp_CannotReadSuspendedTargetOutsideCatchUp()
        {
            SetProfileValue("currentLevelNumber", 30);
            SetProfileValue("currentSeed", 303030);
            SetProfileValue("currentLevelIsHard", true);

            Assert.IsFalse(_progression.TryGetSuspendedNormalProgression(
                out int suspendedLevel, out int suspendedSeed));
            Assert.AreEqual(0, suspendedLevel);
            Assert.AreEqual(0, suspendedSeed);
        }

        [Test]
        public void HardThirtyCatchUp_DoesNotReplayAlreadyRewardedHardLevel()
        {
            SetProfileValue("currentLevelNumber", 31);
            SetProfileValue("lastRewardedLevelNumber", 30);
            SetProfileValue("lastRewardedHardLevelNumber", 30);

            Assert.IsFalse(_progression.TryBeginHardCatchUp(30, 12345));
            Assert.AreEqual(31, _progression.CurrentLevelNumber);
            Assert.IsFalse(_progression.CurrentLevelIsHard);
        }

        [Test]
        public void RecordHardCompletion_RejectsWhenNoMatchingHardLevelIsActive()
        {
            SetProfileValue("coins", 100);

            Assert.IsFalse(_progression.RecordHardLevelCompletion(10, 0));
            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(0, _progression.CompletedLevels);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        [Test]
        public void RecordHardCompletion_RejectsNonTenthProgressionLevel()
        {
            SetProfileValue("coins", 100);
            Assert.IsFalse(_progression.RecordHardLevelCompletion(11, 5));
            Assert.AreEqual(100, _progression.Coins);
            Assert.AreEqual(0, _progression.CompletedLevels);
        }

        [Test]
        public void RecordHardCompletion_RejectsBonusAboveApprovedMaximum()
        {
            SetProfileValue("coins", 100);
            Assert.IsFalse(_progression.RecordHardLevelCompletion(10, 16));
            Assert.AreEqual(100, _progression.Coins);
            Assert.IsFalse(File.Exists(GetSavePath()));
        }

        private void AssertCommittedDragRestoredAfterLifecycle(
            string callbackName, params object[] callbackArguments)
        {
            var piece = new PieceDefinition("lifecycle-piece",
                new PolyominoShape(new[] { new CellCoord(0, 0) }));
            var level = new PuzzleLevel(99117, 1,
                new[] { new CellCoord(0, 0) }, new[] { piece });
            var session = new PuzzleSession(level);
            var host = new GameObject("PieceDragLifecycleTests");
            host.transform.SetParent(_host.transform, false);

            var boardObject = new GameObject("Board", typeof(RectTransform));
            boardObject.transform.SetParent(host.transform, false);
            BoardView board = boardObject.AddComponent<BoardView>();
            board.Build(level);

            var trayObject = new GameObject("Tray", typeof(RectTransform));
            trayObject.transform.SetParent(host.transform, false);
            RectTransform tray = (RectTransform)trayObject.transform;

            var pieceObject = new GameObject("Piece", typeof(RectTransform));
            pieceObject.transform.SetParent(tray, false);
            PieceView pieceView = pieceObject.AddComponent<PieceView>();
            pieceView.Build(piece, Color.white);

            PieceDragController drag = pieceObject.AddComponent<PieceDragController>();
            drag.Configure(session, board, null, tray, null);

            var placement = new PiecePlacement("lifecycle-piece", new CellCoord(0, 0));
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace(placement.PieceId, placement.Translation));
            Assert.IsTrue(drag.RestoreExistingPlacement(placement),
                "The test must begin with a visually committed piece.");

            // Match the state after OnBeginDrag has removed the placement from the
            // authoritative session but before the pointer interaction is cancelled.
            Assert.IsTrue(session.RemovePlacement(placement.PieceId));
            SetPrivateField(drag, "_dragging", true);
            Assert.IsFalse(session.IsPiecePlaced(placement.PieceId));

            MethodInfo callback = typeof(PieceDragController).GetMethod(callbackName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(callback, "Missing lifecycle callback: " + callbackName);
            callback.Invoke(drag, callbackArguments);

            Assert.IsFalse((bool)GetPrivateField(drag, "_dragging"),
                "Lifecycle cancellation must settle the drag state.");
            Assert.IsTrue(drag.IsCommitted,
                "A cancelled drag of an existing placement must remain committed.");
            Assert.IsTrue(session.TryGetPlacement(placement.PieceId, out PiecePlacement restored));
            Assert.AreEqual(placement.Translation, restored.Translation,
                "The original authoritative placement must be restored.");
            Assert.AreSame(board.RectTransform, pieceObject.transform.parent,
                "The visual piece must return to its board parent.");
        }

        private static PuzzleGenerationSettings CreateHardGenerationSettings()
        {
            return new PuzzleGenerationSettings(4, 12, 2, 4, 6, 6, 100, 100000);
        }

        private void NormalizeProfile()
        {
            MethodInfo normalize = typeof(GameProgression).GetMethod("Normalize",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(normalize);
            normalize.Invoke(_progression, null);
        }

        private static Array CreatePlacementArray(params object[][] entries)
        {
            Type placementType = typeof(GameProgression).GetNestedType(
                "SavedPlacement", BindingFlags.NonPublic);
            Assert.IsNotNull(placementType);
            Array placements = Array.CreateInstance(placementType, entries.Length);
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] == null)
                {
                    placements.SetValue(null, i);
                    continue;
                }

                object placement = Activator.CreateInstance(placementType, true);
                SetSavedPlacementValue(placement, "pieceId", entries[i][0]);
                SetSavedPlacementValue(placement, "x", entries[i][1]);
                SetSavedPlacementValue(placement, "y", entries[i][2]);
                placements.SetValue(placement, i);
            }
            return placements;
        }

        private static Array CreateMalformedDuplicatePlacements()
        {
            Type placementType = typeof(GameProgression).GetNestedType(
                "SavedPlacement", BindingFlags.NonPublic);
            Assert.IsNotNull(placementType);
            Array placements = Array.CreateInstance(placementType, 2);
            for (int i = 0; i < placements.Length; i++)
            {
                object placement = Activator.CreateInstance(placementType, true);
                SetSavedPlacementValue(placement, "pieceId", "duplicate-piece");
                SetSavedPlacementValue(placement, "x", i);
                SetSavedPlacementValue(placement, "y", 0);
                placements.SetValue(placement, i);
            }
            return placements;
        }

        private static Array CreateSavedPlacements(string pieceId, int x, int y)
        {
            Type placementType = typeof(GameProgression).GetNestedType(
                "SavedPlacement", BindingFlags.NonPublic);
            Assert.IsNotNull(placementType);
            object placement = Activator.CreateInstance(placementType, true);
            SetSavedPlacementValue(placement, "pieceId", pieceId);
            SetSavedPlacementValue(placement, "x", x);
            SetSavedPlacementValue(placement, "y", y);
            Array placements = Array.CreateInstance(placementType, 1);
            placements.SetValue(placement, 0);
            return placements;
        }

        private static void SetSavedPlacementValue(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing saved placement field: " + name);
            field.SetValue(target, value);
        }

        private static object GetSavedPlacementValue(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing saved placement field: " + name);
            return field.GetValue(target);
        }

        private void MakeSavePathUnwritable()
        {
            string blockingFile = Path.Combine(_temporaryDirectory, "not-a-directory");
            File.WriteAllText(blockingFile, "block directory creation");
            SetPrivateField(_progression, "_savePath",
                Path.Combine(blockingFile, "profile.json"));
        }

        private string GetSavePath()
        {
            return (string)GetPrivateField(_progression, "_savePath");
        }

        private static DateTime UtcDate(string dateKey)
        {
            return DateTime.ParseExact(dateKey, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        }

        private void SetProfileValue(string name, object value)
        {
            FieldInfo field = _profile.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing profile field: " + name);
            field.SetValue(_profile, value);
        }

        private static T GetProfileValue<T>(object profile, string name)
        {
            FieldInfo field = profile.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing profile field: " + name);
            return (T)field.GetValue(profile);
        }

        private object ReadProfile(string path)
        {
            MethodInfo read = typeof(GameProgression).GetMethod("TryRead",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(read, "TryRead method must remain available to the service.");
            return read.Invoke(_progression, new object[] { path });
        }

        private static Delegate GetEventDelegate(object target, string eventName)
        {
            FieldInfo backingField = target.GetType().GetField(eventName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(backingField, "Missing event backing field: " + eventName);
            return backingField.GetValue(target) as Delegate;
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing private field: " + name);
            field.SetValue(target, value);
        }

        private static object GetPrivateField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing private field: " + name);
            return field.GetValue(target);
        }
        [Test]
        public void Load_WhenPrimaryWasRotatedAndInterruptedTemporaryExists_RecoversBackup()
        {
            string primaryPath = Path.Combine(_temporaryDirectory, "profile.json");
            string backupPath = Path.Combine(_temporaryDirectory, "jt-profile-v1.backup.json");
            SetProfileValue("coins", 77);
            File.WriteAllText(backupPath, JsonUtility.ToJson(_profile));
            File.WriteAllText(primaryPath + ".tmp", "{ incomplete interrupted write");

            SetPrivateField(_progression, "_initialized", false);
            SetPrivateField(_progression, "_data", null);
            SetPrivateField(_progression, "_savePath", primaryPath);

            MethodInfo load = typeof(GameProgression).GetMethod("Load",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(load);
            load.Invoke(_progression, null);

            Assert.AreEqual(77, _progression.Coins,
                "When the primary is absent, the last known-good backup must win over an interrupted temp file.");
            Assert.IsTrue((bool)GetPrivateField(_progression, "_loadedFromBackup"));

            _progression.GrantCoins(1);

            Assert.AreEqual(78, GetProfileValue<int>(ReadProfile(primaryPath), "coins"));
            Assert.AreEqual(77, GetProfileValue<int>(ReadProfile(backupPath), "coins"));
            Assert.IsFalse(File.Exists(primaryPath + ".tmp"));
        }

    }
}
