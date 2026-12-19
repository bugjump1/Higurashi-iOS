using System;
using System.Collections.Generic;

namespace Higurashi.IOS.Playback
{
    public sealed class CheckpointTimeline<T>
    {
        private readonly List<T> _items;
        private readonly int _capacity;
        private readonly bool _preserveFirst;
        private int _cursor = -1;

        public CheckpointTimeline(int capacity = 200, bool preserveFirst = false)
        {
            if (capacity < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _capacity = capacity;
            _preserveFirst = preserveFirst;
            _items = new List<T>(capacity);
        }

        public int Count => _items.Count;
        public int Cursor => _cursor;
        public bool CanMovePrevious => _cursor > 0;
        public bool CanMoveNext => _cursor >= 0 && _cursor < _items.Count - 1;

        public void Push(T checkpoint)
        {
            if (_cursor < _items.Count - 1)
            {
                _items.RemoveRange(_cursor + 1, _items.Count - _cursor - 1);
            }

            _items.Add(checkpoint);
            _cursor = _items.Count - 1;

            if (_items.Count <= _capacity)
            {
                return;
            }

            var overflow = _items.Count - _capacity;
            if (_preserveFirst && _items.Count > 1)
            {
                _items.RemoveRange(1, overflow);
                _cursor -= overflow;
            }
            else
            {
                _items.RemoveRange(0, overflow);
                _cursor -= overflow;
            }
        }

        public bool TryGetCurrent(out T checkpoint)
        {
            if (_cursor < 0 || _cursor >= _items.Count)
            {
                checkpoint = default;
                return false;
            }

            checkpoint = _items[_cursor];
            return true;
        }

        public bool TryMovePrevious(out T checkpoint)
        {
            if (!CanMovePrevious)
            {
                checkpoint = default;
                return false;
            }

            _cursor--;
            checkpoint = _items[_cursor];
            return true;
        }

        public bool TryMoveNext(out T checkpoint)
        {
            if (!CanMoveNext)
            {
                checkpoint = default;
                return false;
            }

            _cursor++;
            checkpoint = _items[_cursor];
            return true;
        }

        public void DiscardFuture()
        {
            if (_cursor < 0 || _cursor >= _items.Count - 1)
            {
                return;
            }

            _items.RemoveRange(_cursor + 1, _items.Count - _cursor - 1);
        }

        public T[] CopyThroughCurrent()
        {
            if (_cursor < 0)
            {
                return Array.Empty<T>();
            }

            var result = new T[_cursor + 1];
            _items.CopyTo(0, result, 0, result.Length);
            return result;
        }

        public T[] CopyAll(out int cursor)
        {
            cursor = _cursor;
            if (_items.Count == 0)
            {
                return Array.Empty<T>();
            }

            var result = new T[_items.Count];
            _items.CopyTo(0, result, 0, result.Length);
            return result;
        }

        public void RestoreAll(T[] items, int cursor)
        {
            _items.Clear();
            if (items != null && items.Length > 0)
            {
                var count = Math.Min(items.Length, _capacity);
                for (var i = 0; i < count; i++)
                {
                    _items.Add(items[i]);
                }
            }

            if (_items.Count == 0)
            {
                _cursor = -1;
            }
            else
            {
                _cursor = Math.Max(0, Math.Min(cursor, _items.Count - 1));
            }
        }

        public void Clear()
        {
            _items.Clear();
            _cursor = -1;
        }
    }

    public enum TimelineScopeKind
    {
        None = 0,
        Story = 1,
        FragmentReading = 2,
        TipReading = 3,
        NonRewindable = 4
    }

    public readonly struct TimelineScope : IEquatable<TimelineScope>
    {
        public TimelineScope(
            TimelineScopeKind kind,
            int chapterNumber,
            int fragmentId = -1,
            int sessionId = 0)
        {
            Kind = kind;
            ChapterNumber = Math.Max(0, chapterNumber);
            FragmentId = fragmentId;
            SessionId = Math.Max(0, sessionId);
        }

        public TimelineScopeKind Kind { get; }
        public int ChapterNumber { get; }
        public int FragmentId { get; }
        public int SessionId { get; }

        public bool IsRewindable =>
            Kind == TimelineScopeKind.Story ||
            Kind == TimelineScopeKind.FragmentReading ||
            Kind == TimelineScopeKind.TipReading;

        public static TimelineScope Story(int chapterNumber)
        {
            return new TimelineScope(TimelineScopeKind.Story, chapterNumber);
        }

        public static TimelineScope Fragment(int chapterNumber, int fragmentId, int sessionId)
        {
            return new TimelineScope(TimelineScopeKind.FragmentReading, chapterNumber, fragmentId, sessionId);
        }

        public static TimelineScope Tip(int chapterNumber, int sessionId)
        {
            return new TimelineScope(TimelineScopeKind.TipReading, chapterNumber, -1, sessionId);
        }

        public static TimelineScope NonRewindable(int chapterNumber)
        {
            return new TimelineScope(TimelineScopeKind.NonRewindable, chapterNumber);
        }

        public TimelineScope WithSessionId(int sessionId)
        {
            return new TimelineScope(Kind, ChapterNumber, FragmentId, sessionId);
        }

        public bool Equals(TimelineScope other)
        {
            return Kind == other.Kind &&
                   ChapterNumber == other.ChapterNumber &&
                   FragmentId == other.FragmentId &&
                   SessionId == other.SessionId;
        }

        public override bool Equals(object obj)
        {
            return obj is TimelineScope other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = (int)Kind;
                hash = (hash * 397) ^ ChapterNumber;
                hash = (hash * 397) ^ FragmentId;
                hash = (hash * 397) ^ SessionId;
                return hash;
            }
        }

        public static bool operator ==(TimelineScope left, TimelineScope right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(TimelineScope left, TimelineScope right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return Kind + "(ch=" + ChapterNumber + ",frag=" + FragmentId + ",sess=" + SessionId + ")";
        }
    }

    public readonly struct TimelineSurfaceDescriptor
    {
        public TimelineSurfaceDescriptor(
            int episodeNumber,
            int chapterNumber,
            int fragmentId,
            bool tipReading,
            bool isTipScript,
            bool isNonRewindableSurface)
        {
            EpisodeNumber = episodeNumber;
            ChapterNumber = Math.Max(0, chapterNumber);
            FragmentId = fragmentId;
            TipReading = tipReading;
            IsTipScript = isTipScript;
            IsNonRewindableSurface = isNonRewindableSurface;
        }

        public int EpisodeNumber { get; }
        public int ChapterNumber { get; }
        public int FragmentId { get; }
        public bool TipReading { get; }
        public bool IsTipScript { get; }
        public bool IsNonRewindableSurface { get; }
    }

    /// <summary>
    /// Enforces rewind timeline isolation across main-story chapters,
    /// individual EP08 fragment reading sessions, and TIPS reading sessions
    /// without altering the binary HTL1 persistence layout.
    /// </summary>
    public static class TimelineIsolationPolicy
    {
        public static bool IsTipScriptName(string scriptName)
        {
            return !string.IsNullOrWhiteSpace(scriptName) &&
                   scriptName.IndexOf("_tips_", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool HasTipScriptInCallStack(IReadOnlyList<string> scriptNames)
        {
            if (scriptNames == null)
            {
                return false;
            }

            for (var i = 0; i < scriptNames.Count; i++)
            {
                if (IsTipScriptName(scriptNames[i]))
                {
                    return true;
                }
            }

            return false;
        }

        public static TimelineScope ResolveScope(
            TimelineSurfaceDescriptor descriptor,
            int activeFragmentSessionId = 0,
            int activeTipSessionId = 0)
        {
            if (descriptor.IsNonRewindableSurface)
            {
                return TimelineScope.NonRewindable(descriptor.ChapterNumber);
            }

            if (descriptor.TipReading || descriptor.IsTipScript)
            {
                return TimelineScope.Tip(descriptor.ChapterNumber, activeTipSessionId);
            }

            if (descriptor.EpisodeNumber == 8 && descriptor.FragmentId >= 0)
            {
                return TimelineScope.Fragment(
                    descriptor.ChapterNumber,
                    descriptor.FragmentId,
                    activeFragmentSessionId);
            }

            return TimelineScope.Story(descriptor.ChapterNumber);
        }

        public static bool CanRewindTo(TimelineScope currentScope, TimelineScope targetScope)
        {
            return currentScope.IsRewindable && currentScope.Equals(targetScope);
        }

        public static bool ShouldKeepPersistedCheckpoint(
            TimelineScope expectedScope,
            TimelineScope entryScope,
            int expectedFragmentReadCount,
            int entryFragmentReadCount,
            int expectedFragment51Read,
            int entryFragment51Read,
            int expectedFragment51NoticeShown,
            int entryFragment51NoticeShown,
            int expectedFragmentMiss,
            int entryFragmentMiss)
        {
            if (!expectedScope.IsRewindable)
            {
                return false;
            }

            if (expectedScope.Kind != entryScope.Kind ||
                expectedScope.ChapterNumber != entryScope.ChapterNumber ||
                expectedScope.FragmentId != entryScope.FragmentId)
            {
                return false;
            }

            if (expectedScope.Kind == TimelineScopeKind.FragmentReading)
            {
                if (entryFragmentReadCount != expectedFragmentReadCount ||
                    entryFragment51Read != expectedFragment51Read ||
                    entryFragment51NoticeShown != expectedFragment51NoticeShown ||
                    entryFragmentMiss != expectedFragmentMiss)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Keeps only the latest contiguous suffix of persisted legacy HTL1
        /// checkpoints that match the expected scope. Any intervening entry
        /// from another fragment, main story, browser, or TIPS breaks
        /// continuity and discards all earlier entries so separate readings of
        /// the same fragment ID are never stitched back together across a known
        /// boundary. Legacy saves without a persisted SessionId and with zero
        /// intervening boundaries or progress-flag changes explicitly degrade
        /// because the original session boundary cannot be reconstructed.
        /// </summary>
        public static List<T> FilterLatestContiguousScopeSuffix<T>(
            IReadOnlyList<T> entries,
            Func<T, bool> belongsToExpectedScope,
            out int discardedCount)
        {
            var kept = new List<T>();
            discardedCount = 0;
            if (entries == null || entries.Count == 0 || belongsToExpectedScope == null)
            {
                return kept;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (belongsToExpectedScope(entry))
                {
                    kept.Add(entry);
                }
                else
                {
                    discardedCount += kept.Count + 1;
                    kept.Clear();
                }
            }

            return kept;
        }
    }
}

