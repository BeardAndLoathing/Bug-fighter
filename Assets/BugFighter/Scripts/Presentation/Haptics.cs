#if BUGFIGHTER_CANDYCODED
using CandyCoded.HapticFeedback;
#endif
using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Vibration wrapper. Add BUGFIGHTER_CANDYCODED to Player Settings > Scripting Define Symbols
    /// after installing CandyCoded.HapticFeedback to get proper light/heavy taps; without it the
    /// game falls back to the plain device vibration on heavy hits only.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;

        public static void Light()
        {
            if (!Enabled) return;
#if BUGFIGHTER_CANDYCODED
            HapticFeedback.LightFeedback();
#endif
        }

        public static void Heavy()
        {
            if (!Enabled) return;
#if BUGFIGHTER_CANDYCODED
            HapticFeedback.HeavyFeedback();
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
