using System;

namespace Higurashi.IOS.Playback
{
    /// <summary>
    /// Coordinates startup initialization, startup fault teardown, and user-driven
    /// data-pack re-import. Preserves the initial root-cause fault status so a
    /// secondary teardown call can never overwrite it, and prevents per-frame
    /// initialization retry loops until a replacement pack actually succeeds.
    /// </summary>
    public sealed class StartupLifecycleController
    {
        public bool InitializationAttempted { get; private set; }
        public bool InitializationFailed { get; private set; }
        public bool ReimportPending { get; private set; }
        public string RuntimeStatus { get; set; } = "Waiting for game data";

        public bool IsInitializationStatusVisible =>
            InitializationAttempted && !ReimportPending;

        public void BeginInitialization()
        {
            InitializationAttempted = true;
            InitializationFailed = false;
            ReimportPending = false;
        }

        public void MarkReady()
        {
            InitializationFailed = false;
            ReimportPending = false;
            RuntimeStatus = "Ready";
        }

        /// <summary>
        /// Records a startup/runtime failure that tears down the live host and VM.
        /// Returns false when an earlier startup abandonment already recorded the
        /// root-cause fault with no live runtime remaining, preventing secondary
        /// errors from overwriting the original failure status.
        /// </summary>
        public bool TryRecordAbandonment(string status, bool hadLiveRuntimeOrHost)
        {
            if (InitializationFailed && !hadLiveRuntimeOrHost)
            {
                return false;
            }

            RuntimeStatus = string.IsNullOrEmpty(status)
                ? "Runtime initialization failed."
                : status;
            InitializationAttempted = true;
            InitializationFailed = true;
            return true;
        }

        public void OnReimportSelectionStarted()
        {
            if (InitializationFailed)
            {
                ReimportPending = true;
            }
        }

        /// <summary>
        /// Releases the failed-start gate only after a replacement pack finishes
        /// full verification and installation.
        /// </summary>
        public bool TryConsumeCompletedReimport(bool isImportRunning, bool lastImportSucceeded)
        {
            if (!ReimportPending || isImportRunning || !lastImportSucceeded)
            {
                return false;
            }

            ReimportPending = false;
            InitializationFailed = false;
            InitializationAttempted = false;
            RuntimeStatus = "Waiting for game data";
            return true;
        }

        public bool CanInitializeOnUpdate(
            bool hasLiveRuntime,
            bool isImportRunning,
            bool lastImportSucceeded)
        {
            return !hasLiveRuntime &&
                   !InitializationAttempted &&
                   !isImportRunning &&
                   lastImportSucceeded;
        }

        /// <summary>
        /// Short-circuits before invoking <paramref name="checkInstalled"/> so
        /// normal gameplay, active imports, idle pre-import frames, and failed-start
        /// wait frames perform zero filesystem probes.
        /// </summary>
        public bool ShouldInitializeOnUpdate(
            bool hasLiveRuntime,
            bool isImportRunning,
            bool lastImportSucceeded,
            Func<bool> checkInstalled)
        {
            return CanInitializeOnUpdate(hasLiveRuntime, isImportRunning, lastImportSucceeded) &&
                   checkInstalled != null &&
                   checkInstalled();
        }
    }

    /// <summary>
    /// Holds transient per-session checkpoints, call depths, fragment/TIPS
    /// session cursors, and dialogue counters so abandoning a failed session
    /// or re-initializing after a data-pack re-import clears every return point
    /// in one place without touching disk saves, settings, or permanent unlocks.
    /// </summary>
    public sealed class RuntimeSessionOverlayState<TCheckpoint, TSuspendedTimeline>
        where TCheckpoint : class
        where TSuspendedTimeline : class
    {
        public TCheckpoint TitleCheckpoint { get; set; }
        public TCheckpoint TipsLibraryReturnCheckpoint { get; set; }
        public int TipsLibraryReturnCallDepth { get; set; }
        public TSuspendedTimeline TipsSuspendedTimeline { get; set; }
        public TCheckpoint StandaloneTipsTitleCheckpoint { get; set; }
        public TCheckpoint BonusContentReturnCheckpoint { get; set; }
        public int BonusContentReturnCallDepth { get; set; }
        public TCheckpoint StoryChoiceCheckpoint { get; set; }
        public string LastStoryChoiceRefusalKey { get; set; } = string.Empty;
        public int ActiveFragmentId { get; set; } = -1;
        public int FragmentSessionId { get; set; }
        public int TipSessionId { get; set; }
        public bool PendingFragment50ContinuationAutoSave { get; set; }
        public int TimelineChapterNumber { get; set; } = -1;
        public TimelineScope TimelineScope { get; set; }
        public int CapturedDialogueSerial { get; set; }
        public int DialoguesSinceAutoSave { get; set; }

        public bool ShouldRestoreTipsLibrary(
            int currentCallDepth,
            bool tipReturnRequested,
            bool titleVisible,
            bool chapterPreviewVisible,
            bool completed)
        {
            return TipsLibraryReturnCheckpoint != null &&
                   (tipReturnRequested ||
                    currentCallDepth <= TipsLibraryReturnCallDepth ||
                    titleVisible ||
                    chapterPreviewVisible ||
                    completed);
        }

        public bool ShouldRestoreBonusContent(
            int currentCallDepth,
            bool titleVisible,
            bool completed)
        {
            return BonusContentReturnCheckpoint != null &&
                   (currentCallDepth <= BonusContentReturnCallDepth ||
                    titleVisible ||
                    completed);
        }

        public void ResetAll()
        {
            TitleCheckpoint = null;
            TipsLibraryReturnCheckpoint = null;
            TipsLibraryReturnCallDepth = 0;
            TipsSuspendedTimeline = null;
            StandaloneTipsTitleCheckpoint = null;
            BonusContentReturnCheckpoint = null;
            BonusContentReturnCallDepth = 0;
            StoryChoiceCheckpoint = null;
            LastStoryChoiceRefusalKey = string.Empty;
            ActiveFragmentId = -1;
            FragmentSessionId = 0;
            TipSessionId = 0;
            PendingFragment50ContinuationAutoSave = false;
            TimelineChapterNumber = -1;
            TimelineScope = default;
            CapturedDialogueSerial = 0;
            DialoguesSinceAutoSave = 0;
        }
    }
}
