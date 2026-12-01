using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SocialPlatforms;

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
    /// is imported. The scene must provide the two Play Console leaderboard IDs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GooglePlayGamesLeaderboardService : MonoBehaviour
    {
        [SerializeField] private GameProgression progression;
        [SerializeField] private string todayLeaderboardId;
        [SerializeField] private string allTimeLeaderboardId;

        private bool _providerActivated;
        private bool _authenticated;

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(todayLeaderboardId) &&
            !string.IsNullOrWhiteSpace(allTimeLeaderboardId);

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
            string leaderboardId = GetLeaderboardId(period);
            if (string.IsNullOrWhiteSpace(leaderboardId))
            {
                statusCallback?.Invoke("Leaderboard IDs are not configured in the Inspector.");
                return;
            }

            if (!_providerActivated)
            {
                statusCallback?.Invoke("Google Play Games is not installed or configured.");
                return;
            }

            if (_authenticated)
            {
                OpenLeaderboard(leaderboardId, statusCallback);
                return;
            }

            statusCallback?.Invoke("Connecting to Google Play Games…");
            Authenticate(success =>
            {
                if (!success)
                {
                    statusCallback?.Invoke("Sign-in failed. Check Google Play Games and try again.");
                    return;
                }
                OpenLeaderboard(leaderboardId, statusCallback);
            });
        }

        private string GetLeaderboardId(LeaderboardPeriod period)
        {
            return period == LeaderboardPeriod.Today
                ? todayLeaderboardId : allTimeLeaderboardId;
        }

        private void Authenticate(Action<bool> completed)
        {
            if (!_providerActivated)
            {
                completed?.Invoke(false);
                return;
            }

            Social.localUser.Authenticate(success =>
            {
                _authenticated = success;
                if (!success)
                    Debug.LogWarning("Google Play Games authentication failed.", this);
                completed?.Invoke(success);
            });
        }

        private void OpenLeaderboard(string leaderboardId, Action<string> statusCallback)
        {
            try
            {
                Social.ShowLeaderboardUI(leaderboardId);
                statusCallback?.Invoke("Opening Google Play Games leaderboard.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                statusCallback?.Invoke("Could not open the leaderboard. Try again later.");
            }
        }

        private void HandleNormalLevelCompleted(int levelNumber)
        {
            if (levelNumber < 1 || !_authenticated || !IsConfigured)
                return;

            // Larger scores are better in Play Console. Google retains each player's
            // best score, so reporting every durable normal completion is idempotent
            // at the leaderboard level and allows Today to track the day's best.
            ReportScore(levelNumber, todayLeaderboardId, "Today");
            ReportScore(levelNumber, allTimeLeaderboardId, "All Time");
        }

        private void ReportScore(int levelNumber, string leaderboardId, string label)
        {
            Social.ReportScore(levelNumber, leaderboardId, success =>
            {
                if (!success)
                    Debug.LogWarning(
                        "Google Play Games rejected the " + label +
                        " leaderboard score submission. The completion remains saved locally.",
                        this);
            });
        }

        private static bool TryActivatePlugin()
        {
            // Avoid a compile-time assembly reference: importing the official plugin
            // is an explicit Unity Editor setup step and is not part of the core game.
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type platformType = assembly.GetType("GooglePlayGames.PlayGamesPlatform");
                if (platformType == null) continue;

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

            return false;
        }
    }
}
