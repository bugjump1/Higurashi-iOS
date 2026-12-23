using Higurashi.IOS.Buriko;
using Higurashi.IOS.Input;

namespace Higurashi.IOS.Playback
{
    /// <summary>
    /// Enforces PC Buriko <c>SetValidityOfInput</c> (<c>__CanInput</c>) and
    /// <c>SetValidityOfSkipping</c> (<c>__CanSkip</c>) semantics while keeping
    /// the previously confirmed iOS endroll skip/advance experience (commit
    /// <c>06c1267</c>) intact and preventing any <c>WaitForInput</c> softlock.
    /// </summary>
    public static class ScriptInputValidityPolicy
    {
        public static bool CanSkip(bool scriptCanSkip, bool endrollVisible)
        {
            return endrollVisible || scriptCanSkip;
        }

        public static bool CanStartFastForward(
            bool scriptCanInput,
            bool scriptCanSkip,
            bool endrollVisible)
        {
            if (endrollVisible)
            {
                return true;
            }

            return scriptCanInput && scriptCanSkip;
        }

        public static bool ShouldStopActiveFastForward(
            FastTraversalMode mode,
            bool scriptCanSkip,
            bool endrollVisible)
        {
            return mode == FastTraversalMode.Forward &&
                   !CanSkip(scriptCanSkip, endrollVisible);
        }

        /// <summary>
        /// Returns true when an active fast traversal (forward or rewind) has
        /// reached a non-traversable boundary (blocking menu/overlay, OP,
        /// credits, title, modal, completed, or faulted state) and must stop on
        /// the same frame instead of waiting for the next traversal tick.
        /// Normal dialogue, timed waits, non-menu host animations, and endroll
        /// keep <paramref name="canTraverseGameplay"/> true.
        /// </summary>
        public static bool ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode mode,
            BurikoBlockReason blockReason,
            bool canTraverseGameplay)
        {
            if (mode == FastTraversalMode.Normal)
            {
                return false;
            }

            return !canTraverseGameplay ||
                   blockReason == BurikoBlockReason.Completed ||
                   blockReason == BurikoBlockReason.Faulted;
        }

        /// <summary>
        /// Decides whether an in-flight <c>DriveRuntime</c> loop may collapse a
        /// timed <c>Wait(...)</c>. Re-evaluated per loop iteration so a script
        /// calling <c>SetValidityOfSkipping(FALSE)</c> mid-step immediately
        /// protects the following waits.
        /// </summary>
        public static bool ShouldSkipTimedWaitInDrive(
            bool skipTimedWaits,
            bool scriptCanSkip,
            bool endrollVisible)
        {
            return skipTimedWaits && CanSkip(scriptCanSkip, endrollVisible);
        }

        /// <summary>
        /// Decides whether a single manual player advance (tap / swipe-advance)
        /// may skip the current wait or blocking animation.
        /// <list type="bullet">
        /// <item><description><c>CanSkip == false</c> alone never blocks manual taps (matches PC <c>StateNormal.InputHandler</c>).</description></item>
        /// <item><description><c>WaitForInput</c> is always advanceable so a legacy/edge state with <c>__CanInput == 0</c> can never softlock.</description></item>
        /// <item><description><c>EndrollVisible</c> preserves the confirmed iOS staff-roll skip gesture (<c>06c1267</c>).</description></item>
        /// </list>
        /// </summary>
        public static bool CanManualAdvance(
            BurikoBlockReason blockReason,
            bool scriptCanInput,
            bool endrollVisible)
        {
            if (endrollVisible || blockReason == BurikoBlockReason.WaitForInput)
            {
                return true;
            }

            return scriptCanInput;
        }

        /// <summary>
        /// Allows a legitimate <see cref="NovelInputAction.StopFastTraversal"/>
        /// to stop an active gameplay or endroll fast traversal immediately even
        /// during the short post-UI-button input-suppression window, while
        /// keeping ordinary actions (Advance, PreviousTextBox, menus, choices,
        /// OP skip) protected against touch pass-through.
        /// </summary>
        public static bool ShouldBypassInputSuppression(
            NovelInputAction action,
            bool fastTraversalActive,
            bool canStopGameplayFastTraversal)
        {
            return action == NovelInputAction.StopFastTraversal &&
                   fastTraversalActive &&
                   canStopGameplayFastTraversal;
        }

        /// <summary>
        /// Gates normal-gameplay gestures (outside Movie, Title, Choice, TIPS,
        /// Fragment, Credits, Endroll, History, and modals).
        /// <see cref="NovelInputAction.StopFastTraversal"/> is always allowed so
        /// players are never trapped in traversal.
        /// </summary>
        public static bool CanHandleNormalGameplayAction(
            NovelInputAction action,
            BurikoBlockReason blockReason,
            bool scriptCanInput,
            bool scriptCanSkip)
        {
            switch (action)
            {
                case NovelInputAction.StopFastTraversal:
                    return true;
                case NovelInputAction.StartFastForward:
                    return scriptCanInput && scriptCanSkip;
                case NovelInputAction.Advance:
                    return CanManualAdvance(blockReason, scriptCanInput, endrollVisible: false);
                case NovelInputAction.StartFastRewind:
                case NovelInputAction.PreviousTextBox:
                case NovelInputAction.OpenHistory:
                case NovelInputAction.ToggleTextWindow:
                    return scriptCanInput;
                default:
                    return false;
            }
        }
    }
}
