using System.Collections.Generic;
using Higurashi.IOS.Buriko;

namespace Higurashi.IOS.Compatibility
{
    public static class EpisodeEightFragmentContinuationPolicy
    {
        // flow.Game resumes at _mats_009 after the fragment loop has returned.
        public const int ResumeStoryJumpValue = 9;
        // flow.Game writes ChapterNumber = 8 right after StartFragmentLoop returns.
        public const int CompletedFragmentChapterNumber = 8;
        // Distinct non-positive identifier for kakera_miss so it stays isolated
        // from both main story and regular fragments 1..52.
        public const int FragmentMissId = 0;

        public static int TryParseFragmentIdFromScript(string scriptName)
        {
            if (string.IsNullOrWhiteSpace(scriptName))
            {
                return -1;
            }

            var name = scriptName.Trim();
            const string prefix = "_kakera";
            if (!name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                return -1;
            }

            var suffix = name.Substring(prefix.Length);
            var underscore = suffix.IndexOf('_');
            if (underscore >= 0)
            {
                suffix = suffix.Substring(0, underscore);
            }

            return int.TryParse(suffix, System.Globalization.NumberStyles.None,
                       System.Globalization.CultureInfo.InvariantCulture, out var id) &&
                   id >= 1 && id <= 52
                ? id
                : -1;
        }

        public static bool IsFragmentMissScript(string scriptName)
        {
            return !string.IsNullOrWhiteSpace(scriptName) &&
                   string.Equals(scriptName.Trim(), "kakera_miss", System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Resolves the active EP08 fragment identifier from a top-to-bottom call
        /// stack so helper scripts called from inside a fragment keep the parent
        /// fragment's identity instead of falling back to main-story scope.
        /// Returns 1..52 for _kakera01.._kakera52 (including _kakera50_02),
        /// FragmentMissId (0) for kakera_miss, or -1 if no fragment script is active.
        /// </summary>
        public static int TryResolveFragmentIdFromCallStack(IReadOnlyList<string> scriptNamesTopToBottom)
        {
            if (scriptNamesTopToBottom == null)
            {
                return -1;
            }

            for (var i = 0; i < scriptNamesTopToBottom.Count; i++)
            {
                var name = scriptNamesTopToBottom[i];
                var id = TryParseFragmentIdFromScript(name);
                if (id > 0)
                {
                    return id;
                }

                if (IsFragmentMissScript(name))
                {
                    return FragmentMissId;
                }
            }

            return -1;
        }

        public static bool ShouldContinueStoryAfterFragment50(
            int episodeNumber,
            int activeFragmentId,
            int fragmentLoop,
            int fragment51Read)
        {
            return episodeNumber == 8 &&
                   activeFragmentId == 50 &&
                   fragmentLoop == 0 &&
                   fragment51Read != 0;
        }

        public static bool ShouldRecoverFromUnexpectedExit(
            int episodeNumber,
            int activeFragmentId,
            int fragmentLoop,
            int fragment51Read,
            bool titleVisible,
            bool runtimeCompleted)
        {
            return ShouldContinueStoryAfterFragment50(
                       episodeNumber, activeFragmentId, fragmentLoop, fragment51Read) &&
                   (titleVisible || runtimeCompleted);
        }

        public static bool HasReachedStoryContinuation(
            int episodeNumber,
            int activeFragmentId,
            int fragmentLoop,
            string currentScriptName)
        {
            return episodeNumber == 8 &&
                   activeFragmentId == 50 &&
                   fragmentLoop == 0 &&
                   string.Equals(currentScriptName, "_mats_009",
                       System.StringComparison.OrdinalIgnoreCase);
        }

        // Earlier manually generated fragment saves can omit init.txt's globals.
        // Restore only that known incomplete EP08 fragment state and leave normal
        // saves, including users' display and audio preferences, untouched.
        public static bool RestoreMissingFragmentDefaults(int episodeNumber, BurikoMemory memory)
        {
            if (episodeNumber != 8 || memory == null ||
                memory.GetLocalFlag("LFragmentLoop") == 0 ||
                memory.HasGlobalFlag("GADVMode"))
            {
                return false;
            }

            memory.SetGlobalFlag("GADVMode", 1);
            memory.SetGlobalFlag("GLinemodeSp", 0);
            memory.SetGlobalFlag("GWindowOpacity", 50);
            memory.SetGlobalFlag("GVoiceVolume", 75);
            memory.SetGlobalFlag("GBGMVolume", 50);
            memory.SetGlobalFlag("GSEVolume", 50);
            memory.SetGlobalFlag("GLanguage", 0);
            memory.SetGlobalFlag("GMOD_SETTING_LOADER", 3);
            return true;
        }
    }
}
