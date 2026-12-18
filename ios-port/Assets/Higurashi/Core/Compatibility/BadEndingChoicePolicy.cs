using System;
using System.IO;

namespace Higurashi.IOS.Compatibility
{
    public static class BadEndingChoicePolicy
    {
        public static bool IsBadEndingChoice(int episode, string scriptName, int choiceIndex)
        {
            var script = NormalizeScriptName(scriptName);
            switch (episode)
            {
                case 4:
                    return MatchesScript(script, "hima_003_03") &&
                           choiceIndex == 1;
                case 5:
                    return MatchesScript(script, "_meak_024") &&
                           choiceIndex == 0;
                case 6:
                    return (MatchesScript(script, "_tsum_024_1") &&
                            choiceIndex == 1) ||
                           (MatchesScript(script, "_tsum_026") &&
                            choiceIndex == 0);
                default:
                    return false;
            }
        }

        public static bool IsBadEndingScript(string scriptName)
        {
            if (string.IsNullOrEmpty(scriptName))
            {
                return false;
            }

            return scriptName.IndexOf("badend", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scriptName.IndexOf("bad_end", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool MatchesScript(string actual, string expected)
        {
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase) ||
                   actual.EndsWith("/" + expected, StringComparison.OrdinalIgnoreCase) ||
                   actual.EndsWith("\\" + expected, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeScriptName(string scriptName)
        {
            var script = (scriptName ?? string.Empty).Replace('\\', '/');
            script = Path.GetFileNameWithoutExtension(script);
            var separator = script.IndexOf(':');
            if (separator >= 0)
            {
                script = script.Substring(0, separator);
            }
            return script;
        }
    }

    /// <summary>
    /// Tracks bad-ending branch selection, playback, return-to-choice recovery,
    /// and rewind cleanup so returning to the story choice and picking the good
    /// branch never leaves stale bad-ending flags active.
    /// </summary>
    public sealed class BadEndingTrackingState
    {
        public string StoryChoiceScript { get; private set; } = string.Empty;
        public int StoryChoiceLine { get; private set; } = -1;
        public bool BadEndingChoiceSelected { get; private set; }
        public bool BadEndingPlaybackActive { get; private set; }
        public bool BadEndingDecisionVisible { get; private set; }
        public bool MissingCheckpointLogged { get; private set; }

        public bool MatchesCapturedStoryChoice(string scriptName, int lineNumber)
        {
            return !string.IsNullOrEmpty(StoryChoiceScript) &&
                   string.Equals(StoryChoiceScript, scriptName, StringComparison.OrdinalIgnoreCase) &&
                   StoryChoiceLine == lineNumber;
        }

        public void OnStoryChoiceCaptured(string scriptName, int lineNumber)
        {
            StoryChoiceScript = scriptName ?? string.Empty;
            StoryChoiceLine = lineNumber;
            BadEndingChoiceSelected = false;
            BadEndingPlaybackActive = false;
            BadEndingDecisionVisible = false;
            MissingCheckpointLogged = false;
        }

        public void OnChoiceSelected(bool isBadEndingChoice)
        {
            BadEndingChoiceSelected = isBadEndingChoice;
            if (!isBadEndingChoice)
            {
                BadEndingPlaybackActive = false;
                BadEndingDecisionVisible = false;
            }
        }

        public void OnReturnToStoryChoice()
        {
            // Keep StoryChoiceScript / StoryChoiceLine (and the caller's checkpoint)
            // intact so the player can pick wrong repeatedly and still return, while
            // clearing every bad-ending execution flag before the next Update tick.
            BadEndingChoiceSelected = false;
            BadEndingPlaybackActive = false;
            BadEndingDecisionVisible = false;
        }

        public void OnMissingCheckpointReturnDismissed()
        {
            BadEndingChoiceSelected = false;
            BadEndingPlaybackActive = false;
            BadEndingDecisionVisible = false;
        }

        public void OnRewindRestored(
            string currentScript,
            int currentLine,
            bool choiceVisible,
            bool hasStoryChoiceCheckpoint)
        {
            if (!BadEndingChoiceSelected && !BadEndingPlaybackActive && !BadEndingDecisionVisible)
            {
                return;
            }

            var atOrBeforeChoice =
                choiceVisible ||
                (hasStoryChoiceCheckpoint &&
                 !string.IsNullOrEmpty(StoryChoiceScript) &&
                 string.Equals(StoryChoiceScript, currentScript, StringComparison.OrdinalIgnoreCase) &&
                 currentLine <= StoryChoiceLine);
            if (atOrBeforeChoice)
            {
                BadEndingChoiceSelected = false;
                BadEndingPlaybackActive = false;
                BadEndingDecisionVisible = false;
            }
        }

        public void Update(
            string currentScript,
            bool hasStoryChoiceCheckpoint,
            bool reachedEndOfBranch,
            out bool enteredPlayback,
            out string playbackSource,
            out bool showReturnDialog,
            out bool logMissingCheckpointWarning)
        {
            enteredPlayback = false;
            playbackSource = string.Empty;
            showReturnDialog = false;
            logMissingCheckpointWarning = false;

            if (BadEndingDecisionVisible)
            {
                return;
            }

            var script = currentScript ?? string.Empty;
            if (BadEndingChoiceSelected || BadEndingChoicePolicy.IsBadEndingScript(script))
            {
                if (!BadEndingPlaybackActive)
                {
                    enteredPlayback = true;
                    playbackSource = BadEndingChoiceSelected ? "choice" : ("script:" + script);
                }
                BadEndingPlaybackActive = true;
            }

            if (!BadEndingPlaybackActive || !reachedEndOfBranch)
            {
                return;
            }

            if (!hasStoryChoiceCheckpoint)
            {
                if (!MissingCheckpointLogged)
                {
                    MissingCheckpointLogged = true;
                    logMissingCheckpointWarning = true;
                }
                return;
            }

            BadEndingPlaybackActive = false;
            BadEndingDecisionVisible = true;
            showReturnDialog = true;
        }

        public void ResetAll()
        {
            StoryChoiceScript = string.Empty;
            StoryChoiceLine = -1;
            BadEndingChoiceSelected = false;
            BadEndingPlaybackActive = false;
            BadEndingDecisionVisible = false;
            MissingCheckpointLogged = false;
        }
    }
}
