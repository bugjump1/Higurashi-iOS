using System;
using System.Collections.Generic;

namespace Higurashi.IOS.Compatibility
{
    public static class OpeningChoicePolicy
    {
        public const string LocalizedEnable = "启用 OP 动画";
        public const string LocalizedDisable = "禁用 OP 动画";
        public const string LocalizedPrompt = "OP 动画中包含剧透，是否要启用？";

        public static bool IsOpeningPrompt(string dialogue)
        {
            return Contains(dialogue, "OP 动画中包含剧透") ||
                   Contains(dialogue, "OP动画中包含剧透") ||
                   Contains(dialogue, "开场动画包含剧透") ||
                   (IsChineseOpeningLabel(dialogue) &&
                    Contains(dialogue, "剧透") &&
                    (Contains(dialogue, "启用") || Contains(dialogue, "播放"))) ||
                   (Contains(dialogue, "Video opening") && Contains(dialogue, "spoiler")) ||
                   (Contains(dialogue, "オープニング動画") && Contains(dialogue, "ネタバレ"));
        }

        public static bool IsOpeningChoice(string dialogue, IReadOnlyList<string> choices)
        {
            if (choices == null || choices.Count < 2)
            {
                return false;
            }

            if (IsOpeningPrompt(dialogue))
            {
                return true;
            }

            return IsKnownPair(choices[0], choices[1]);
        }

        private static bool IsKnownPair(string first, string second)
        {
            return (Contains(first, "Enable opening") && Contains(second, "Disable opening")) ||
                   (Contains(first, "動画再生を有効化") && Contains(second, "動画再生を無効化")) ||
                   (Contains(first, "启用播放") && Contains(second, "禁用播放")) ||
                   // EP01-EP04 Chinese packs ship "启用 OP"/"禁用 OP". The substring
                   // check also matches after ShowChoices rewrites the labels to
                   // LocalizedEnable/LocalizedDisable, which host IsOpeningChoice
                   // re-evaluates on already-rewritten choices (e.g. snapshot restore).
                   (Contains(first, "启用 OP") && Contains(second, "禁用 OP"));
        }

        private static bool IsChineseOpeningLabel(string value)
        {
            return Contains(value, "开场动画") || Contains(value, "片头动画") ||
                   Contains(value, "OP 动画") || Contains(value, "OP动画");
        }

        private static bool Contains(string value, string expected)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    /// <summary>
    /// Tracks OP movie prepare-phase watchdog state, foreground pause gating,
    /// stale-callback filtering, and single-fire completion semantics.
    /// </summary>
    public sealed class MoviePlaybackSession
    {
        public const float DefaultPrepareTimeoutSeconds = 12f;
        public const float MaxForegroundTickDeltaSeconds = 0.25f;

        private readonly float _prepareTimeoutSeconds;
        private bool _isAppPaused;
        private bool _isFocusLost;

        public MoviePlaybackSession(float prepareTimeoutSeconds = DefaultPrepareTimeoutSeconds)
        {
            _prepareTimeoutSeconds = prepareTimeoutSeconds > 0f
                ? prepareTimeoutSeconds
                : DefaultPrepareTimeoutSeconds;
        }

        public int SessionId { get; private set; }
        public string ActiveUrl { get; private set; } = string.Empty;
        public bool IsActive { get; private set; }
        public bool IsPreparing { get; private set; }
        public bool IsPrepared { get; private set; }
        public float PrepareElapsedSeconds { get; private set; }
        public bool IsBackgroundPaused => _isAppPaused || _isFocusLost;

        public int BeginPrepare(string url)
        {
            SessionId++;
            ActiveUrl = url ?? string.Empty;
            IsActive = true;
            IsPreparing = true;
            IsPrepared = false;
            PrepareElapsedSeconds = 0f;
            return SessionId;
        }

        public void SetAppPaused(bool paused)
        {
            _isAppPaused = paused;
        }

        public void SetFocusLost(bool focusLost)
        {
            _isFocusLost = focusLost;
        }

        public bool TryMarkPrepared(int sessionId, string callbackUrl)
        {
            if (!IsActive || !IsPreparing || sessionId != SessionId ||
                !MatchesActiveUrl(callbackUrl))
            {
                return false;
            }

            IsPreparing = false;
            IsPrepared = true;
            PrepareElapsedSeconds = 0f;
            return true;
        }

        public bool TryMarkStarted(int sessionId, string callbackUrl)
        {
            if (!IsActive || sessionId != SessionId || !MatchesActiveUrl(callbackUrl))
            {
                return false;
            }

            IsPreparing = false;
            IsPrepared = true;
            PrepareElapsedSeconds = 0f;
            return true;
        }

        public bool TryAcceptPlaybackEvent(int sessionId, string callbackUrl)
        {
            return IsActive && sessionId == SessionId && MatchesActiveUrl(callbackUrl);
        }

        public bool TickPrepare(float unscaledDeltaTime)
        {
            if (!IsActive || !IsPreparing || IsBackgroundPaused || unscaledDeltaTime <= 0f)
            {
                return false;
            }

            var clampedDelta = unscaledDeltaTime > MaxForegroundTickDeltaSeconds
                ? MaxForegroundTickDeltaSeconds
                : unscaledDeltaTime;
            PrepareElapsedSeconds += clampedDelta;
            return PrepareElapsedSeconds >= _prepareTimeoutSeconds;
        }

        public bool TryFinish(int sessionId)
        {
            if (!IsActive || sessionId != SessionId)
            {
                return false;
            }

            IsActive = false;
            IsPreparing = false;
            IsPrepared = false;
            PrepareElapsedSeconds = 0f;
            ActiveUrl = string.Empty;
            return true;
        }

        public void Cancel()
        {
            IsActive = false;
            IsPreparing = false;
            IsPrepared = false;
            PrepareElapsedSeconds = 0f;
            ActiveUrl = string.Empty;
        }

        private bool MatchesActiveUrl(string callbackUrl)
        {
            if (string.IsNullOrEmpty(ActiveUrl) || string.IsNullOrEmpty(callbackUrl))
            {
                return true;
            }

            return string.Equals(ActiveUrl, callbackUrl, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static class MoviePlaybackPolicy
    {
        public static float NormalizeBgmVolume(int bgmVolumePercent)
        {
            if (bgmVolumePercent <= 0)
            {
                return 0f;
            }
            if (bgmVolumePercent >= 100)
            {
                return 1f;
            }
            return bgmVolumePercent / 100f;
        }

        public static bool ShouldMuteMovie(float normalizedVolume)
        {
            return normalizedVolume <= 0.0001f;
        }

        public static bool TryResolveDirectAudioControl(
            bool isDirectOutput,
            bool isPrepared,
            ushort audioTrackCount,
            bool canSetDirectAudioVolume,
            int bgmVolumePercent,
            out float volume,
            out bool mute,
            out bool applyVolume)
        {
            volume = 0f;
            mute = false;
            applyVolume = false;
            if (!isDirectOutput || !isPrepared || audioTrackCount == 0)
            {
                return false;
            }

            volume = NormalizeBgmVolume(bgmVolumePercent);
            mute = ShouldMuteMovie(volume);
            applyVolume = canSetDirectAudioVolume;
            return true;
        }
    }
}
