using System;

namespace Higurashi.IOS.Persistence
{
    public enum SaveSurface
    {
        Story,
        Title,
        Credits,
        Movie,
        Choice,
        ChapterPreview,
        TipsChapter,
        TipsList,
        TipReading,
        FragmentChapter,
        FragmentList,
        FragmentReading,
        BonusContent,
        Faulted,
        Completed
    }

    public static class SaveStatePolicy
    {
        public static bool CanWriteRegularSave(
            SaveSurface surface,
            bool savingEnabled,
            bool interfaceEnabled)
        {
            return (surface == SaveSurface.Story ||
                    surface == SaveSurface.FragmentChapter ||
                    surface == SaveSurface.FragmentList ||
                    surface == SaveSurface.FragmentReading ||
                    surface == SaveSurface.BonusContent) &&
                   savingEnabled && interfaceEnabled;
        }

        public static bool IsRecoverableStorySave(
            SaveSurface surface,
            bool savingEnabled,
            bool interfaceEnabled)
        {
            return savingEnabled && interfaceEnabled &&
                   (surface == SaveSurface.Story ||
                    surface == SaveSurface.Choice ||
                    surface == SaveSurface.TipsChapter ||
                    surface == SaveSurface.FragmentChapter ||
                    surface == SaveSurface.FragmentList ||
                    surface == SaveSurface.FragmentReading ||
                    surface == SaveSurface.BonusContent);
        }

        public static bool IsKnownLegacyTipsBrowserSave(string script, string summary)
        {
            return string.Equals(script, "flow", StringComparison.OrdinalIgnoreCase) &&
                   !string.IsNullOrEmpty(summary) &&
                   (summary.IndexOf("OP 动画中包含剧透", StringComparison.Ordinal) >= 0 ||
                    summary.IndexOf("开场动画包含剧透", StringComparison.Ordinal) >= 0);
        }

        public static bool IsRuntimeControlScript(string script)
        {
            return string.Equals(script, "flow", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(script, "init", StringComparison.OrdinalIgnoreCase) ||
                   (!string.IsNullOrEmpty(script) && script[0] == '&');
        }

        public static bool IsKnownInvalidControlFlowSave(string script, string summary)
        {
            return IsRuntimeControlScript(script) && string.IsNullOrWhiteSpace(summary);
        }

        public static bool HasStableResumeSummary(SaveSurface surface, string summary)
        {
            return surface != SaveSurface.Story || !string.IsNullOrWhiteSpace(summary);
        }
    }

    /// <summary>
    /// Scopes chapter-end completion auto-save deduplication to a single
    /// chapter-end screen visit so repeated OnGUI draws, in-flow TIPS returns,
    /// save/load modal open-close, and failed loads never duplicate writes,
    /// while restarting, chapter jumping, continuing, or loading another story
    /// state allows saving again when the same chapter is completed anew.
    /// </summary>
    public sealed class ChapterCompletionAutoSaveTracker
    {
        private int _savedChapter = -1;

        public int SavedChapter => _savedChapter;

        public bool ShouldAutoSave(int completedChapter)
        {
            return completedChapter >= 0 && _savedChapter != completedChapter;
        }

        public bool TryRecordAutoSave(int completedChapter, Func<int, bool> saveAction)
        {
            if (!ShouldAutoSave(completedChapter) || saveAction == null)
            {
                return false;
            }

            if (!saveAction(completedChapter))
            {
                return false;
            }

            _savedChapter = completedChapter;
            return true;
        }

        public void ResetForNewStoryLifecycle()
        {
            _savedChapter = -1;
        }

        public void Restore(int savedChapter)
        {
            _savedChapter = savedChapter < 0 ? -1 : savedChapter;
        }
    }

    /// <summary>
    /// Resolves stable resting vs. persisted texture names for lip-sync layers
    /// without altering the binary save format or mutating non-lip-sync layers.
    /// </summary>
    public static class LipSyncPersistencePolicy
    {
        public static string ResolveRestTextureName(
            string textureName,
            string lipSyncBaseName,
            string lipSyncRestName,
            bool lipSyncEnabled)
        {
            if (string.IsNullOrEmpty(lipSyncBaseName))
            {
                return textureName ?? string.Empty;
            }

            if (lipSyncEnabled || string.IsNullOrEmpty(lipSyncRestName))
            {
                return lipSyncBaseName + "0";
            }

            return lipSyncRestName;
        }

        public static string ResolvePersistedTextureName(
            string textureName,
            string lipSyncBaseName,
            string lipSyncRestName,
            int lipSyncFrame,
            bool lipSyncEnabled)
        {
            if (string.IsNullOrEmpty(lipSyncBaseName) || lipSyncFrame == 0)
            {
                return textureName ?? string.Empty;
            }

            return ResolveRestTextureName(
                textureName, lipSyncBaseName, lipSyncRestName, lipSyncEnabled);
        }
    }
}
