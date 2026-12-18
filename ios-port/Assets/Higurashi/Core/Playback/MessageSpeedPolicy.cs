using System;

namespace Higurashi.IOS.Playback
{
    public static class MessageSpeedPolicy
    {
        public static int ScriptOverride(bool enabled, int scriptValue)
        {
            return enabled ? 50 * (Math.Max(0, scriptValue) / 100) : -1;
        }

        public static int EffectiveSpeed(int userSpeed, int scriptOverride)
        {
            return Math.Max(0, Math.Min(100,
                scriptOverride >= 0 ? scriptOverride : userSpeed));
        }

        public static float CharactersPerSecond(int userSpeed, int scriptOverride)
        {
            var normalized = EffectiveSpeed(userSpeed, scriptOverride) / 100f;
            return 18f + 72f * normalized;
        }
    }

    /// <summary>
    /// Aligns StartShakingOfAllObjects / StartShakingOfWindow speed and duration
    /// calculations with PC decompiled BurikoScriptFile.cs + Shaker.cs:
    /// - EP01-04: speed = rawSpeed / 1000f; duration = max(0.01f, speed) * loops + loops * 0.005f
    /// - EP05-08: speed = (256 - rawSpeed) * 5 / 1000f;
    ///            duration = max(0.01f, speed) * loops + loops * 0.01f + max(0f, speed * 0.5f)
    /// ShakeScreen / ShakeScreenSx remain independent.
    /// </summary>
    public static class SceneShakePolicy
    {
        public static bool UsesEarlySpeedFormula(int episode)
        {
            return episode >= 1 && episode <= 4;
        }

        public static float SpeedSeconds(int episode, int rawSpeedParameter)
        {
            if (UsesEarlySpeedFormula(episode))
            {
                return rawSpeedParameter / 1000f;
            }

            return (256 - rawSpeedParameter) * 5 / 1000f;
        }

        public static float DurationSeconds(int episode, float speedSeconds, int loopCount)
        {
            if (loopCount <= 0)
            {
                return 0f;
            }

            var swing = Math.Max(0.01f, speedSeconds);
            if (UsesEarlySpeedFormula(episode))
            {
                return swing * loopCount + loopCount * 0.005f;
            }

            var timeToSwitch = Math.Max(0f, speedSeconds * 0.5f);
            return swing * loopCount + loopCount * 0.01f + timeToSwitch;
        }
    }
}
