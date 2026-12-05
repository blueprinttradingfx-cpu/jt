using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    public enum LeaderboardPeriod
    {
        Today,
        AllTime
    }

    /// <summary>
    /// Thin Google Play Games bridge. The plugin is activated by reflection so the
    /// core JT.Runtime assembly remains buildable before the optional Unity package
    /// is imported. The scene must provide the Play Console leaderboard ID.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GooglePlayGamesLeaderboardService : MonoBehaviour
    {
        [SerializeField] private GameProgression progression;
        [SerializeField] private string leaderboardId;

        private bool _providerActivated;
        private bool _authenticated;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(leaderboardId);

        public bool IsAuthenticated => _authenticated;

        private void Awake()
        {
            if (progression == null)
                progression = FindObjectOfType<GameProgression>();
        }

        private void Start()
        {
            if (progression != null)
                progression.NormalLevelCompleted += HandleNormalLevelCompleted;

            _providerActivated = TryActivatePlugin();
            if (!_providerActivated)
            {
                Debug.LogWarning(
                    "Google Play Games plugin is not installed or its activation API could not be found.",
                    this);
                return;
            }

            Authenticate(null);
        }

        private void OnDestroy()
        {
            if (progression != null)
                progression.NormalLevelCompleted -= HandleNormalLevelCompleted;
        }

        public void ShowLeaderboard(LeaderboardPeriod period, Action<string> statusCallback)
        {
            if (string.IsNullOrWhiteSpace(leaderboardId))
            {
                UiEventDispatcher.Raise(statusCallback, "Leaderboards are not available yet. Please try again later.", this);
                return;
            }

            if (!_providerActivated)
            {
                UiEventDispatcher.Raise(statusCallback, "Google Play Games is unavailable right now. Please try again later.", this);
                return;
            }

            if (_authenticated)
            {
                OpenLeaderboard(period, statusCallback);
                return;
            }

            UiEventDispatcher.Raise(statusCallback, "Connecting to Google Play Games…", this);
            Authenticate(success =>
            {
                if (!success)
                {
                    UiEventDispatcher.Raise(statusCallback, "Sign-in was unsuccessful. Check your Google Play Games account and try again.", this);
                    return;
                }
                OpenLeaderboard(period, statusCallback);
            });
        }

        private void Authenticate(Action<bool> completed)
        {
            if (!_providerActivated)
            {
                UiEventDispatcher.Raise(completed, false, this);
                return;
            }

            Social.localUser.Authenticate(success =>
            {
                if (this == null) return;
                _authenticated = success;
                if (!success)
                    Debug.LogWarning("Google Play Games authentication failed.", this);
                UiEventDispatcher.Raise(completed, success, this);
            });
        }

        private void OpenLeaderboard(LeaderboardPeriod period, Action<string> statusCallback)
        {
            try
            {
                Type platformType = FindPlatformType();
                Type timeSpanType = platformType?.Assembly.GetType(
                    "GooglePlayGames.BasicApi.LeaderboardTimeSpan");
                Type uiStatusType = platformType?.Assembly.GetType(
                    "GooglePlayGames.BasicApi.UIStatus");
                if (platformType == null || timeSpanType == null || uiStatusType == null)
                {
                    UiEventDispatcher.Raise(statusCallback, "The leaderboard view is unavailable right now. Please try again later.", this);
                    return;
                }

                PropertyInfo instanceProperty = platformType.GetProperty(
                    "Instance", BindingFlags.Public | BindingFlags.Static);
                object platformInstance = instanceProperty?.GetValue(null);
                Type callbackType = typeof(Action<>).MakeGenericType(uiStatusType);
                MethodInfo show = platformType.GetMethod("ShowLeaderboardUI",
                    new[] { typeof(string), timeSpanType, callbackType });
                if (platformInstance == null || show == null)
                {
                    UiEventDispatcher.Raise(statusCallback, "The leaderboard view is unavailable right now. Please try again later.", this);
                    return;
                }

                string timeSpanName = period == LeaderboardPeriod.Today ? "Daily" : "AllTime";
                object timeSpan = Enum.Parse(timeSpanType, timeSpanName);
                show.Invoke(platformInstance, new object[] { leaderboardId, timeSpan, null });
                UiEventDispatcher.Raise(statusCallback, "Opening Google Play Games leaderboard.", this);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                UiEventDispatcher.Raise(statusCallback, "Could not open the leaderboard. Please try again later.", this);
            }
        }

        private void HandleNormalLevelCompleted(int levelNumber)
        {
            if (levelNumber < 1 || !_authenticated || !IsConfigured)
                return;

            // One Google leaderboard ID owns Daily, Weekly, and All Time timeframes.
            // A single score report updates the eligible timeframes; the platform keeps
            // the player's best score for each timeframe.
            Social.ReportScore(levelNumber, leaderboardId, success =>
            {
                if (this == null) return;
                if (!success)
                    Debug.LogWarning(
                        "Google Play Games rejected the level " + levelNumber +
                        " score submission. The completion remains saved locally.",
                        this);
            });
        }

        private static Type FindPlatformType()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type platformType = assembly.GetType("GooglePlayGames.PlayGamesPlatform");
                if (platformType != null) return platformType;
            }
            return null;
        }

        private static bool TryActivatePlugin()
        {
            // Avoid a compile-time assembly reference: importing the official plugin
            // is an explicit Unity Editor setup step and is not part of the core game.
            Type platformType = FindPlatformType();
            if (platformType == null) return false;

            MethodInfo activate = platformType.GetMethod(
                "Activate", BindingFlags.Public | BindingFlags.Static,
                null, Type.EmptyTypes, null);
            if (activate == null) return false;

            try
            {
                activate.Invoke(null, null);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }
    }
}
