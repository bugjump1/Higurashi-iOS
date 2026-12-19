using System;

namespace Higurashi.IOS.Playback
{
    public sealed class AutoAdvanceScheduler
    {
        private int _dialogueSerial = int.MinValue;
        private bool _delayScheduled;
        private bool _voiceWasPlaying;
        private double _deadline = double.PositiveInfinity;

        public void Reset()
        {
            _dialogueSerial = int.MinValue;
            _delayScheduled = false;
            _voiceWasPlaying = false;
            _deadline = double.PositiveInfinity;
        }

        /// <summary>
        /// Suspends any pending wall-clock deadline (for example while a modal,
        /// history overlay, or background pause covers gameplay) so returning
        /// to the same dialogue starts a fresh reading delay instead of firing
        /// immediately on a stale deadline.
        /// </summary>
        public void Suspend()
        {
            Reset();
        }

        public bool ShouldAdvance(
            int dialogueSerial,
            bool revealComplete,
            bool voicePlaying,
            double now,
            double readingDelay,
            double postVoiceDelay)
        {
            if (_dialogueSerial != dialogueSerial)
            {
                _dialogueSerial = dialogueSerial;
                _delayScheduled = false;
                _voiceWasPlaying = voicePlaying;
                _deadline = double.PositiveInfinity;
            }

            if (!revealComplete)
            {
                return false;
            }

            if (!_delayScheduled)
            {
                _delayScheduled = true;
                _voiceWasPlaying = voicePlaying;
                _deadline = now + Math.Max(0, readingDelay);
                return false;
            }

            if (voicePlaying)
            {
                _voiceWasPlaying = true;
                return false;
            }

            if (_voiceWasPlaying)
            {
                _voiceWasPlaying = false;
                _deadline = Math.Max(_deadline, now + Math.Max(0, postVoiceDelay));
            }

            if (now < _deadline)
            {
                return false;
            }

            // Avoid issuing an advance every frame if the caller cannot move yet.
            _deadline = now + Math.Max(0, readingDelay);
            return true;
        }
    }

    /// <summary>
    /// Coordinates auto-advance mode, fast-traversal mutual exclusion, modal
    /// suspension, and state-restore timer cleanup so HUD buttons, gestures,
    /// loads, and lifecycle transitions share one consistent rule set.
    /// </summary>
    public sealed class AutoPlaybackController
    {
        private readonly AutoAdvanceScheduler _scheduler;
        private bool _autoMode;
        private bool _applicationPaused;
        private bool _applicationFocusLost;

        public AutoPlaybackController(AutoAdvanceScheduler scheduler = null)
        {
            _scheduler = scheduler ?? new AutoAdvanceScheduler();
        }

        public bool AutoMode => _autoMode;
        public AutoAdvanceScheduler Scheduler => _scheduler;
        public bool IsApplicationPaused => _applicationPaused;
        public bool IsApplicationFocusLost => _applicationFocusLost;
        public bool IsApplicationSuspended => _applicationPaused || _applicationFocusLost;

        public bool ToggleAutoMode(FastTraversalController fastTraversal)
        {
            _autoMode = !_autoMode;
            fastTraversal?.Stop();
            _scheduler.Reset();
            return _autoMode;
        }

        public void DisableAutoMode()
        {
            _autoMode = false;
            _scheduler.Reset();
        }

        public void StartFastForward(FastTraversalController fastTraversal)
        {
            _autoMode = false;
            _scheduler.Reset();
            fastTraversal?.StartForward();
        }

        public void StartFastRewind(FastTraversalController fastTraversal)
        {
            _autoMode = false;
            _scheduler.Reset();
            fastTraversal?.StartRewind();
        }

        public bool ToggleHudFastForward(FastTraversalController fastTraversal)
        {
            if (fastTraversal == null)
            {
                return false;
            }

            if (fastTraversal.IsActive)
            {
                // Stopping fast traversal must never restore an earlier auto mode.
                fastTraversal.Stop();
                _scheduler.Reset();
                return false;
            }

            StartFastForward(fastTraversal);
            return true;
        }

        public void StopFastTraversal(FastTraversalController fastTraversal)
        {
            fastTraversal?.Stop();
            _scheduler.Reset();
        }

        public void StopAll(FastTraversalController fastTraversal)
        {
            fastTraversal?.Stop();
            _autoMode = false;
            _scheduler.Reset();
        }

        public void SetApplicationPaused(bool paused)
        {
            _applicationPaused = paused;
            if (IsApplicationSuspended)
            {
                _scheduler.Suspend();
            }
            else
            {
                _scheduler.Reset();
            }
        }

        public void SetApplicationFocus(bool hasFocus)
        {
            _applicationFocusLost = !hasFocus;
            if (IsApplicationSuspended)
            {
                _scheduler.Suspend();
            }
            else
            {
                _scheduler.Reset();
            }
        }

        public void OnOverlayOrPauseSuspended()
        {
            _scheduler.Suspend();
        }

        public void OnStateRestored(bool keepAutoMode)
        {
            if (!keepAutoMode)
            {
                _autoMode = false;
            }
            _scheduler.Reset();
        }

        public bool TryEvaluateAdvance(
            bool canAutoAdvance,
            FastTraversalController fastTraversal,
            int dialogueSerial,
            bool revealComplete,
            bool voicePlaying,
            double now,
            double readingDelay,
            double postVoiceDelay)
        {
            if (!_autoMode || !canAutoAdvance || IsApplicationSuspended ||
                (fastTraversal != null && fastTraversal.IsActive))
            {
                _scheduler.Suspend();
                return false;
            }

            return _scheduler.ShouldAdvance(
                dialogueSerial,
                revealComplete,
                voicePlaying,
                now,
                readingDelay,
                postVoiceDelay);
        }
    }
}
