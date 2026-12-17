using System;
using System.Globalization;

namespace Higurashi.IOS.Compatibility
{
    public static class EpisodeChapterJumpMap
    {
        private static readonly string[] Episode01Sections =
        {
            "Game", "Day2", "Day3", "Day4", "Day5", "Day9",
            "Day10", "Day11", "Day12", "Day13", "Day14", "Day15"
        };

        private static readonly string[] Episode02Sections =
        {
            "Day1", "Day2", "Day3", "Day4", "Day5", "Day6",
            "Day8", "Day9", "Day10", "Day10_3", "Day11", "Day12"
        };

        private static readonly string[] Episode03Sections =
        {
            "Day1", "Day2", "Day3", "Day4", "Day5", "Day8",
            "Day8_2", "Day9_2", "Day10_3", "Day11", "Day12",
            "Day13", "Day14"
        };

        private static readonly string[] Episode04Sections =
        {
            "Day1", "Day2", "Day2_3", "Day3", "Day3_4", "Day4"
        };

        // Original flow scripts use these non-contiguous s_jump values as chapter starts.
        private static readonly int[] Episode05JumpValues =
        {
            1, 2, 4, 6, 8, 10, 12, 14, 15, 17, 19, 21, 23, 25
        };

        private static readonly int[] Episode06JumpValues =
        {
            0, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24
        };

        private static readonly int[] Episode07JumpValues =
        {
            0, 2, 3, 6, 9, 11, 13, 15, 17, 19, 21, 25
        };

        // PC flow.txt writes non-contiguous script ChapterNumber values at each
        // chapter's ViewTips / completion boundary. Map raw script ChapterNumber
        // to completed logical chapters (1..Count) so mid-story episodes do not
        // prematurely unlock later chapter jumps or spoiler TIPS.
        private static readonly int[] Episode01CompletionValues =
        {
            1, 2, 3, 4, 5, 7, 8, 9, 10, 11, 13, 15
        };

        private static readonly int[] Episode02CompletionValues =
        {
            1, 2, 3, 4, 5, 7, 8, 10, 12, 14, 16, 20
        };

        private static readonly int[] Episode03CompletionValues =
        {
            1, 2, 3, 4, 5, 6, 8, 11, 13, 16, 17, 19, 21
        };

        private static readonly int[] Episode04CompletionValues =
        {
            1, 3, 4, 7, 9, 10
        };

        private static readonly int[] Episode05CompletionValues =
        {
            1, 3, 5, 7, 9, 11, 13, 14, 16, 18, 20, 22, 24, 26
        };

        // CompiledChineseScripts/flow.mg writes 1..25 (two script steps per
        // chapter after Chapter 1, ending Ch.12 at 23, writing 25 before
        // _tsum_026, and setting GFlag_GameClear=1 after _tsum_026a). Keep
        // slot 13 at 26 so mid-Ch.13 does not prematurely count as cleared;
        // GFlag_GameClear promotes completion to 13.
        private static readonly int[] Episode06CompletionValues =
        {
            1, 3, 5, 7, 9, 11, 13, 15, 17, 19, 21, 23, 26
        };

        private static readonly int[] Episode07CompletionValues =
        {
            1, 2, 5, 8, 10, 12, 14, 16, 18, 20, 24, 27
        };

        private static readonly int[] Episode08CompletionValues =
        {
            2, 4, 6, 7, 10, 12, 14, 16, 18, 25
        };

        public static int Count(int episode)
        {
            var direct = GetDirectSections(episode);
            if (direct != null)
            {
                return direct.Length;
            }

            var jumps = GetFlowJumpValues(episode);
            if (jumps != null)
            {
                return jumps.Length;
            }

            return episode == 8 ? EpisodeEightChapterMap.Count : 0;
        }

        public static string Token(int episode, int chapterIndex)
        {
            var direct = GetDirectSections(episode);
            if (direct != null)
            {
                if (chapterIndex < 0 || chapterIndex >= direct.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(chapterIndex));
                }
                return direct[chapterIndex];
            }

            if (episode == 8)
            {
                return EpisodeEightChapterMap.Token(chapterIndex);
            }

            var jumps = GetFlowJumpValues(episode);
            if (jumps == null || chapterIndex < 0 || chapterIndex >= jumps.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(chapterIndex));
            }
            return TokenPrefix(episode) + chapterIndex.ToString("00", CultureInfo.InvariantCulture);
        }

        public static bool TryGetFlowJumpValue(int episode, string token, out int jumpValue)
        {
            jumpValue = 0;
            if (episode == 8)
            {
                return EpisodeEightChapterMap.TryGetJumpValue(token, out jumpValue);
            }

            var jumps = GetFlowJumpValues(episode);
            var prefix = TokenPrefix(episode);
            if (jumps == null || string.IsNullOrEmpty(token) ||
                !token.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                !int.TryParse(token.Substring(prefix.Length), NumberStyles.None,
                    CultureInfo.InvariantCulture, out var chapterIndex) ||
                chapterIndex < 0 || chapterIndex >= jumps.Length)
            {
                return false;
            }

            jumpValue = jumps[chapterIndex];
            return true;
        }

        public static int CompletedChapterCount(int episode, int scriptChapterNumber)
        {
            if (episode == 8)
            {
                return EpisodeEightChapterMap.CompletedChapterCount(scriptChapterNumber);
            }

            var completions = GetCompletionValues(episode);
            if (completions == null)
            {
                return Math.Max(0, scriptChapterNumber);
            }

            var completed = 0;
            for (var i = 0; i < completions.Length; i++)
            {
                if (scriptChapterNumber < completions[i])
                {
                    break;
                }
                completed = i + 1;
            }
            return completed;
        }

        public static int StartingScriptChapterNumber(int episode, int chapterIndex)
        {
            if (chapterIndex <= 0)
            {
                return 0;
            }

            var completions = GetCompletionValues(episode);
            if (completions == null || completions.Length == 0)
            {
                return chapterIndex;
            }

            return completions[Math.Min(chapterIndex - 1, completions.Length - 1)];
        }

        public static int ClampUnlockedChapterJumpCount(int episode, int candidateCount)
        {
            var maxCount = Count(episode);
            if (maxCount <= 0)
            {
                return Math.Max(0, candidateCount);
            }

            if (candidateCount <= 0)
            {
                return 0;
            }

            return candidateCount > maxCount ? maxCount : candidateCount;
        }

        public static int TargetChapterJumpUnlockCount(
            int episode,
            int scriptChapterNumber,
            bool gameplayUiVisible,
            bool tipsChapterVisible,
            bool tipsListVisible,
            bool tipReading)
        {
            var chapter = CompletedChapterCount(episode, scriptChapterNumber);
            if (gameplayUiVisible && !tipsChapterVisible && !tipsListVisible && !tipReading)
            {
                chapter++;
            }

            return ClampUnlockedChapterJumpCount(episode, chapter);
        }

        public static bool TryAdvanceChapterJumpUnlockCount(
            int episode,
            int storedUnlockedCount,
            int candidateUnlockedCount,
            out int nextStoredValue)
        {
            var clampedCandidate = ClampUnlockedChapterJumpCount(episode, candidateUnlockedCount);
            var effectiveStored = ClampUnlockedChapterJumpCount(episode, storedUnlockedCount);
            if (clampedCandidate <= effectiveStored || clampedCandidate <= storedUnlockedCount)
            {
                nextStoredValue = storedUnlockedCount;
                return false;
            }

            nextStoredValue = clampedCandidate;
            return true;
        }

        private static string TokenPrefix(int episode)
        {
            return "EP" + episode.ToString("00", CultureInfo.InvariantCulture) + "_CHAPTER_";
        }

        private static string[] GetDirectSections(int episode)
        {
            switch (episode)
            {
                case 1: return Episode01Sections;
                case 2: return Episode02Sections;
                case 3: return Episode03Sections;
                case 4: return Episode04Sections;
                default: return null;
            }
        }

        private static int[] GetFlowJumpValues(int episode)
        {
            switch (episode)
            {
                case 5: return Episode05JumpValues;
                case 6: return Episode06JumpValues;
                case 7: return Episode07JumpValues;
                default: return null;
            }
        }

        private static int[] GetCompletionValues(int episode)
        {
            switch (episode)
            {
                case 1: return Episode01CompletionValues;
                case 2: return Episode02CompletionValues;
                case 3: return Episode03CompletionValues;
                case 4: return Episode04CompletionValues;
                case 5: return Episode05CompletionValues;
                case 6: return Episode06CompletionValues;
                case 7: return Episode07CompletionValues;
                case 8: return Episode08CompletionValues;
                default: return null;
            }
        }
    }
}
