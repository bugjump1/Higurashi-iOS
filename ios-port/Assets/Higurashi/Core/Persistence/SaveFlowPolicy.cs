using System;

namespace Higurashi.IOS.Persistence
{
    /// <summary>
    /// Result of one user-visible save request. A failed primary write throws
    /// inside the runtime and maps to <see cref="Failed"/>.
    /// </summary>
    public enum SaveAttemptResult
    {
        /// <summary>Saving was not allowed on the current surface.</summary>
        Rejected,
        /// <summary>Primary slot and the Latest Save mirror were written.</summary>
        Saved,
        /// <summary>The primary slot is safe but the Latest Save mirror failed.</summary>
        SavedMirrorFailed,
        /// <summary>The primary slot could not be written; the previous file is intact.</summary>
        Failed
    }

    /// <summary>
    /// Explicit outcome of a periodic or forced auto-save request so callers
    /// and diagnostics distinguish saved, intentionally skipped, and failed.
    /// </summary>
    public enum AutoSaveAttemptOutcome
    {
        Saved,
        SavedMirrorFailed,
        SkippedDisabled,
        SkippedCannotSave,
        SkippedThrottled,
        Failed
    }

    public enum ReturnToTitleSaveDecision
    {
        SaveBeforeReturn,
        SkipAutoSaveDisabled,
        SkipCannotSave
    }

    public enum ReturnToTitleSaveOutcome
    {
        Saved,
        SavedMirrorFailed,
        SkippedAutoSaveDisabled,
        SkippedCannotSave,
        Failed
    }

    public enum ReturnToTitleAction
    {
        Proceed,
        StayAndOfferRetryOrDiscard,
        ProceedDiscardingProgress
    }

    public static class SaveFlowPolicy
    {
        public static bool IsPrimaryPersisted(SaveAttemptResult result)
        {
            return result == SaveAttemptResult.Saved ||
                   result == SaveAttemptResult.SavedMirrorFailed;
        }

        public static bool IsPrimaryPersisted(AutoSaveAttemptOutcome outcome)
        {
            return outcome == AutoSaveAttemptOutcome.Saved ||
                   outcome == AutoSaveAttemptOutcome.SavedMirrorFailed;
        }

        public static AutoSaveAttemptOutcome ClassifyAutoSave(
            bool autoSaveEnabled,
            bool canSaveNow,
            bool force,
            int dialoguesSinceAutoSave,
            double secondsSinceAutoSave,
            int dialogueThreshold = 12,
            double intervalSeconds = 45.0)
        {
            if (!autoSaveEnabled)
            {
                return AutoSaveAttemptOutcome.SkippedDisabled;
            }
            if (!canSaveNow)
            {
                return AutoSaveAttemptOutcome.SkippedCannotSave;
            }
            if (!force &&
                dialoguesSinceAutoSave < dialogueThreshold &&
                secondsSinceAutoSave < intervalSeconds)
            {
                return AutoSaveAttemptOutcome.SkippedThrottled;
            }
            return AutoSaveAttemptOutcome.Saved;
        }

        public static AutoSaveAttemptOutcome FromSaveAttempt(SaveAttemptResult attempt)
        {
            switch (attempt)
            {
                case SaveAttemptResult.Saved:
                    return AutoSaveAttemptOutcome.Saved;
                case SaveAttemptResult.SavedMirrorFailed:
                    return AutoSaveAttemptOutcome.SavedMirrorFailed;
                case SaveAttemptResult.Rejected:
                    return AutoSaveAttemptOutcome.SkippedCannotSave;
                default:
                    return AutoSaveAttemptOutcome.Failed;
            }
        }

        public static string SaveResultToast(SaveAttemptResult result, string successMessage)
        {
            switch (result)
            {
                case SaveAttemptResult.Saved:
                    return successMessage;
                case SaveAttemptResult.SavedMirrorFailed:
                    return string.IsNullOrEmpty(successMessage)
                        ? "已保存，但最新保存镜像更新失败"
                        : successMessage + "，但最新保存镜像更新失败";
                case SaveAttemptResult.Rejected:
                    return "当前画面不能保存";
                default:
                    return "保存失败，请稍后重试";
            }
        }
    }

    /// <summary>
    /// Decides what "return to title" may promise and do about saving, honoring
    /// the player's auto-save setting and the real save capability.
    /// </summary>
    public static class ReturnToTitleSavePolicy
    {
        public static ReturnToTitleSaveDecision Decide(bool autoSaveEnabled, bool canSaveNow)
        {
            if (!autoSaveEnabled)
            {
                return ReturnToTitleSaveDecision.SkipAutoSaveDisabled;
            }
            return canSaveNow
                ? ReturnToTitleSaveDecision.SaveBeforeReturn
                : ReturnToTitleSaveDecision.SkipCannotSave;
        }

        public static string ConfirmPrompt(ReturnToTitleSaveDecision decision)
        {
            switch (decision)
            {
                case ReturnToTitleSaveDecision.SaveBeforeReturn:
                    return "再次点击以返回主菜单；当前进度将自动保存";
                case ReturnToTitleSaveDecision.SkipAutoSaveDisabled:
                    return "再次点击以返回主菜单；自动保存已关闭，当前进度不会保存";
                default:
                    return "再次点击以返回主菜单；当前画面无法保存，进度不会保存";
            }
        }

        public static ReturnToTitleSaveOutcome ToOutcome(
            ReturnToTitleSaveDecision decision,
            SaveAttemptResult attempt)
        {
            switch (decision)
            {
                case ReturnToTitleSaveDecision.SkipAutoSaveDisabled:
                    return ReturnToTitleSaveOutcome.SkippedAutoSaveDisabled;
                case ReturnToTitleSaveDecision.SkipCannotSave:
                    return ReturnToTitleSaveOutcome.SkippedCannotSave;
                default:
                    if (attempt == SaveAttemptResult.Saved)
                    {
                        return ReturnToTitleSaveOutcome.Saved;
                    }
                    if (attempt == SaveAttemptResult.SavedMirrorFailed)
                    {
                        return ReturnToTitleSaveOutcome.SavedMirrorFailed;
                    }
                    return ReturnToTitleSaveOutcome.Failed;
            }
        }

        /// <summary>
        /// A failed save never silently leaves the story: the player stays in
        /// the scene and chooses to retry or to explicitly discard.
        /// </summary>
        public static ReturnToTitleAction Resolve(
            ReturnToTitleSaveOutcome outcome,
            bool discardConfirmed)
        {
            if (outcome != ReturnToTitleSaveOutcome.Failed)
            {
                return ReturnToTitleAction.Proceed;
            }
            return discardConfirmed
                ? ReturnToTitleAction.ProceedDiscardingProgress
                : ReturnToTitleAction.StayAndOfferRetryOrDiscard;
        }

        public static string SaveFailedToast()
        {
            return "自动保存失败，当前进度尚未保存；可重试保存或放弃进度返回";
        }
    }
}
