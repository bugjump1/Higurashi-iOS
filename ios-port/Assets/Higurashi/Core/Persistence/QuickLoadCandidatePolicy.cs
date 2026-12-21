using System;
using System.Collections.Generic;

namespace Higurashi.IOS.Persistence
{
    public readonly struct QuickLoadSlotState
    {
        public QuickLoadSlotState(
            int slot,
            bool existsOnDisk,
            bool headerReadable,
            long timestampTicks)
        {
            Slot = slot;
            ExistsOnDisk = existsOnDisk;
            HeaderReadable = existsOnDisk && headerReadable;
            TimestampTicks = HeaderReadable ? timestampTicks : 0L;
        }

        public int Slot { get; }

        /// <summary>True when a save file is present on disk, even if its header is damaged.</summary>
        public bool ExistsOnDisk { get; }

        /// <summary>False for missing files and for unreadable, truncated, or known non-story headers.</summary>
        public bool HeaderReadable { get; }

        public long TimestampTicks { get; }
    }

    public sealed class QuickLoadPlan
    {
        public QuickLoadPlan(
            bool hasAnyPrimarySave,
            int primaryExpectedSlot,
            IReadOnlyList<int> candidates)
        {
            HasAnyPrimarySave = hasAnyPrimarySave;
            PrimaryExpectedSlot = primaryExpectedSlot;
            Candidates = candidates ?? Array.Empty<int>();
        }

        public bool HasAnyPrimarySave { get; }

        /// <summary>
        /// The top slot the player expected quick load to restore (for example
        /// <see cref="QuickLoadCandidatePolicy.LatestSlot"/> when slot 1 exists on
        /// disk, even if damaged). Used to announce the real fallback source.
        /// </summary>
        public int PrimaryExpectedSlot { get; }

        public IReadOnlyList<int> Candidates { get; }
    }

    /// <summary>
    /// Orders quick-load candidates: a readable Latest Save keeps the highest
    /// priority, then readable quick slots newest first, then legacy slot 0,
    /// and (only when Latest Save exists on disk) readable auto/manual slots
    /// newest first as a recovery fallback. Unreadable headers are never
    /// candidates so a damaged newest slot cannot shadow a valid older one.
    /// </summary>
    public static class QuickLoadCandidatePolicy
    {
        public const int LatestSlot = 1;
        public const int LegacyLatestSlot = 0;
        public const int FirstManualSlot = 2;
        public const int LastManualSlot = 10;
        public const int FirstQuickSlot = 101;
        public const int LastQuickSlot = 103;
        public const int FirstAutoSlot = 201;
        public const int LastAutoSlot = 203;

        public static QuickLoadPlan BuildPlan(IReadOnlyList<QuickLoadSlotState> states)
        {
            if (states == null || states.Count == 0)
            {
                return new QuickLoadPlan(false, -1, Array.Empty<int>());
            }

            var hasAnyPrimary = false;
            var latestExists = false;
            var latestReadable = false;
            var legacyReadable = false;
            var firstExistingPrimary = -1;

            var quick = new List<QuickLoadSlotState>();
            var fallbackStory = new List<QuickLoadSlotState>();
            var seen = new HashSet<int>();

            for (var i = 0; i < states.Count; i++)
            {
                var state = states[i];
                if (!seen.Add(state.Slot))
                {
                    continue;
                }

                if (state.Slot == LatestSlot)
                {
                    if (state.ExistsOnDisk)
                    {
                        hasAnyPrimary = true;
                        latestExists = true;
                        if (firstExistingPrimary < 0)
                        {
                            firstExistingPrimary = LatestSlot;
                        }
                    }
                    latestReadable = state.HeaderReadable;
                }
                else if (state.Slot >= FirstQuickSlot && state.Slot <= LastQuickSlot)
                {
                    if (state.ExistsOnDisk)
                    {
                        hasAnyPrimary = true;
                        if (firstExistingPrimary < 0)
                        {
                            firstExistingPrimary = state.Slot;
                        }
                    }
                    if (state.HeaderReadable)
                    {
                        quick.Add(state);
                    }
                }
                else if (state.Slot == LegacyLatestSlot)
                {
                    if (state.ExistsOnDisk)
                    {
                        hasAnyPrimary = true;
                        if (firstExistingPrimary < 0)
                        {
                            firstExistingPrimary = LegacyLatestSlot;
                        }
                    }
                    legacyReadable = state.HeaderReadable;
                }
                else if ((state.Slot >= FirstAutoSlot && state.Slot <= LastAutoSlot) ||
                         (state.Slot >= FirstManualSlot && state.Slot <= LastManualSlot))
                {
                    if (state.HeaderReadable)
                    {
                        fallbackStory.Add(state);
                    }
                }
            }

            if (!hasAnyPrimary)
            {
                return new QuickLoadPlan(false, -1, Array.Empty<int>());
            }

            var ordered = new List<int>();
            if (latestReadable)
            {
                ordered.Add(LatestSlot);
            }

            quick.Sort(CompareNewestFirst);
            for (var i = 0; i < quick.Count; i++)
            {
                ordered.Add(quick[i].Slot);
            }

            if (legacyReadable)
            {
                ordered.Add(LegacyLatestSlot);
            }

            if (latestExists)
            {
                fallbackStory.Sort(CompareNewestFirst);
                for (var i = 0; i < fallbackStory.Count; i++)
                {
                    ordered.Add(fallbackStory[i].Slot);
                }
            }

            var expectedPrimary = latestExists
                ? LatestSlot
                : (ordered.Count > 0 ? ordered[0] : firstExistingPrimary);

            return new QuickLoadPlan(true, expectedPrimary, ordered);
        }

        public static string SlotDisplayName(int slot)
        {
            if (slot == LatestSlot) return "最新保存";
            if (slot == LegacyLatestSlot) return "旧版最新保存";
            if (slot >= FirstQuickSlot && slot <= LastQuickSlot)
            {
                return "快速存档 " + (slot - 100);
            }
            if (slot >= FirstAutoSlot && slot <= LastAutoSlot)
            {
                return "自动存档 " + (slot - 200);
            }
            if (slot >= FirstManualSlot && slot <= LastManualSlot)
            {
                return "文件 " + (slot - 1).ToString("00");
            }
            return "存档槽 " + slot;
        }

        public static string LoadedFallbackToast(int primaryExpectedSlot, int loadedSlot)
        {
            if (primaryExpectedSlot < 0 || loadedSlot == primaryExpectedSlot)
            {
                return null;
            }
            return SlotDisplayName(primaryExpectedSlot) + "不可用，已改为读取" +
                   SlotDisplayName(loadedSlot);
        }

        public static string NoUsableSaveToast(bool hasAnyPrimarySave)
        {
            return hasAnyPrimarySave
                ? "没有可读取的有效快速存档，当前进度保持不变"
                : "没有快速存档";
        }

        private static int CompareNewestFirst(QuickLoadSlotState left, QuickLoadSlotState right)
        {
            var byTime = right.TimestampTicks.CompareTo(left.TimestampTicks);
            return byTime != 0 ? byTime : left.Slot.CompareTo(right.Slot);
        }
    }
}
