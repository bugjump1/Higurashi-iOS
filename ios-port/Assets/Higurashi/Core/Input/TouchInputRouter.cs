using System;
using System.Collections.Generic;

namespace Higurashi.IOS.Input
{
    /// <summary>
    /// Coordinates raw touch samples with UI hit-testing before delegating
    /// story-area samples to <see cref="TouchGestureInterpreter"/>.
    ///
    /// Guarantees two invariants that pre-filtering alone cannot preserve:
    /// 1. Mixed HUD + story multi-touch keeps raw active pointer counts visible
    ///    to the gesture interpreter so a finger held on HUD suppresses single-
    ///    finger story taps/swipes until all fingers release.
    /// 2. When fast traversal is armed to stop, any new touch (whether over
    ///    story or HUD buttons such as Quick Save / Quick Load / Auto / Menu)
    ///    immediately stops traversal and is fully consumed through release so
    ///    the same touch cannot accidentally trigger a HUD button on lift.
    /// </summary>
    public sealed class TouchInputRouter
    {
        private static readonly PointerSample[] EmptySamples = Array.Empty<PointerSample>();

        private readonly TouchGestureInterpreter _interpreter = new TouchGestureInterpreter();
        private readonly HashSet<int> _uiPointerIds = new HashSet<int>();
        private readonly HashSet<int> _stopConsumedPointerIds = new HashSet<int>();
        private readonly List<PointerSample> _storySamples = new List<PointerSample>(5);
        private readonly List<int> _pruneBuffer = new List<int>(8);
        private bool _suppressUiForStopReleaseFrame;

        public bool FastStopArmed => _interpreter.FastStopArmed;

        /// <summary>
        /// True while a touch that stopped fast traversal is still pressed or
        /// ending on the current frame. IMGUI HUD buttons check this flag so
        /// lifting the stopping finger never triggers Quick Save / Quick Load /
        /// Auto / Menu / Fast Forward.
        /// </summary>
        public bool SuppressUiForFastStop =>
            _stopConsumedPointerIds.Count > 0 || _suppressUiForStopReleaseFrame;

        public NovelInputAction ProcessRawFrame(
            IReadOnlyList<PointerSample> rawSamples,
            Func<PointerSample, bool> isUiHit,
            float screenWidth,
            float screenHeight,
            double nowSeconds,
            bool fastTraversalActive,
            bool canInterceptUiForFastStop)
        {
            _suppressUiForStopReleaseFrame = false;
            _storySamples.Clear();

            if (rawSamples == null || rawSamples.Count == 0)
            {
                _uiPointerIds.Clear();
                _stopConsumedPointerIds.Clear();
                return _interpreter.ProcessFrame(
                    EmptySamples,
                    screenWidth,
                    screenHeight,
                    nowSeconds,
                    fastTraversalActive,
                    totalRawActiveCount: 0);
            }

            PruneOrphanedIds(_uiPointerIds, rawSamples);
            PruneOrphanedIds(_stopConsumedPointerIds, rawSamples);

            // Clear any stale membership when iOS reuses a fingerId on a fresh Began.
            var rawActiveCount = 0;
            for (var i = 0; i < rawSamples.Count; i++)
            {
                var sample = rawSamples[i];
                if (sample.Phase == PointerPhase.Began)
                {
                    _uiPointerIds.Remove(sample.Id);
                    _stopConsumedPointerIds.Remove(sample.Id);
                }
                if (sample.IsActive)
                {
                    rawActiveCount++;
                }
            }

            // Priority 1: When fast traversal is armed to stop, any new touch
            // over story OR (during gameplay/endroll) over HUD stops traversal
            // immediately and consumes all current touches until release.
            // When armed immediately after an external (HUD) start without an
            // intervening zero-touch frame, only a fresh Began stops traversal
            // so residual Moved samples from the launching touch never stop it.
            if (fastTraversalActive &&
                _interpreter.FastStopArmed &&
                HasInterceptableStoppingTouch(
                    rawSamples,
                    isUiHit,
                    canInterceptUiForFastStop,
                    requireBeganOnly: !_interpreter.IsFullyArmedForFastStop))
            {
                for (var i = 0; i < rawSamples.Count; i++)
                {
                    var sample = rawSamples[i];
                    if (sample.IsActive)
                    {
                        _stopConsumedPointerIds.Add(sample.Id);
                    }
                    else
                    {
                        _suppressUiForStopReleaseFrame = true;
                    }
                }
                _uiPointerIds.Clear();
                _interpreter.ConsumeFastStop();
                return NovelInputAction.StopFastTraversal;
            }

            // Priority 2: Route consumed stop touches, UI touches, and story touches
            // while preserving the raw active pointer count for multi-touch suppression.
            for (var i = 0; i < rawSamples.Count; i++)
            {
                var sample = rawSamples[i];

                if (_stopConsumedPointerIds.Contains(sample.Id))
                {
                    if (!sample.IsActive)
                    {
                        _stopConsumedPointerIds.Remove(sample.Id);
                        _suppressUiForStopReleaseFrame = true;
                    }
                    continue;
                }

                if (sample.Phase == PointerPhase.Began &&
                    isUiHit != null && isUiHit(sample))
                {
                    _uiPointerIds.Add(sample.Id);
                }

                if (_uiPointerIds.Contains(sample.Id))
                {
                    if (!sample.IsActive)
                    {
                        _uiPointerIds.Remove(sample.Id);
                    }
                    continue;
                }

                _storySamples.Add(sample);
            }

            return _interpreter.ProcessFrame(
                _storySamples,
                screenWidth,
                screenHeight,
                nowSeconds,
                fastTraversalActive,
                totalRawActiveCount: rawActiveCount);
        }

        public void NotifyExternalFastTraversalStarted()
        {
            _interpreter.ArmFastStopForExternalStart();
        }

        public void NotifyFastTraversalStopped()
        {
            _interpreter.DisarmFastStop();
        }

        public void Reset()
        {
            _uiPointerIds.Clear();
            _stopConsumedPointerIds.Clear();
            _storySamples.Clear();
            _suppressUiForStopReleaseFrame = false;
            _interpreter.Reset();
        }

        private bool HasInterceptableStoppingTouch(
            IReadOnlyList<PointerSample> rawSamples,
            Func<PointerSample, bool> isUiHit,
            bool canInterceptUiForFastStop,
            bool requireBeganOnly)
        {
            for (var i = 0; i < rawSamples.Count; i++)
            {
                var sample = rawSamples[i];
                if (requireBeganOnly)
                {
                    if (sample.Phase != PointerPhase.Began)
                    {
                        continue;
                    }
                }
                else if (sample.Phase != PointerPhase.Began && sample.Phase != PointerPhase.Moved)
                {
                    continue;
                }

                if (canInterceptUiForFastStop)
                {
                    return true;
                }

                var isUi = _uiPointerIds.Contains(sample.Id) ||
                           (sample.Phase == PointerPhase.Began && isUiHit != null && isUiHit(sample));
                if (!isUi)
                {
                    return true;
                }
            }

            return false;
        }

        private void PruneOrphanedIds(HashSet<int> tracked, IReadOnlyList<PointerSample> rawSamples)
        {
            if (tracked.Count == 0)
            {
                return;
            }

            _pruneBuffer.Clear();
            foreach (var id in tracked)
            {
                if (!ContainsPointer(rawSamples, id))
                {
                    _pruneBuffer.Add(id);
                }
            }

            for (var i = 0; i < _pruneBuffer.Count; i++)
            {
                tracked.Remove(_pruneBuffer[i]);
            }
        }

        private static bool ContainsPointer(IReadOnlyList<PointerSample> samples, int id)
        {
            for (var i = 0; i < samples.Count; i++)
            {
                if (samples[i].Id == id)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
