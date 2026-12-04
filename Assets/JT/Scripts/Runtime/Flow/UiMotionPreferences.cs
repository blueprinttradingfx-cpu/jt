namespace JT.Runtime.Flow
{
    /// <summary>
    /// Runtime accessibility switch for optional UI motion. A settings UI or platform
    /// accessibility adapter can set this value; static presentation remains intact
    /// when reduced motion is enabled.
    /// </summary>
    public static class UiMotionPreferences
    {
        [UnityEngine.RuntimeInitializeOnLoadMethod(
            UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForSubsystemRegistration()
        {
            ReduceMotion = false;
        }

        /// <summary>When true, suppresses decorative UI scale animations.</summary>
        public static bool ReduceMotion { get; set; }
    }
}
