using UnityEngine;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Platform-gated haptic feedback. Unsupported devices silently skip the
    /// request so placement and progression never depend on vibration hardware.
    /// </summary>
    public static class HapticFeedback
    {
        public static bool ShouldVibrate(bool preferenceEnabled, bool mobilePlatform, bool supportsVibration)
        {
            return preferenceEnabled && mobilePlatform && supportsVibration;
        }

        public static bool TryVibrate(bool preferenceEnabled)
        {
            if (!ShouldVibrate(preferenceEnabled, Application.isMobilePlatform,
                    SystemInfo.supportsVibration))
                return false;

            Handheld.Vibrate();
            return true;
        }
    }
}
