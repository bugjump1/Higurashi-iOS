using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Higurashi.IOS.Buriko;
using Higurashi.IOS.Compatibility;
using Higurashi.IOS.Data;
using Higurashi.IOS.Input;
using Higurashi.IOS.Playback;
using Higurashi.IOS.Persistence;
using Higurashi.IOS.Runtime.Buriko;
using Higurashi.IOS.Runtime.Data;
using Higurashi.IOS.Runtime.Diagnostics;
using Higurashi.IOS.Runtime.Input;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    public sealed partial class HigurashiGameRuntime : MonoBehaviour, INovelTraversalDriver
    {
        private const string SettingsKey = "higurashi-ios-settings-v1";
        private const string HelpSeenKey = "higurashi-ios-help-seen-v1";
        private const string FragmentTutorialSeenKey = "higurashi-ios-ep08-fragment-tutorial-seen-v1";
        private const string OpeningPreferenceKey = "higurashi-ios-opening-preference-v1";
        private const string TipsMenuUnlockedKeyPrefix = "higurashi-ios-tips-menu-unlocked-ep";
        private const string TipsUnlockedChapterKeyPrefix = "higurashi-ios-tips-unlocked-chapter-ep";
        private const string TipsGlobalProgressKeyPrefix = "higurashi-ios-tips-global-progress-ep";
        private const string ChapterJumpUnlockedKeyPrefix = "higurashi-ios-chapter-jump-unlocked-ep";
        private const string BonusContentUnlockedKeyPrefix = "higurashi-ios-bonus-unlocked-ep";
        private const string EpisodeFourRedBoxKey = "higurashi-ios-ep04-redbox-v1";
        private const string EpisodeFourBlueBoxKey = "higurashi-ios-ep04-bluebox-v1";
        private const int SaveFileMagic = 0x31534748; // HGS1
        private const int SaveFileVersion = 1;
        private const int SaveTimelineMagic = 0x314C5448; // HTL1
        private const int PersistedTimelineLimit = 200;
        private const float EpisodeEightCreditsAutoAdvanceDelay = 4f;
        // This is a read-only summary slot in the save/load UI. Every successful
        // save path mirrors its current state here, so Continue and quick load
        // always have one unambiguous latest save to use.
        private const int LatestSaveSlot = 1;
        private static readonly Func<bool> DataPackInstalledProbe =
            () => DataPackImportService.IsInstalled(Application.persistentDataPath);
        private readonly FastTraversalController _fastTraversal = new FastTraversalController(10f);
        private readonly AutoPlaybackController _autoPlayback = new AutoPlaybackController();
        private readonly StartupLifecycleController _startupLifecycle = new StartupLifecycleController();
        private readonly RuntimeSessionOverlayState<RuntimeCheckpoint, SuspendedTimelineState> _session =
            new RuntimeSessionOverlayState<RuntimeCheckpoint, SuspendedTimelineState>();
        private readonly DataPackImportService _dataPack = new DataPackImportService();
        private readonly CheckpointTimeline<RuntimeCheckpoint> _timeline =
            new CheckpointTimeline<RuntimeCheckpoint>(200, preserveFirst: true);
        private readonly List<PresentationLayer> _orderedLayers = new List<PresentationLayer>();
        private TouchInputBehaviour _touchInput;
        private IOSDataPackFilePicker _dataPackFilePicker;
        private DirectoryBurikoScriptRepository _scripts;
        private BurikoRuntime _runtime;
        private UnityBurikoHost _host;
        private HigurashiUserSettings _settings;
        private string _runtimeStatus
        {
            get => _startupLifecycle.RuntimeStatus;
            set => _startupLifecycle.RuntimeStatus = value;
        }
        private int _capturedDialogueSerial
        {
            get => _session.CapturedDialogueSerial;
            set => _session.CapturedDialogueSerial = value;
        }
        private int _dialoguesSinceAutoSave
        {
            get => _session.DialoguesSinceAutoSave;
            set => _session.DialoguesSinceAutoSave = value;
        }
        private float _lastAutoSaveAt;
        private float _nextSaveProgressScanAt;
        private int _suppressInputUntilFrame;
        private bool _settingsVisible;
        private bool _helpVisible;
        private bool _systemMenuVisible;
        private bool _saveLoadVisible;
        private bool _autoMode => _autoPlayback.AutoMode;
        private bool _showHelpWhenGameplayStarts;
        private float _episodeEightCreditsAutoAdvanceAt = -1f;
        private bool _initializationAttempted => _startupLifecycle.InitializationAttempted;
        private bool _initializationFailed => _startupLifecycle.InitializationFailed;
        private bool _reimportPending => _startupLifecycle.ReimportPending;
        private bool _returnTitleSaveFailed;
        private SaveAttemptResult _lastChapterCompletionSaveResult = SaveAttemptResult.Saved;
        private RuntimeCheckpoint _titleCheckpoint
        {
            get => _session.TitleCheckpoint;
            set => _session.TitleCheckpoint = value;
        }
        private RuntimeCheckpoint _tipsLibraryReturnCheckpoint
        {
            get => _session.TipsLibraryReturnCheckpoint;
            set => _session.TipsLibraryReturnCheckpoint = value;
        }
        private SuspendedTimelineState _tipsSuspendedTimeline
        {
            get => _session.TipsSuspendedTimeline;
            set => _session.TipsSuspendedTimeline = value;
        }
        private RuntimeCheckpoint _standaloneTipsTitleCheckpoint
        {
            get => _session.StandaloneTipsTitleCheckpoint;
            set => _session.StandaloneTipsTitleCheckpoint = value;
        }
        private RuntimeCheckpoint _bonusContentReturnCheckpoint
        {
            get => _session.BonusContentReturnCheckpoint;
            set => _session.BonusContentReturnCheckpoint = value;
        }
        private RuntimeCheckpoint _storyChoiceCheckpoint
        {
            get => _session.StoryChoiceCheckpoint;
            set => _session.StoryChoiceCheckpoint = value;
        }
        private int _tipsLibraryReturnCallDepth
        {
            get => _session.TipsLibraryReturnCallDepth;
            set => _session.TipsLibraryReturnCallDepth = value;
        }
        private int _bonusContentReturnCallDepth
        {
            get => _session.BonusContentReturnCallDepth;
            set => _session.BonusContentReturnCallDepth = value;
        }
        private int _timelineChapterNumber
        {
            get => _session.TimelineChapterNumber;
            set => _session.TimelineChapterNumber = value;
        }
        private TimelineScope _timelineScope
        {
            get => _session.TimelineScope;
            set => _session.TimelineScope = value;
        }
        private readonly BadEndingTrackingState _badEndingState = new BadEndingTrackingState();
        private bool _badEndingDecisionVisible => _badEndingState.BadEndingDecisionVisible;
        private string _lastStoryChoiceRefusalKey
        {
            get => _session.LastStoryChoiceRefusalKey;
            set => _session.LastStoryChoiceRefusalKey = value;
        }
        private int _activeFragmentId
        {
            get => _session.ActiveFragmentId;
            set => _session.ActiveFragmentId = value;
        }
        private int _fragmentSessionId
        {
            get => _session.FragmentSessionId;
            set => _session.FragmentSessionId = value;
        }
        private int _tipSessionId
        {
            get => _session.TipSessionId;
            set => _session.TipSessionId = value;
        }
        private bool _pendingFragment50ContinuationAutoSave
        {
            get => _session.PendingFragment50ContinuationAutoSave;
            set => _session.PendingFragment50ContinuationAutoSave = value;
        }
        private int _cachedPersistedGlobalTipsProgress = -1;
        private int _lastPersistedRedBox = int.MinValue;
        private int _lastPersistedBlueBox = int.MinValue;
        private bool _fragment51ContinuationNoticeVisible;
        private Vector2 _historyScroll;
        private bool _historyAutoScrollPending;
        private GUIStyle _dialogueStyle;
        private GUIStyle _speakerStyle;
        private GUIStyle _creditsTitleStyle;
        private GUIStyle _statusStyle;

        private string TipsMenuUnlockedKey => TipsMenuUnlockedKeyPrefix +
            HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00");

        private string TipsMenuUnlockMarkerPath => Path.Combine(Application.persistentDataPath,
            "tips-menu-unlocked-ep" + HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00") + ".flag");

        private string BonusContentUnlockedKey => BonusContentUnlockedKeyPrefix +
            HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00");

        private string BonusContentUnlockMarkerPath => Path.Combine(Application.persistentDataPath,
            "bonus-unlocked-ep" + HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00") + ".flag");

        private string BonusContentName =>
            HigurashiActiveChapter.Profile.EpisodeNumber <= 4 ? "慰劳茶会" : "工作室闲谈";

        private string BonusContentScript =>
            HigurashiActiveChapter.Profile.EpisodeNumber <= 4
                ? "omake_" + HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00")
                : "staffroom";

        private bool IsBonusContentUnlocked
        {
            get
            {
                if (File.Exists(BonusContentUnlockMarkerPath))
                {
                    return true;
                }

                // LiveContainer may keep PlayerPrefs after Documents has been
                // cleared. Only migrate the old preference when a real save is
                // also present, matching the TIPS unlock migration policy.
                var saveDirectory = Path.Combine(Application.persistentDataPath, "Saves");
                if (PlayerPrefs.GetInt(BonusContentUnlockedKey, 0) != 0 &&
                    Directory.Exists(saveDirectory) &&
                    Directory.GetFiles(saveDirectory, "slot-*.hgs").Length > 0)
                {
                    try
                    {
                        File.WriteAllText(BonusContentUnlockMarkerPath, "unlocked");
                    }
                    catch
                    {
                        // The preference remains usable for this session.
                    }
                    return true;
                }
                return false;
            }
        }

        private bool IsTipsMenuUnlocked
        {
            get
            {
                if (File.Exists(TipsMenuUnlockMarkerPath))
                {
                    return true;
                }

                // LiveContainer can retain PlayerPrefs even when an app is
                // reinstalled. Only migrate the old preference when this app
                // also has a real save file; a clean installation stays locked.
                var saveDirectory = Path.Combine(Application.persistentDataPath, "Saves");
                if (PlayerPrefs.GetInt(TipsMenuUnlockedKey, 0) != 0 &&
                    Directory.Exists(saveDirectory) &&
                    Directory.GetFiles(saveDirectory, "slot-*.hgs").Length > 0)
                {
                    UnlockTipsMenu();
                    return true;
                }
                return false;
            }
        }

        private string ChapterJumpUnlockedKey => ChapterJumpUnlockedKeyPrefix +
            HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00");

        private string TipsUnlockedChapterKey => TipsUnlockedChapterKeyPrefix +
            HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00");

        private string TipsGlobalProgressKey => TipsGlobalProgressKeyPrefix +
            HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00");

        private string TipsGlobalProgressPath => Path.Combine(Application.persistentDataPath,
            "tips-global-progress-ep" + HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00") + ".txt");

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            ApplyLandscapeOrientation();
            EnsureEffectMaterials();
            HigurashiDiagnosticLog.Initialize(Application.persistentDataPath);
            _settings = LoadSettings();
            _touchInput = gameObject.AddComponent<TouchInputBehaviour>();
            _dataPackFilePicker = gameObject.AddComponent<IOSDataPackFilePicker>();
            _touchInput.ActionRaised += HandleInput;
            _touchInput.UiHitTest = UiConsumesPoint;
            _fastTraversal.ModeChanged += mode =>
            {
                if (_touchInput != null)
                {
                    if (mode == FastTraversalMode.Normal)
                    {
                        _touchInput.NotifyFastTraversalStopped();
                    }
                    else
                    {
                        _touchInput.FastTraversalActive = true;
                    }
                }
                if (_runtime != null && !_initializationFailed)
                {
                    _runtimeStatus = "Traversal: " + mode;
                }
            };
            HigurashiDiagnosticLog.Info("App", BuildDiagnosticState("Awake"));

            RecoverInterruptedSaveFiles();
            var installState = DataPackImportService.InspectInstall(Application.persistentDataPath);
            if (installState == DataPackInstallState.Ready)
            {
                InitializeRuntime();
            }
            else if (installState == DataPackInstallState.Incomplete)
            {
                // The manifest exists but the VM cannot start from this install.
                // Saves, settings and unlocks are untouched; re-importing swaps
                // the install atomically after full verification.
                HigurashiDiagnosticLog.Warning("Runtime",
                    "Installed data is incomplete (startup script missing); offering re-import.");
                _dataPack.SetWaitingStatus(
                    "导入失败：已安装的数据包不完整或已损坏，请重新选择并导入数据包。");
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            _autoPlayback.SetApplicationFocus(hasFocus);
            if (hasFocus)
            {
                ApplyLandscapeOrientation();
            }
        }

        private static void ApplyLandscapeOrientation()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            // AutoRotation can still hand control back to newer iPadOS versions.
            // Select only a physical landscape side ourselves. Portrait sensor
            // states are ignored, while turning the device by 180 degrees still
            // switches cleanly between the two landscape orientations.
            var desired = Screen.orientation == ScreenOrientation.LandscapeRight
                ? ScreenOrientation.LandscapeRight
                : ScreenOrientation.LandscapeLeft;
            if (UnityEngine.Input.deviceOrientation == UnityEngine.DeviceOrientation.LandscapeLeft)
            {
                desired = ScreenOrientation.LandscapeLeft;
            }
            else if (UnityEngine.Input.deviceOrientation == UnityEngine.DeviceOrientation.LandscapeRight)
            {
                desired = ScreenOrientation.LandscapeRight;
            }
            if (Screen.orientation != desired)
            {
                Screen.orientation = desired;
            }
        }
        private void OnDestroy()
        {
            _skin?.Dispose();
            if (_touchInput != null)
            {
                _touchInput.ActionRaised -= HandleInput;
            }
            if (_host != null)
            {
                _host.MovieFinished -= HandleMovieFinished;
            }
            SaveOpeningPreference();
            HigurashiDiagnosticLog.Shutdown();
        }

        private void Update()
        {
            ApplyLandscapeOrientation();
            PollReimportAfterFailedStart();
            if (_startupLifecycle.ShouldInitializeOnUpdate(
                    _runtime != null,
                    _dataPack.IsRunning,
                    _dataPack.LastImportSucceeded,
                    DataPackInstalledProbe))
            {
                InitializeRuntime();
            }

            if (_host != null && _host.HistoryVisible && !_host.GameplayUiVisible)
            {
                // Defensive self-heal: History overlay is only drawn when
                // GameplayUiVisible is true. Never allow an invisible History
                // flag to stall timed waits, animations, or touch input.
                _host.HistoryVisible = false;
                _historyAutoScrollPending = false;
            }
            var gameplayPausedByOverlay = IsModalVisible || (_host != null && _host.HistoryVisible);
            if (!gameplayPausedByOverlay &&
                _runtime != null && _runtime.BlockReason == BurikoBlockReason.WaitForTime)
            {
                _runtime.AdvanceTime(Mathf.CeilToInt(Time.unscaledDeltaTime * 1000f));
                if (_runtime.BlockReason == BurikoBlockReason.None)
                {
                    if (!DriveRuntime(false))
                    {
                        return;
                    }
                }
            }

            if (!gameplayPausedByOverlay &&
                _runtime != null && _host != null &&
                _runtime.BlockReason == BurikoBlockReason.Host &&
                _host.ConsumeCompletedBlockingAnimation())
            {
                _runtime.ResumeInput();
                if (!DriveRuntime(false))
                {
                    return;
                }
            }

            if (!gameplayPausedByOverlay)
            {
                UpdateEpisodeEightCreditsAutoAdvance();
            }

            StopFastTraversalIfBoundaryBlocked();
            SyncTouchInputTraversalState();
            if (_runtime != null && _host != null &&
                ScriptInputValidityPolicy.ShouldStopActiveFastForward(
                    _fastTraversal.Mode, _runtime.CanSkip, _host.EndrollVisible))
            {
                _autoPlayback.StopFastTraversal(_fastTraversal);
                SyncTouchInputTraversalState();
            }
            UpdateHistoryTouchScroll();
            _fastTraversal.Tick(Time.unscaledDeltaTime, this);
            UpdateEndrollMode();
            StopFastTraversalIfBoundaryBlocked();
            SyncTouchInputTraversalState();
            if (_showHelpWhenGameplayStarts && _host != null && _host.GameplayUiVisible &&
                _host.SavingEnabled && _host.InterfaceEnabled &&
                _runtime != null && _runtime.BlockReason == BurikoBlockReason.WaitForInput &&
                !IsModalVisible)
            {
                _showHelpWhenGameplayStarts = false;
                _helpVisible = true;
            }
            var canAutoAdvance = _runtime != null && _host != null &&
                !IsModalVisible &&
                !_host.TitleVisible && !_host.CreditsVisible && !_host.ChoiceVisible &&
                !_host.HistoryVisible && !_host.MovieVisible &&
                !_host.ChapterPreviewVisible &&
                !_host.FragmentChapterVisible && !_host.FragmentListVisible &&
                !_host.TipsChapterVisible && !_host.TipsListVisible &&
                _runtime.BlockReason == BurikoBlockReason.WaitForInput;
            var normalizedAutoSpeed = Mathf.Clamp01(_settings.autoSpeed / 100f);
            var readingDelay = Mathf.Lerp(6f, 1.2f, normalizedAutoSpeed);
            if (_autoPlayback.TryEvaluateAdvance(
                    canAutoAdvance,
                    _fastTraversal,
                    _host == null ? 0 : _host.DialogueSerial,
                    _host != null && _host.IsDialogueRevealComplete,
                    _host != null && _host.IsVoicePlaying,
                    Time.unscaledTime,
                    readingDelay,
                    0.7f))
            {
                StepForward();
            }

            UpdateChapterJumpUnlockProgress();
            UpdateBonusContentUnlockProgress();
            PersistGlobalTipsProgressFromMemoryIfAdvanced();
            PersistEpisodeFourBoxFlagsIfChanged();
            CaptureStoryChoiceCheckpointIfNeeded();
            UpdateBadEndingDecision();
            if (_host != null && _host.TitleVisible &&
                Time.unscaledTime >= _nextSaveProgressScanAt)
            {
                _nextSaveProgressScanAt = Time.unscaledTime + 2f;
                RefreshUnlockProgressFromSaves();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            _autoPlayback.SetApplicationPaused(paused);
            if (paused)
            {
                _autoPlayback.StopFastTraversal(_fastTraversal);
                MaybeAutoSave(true);
                SaveSettings();
                SaveOpeningPreference();
            }
        }

        private void BeginDataPackSelection()
        {
            if (_dataPack.IsRunning ||
                (_dataPackFilePicker != null && _dataPackFilePicker.IsPresenting))
            {
                return;
            }

            _dataPack.SetWaitingStatus("请在 iOS“文件”中选择本章数据包…");
            if (_initializationFailed)
            {
                // Recovery path: the previous install could not start. Show the
                // import progress instead of the stale failure and wait for a
                // fully verified replacement before trying to start again.
                _startupLifecycle.OnReimportSelectionStarted();
                _dataPack.ResetImportResult();
            }
            _dataPackFilePicker.Pick(
                DataPackImportService.GetIncomingPackPath(Application.persistentDataPath),
                selectedPath =>
                {
                    _dataPack.SetWaitingStatus("已选择数据包，准备校验…");
                    _dataPack.BeginSelectedImport(Application.persistentDataPath, selectedPath);
                },
                message => _dataPack.SetWaitingStatus(message));
        }

        private void InitializeRuntime()
        {
            // Clear any transient checkpoints or session cursors before building
            // a new VM/Host so a re-imported pack can never resume stale TIPS,
            // bonus, choice, bad-ending, or fragment state. Disk saves, settings,
            // PlayerPrefs, and permanent unlocks are untouched.
            ResetTransientSessionState();
            _startupLifecycle.BeginInitialization();
            try
            {
                BurikoOperationCatalog.ConfigureForEpisode(HigurashiActiveChapter.Profile.EpisodeNumber);
                var installRoot = DataPackImportService.GetInstallPath(Application.persistentDataPath);
                var streamingAssets = Path.Combine(installRoot, "StreamingAssets");
                var repository = new DirectoryBurikoScriptRepository(
                    Path.Combine(streamingAssets, "CompiledChineseScripts"),
                    Path.Combine(streamingAssets, "CompiledUpdateScripts"),
                    Path.Combine(streamingAssets, "CompiledScripts"));
                _scripts = repository;

                _host = gameObject.AddComponent<UnityBurikoHost>();
                _host.Initialize(installRoot, _settings);
                _host.MovieFinished += HandleMovieFinished;
                _runtime = new BurikoRuntime(repository, _host);
                _runtime.Start("init");
                var openingPreference = PlayerPrefs.GetInt(OpeningPreferenceKey, 0);
                if (openingPreference > 0)
                {
                    _runtime.Memory.SetGlobalFlag("GVideoOpening", openingPreference);
                }
                RestorePersistedEpisodeFourBoxFlags();
                SyncGlobalTipsProgressWithMemory();
                if (!DriveRuntime(false) || _runtime == null || _host == null)
                {
                    // DriveRuntime already abandoned startup and recorded the
                    // root-cause VM fault; exit cleanly without dereferencing.
                    return;
                }

                if (_runtime.BlockReason == BurikoBlockReason.Faulted)
                {
                    AbandonFailedInitialization(FormatRuntimeFault());
                    return;
                }

                _host.ApplySettings(_runtime.Memory);
                _capturedDialogueSerial = _host.DialogueSerial;
                _lastAutoSaveAt = Time.unscaledTime;
                RefreshUnlockProgressFromSaves();
                _startupLifecycle.MarkReady();
                HigurashiDiagnosticLog.Info("Runtime", BuildDiagnosticState("Initialized"));
            }
            catch (Exception exception)
            {
                AbandonFailedInitialization("Runtime initialization failed: " + exception);
            }
        }

        /// <summary>
        /// Centralized, idempotent reset of all transient per-session state
        /// (return checkpoints, suspended TIPS timeline, story choice &amp; bad-ending
        /// tracking, fragment cursors, dialogue/auto-save counters, and UI modals).
        /// Never touches disk saves, PlayerPrefs, user settings, OP preference,
        /// or permanent unlock records.
        /// </summary>
        private void ResetTransientSessionState()
        {
            _autoPlayback.StopAll(_fastTraversal);
            if (_touchInput != null)
            {
                _touchInput.NotifyFastTraversalStopped();
            }
            _session.ResetAll();
            _timeline.Clear();
            _badEndingState.ResetAll();
            _tipsChapterAutoSaveTracker.ResetForNewStoryLifecycle();
            _lastChapterCompletionSaveResult = SaveAttemptResult.Saved;
            _lastAutoSaveAt = 0f;
            _nextSaveProgressScanAt = 0f;
            _suppressInputUntilFrame = 0;
            _showHelpWhenGameplayStarts = false;
            _episodeEightCreditsAutoAdvanceAt = -1f;
            _orderedLayers.Clear();
            _cachedPersistedGlobalTipsProgress = -1;
            _lastPersistedRedBox = int.MinValue;
            _lastPersistedBlueBox = int.MinValue;
            _historyScroll = Vector2.zero;
            _historyAutoScrollPending = false;
            _chapterJumpSections.Clear();
            _chapterJumpScroll = Vector2.zero;
            _messageTop = 0f;
            _defaultAdvFilter = null;
            _fragmentOverviewBackdrop = null;
            _portCreditTapCount = 0;
            _portCreditTapDeadline = 0f;
            CloseAllModals();
        }

        /// <summary>
        /// Tears down everything a failed start or runtime fault created (host
        /// component, audio sources, event subscription, VM, and all transient
        /// session checkpoints) so a later re-import starts from a clean slate
        /// without duplicating components or resuming stale session state.
        /// Preserves the initial fault status if called again after teardown.
        /// </summary>
        private void AbandonFailedInitialization(string status)
        {
            var hadLiveObjects = _runtime != null || _host != null;
            if (!_startupLifecycle.TryRecordAbandonment(status, hadLiveObjects))
            {
                return;
            }

            HigurashiDiagnosticLog.Warning("Runtime", _runtimeStatus);
            _creditsSeriesLogo = null;
            _creditsChapterTitle = null;
            if (_host != null)
            {
                _host.MovieFinished -= HandleMovieFinished;
                _host.enabled = false;
                try
                {
                    _host.Shutdown();
                }
                catch (Exception exception)
                {
                    HigurashiDiagnosticLog.Warning("Runtime",
                        "Host shutdown after failed start threw: " + exception.Message);
                }
                Destroy(_host);
                _host = null;
            }
            _runtime = null;
            _scripts = null;
            ResetTransientSessionState();
        }

        private void PollReimportAfterFailedStart()
        {
            _startupLifecycle.TryConsumeCompletedReimport(
                _dataPack.IsRunning, _dataPack.LastImportSucceeded);
        }

        private bool CanStopGameplayFastTraversal()
        {
            return _runtime != null && _host != null &&
                !IsModalVisible &&
                !_host.TitleVisible && !_host.ChoiceVisible && !_host.HistoryVisible &&
                !_host.MovieVisible && !_host.CreditsVisible && !_host.ChapterPreviewVisible &&
                !_host.TipsChapterVisible && !_host.TipsListVisible &&
                !_host.FragmentChapterVisible && !_host.FragmentListVisible;
        }

        private bool CanContinueFastTraversal()
        {
            return CanStopGameplayFastTraversal() &&
                _runtime.BlockReason != BurikoBlockReason.Completed &&
                _runtime.BlockReason != BurikoBlockReason.Faulted;
        }

        private void StopFastTraversalIfBoundaryBlocked()
        {
            if (_fastTraversal.IsActive &&
                ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
                    _fastTraversal.Mode,
                    _runtime == null ? BurikoBlockReason.Faulted : _runtime.BlockReason,
                    CanStopGameplayFastTraversal()))
            {
                _autoPlayback.StopAll(_fastTraversal);
                SyncTouchInputTraversalState();
            }
        }

        private void SyncTouchInputTraversalState()
        {
            if (_touchInput == null)
            {
                return;
            }

            _touchInput.FastTraversalActive = _fastTraversal.IsActive;
            _touchInput.CanInterceptUiForFastStop = CanStopGameplayFastTraversal();
        }

        private void HandleInput(NovelInputAction action)
        {
            if (_runtime == null || _host == null)
            {
                return;
            }

            var inputSuppressed = Time.frameCount <= _suppressInputUntilFrame;
            if (inputSuppressed &&
                !ScriptInputValidityPolicy.ShouldBypassInputSuppression(
                    action,
                    _fastTraversal.IsActive,
                    CanStopGameplayFastTraversal()))
            {
                return;
            }
            HigurashiDiagnosticLog.Info("Input", action + " " + RuntimeLocation());

            if (_host.MovieVisible)
            {
                if (action == NovelInputAction.Advance ||
                    action == NovelInputAction.StopFastTraversal)
                {
                    _fastTraversal.Stop();
                    _host.CompleteMovie();
                }
                return;
            }

            if (_host.CreditsVisible)
            {
                if (action == NovelInputAction.Advance)
                {
                    CompleteCreditsAndResume();
                }
                return;
            }

            if (_host.EndrollVisible)
            {
                if (action == NovelInputAction.Advance)
                {
                    _autoPlayback.DisableAutoMode();
                    StepForward();
                }
                else if (action == NovelInputAction.StartFastForward)
                {
                    _autoPlayback.StartFastForward(_fastTraversal);
                }
                else if (action == NovelInputAction.StopFastTraversal)
                {
                    _autoPlayback.StopFastTraversal(_fastTraversal);
                }
                return;
            }

            if (_host.TitleVisible || _host.ChapterPreviewVisible ||
                _host.FragmentChapterVisible || _host.FragmentListVisible ||
                _host.TipsChapterVisible || _host.TipsListVisible ||
                _host.HistoryVisible || IsModalVisible || _host.ChoiceVisible)
            {
                return;
            }

            if (!ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
                    action, _runtime.BlockReason, _runtime.CanInput, _runtime.CanSkip))
            {
                HigurashiDiagnosticLog.Info("Input",
                    "Blocked action=" + action + " canInput=" + _runtime.CanInput +
                    " canSkip=" + _runtime.CanSkip + " " + RuntimeLocation());
                return;
            }

            switch (action)
            {
                case NovelInputAction.StartFastForward:
                    _autoPlayback.StartFastForward(_fastTraversal);
                    _host.StopVoices();
                    _host.HistoryVisible = false;
                    break;
                case NovelInputAction.StartFastRewind:
                    _autoPlayback.StartFastRewind(_fastTraversal);
                    _host.StopVoices();
                    _host.HistoryVisible = false;
                    break;
                case NovelInputAction.StopFastTraversal:
                    _autoPlayback.StopFastTraversal(_fastTraversal);
                    if (_runtime.BlockReason == BurikoBlockReason.WaitForInput)
                    {
                        _host.ReplayRestoredVoice(_runtime.Memory);
                    }
                    break;
                case NovelInputAction.Advance:
                    _autoPlayback.DisableAutoMode();
                    if (_host.HistoryVisible)
                    {
                        _host.HistoryVisible = false;
                    }
                    else
                    {
                        if (!_host.IsDialogueRevealComplete &&
                            _runtime.BlockReason == BurikoBlockReason.WaitForInput)
                        {
                            _host.CompleteDialogueReveal();
                        }
                        else
                        {
                            StepForward();
                        }
                    }
                    break;
                case NovelInputAction.PreviousTextBox:
                    _autoPlayback.StopAll(_fastTraversal);
                    StepBackwardToPreviousTextBox();
                    break;
                case NovelInputAction.OpenHistory:
                    if (!_host.GameplayUiVisible)
                    {
                        return;
                    }
                    _autoPlayback.StopAll(_fastTraversal);
                    _host.HistoryVisible = true;
                    _historyAutoScrollPending = true;
                    break;
                case NovelInputAction.ToggleTextWindow:
                    _autoPlayback.StopFastTraversal(_fastTraversal);
                    _host.ToggleWindow();
                    break;
            }
        }

        private void UpdateEndrollMode()
        {
            if (_runtime == null || _host == null)
            {
                return;
            }

            var script = _runtime.CurrentScriptName ?? string.Empty;
            var isEndroll = EndrollAndFlowTransitionPolicy.IsEndrollScript(script);
            if (isEndroll && !_host.EndrollVisible &&
                HigurashiActiveChapter.Profile.EpisodeNumber == 6)
            {
                // A generated save may enter the normal staff roll directly,
                // bypassing flow's final flag writes. The real EP06 ending
                // reaches this script only after the normal route, so mirror
                // those writes here without treating bad-end scripts as clear.
                _runtime.Memory.SetGlobalFlag("GFlag_GameClear", 1);
                _runtime.Memory.SetGlobalFlag("GHighestChapter", 26);
                _runtime.Memory.SetGlobalFlag("GTotalTips", 38);
            }
            _host.SetEndrollMode(isEndroll);
        }

        private void UpdateEpisodeEightCreditsAutoAdvance()
        {
            if (_runtime == null || _host == null || !_host.CreditsVisible ||
                HigurashiActiveChapter.Profile.EpisodeNumber != 8)
            {
                _episodeEightCreditsAutoAdvanceAt = -1f;
                return;
            }

            if (_episodeEightCreditsAutoAdvanceAt < 0f)
            {
                _episodeEightCreditsAutoAdvanceAt =
                    Time.unscaledTime + EpisodeEightCreditsAutoAdvanceDelay;
                return;
            }

            if (Time.unscaledTime < _episodeEightCreditsAutoAdvanceAt)
            {
                return;
            }

            _episodeEightCreditsAutoAdvanceAt = -1f;
            CompleteCreditsAndResume();
        }

        private bool CompleteCreditsAndResume()
        {
            if (_runtime == null || _host == null || !_host.CompleteCredits())
            {
                return false;
            }

            if (_activeFragmentId > 0)
            {
                AutoSaveFragmentProgress("fragment-credits-complete-" + _activeFragmentId);
            }
            _runtime.ResumeInput();
            _suppressInputUntilFrame = Time.frameCount + 2;
            return DriveRuntime(false);
        }

        private void UpdateHistoryTouchScroll()
        {
            if (_host == null || !_host.HistoryVisible || UnityEngine.Input.touchCount != 1)
            {
                return;
            }

            var touch = UnityEngine.Input.GetTouch(0);
            if (touch.phase == UnityEngine.TouchPhase.Moved)
            {
                _historyScroll.y = Mathf.Max(0f, _historyScroll.y + touch.deltaPosition.y);
            }
        }

        public bool StepForward()
        {
            if (_runtime == null || _host == null ||
                _runtime.BlockReason == BurikoBlockReason.Faulted ||
                IsModalVisible || _host.HistoryVisible ||
                _host.TitleVisible || _host.ChoiceVisible ||
                _host.CreditsVisible || _host.ChapterPreviewVisible ||
                _host.FragmentChapterVisible || _host.FragmentListVisible ||
                _host.TipsChapterVisible || _host.TipsListVisible)
            {
                _autoPlayback.StopAll(_fastTraversal);
                return false;
            }

            if (_host.MovieVisible)
            {
                _autoPlayback.StopAll(_fastTraversal);
                return false;
            }

            var isFastForwardStep = _fastTraversal.Mode == FastTraversalMode.Forward;
            if (isFastForwardStep)
            {
                if (!ScriptInputValidityPolicy.CanSkip(_runtime.CanSkip, _host.EndrollVisible))
                {
                    _autoPlayback.StopFastTraversal(_fastTraversal);
                    return false;
                }
            }
            else if (!ScriptInputValidityPolicy.CanManualAdvance(
                         _runtime.BlockReason, _runtime.CanInput, _host.EndrollVisible))
            {
                return false;
            }

            if (_timeline.CanMoveNext)
            {
                // Continue from the restored interpreter state. Replaying future
                // snapshots skips the scene script's pans/fades and restarts BGM.
                _timeline.DiscardFuture();
                HigurashiDiagnosticLog.Info("Timeline",
                    "Discarded future checkpoints before script replay " + RuntimeLocation());
            }

            if (!_fastTraversal.IsActive &&
                _runtime.BlockReason == BurikoBlockReason.WaitForInput &&
                !_host.IsDialogueRevealComplete)
            {
                _host.CompleteDialogueReveal();
                return true;
            }

            _host.StopVoices();
            var skippedTimedWait = _runtime.BlockReason == BurikoBlockReason.WaitForTime;

            var skipTimedWaits = isFastForwardStep &&
                                 ScriptInputValidityPolicy.CanSkip(_runtime.CanSkip, _host.EndrollVisible);
            if (_runtime.BlockReason == BurikoBlockReason.Host && _host.SkipBlockingAnimation())
            {
                _runtime.ResumeInput();
                if (!DriveRuntime(skipTimedWaits))
                {
                    return false;
                }
                CaptureDialogueCheckpoint();
                if (!CanContinueFastTraversal())
                {
                    StopFastTraversalIfBoundaryBlocked();
                    return false;
                }
                return true;
            }

            if (_runtime.BlockReason == BurikoBlockReason.WaitForInput ||
                _runtime.BlockReason == BurikoBlockReason.Host)
            {
                _runtime.ResumeInput();
            }
            else if (_runtime.BlockReason == BurikoBlockReason.WaitForTime)
            {
                _runtime.AdvanceTime(int.MaxValue);
            }

            var previousSerial = _host.DialogueSerial;
            if (!DriveRuntime(skipTimedWaits) || _runtime == null || _host == null)
            {
                return false;
            }
            CaptureDialogueCheckpoint();
            if (!CanContinueFastTraversal())
            {
                StopFastTraversalIfBoundaryBlocked();
                return false;
            }
            var advanced = _host.DialogueSerial != previousSerial ||
                           _runtime.BlockReason == BurikoBlockReason.Completed || skippedTimedWait;
            if (!advanced && _fastTraversal.IsActive &&
                _runtime.BlockReason != BurikoBlockReason.Completed &&
                _runtime.BlockReason != BurikoBlockReason.Faulted &&
                CanStopGameplayFastTraversal())
            {
                // Voice-bearing lines can contain an intermediate non-dialogue boundary.
                // Keep traversal alive and retry on the next rendered frame instead of
                // treating that transient boundary as the end of fast traversal.
                // Host-blocked menus (fragment browser, TIPS screens) are excluded:
                // each retry would ResumeInput past them, re-run the flow loop,
                // redraw the scene transition and reset the selection every tick,
                // which showed up as the flickering EP08 fragment list after a
                // fast-forwarded fragment finished.
                return true;
            }
            return advanced;
        }

        public bool StepBackward()
        {
            if (_host == null || IsModalVisible || _host.HistoryVisible ||
                _host.TitleVisible || _host.CreditsVisible || _host.MovieVisible)
            {
                _autoPlayback.StopAll(_fastTraversal);
                return false;
            }

            if (!TryMovePreviousInCurrentChapter(out var checkpoint))
            {
                return false;
            }

            _autoPlayback.DisableAutoMode();
            _host.StopVoices();
            RestoreCheckpoint(checkpoint);
            _badEndingState.OnRewindRestored(
                _runtime == null ? string.Empty : _runtime.CurrentScriptName,
                _runtime == null ? -1 : _runtime.CurrentLine,
                _host.ChoiceVisible,
                _storyChoiceCheckpoint != null);
            return true;
        }

        private bool StepBackwardToPreviousTextBox()
        {
            if (!TryMovePreviousInCurrentChapter(out var checkpoint))
            {
                return false;
            }

            // WaitForInput continuation checkpoints are the first half of a
            // text box which will later receive another line. A one-finger
            // rewind targets the previous completed text box instead.
            while (checkpoint.AppendNext &&
                   TryMovePreviousInCurrentChapter(out var previous))
            {
                checkpoint = previous;
            }

            _host.StopVoices();
            RestoreCheckpoint(checkpoint);
            _badEndingState.OnRewindRestored(
                _runtime == null ? string.Empty : _runtime.CurrentScriptName,
                _runtime == null ? -1 : _runtime.CurrentLine,
                _host.ChoiceVisible,
                _storyChoiceCheckpoint != null);
            _host.CompleteDialogueReveal();
            _host.ReplayRestoredVoice(_runtime.Memory);
            return true;
        }

        private bool TryMovePreviousInCurrentChapter(out RuntimeCheckpoint checkpoint)
        {
            checkpoint = null;
            if (_runtime == null || !_timeline.TryMovePrevious(out var previous))
            {
                return false;
            }

            var currentScope = ResolveCurrentTimelineScope();
            if (previous == null ||
                !TimelineIsolationPolicy.CanRewindTo(currentScope, previous.Scope))
            {
                // Put the cursor back where it was. The presentation/runtime was
                // never restored, so this is only a timeline cursor correction.
                _timeline.TryMoveNext(out _);
                return false;
            }

            checkpoint = previous;
            return true;
        }

        private bool DriveRuntime(bool skipTimedWaits)
        {
            if (_runtime == null || _host == null)
            {
                return false;
            }

            for (var boundaryCount = 0; boundaryCount < 1000; boundaryCount++)
            {
                var completedFragmentId = -1;
                if (_runtime.BlockReason == BurikoBlockReason.None)
                {
                    _runtime.RunUntilBlocked();
                    UpdateEndrollMode();
                }

                if (ScriptInputValidityPolicy.ShouldStopActiveFastForward(
                        _fastTraversal.Mode, _runtime.CanSkip, _host.EndrollVisible))
                {
                    _autoPlayback.StopFastTraversal(_fastTraversal);
                    skipTimedWaits = false;
                }

                if (_runtime.BlockReason == BurikoBlockReason.Faulted)
                {
                    var fault = FormatRuntimeFault();
                    _fastTraversal.Stop();
                    if (_titleCheckpoint == null)
                    {
                        AbandonFailedInitialization(fault);
                        return false;
                    }
                    _runtimeStatus = fault;
                    return true;
                }

                if (TryRestoreTipsLibraryBeforeFlowTransition())
                {
                    StopFastTraversalIfBoundaryBlocked();
                    return true;
                }

                if (TryRedirectUnexpectedChapterPreviewToTitle())
                {
                    continue;
                }

                if (ClampEndrollWaitIfNeeded())
                {
                    continue;
                }

                if (TryContinueEpisodeEightStoryAfterFragment50())
                {
                    continue;
                }

                if (_activeFragmentId > 0 && _host.FragmentListVisible)
                {
                    completedFragmentId = _activeFragmentId;
                    _activeFragmentId = -1;
                    ClearTimelineForBoundary();
                    if (completedFragmentId == 51 &&
                        _runtime.Memory.GetLocalFlag("LFragment51NoticeShown") == 0)
                    {
                        _runtime.Memory.SetLocalFlag("LFragment51NoticeShown", 1);
                        _fragment51ContinuationNoticeVisible = true;
                        HigurashiDiagnosticLog.Info("Fragment",
                            "Fragment 51 returned to list; continuation notice shown " +
                            RuntimeLocation());
                    }
                    if (_runtime.Memory.GetLocalFlag(
                            HigurashiFragmentCatalog.FragmentReadFlag(completedFragmentId)) != 0)
                    {
                        AutoSaveFragmentProgress("fragment-complete-" + completedFragmentId);
                    }
                }

                if ((_host.FragmentChapterVisible || _host.FragmentListVisible) &&
                    _timeline.Count > 0 &&
                    _timelineScope.Kind != TimelineScopeKind.NonRewindable)
                {
                    ClearTimelineForBoundary();
                }

                if ((_pendingFragment50ContinuationAutoSave &&
                     string.Equals(_runtime.CurrentScriptName, "_mats_009",
                         StringComparison.OrdinalIgnoreCase)) ||
                    EpisodeEightFragmentContinuationPolicy.HasReachedStoryContinuation(
                        HigurashiActiveChapter.Profile.EpisodeNumber,
                        _activeFragmentId,
                        _runtime.Memory.GetLocalFlag("LFragmentLoop"),
                        _runtime.CurrentScriptName))
                {
                    _pendingFragment50ContinuationAutoSave = false;
                    _activeFragmentId = -1;
                    if (_timelineScope.Kind == TimelineScopeKind.FragmentReading)
                    {
                        ClearTimelineForBoundary();
                    }
                    AutoSaveFragmentProgress("fragment-complete-50-story-continuation");
                    HigurashiDiagnosticLog.Info("Fragment",
                        "Fragment 50 continued into _mats_009 " + RuntimeLocation());
                }

                if (TryRecoverEpisodeEightFragmentContinuation())
                {
                    continue;
                }

                if (_host.TitleVisible)
                {
                    _activeFragmentId = -1;
                    _pendingFragment50ContinuationAutoSave = false;
                }

                if (_session.ShouldRestoreTipsLibrary(
                        _runtime.CallDepth,
                        _tipsLibraryReturnCheckpoint != null && _host.ConsumeTipReturnRequest(),
                        _host.TitleVisible,
                        _host.ChapterPreviewVisible,
                        _runtime.BlockReason == BurikoBlockReason.Completed))
                {
                    RestoreTipsLibraryReturnState();
                    StopFastTraversalIfBoundaryBlocked();
                    return true;
                }

                if (_session.ShouldRestoreBonusContent(
                        _runtime.CallDepth,
                        _host.TitleVisible,
                        _runtime.BlockReason == BurikoBlockReason.Completed))
                {
                    RestoreCheckpoint(_bonusContentReturnCheckpoint);
                    _bonusContentReturnCheckpoint = null;
                    _bonusContentReturnCallDepth = 0;
                    ClearTimelineForBoundary();
                    CloseAllModals();
                    _extrasVisible = true;
                    StopFastTraversalIfBoundaryBlocked();
                    SuppressInput();
                    HigurashiDiagnosticLog.Info("Bonus",
                        "Returned to extras after " + BonusContentScript);
                    return true;
                }

                if (_runtime.BlockReason == BurikoBlockReason.WaitForTime &&
                    ScriptInputValidityPolicy.ShouldSkipTimedWaitInDrive(
                        skipTimedWaits, _runtime.CanSkip, _host.EndrollVisible))
                {
                    _runtime.AdvanceTime(int.MaxValue);
                    continue;
                }

                CaptureDialogueCheckpoint();
                CaptureTitleCheckpointIfNeeded();
                CaptureStoryChoiceCheckpointIfNeeded();
                UpdateBadEndingDecision();
                if (_runtime.BlockReason == BurikoBlockReason.Faulted)
                {
                    var fault = FormatRuntimeFault();
                    _fastTraversal.Stop();
                    if (_titleCheckpoint == null)
                    {
                        AbandonFailedInitialization(fault);
                        return false;
                    }
                    _runtimeStatus = fault;
                }
                StopFastTraversalIfBoundaryBlocked();
                return true;
            }

            _runtimeStatus = "Runtime exceeded its interactive-boundary budget.";
            _fastTraversal.Stop();
            return _runtime != null && _host != null;
        }

        private bool TryRecoverEpisodeEightFragmentContinuation()
        {
            if (_runtime == null || _host == null ||
                !EpisodeEightFragmentContinuationPolicy.ShouldRecoverFromUnexpectedExit(
                    HigurashiActiveChapter.Profile.EpisodeNumber,
                    _activeFragmentId,
                    _runtime.Memory.GetLocalFlag("LFragmentLoop"),
                    _runtime.Memory.GetLocalFlag("FragmentRead51"),
                    _host.TitleVisible,
                    _runtime.BlockReason == BurikoBlockReason.Completed))
            {
                return false;
            }

            _autoPlayback.StopAll(_fastTraversal);
            _activeFragmentId = -1;
            _pendingFragment50ContinuationAutoSave = true;
            ClearTimelineForBoundary();
            _runtime.Memory.SetLocalFlag("TipsMode", 0);
            _runtime.Memory.SetLocalFlag("ChapterNumber",
                EpisodeEightFragmentContinuationPolicy.CompletedFragmentChapterNumber);
            if (_runtime.Memory.GetGlobalFlag("GHighestChapter") <
                EpisodeEightFragmentContinuationPolicy.CompletedFragmentChapterNumber)
            {
                _runtime.Memory.SetGlobalFlag("GHighestChapter",
                    EpisodeEightFragmentContinuationPolicy.CompletedFragmentChapterNumber);
            }
            _runtime.Memory.SetLocalFlag("s_jump",
                EpisodeEightFragmentContinuationPolicy.ResumeStoryJumpValue);
            _host.PrepareStoryContinuation();
            _runtime.JumpToScriptSectionFromUi("flow", "Game");
            _suppressInputUntilFrame = Time.frameCount + 2;
            HigurashiDiagnosticLog.Warning("Fragment",
                "Recovered fragment 50 continuation at flow.Game s_jump=" +
                EpisodeEightFragmentContinuationPolicy.ResumeStoryJumpValue + " " +
                RuntimeLocation());
            return true;
        }

        private bool TryContinueEpisodeEightStoryAfterFragment50()
        {
            if (_runtime == null || _host == null ||
                !EpisodeEightFragmentContinuationPolicy.ShouldContinueStoryAfterFragment50(
                    HigurashiActiveChapter.Profile.EpisodeNumber,
                    _activeFragmentId,
                    _runtime.Memory.GetLocalFlag("LFragmentLoop"),
                    _runtime.Memory.GetLocalFlag("FragmentRead51")))
            {
                return false;
            }

            _autoPlayback.StopAll(_fastTraversal);
            _activeFragmentId = -1;
            _pendingFragment50ContinuationAutoSave = true;
            ClearTimelineForBoundary();
            _runtime.Memory.SetLocalFlag("TipsMode", 0);
            _runtime.Memory.SetLocalFlag("ChapterNumber",
                EpisodeEightFragmentContinuationPolicy.CompletedFragmentChapterNumber);
            if (_runtime.Memory.GetGlobalFlag("GHighestChapter") <
                EpisodeEightFragmentContinuationPolicy.CompletedFragmentChapterNumber)
            {
                _runtime.Memory.SetGlobalFlag("GHighestChapter",
                    EpisodeEightFragmentContinuationPolicy.CompletedFragmentChapterNumber);
            }
            _runtime.Memory.SetLocalFlag("s_jump",
                EpisodeEightFragmentContinuationPolicy.ResumeStoryJumpValue);
            _host.PrepareStoryContinuation();
            _runtime.JumpToScriptSectionFromUi("flow", "Game");
            _suppressInputUntilFrame = Time.frameCount + 2;
            HigurashiDiagnosticLog.Info("Fragment",
                "Fragment 50 completed with FragmentRead51; continuing immediately at flow.Game s_jump=" +
                EpisodeEightFragmentContinuationPolicy.ResumeStoryJumpValue + " " + RuntimeLocation());
            return true;
        }

        private bool TryRedirectUnexpectedChapterPreviewToTitle()
        {
            if (_runtime == null || _host == null ||
                _tipsLibraryReturnCheckpoint != null ||
                _bonusContentReturnCheckpoint != null)
            {
                return false;
            }

            if (_host.IsChapterPreviewAuthorized &&
                (!string.Equals(_runtime.CurrentScriptName, "flow",
                     StringComparison.OrdinalIgnoreCase) ||
                 (!string.Equals(_runtime.CurrentSectionName, "Title",
                      StringComparison.OrdinalIgnoreCase) &&
                  !string.Equals(_runtime.CurrentSectionName, "ChapterPreview",
                      StringComparison.OrdinalIgnoreCase))))
            {
                _host.ClearChapterPreviewAuthorization();
            }

            if (!EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
                    _runtime.CurrentScriptName,
                    _runtime.CurrentSectionName,
                    _host.ChapterPreviewVisible,
                    _host.IsChapterPreviewAuthorized,
                    _host.TipReading))
            {
                return false;
            }

            _autoPlayback.StopAll(_fastTraversal);
            _host.StopAllAudio();
            _host.ClearChapterPreviewAuthorization();
            _runtime.JumpToScriptSectionFromUi("flow", "Title");
            _suppressInputUntilFrame = Time.frameCount + 2;
            HigurashiDiagnosticLog.Info("Flow",
                "Redirected unexpected ChapterPreview entry to flow.Title " + RuntimeLocation());
            return true;
        }

        private bool ClampEndrollWaitIfNeeded()
        {
            if (_runtime == null || _host == null || !_host.EndrollVisible ||
                _runtime.BlockReason != BurikoBlockReason.WaitForTime)
            {
                return false;
            }

            _host.GetEndrollLayerState(
                out var endrollLayerShown,
                out var hasVisibleTarget,
                out var remainingTransitionMs);
            var clamped = EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
                _runtime.CurrentScriptName,
                _runtime.RemainingWaitMilliseconds,
                endrollLayerShown,
                hasVisibleTarget,
                remainingTransitionMs);
            if (clamped < _runtime.RemainingWaitMilliseconds)
            {
                _runtime.ClampRemainingWaitMilliseconds(clamped);
            }
            return _runtime.BlockReason == BurikoBlockReason.None;
        }

        private bool TryRestoreTipsLibraryBeforeFlowTransition()
        {
            if (_tipsLibraryReturnCheckpoint == null || _runtime == null ||
                _host == null || !_host.TipReading ||
                !string.Equals(_runtime.CurrentScriptName, "flow",
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Some TIPS scripts end with a direct JumpScriptSection("flow",
            // "Title") instead of returning through the normal ViewTips path.
            // Restore before flow.Title can execute its opening waits and render
            // a one-frame chapter-opening screen.
            RestoreTipsLibraryReturnState();
            HigurashiDiagnosticLog.Info("TIPS",
                "Restored TIPS list before flow transition " + RuntimeLocation());
            return true;
        }

        private void RestoreTipsLibraryReturnState()
        {
            _autoPlayback.StopAll(_fastTraversal);
            var returnCheckpoint = _tipsLibraryReturnCheckpoint;
            var suspendedTimeline = _tipsSuspendedTimeline;
            _tipsLibraryReturnCheckpoint = null;
            _tipsSuspendedTimeline = null;
            if (returnCheckpoint != null)
            {
                RestoreCheckpoint(returnCheckpoint);
            }
            if (suspendedTimeline != null)
            {
                _timeline.RestoreAll(suspendedTimeline.Items, suspendedTimeline.Cursor);
                _timelineChapterNumber = suspendedTimeline.ChapterNumber;
                _timelineScope = suspendedTimeline.Scope;
                _activeFragmentId = suspendedTimeline.ActiveFragmentId;
                _fragmentSessionId = suspendedTimeline.FragmentSessionId;
            }
            else
            {
                ClearTimelineForBoundary();
            }
            _suppressInputUntilFrame = Time.frameCount + 2;
        }

        private void ClearTimelineForBoundary()
        {
            _timeline.Clear();
            _timelineChapterNumber = -1;
            _timelineScope = default;
        }

        private TimelineScope ResolveCurrentTimelineScope(bool useZeroSessionId = false)
        {
            if (_runtime == null || _host == null)
            {
                return default;
            }

            var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
            var chapter = Math.Max(0, _runtime.Memory.GetLocalFlag("ChapterNumber"));
            var isNonRewindableSurface =
                _host.TitleVisible ||
                _host.CreditsVisible ||
                _host.MovieVisible ||
                _host.ChapterPreviewVisible ||
                _host.TipsChapterVisible ||
                _host.TipsListVisible ||
                _host.FragmentChapterVisible ||
                _host.FragmentListVisible;

            var isTipScript = _host.TipReading ||
                              TimelineIsolationPolicy.IsTipScriptName(_runtime.CurrentScriptName);
            var fragmentId = -1;
            if (!isNonRewindableSurface && !isTipScript && episode == 8)
            {
                fragmentId = ResolveActiveFragmentIdFromRuntime();
            }

            var descriptor = new TimelineSurfaceDescriptor(
                episode,
                chapter,
                fragmentId,
                _host.TipReading,
                isTipScript,
                isNonRewindableSurface);
            return TimelineIsolationPolicy.ResolveScope(
                descriptor,
                activeFragmentSessionId: useZeroSessionId ? 0 : _fragmentSessionId,
                activeTipSessionId: useZeroSessionId ? 0 : _tipSessionId);
        }

        private int ResolveActiveFragmentIdFromRuntime()
        {
            if (_runtime == null || HigurashiActiveChapter.Profile.EpisodeNumber != 8)
            {
                return -1;
            }

            var direct = EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript(
                _runtime.CurrentScriptName);
            if (direct > 0)
            {
                return direct;
            }

            if (EpisodeEightFragmentContinuationPolicy.IsFragmentMissScript(_runtime.CurrentScriptName))
            {
                return EpisodeEightFragmentContinuationPolicy.FragmentMissId;
            }

            if (_runtime.CallDepth > 1 &&
                (_activeFragmentId > 0 || _runtime.Memory.GetLocalFlag("LFragmentLoop") > 0))
            {
                var resolved = EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
                    _runtime.GetScriptNamesTopToBottom());
                if (resolved >= 0)
                {
                    return resolved;
                }
            }

            return -1;
        }

        private void CaptureDialogueCheckpoint()
        {
            if (_runtime == null || _host == null ||
                _host.DialogueSerial == _capturedDialogueSerial ||
                _runtime.BlockReason == BurikoBlockReason.Faulted)
            {
                return;
            }

            var currentScope = ResolveCurrentTimelineScope();
            if (!currentScope.IsRewindable)
            {
                _capturedDialogueSerial = _host.DialogueSerial;
                return;
            }

            if (_timelineChapterNumber != currentScope.ChapterNumber ||
                _timelineScope != currentScope)
            {
                // A chapter, fragment-reading session, or TIPS session boundary
                // is a hard rewind floor. The first dialogue captured below
                // becomes the earliest reachable checkpoint.
                _timeline.Clear();
                _timelineChapterNumber = currentScope.ChapterNumber;
                _timelineScope = currentScope;
                HigurashiDiagnosticLog.Info("Timeline",
                    "Scope boundary reset; scope=" + currentScope + " " + RuntimeLocation());
            }
            _timeline.Push(CaptureCurrentCheckpoint(currentScope));
            _capturedDialogueSerial = _host.DialogueSerial;
            _dialoguesSinceAutoSave++;
            MaybeAutoSave(false);
        }

        private void CaptureTitleCheckpointIfNeeded()
        {
            if (_runtime == null || _host == null || !_host.TitleVisible ||
                _runtime.BlockReason != BurikoBlockReason.Host)
            {
                return;
            }
            _titleCheckpoint = CaptureCurrentCheckpoint();
        }

        private void RestoreCheckpoint(RuntimeCheckpoint checkpoint, bool preserveSessionGlobals = true)
        {
            using (var runtimeState = new MemoryStream(checkpoint.RuntimeState, false))
            using (var presentationState = new MemoryStream(checkpoint.PresentationState, false))
            {
                var previousGlobals = preserveSessionGlobals
                    ? _runtime.Memory.CopyGlobalFlags()
                    : null;
                _host.StopTransientAudio();
                _runtime.ReadPersistentState(runtimeState);
                _host.ApplySettings(_runtime.Memory, reloadVisualAssets: false);
                _host.ReadPersistentState(presentationState, _runtime.Memory);
                if (preserveSessionGlobals)
                {
                    _runtime.Memory.MergeSessionGlobalFlags(previousGlobals);
                }
                RestoreLegacyEpisodeEightFragmentState();
                RestoreActiveEpisodeEightFragment();
                _host.ApplySettings(_runtime.Memory, reloadVisualAssets: false);
                if (preserveSessionGlobals)
                {
                    SyncGlobalTipsProgressWithMemory();
                    PersistEpisodeFourBoxFlagsIfChanged();
                }
            }
            _capturedDialogueSerial = _host.DialogueSerial;
            _autoPlayback.OnStateRestored(keepAutoMode: true);
            _timelineChapterNumber = checkpoint.ChapterNumber;
            if (checkpoint.Scope.Kind != TimelineScopeKind.None)
            {
                _timelineScope = checkpoint.Scope;
                if (checkpoint.Scope.Kind == TimelineScopeKind.FragmentReading &&
                    checkpoint.Scope.SessionId > 0)
                {
                    _fragmentSessionId = Math.Max(_fragmentSessionId, checkpoint.Scope.SessionId);
                }
                else if (checkpoint.Scope.Kind == TimelineScopeKind.TipReading &&
                         checkpoint.Scope.SessionId > 0)
                {
                    _tipSessionId = Math.Max(_tipSessionId, checkpoint.Scope.SessionId);
                }
            }
            else
            {
                _timelineScope = ResolveCurrentTimelineScope();
            }
            _runtimeStatus = "Restored " + _runtime.CurrentScriptName + ":" + _runtime.CurrentLine;
            HigurashiDiagnosticLog.Info("Timeline",
                "Restored checkpoint chapter=" + checkpoint.ChapterNumber +
                " scope=" + _timelineScope +
                " script=" + checkpoint.ScriptName + " line=" + checkpoint.LineNumber);
        }

        private RuntimeCheckpoint CaptureCurrentCheckpoint(TimelineScope? scopeOverride = null)
        {
            byte[] runtimeState;
            byte[] presentationState;
            using (var stream = new MemoryStream())
            {
                _runtime.WritePersistentState(stream);
                runtimeState = stream.ToArray();
            }
            using (var stream = new MemoryStream())
            {
                _host.WritePersistentState(stream);
                presentationState = stream.ToArray();
            }

            var scope = scopeOverride ?? ResolveCurrentTimelineScope();
            return new RuntimeCheckpoint(
                Math.Max(0, _runtime.Memory.GetLocalFlag("ChapterNumber")),
                _host.AppendNext,
                _runtime.CurrentScriptName,
                _runtime.CurrentLine,
                runtimeState,
                presentationState,
                scope);
        }

        private void CaptureStoryChoiceCheckpointIfNeeded()
        {
            if (_runtime == null || _host == null || !_host.ChoiceVisible ||
                _runtime.BlockReason != BurikoBlockReason.Choice)
            {
                return;
            }

            if (_host.IsOpeningChoice || _host.IsConsoleChoiceMenu)
            {
                return;
            }

            if (!_host.GameplayUiVisible || !_host.SavingEnabled || !_host.InterfaceEnabled)
            {
                LogStoryChoiceCaptureRefused();
                return;
            }

            if (_storyChoiceCheckpoint != null &&
                _badEndingState.MatchesCapturedStoryChoice(
                    _runtime.CurrentScriptName, _runtime.CurrentLine))
            {
                return;
            }

            _storyChoiceCheckpoint = CaptureCurrentCheckpoint();
            _badEndingState.OnStoryChoiceCaptured(
                _runtime.CurrentScriptName, _runtime.CurrentLine);
            _lastStoryChoiceRefusalKey = string.Empty;

            try
            {
                // A branch choice is itself a safe resume point. Persist it in
                // the rotating auto-save group and mirror it to Latest Save so
                // quitting at the decision cannot lose the preceding chapter.
                var choiceSave = WriteSaveWithLatestMirror(
                    FindOldestOrEmptySlot(201, 203), null, "story-choice",
                    "story-choice-latest", true);
                RefreshUnlockProgressFromSaves();
                _dialoguesSinceAutoSave = 0;
                _lastAutoSaveAt = Time.unscaledTime;
                ShowToast(SaveFlowPolicy.SaveResultToast(choiceSave, "已在剧情选项前自动保存"));
                HigurashiDiagnosticLog.Info("Save",
                    "Saved story choice checkpoint result=" + choiceSave + " " + RuntimeLocation());
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to auto-save story choice: " + exception);
                HigurashiDiagnosticLog.Warning("Save",
                    "Story choice save failed " + exception.Message + " " + RuntimeLocation());
                ShowToast("选项前自动保存失败");
            }
        }

        private void LogStoryChoiceCaptureRefused()
        {
            var key = (_runtime.CurrentScriptName ?? string.Empty) + ":" + _runtime.CurrentLine +
                      ":gameplay=" + _host.GameplayUiVisible +
                      ":saving=" + _host.SavingEnabled +
                      ":interface=" + _host.InterfaceEnabled;
            if (string.Equals(key, _lastStoryChoiceRefusalKey, StringComparison.Ordinal))
            {
                return;
            }

            _lastStoryChoiceRefusalKey = key;
            HigurashiDiagnosticLog.Warning("StoryChoice",
                "Checkpoint refused " + key + " " + RuntimeLocation());
        }

        private void UpdateBadEndingDecision()
        {
            if (_runtime == null || _host == null)
            {
                return;
            }

            _badEndingState.Update(
                _runtime.CurrentScriptName,
                _storyChoiceCheckpoint != null,
                _host.TitleVisible || _runtime.BlockReason == BurikoBlockReason.Completed,
                out var enteredPlayback,
                out var playbackSource,
                out var showReturnDialog,
                out var logMissingCheckpointWarning);

            if (enteredPlayback)
            {
                HigurashiDiagnosticLog.Info("BadEnding",
                    "Playback active source=" + playbackSource);
            }

            if (logMissingCheckpointWarning)
            {
                HigurashiDiagnosticLog.Warning("BadEnding",
                    "Bad end finished without a story-choice checkpoint; return dialog suppressed " +
                    RuntimeLocation());
            }

            if (!showReturnDialog)
            {
                return;
            }

            HigurashiDiagnosticLog.Info("BadEnding",
                "Return dialog shown " + RuntimeLocation());
            _autoPlayback.StopAll(_fastTraversal);
            _host.StopAllAudio();
            CloseAllModals();
            SuppressInput();
        }

        private void ReturnToStoryChoice()
        {
            if (_storyChoiceCheckpoint == null)
            {
                _badEndingState.OnMissingCheckpointReturnDismissed();
                ShowToast("选项前状态不可用，请读取自动存档");
                return;
            }

            _host.StopAllAudio();
            _autoPlayback.StopAll(_fastTraversal);
            _timeline.Clear();
            RestoreCheckpoint(_storyChoiceCheckpoint);
            _timeline.Push(_storyChoiceCheckpoint);
            _badEndingState.OnReturnToStoryChoice();
            CloseAllModals();
            SuppressInput();
        }

        private void AcceptBadEndingAndReturnToTitle()
        {
            _autoPlayback.StopAll(_fastTraversal);
            _tipsChapterAutoSaveTracker.ResetForNewStoryLifecycle();
            ResetStoryChoiceState();
            CloseAllModals();
            SuppressInput();
        }

        private void ResetStoryChoiceState()
        {
            _storyChoiceCheckpoint = null;
            _badEndingState.ResetAll();
            _lastStoryChoiceRefusalKey = string.Empty;
        }

        private void UnlockTipsMenu()
        {
            try
            {
                File.WriteAllText(TipsMenuUnlockMarkerPath, "unlocked");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to write TIPS unlock marker: " + exception.Message);
            }
            PlayerPrefs.SetInt(TipsMenuUnlockedKey, 1);
            PlayerPrefs.Save();
        }

        private void RefreshUnlockProgressFromSaves()
        {
            if (_host == null)
            {
                return;
            }

            var sectionCount = _host.GetChapterJumpSections().Count;
            if (sectionCount <= 0)
            {
                return;
            }

            var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
            var globalFlagName = TipsVisibilityPolicy.GlobalProgressFlagName(episode);
            var highestJump = Mathf.Clamp(
                PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0), 0, sectionCount);
            var highestTips = Mathf.Clamp(
                PlayerPrefs.GetInt(TipsUnlockedChapterKey, 0), 0, sectionCount);
            var highestSavedGlobalTips = 0;
            var anySavedGameClear = false;
            var saveDirectory = Path.Combine(Application.persistentDataPath, "Saves");
            if (Directory.Exists(saveDirectory))
            {
                var paths = Directory.GetFiles(saveDirectory, "slot-*.hgs");
                for (var i = 0; i < paths.Length; i++)
                {
                    if (!TryReadSavedProgress(paths[i], globalFlagName,
                            out var chapter, out var hasChapter,
                            out var savedGlobalTips, out var savedGameClear))
                    {
                        continue;
                    }

                    if (hasChapter)
                    {
                        chapter = ChapterProgressCount(chapter);
                        highestJump = Math.Max(highestJump,
                            Mathf.Clamp(chapter + 1, 0, sectionCount));
                        highestTips = Math.Max(highestTips,
                            Mathf.Clamp(chapter, 0, sectionCount));
                    }
                    highestSavedGlobalTips = Math.Max(highestSavedGlobalTips, savedGlobalTips);
                    if (savedGameClear)
                    {
                        anySavedGameClear = true;
                    }
                }
            }

            if (anySavedGameClear)
            {
                highestJump = sectionCount;
                highestTips = sectionCount;
            }

            var changed = false;
            if (EpisodeChapterJumpMap.TryAdvanceChapterJumpUnlockCount(
                    episode,
                    PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0),
                    highestJump,
                    out var nextJump))
            {
                PlayerPrefs.SetInt(ChapterJumpUnlockedKey, nextJump);
                changed = true;
            }
            if (highestTips > PlayerPrefs.GetInt(TipsUnlockedChapterKey, 0))
            {
                PlayerPrefs.SetInt(TipsUnlockedChapterKey, highestTips);
                changed = true;
            }
            if (highestTips > 0 && !IsTipsMenuUnlocked)
            {
                UnlockTipsMenu();
                changed = false; // UnlockTipsMenu already flushes PlayerPrefs.
            }
            if (changed)
            {
                PlayerPrefs.Save();
            }
            if (highestSavedGlobalTips > 0)
            {
                PersistGlobalTipsProgress(highestSavedGlobalTips);
            }
            SyncGlobalTipsProgressWithMemory(anySavedGameClear);
        }

        private bool TryReadSavedProgress(
            string path,
            string globalTipsFlagName,
            out int chapter,
            out bool hasChapter,
            out int globalTipsProgress,
            out bool gameClear)
        {
            chapter = 0;
            hasChapter = false;
            globalTipsProgress = 0;
            gameClear = false;
            try
            {
                var activeEpisode = HigurashiActiveChapter.Profile.EpisodeNumber;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                           FileShare.ReadWrite))
                using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
                {
                    var header = ReadSaveHeader(reader);
                    if (string.IsNullOrWhiteSpace(header.Script) ||
                        IsKnownLegacyTipsBrowserSave(header) ||
                        IsKnownInvalidControlFlowSave(header) ||
                        !ScriptBelongsToCurrentEpisode(header.Script))
                    {
                        return false;
                    }

                    if (!BurikoRuntime.TryReadPersistentProgressFlags(
                            stream, globalTipsFlagName,
                            out chapter, out hasChapter,
                            out globalTipsProgress, out gameClear,
                            out var frames, out var fragmentLoop, out var globalFlags))
                    {
                        return false;
                    }

                    if (!ValidateSavedFrames(frames) ||
                        HasForeignEpisodeProgressFlag(globalFlags, activeEpisode))
                    {
                        return false;
                    }

                    if (!UnityBurikoHost.TryInspectPersistentState(stream, out var hostSummary))
                    {
                        return false;
                    }

                    if (hostSummary.HasEpisodeId && hostSummary.EpisodeNumber != activeEpisode)
                    {
                        return false;
                    }

                    if ((hostSummary.FragmentChapterVisible || hostSummary.FragmentListVisible) &&
                        activeEpisode != 8)
                    {
                        return false;
                    }

                    // Legacy saves without HHE0 whose call stack only contains shared
                    // control scripts (flow/init/&*) must carry episode-unique progress
                    // evidence to prove ownership before promoting permanent unlocks.
                    if (!HasProvenEpisodeOwnership(frames, hostSummary, globalFlags, activeEpisode))
                    {
                        return false;
                    }

                    var surface = ResolvePersistedSaveSurface(
                        hostSummary, frames[0].ScriptName, fragmentLoop);
                    if (!SaveStatePolicy.IsRecoverableStorySave(
                            surface, hostSummary.SavingEnabled, hostSummary.InterfaceEnabled) ||
                        !SaveStatePolicy.HasStableResumeSummary(surface, header.Summary))
                    {
                        return false;
                    }

                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private bool ValidateSavedFrames(IReadOnlyList<BurikoFrameSnapshot> frames)
        {
            if (frames == null || frames.Count == 0)
            {
                return false;
            }

            if (_scripts != null)
            {
                return BurikoRuntime.ValidateFramesAgainstRepository(frames, _scripts);
            }

            for (var i = 0; i < frames.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(frames[i].ScriptName) ||
                    frames[i].Position < 0 || frames[i].LineNumber < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool HasProvenEpisodeOwnership(
            IReadOnlyList<BurikoFrameSnapshot> frames,
            UnityBurikoHost.PersistedHostStateSummary hostSummary,
            IReadOnlyDictionary<string, int> globalFlags,
            int activeEpisode)
        {
            return HasProvenEpisodeOwnership(
                frames,
                hostSummary.HasEpisodeId,
                hostSummary.EpisodeNumber,
                hostSummary.FragmentChapterVisible || hostSummary.FragmentListVisible,
                globalFlags,
                activeEpisode);
        }

        private static bool HasProvenEpisodeOwnership(
            IReadOnlyList<BurikoFrameSnapshot> frames,
            bool hasEpisodeId,
            int episodeNumber,
            bool fragmentUiVisible,
            IReadOnlyDictionary<string, int> globalFlags,
            int activeEpisode)
        {
            if (hasEpisodeId)
            {
                return episodeNumber == activeEpisode;
            }

            if (HasEpisodeSpecificScript(frames))
            {
                return true;
            }

            if (activeEpisode == 8 && fragmentUiVisible)
            {
                return true;
            }

            return TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(
                globalFlags, activeEpisode);
        }

        private static bool HasEpisodeSpecificScript(IReadOnlyList<BurikoFrameSnapshot> frames)
        {
            if (frames == null)
            {
                return false;
            }

            for (var i = 0; i < frames.Count; i++)
            {
                var name = frames[i].ScriptName;
                if (!string.IsNullOrWhiteSpace(name) &&
                    !SaveStatePolicy.IsRuntimeControlScript(name))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ScriptBelongsToCurrentEpisode(string scriptName)
        {
            if (string.IsNullOrWhiteSpace(scriptName))
            {
                return false;
            }

            return _scripts == null || _scripts.ContainsScript(scriptName);
        }

        private static bool HasForeignEpisodeProgressFlag(
            IReadOnlyDictionary<string, int> globalFlags,
            int activeEpisode)
        {
            return TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(globalFlags, activeEpisode);
        }

        private SaveSurface ResolvePersistedSaveSurface(
            UnityBurikoHost.PersistedHostStateSummary hostSummary,
            string scriptName,
            int fragmentLoop)
        {
            if (hostSummary.TitleVisible) return SaveSurface.Title;
            if (hostSummary.TipsListVisible) return SaveSurface.TipsList;
            if (hostSummary.TipReading) return SaveSurface.TipReading;
            if (hostSummary.FragmentListVisible) return SaveSurface.FragmentList;
            if (hostSummary.FragmentChapterVisible) return SaveSurface.FragmentChapter;
            if (hostSummary.ChapterPreviewVisible) return SaveSurface.ChapterPreview;
            if (hostSummary.TipsChapterVisible) return SaveSurface.TipsChapter;
            if (hostSummary.ChoiceVisible) return SaveSurface.Choice;
            if (IsBonusContentScript(scriptName)) return SaveSurface.BonusContent;
            if (fragmentLoop > 0 && !string.IsNullOrWhiteSpace(scriptName) &&
                (scriptName.StartsWith("_kakera", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(scriptName, "kakera_miss", StringComparison.OrdinalIgnoreCase)))
            {
                return SaveSurface.FragmentReading;
            }
            if (SaveStatePolicy.IsRuntimeControlScript(scriptName))
            {
                return SaveSurface.Title;
            }
            return SaveSurface.Story;
        }

        private void RestorePersistedEpisodeFourBoxFlags()
        {
            if (_runtime == null || HigurashiActiveChapter.Profile.EpisodeNumber != 4)
            {
                return;
            }

            if (PlayerPrefs.HasKey(EpisodeFourRedBoxKey))
            {
                var value = PlayerPrefs.GetInt(EpisodeFourRedBoxKey, 0) != 0 ? 1 : 0;
                _runtime.Memory.SetGlobalFlag("redbox", value);
                _lastPersistedRedBox = value;
            }
            if (PlayerPrefs.HasKey(EpisodeFourBlueBoxKey))
            {
                var value = PlayerPrefs.GetInt(EpisodeFourBlueBoxKey, 0) != 0 ? 1 : 0;
                _runtime.Memory.SetGlobalFlag("bluebox", value);
                _lastPersistedBlueBox = value;
            }
        }

        private void PersistEpisodeFourBoxFlagsIfChanged()
        {
            if (_runtime == null || HigurashiActiveChapter.Profile.EpisodeNumber != 4)
            {
                return;
            }

            var changed = false;
            if (_runtime.Memory.HasGlobalFlag("redbox"))
            {
                var red = _runtime.Memory.GetGlobalFlag("redbox") != 0 ? 1 : 0;
                if (red != _lastPersistedRedBox)
                {
                    PlayerPrefs.SetInt(EpisodeFourRedBoxKey, red);
                    _lastPersistedRedBox = red;
                    changed = true;
                }
            }
            if (_runtime.Memory.HasGlobalFlag("bluebox"))
            {
                var blue = _runtime.Memory.GetGlobalFlag("bluebox") != 0 ? 1 : 0;
                if (blue != _lastPersistedBlueBox)
                {
                    PlayerPrefs.SetInt(EpisodeFourBlueBoxKey, blue);
                    _lastPersistedBlueBox = blue;
                    changed = true;
                }
            }
            if (changed)
            {
                PlayerPrefs.Save();
            }
        }

        private int ReadPersistedGlobalTipsProgress()
        {
            if (_cachedPersistedGlobalTipsProgress >= 0)
            {
                return _cachedPersistedGlobalTipsProgress;
            }

            var best = 0;
            try
            {
                if (File.Exists(TipsGlobalProgressPath) &&
                    int.TryParse(File.ReadAllText(TipsGlobalProgressPath).Trim(),
                        System.Globalization.NumberStyles.Integer,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out var fileValue) &&
                    fileValue > 0)
                {
                    best = fileValue;
                }
            }
            catch
            {
                // Ignore corrupted/unreadable marker; PlayerPrefs or save scan will recover.
            }

            if (best == 0 && (IsTipsMenuUnlocked || IsBonusContentUnlocked))
            {
                best = Math.Max(0, PlayerPrefs.GetInt(TipsGlobalProgressKey, 0));
            }

            _cachedPersistedGlobalTipsProgress = best;
            return best;
        }

        private void PersistGlobalTipsProgress(int value)
        {
            if (value <= 0)
            {
                return;
            }

            var current = ReadPersistedGlobalTipsProgress();
            if (value <= current)
            {
                return;
            }

            _cachedPersistedGlobalTipsProgress = value;
            try
            {
                File.WriteAllText(TipsGlobalProgressPath,
                    value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to write TIPS global progress marker: " + exception.Message);
            }

            PlayerPrefs.SetInt(TipsGlobalProgressKey, value);
            PlayerPrefs.Save();
            if (!IsTipsMenuUnlocked)
            {
                UnlockTipsMenu();
            }
        }

        private void PersistGlobalTipsProgressFromMemoryIfAdvanced()
        {
            if (_runtime == null)
            {
                return;
            }

            var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
            var flagName = TipsVisibilityPolicy.GlobalProgressFlagName(episode);
            var memoryValue = Math.Max(0, _runtime.Memory.GetGlobalFlag(flagName));
            var memoryClear = _runtime.Memory.GetGlobalFlag("GFlag_GameClear") != 0;
            if (memoryClear)
            {
                memoryValue = Math.Max(memoryValue, TipsVisibilityPolicy.FullGlobalProgress(episode));
            }
            if (memoryValue > ReadPersistedGlobalTipsProgress())
            {
                PersistGlobalTipsProgress(memoryValue);
            }
        }

        private void SyncGlobalTipsProgressWithMemory(bool savedGameClear = false)
        {
            if (_runtime == null)
            {
                return;
            }

            var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
            var flagName = TipsVisibilityPolicy.GlobalProgressFlagName(episode);
            var memory = _runtime.Memory;
            var memoryValue = Math.Max(0, memory.GetGlobalFlag(flagName));
            var memoryClear = memory.GetGlobalFlag("GFlag_GameClear") != 0;
            var persisted = ReadPersistedGlobalTipsProgress();
            var cleared = memoryClear || savedGameClear || IsBonusContentUnlocked;
            var legacyUnlockedChapter = persisted == 0 && IsTipsMenuUnlocked
                ? GetTipsUnlockedChapter()
                : 0;
            var merged = TipsVisibilityPolicy.MergeGlobalProgress(
                episode, memoryValue, persisted, legacyUnlockedChapter, cleared);

            if (merged > memoryValue)
            {
                memory.SetGlobalFlag(flagName, merged);
            }
            if (cleared && !memoryClear)
            {
                memory.SetGlobalFlag("GFlag_GameClear", 1);
            }
            if (merged > persisted)
            {
                PersistGlobalTipsProgress(merged);
            }
        }

        private static int ChapterProgressCount(int scriptChapterNumber)
        {
            return EpisodeChapterJumpMap.CompletedChapterCount(
                HigurashiActiveChapter.Profile.EpisodeNumber,
                scriptChapterNumber);
        }

        private void UpdateChapterJumpUnlockProgress()
        {
            if (_runtime == null || _host == null || _host.TitleVisible)
            {
                return;
            }

            var chapter = EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                HigurashiActiveChapter.Profile.EpisodeNumber,
                _host.CurrentChapterNumber,
                _host.GameplayUiVisible,
                _host.TipsChapterVisible,
                _host.TipsListVisible,
                _host.TipReading);
            TryPersistChapterJumpUnlockProgress(chapter);
        }

        private bool TryPersistChapterJumpUnlockProgress(int candidateChapter)
        {
            var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
            if (!EpisodeChapterJumpMap.TryAdvanceChapterJumpUnlockCount(
                    episode,
                    PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0),
                    candidateChapter,
                    out var nextJump))
            {
                return false;
            }

            PlayerPrefs.SetInt(ChapterJumpUnlockedKey, nextJump);
            PlayerPrefs.Save();
            return true;
        }

        private void UnlockTipsThroughChapter(int chapter)
        {
            chapter = Math.Max(0, chapter);
            if (chapter <= PlayerPrefs.GetInt(TipsUnlockedChapterKey, 0))
            {
                return;
            }
            PlayerPrefs.SetInt(TipsUnlockedChapterKey, chapter);
            PlayerPrefs.Save();
        }

        private bool UnlockBonusContent(bool showToast)
        {
            if (IsBonusContentUnlocked)
            {
                return false;
            }

            try
            {
                File.WriteAllText(BonusContentUnlockMarkerPath, "unlocked");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to write bonus unlock marker: " + exception.Message);
            }

            PlayerPrefs.SetInt(BonusContentUnlockedKey, 1);
            PlayerPrefs.Save();
            UnlockTipsMenu();
            PromoteAllChapterUnlocks();
            PersistGlobalTipsProgress(TipsVisibilityPolicy.FullGlobalProgress(
                HigurashiActiveChapter.Profile.EpisodeNumber));
            SyncGlobalTipsProgressWithMemory(savedGameClear: true);
            if (showToast)
            {
                ShowToast("已解锁追加内容：" + BonusContentName);
            }
            HigurashiDiagnosticLog.Info("Bonus",
                "Unlocked " + BonusContentName + " episode=" +
                HigurashiActiveChapter.Profile.EpisodeNumber.ToString("00"));
            return true;
        }

        private void PromoteAllChapterUnlocks()
        {
            if (_host == null)
            {
                return;
            }

            var sectionCount = _host.GetChapterJumpSections().Count;
            if (sectionCount <= 0)
            {
                return;
            }

            var changed = false;
            if (EpisodeChapterJumpMap.TryAdvanceChapterJumpUnlockCount(
                    HigurashiActiveChapter.Profile.EpisodeNumber,
                    PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0),
                    sectionCount,
                    out var nextJump))
            {
                PlayerPrefs.SetInt(ChapterJumpUnlockedKey, nextJump);
                changed = true;
            }
            if (sectionCount > PlayerPrefs.GetInt(TipsUnlockedChapterKey, 0))
            {
                PlayerPrefs.SetInt(TipsUnlockedChapterKey, sectionCount);
                changed = true;
            }
            if (changed)
            {
                PlayerPrefs.Save();
            }
        }

        private void UpdateBonusContentUnlockProgress()
        {
            if (_runtime == null || _host == null || !_host.TitleVisible ||
                _runtime.Memory.GetGlobalFlag("GFlag_GameClear") == 0)
            {
                return;
            }

            // The original PC scripts set this flag only after the normal final
            // route. Bad endings return to the title without setting it.
            PromoteAllChapterUnlocks();
            UnlockBonusContent(true);
        }

        private int GetTipsUnlockedChapter()
        {
            var stored = PlayerPrefs.GetInt(TipsUnlockedChapterKey, -1);
            if (stored >= 0)
            {
                return stored;
            }
            var migrated = IsTipsMenuUnlocked
                ? Math.Max(_host == null ? 0 : ChapterProgressCount(_host.CurrentChapterNumber),
                    Math.Max(0, PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0) - 1))
                : 0;
            PlayerPrefs.SetInt(TipsUnlockedChapterKey, migrated);
            PlayerPrefs.Save();
            return migrated;
        }

        private void UnlockNextChapterFromPortCredit()
        {
            if (_host == null)
            {
                return;
            }
            var sections = _host.GetChapterJumpSections();
            if (sections.Count <= 0)
            {
                ShowToast("当前篇章没有可用的章节跳跃入口");
                return;
            }

            var unlockedJump = Mathf.Clamp(
                PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0), 0, sections.Count);
            var unlockedTips = Mathf.Clamp(
                GetTipsUnlockedChapter(), 0, sections.Count);
            if (unlockedJump >= sections.Count && unlockedTips >= sections.Count)
            {
                UnlockTipsMenu();
                if (!UnlockBonusContent(true))
                {
                    ShowToast("隐藏解锁：本篇追加内容已全部解锁");
                }
                return;
            }

            var activeChapter = Math.Max(1, Math.Max(
                ChapterProgressCount(_host.CurrentChapterNumber) + 1,
                unlockedJump));
            var tipsChapter = Math.Min(activeChapter, sections.Count);
            var jumpChapter = Math.Min(activeChapter + 1, sections.Count);
            var hasChapterTips = _host.HasTipsForChapter(tipsChapter);
            UnlockTipsMenu();
            UnlockTipsThroughChapter(tipsChapter);
            if (hasChapterTips)
            {
                UnlockTipsForChapterInMemory(tipsChapter, sections);
            }
            TryPersistChapterJumpUnlockProgress(jumpChapter);
            ShowToast(hasChapterTips
                ? "隐藏解锁：第" + jumpChapter + "章跳跃／第" + tipsChapter + "章 TIPS"
                : "隐藏解锁：第" + jumpChapter + "章跳跃（本章无 TIPS）");
        }

        /// <summary>
        /// 隐藏解锁的 TIPS 部分同步写 PC 原生全局旗标并持久化：EP1-4 抬
        /// G&lt;篇名&gt;Day（flow.mg 实测 ChapterNumber），EP5-8 抬 GTotalTips
        /// （全局 ID 域累计值）。不写 L/窗口旗标——那是存档本地状态，与 PC 一致。
        /// </summary>
        private void UnlockTipsForChapterInMemory(int tipsChapter, IReadOnlyList<string> sections)
        {
            if (_runtime == null)
            {
                return;
            }
            var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
            var progress = TipsVisibilityPolicy.GlobalProgressThroughChapter(episode, tipsChapter);
            if (progress <= 0)
            {
                return;
            }
            var flag = TipsVisibilityPolicy.GlobalProgressFlagName(episode);
            var memory = _runtime.Memory;
            if (progress > memory.GetGlobalFlag(flag))
            {
                memory.SetGlobalFlag(flag, progress);
            }
            PersistGlobalTipsProgress(progress);
        }

        private void StartBonusContent()
        {
            if (_runtime == null || _host == null || !IsBonusContentUnlocked ||
                !_host.TitleVisible)
            {
                return;
            }

            try
            {
                var returnCheckpoint = CaptureCurrentCheckpoint();
                if (!_host.StartFromTitle(_runtime.Memory, allowChapterPreview: false))
                {
                    return;
                }

                _host.StopAllAudio();
                _host.PrepareForChapterJump();
                _bonusContentReturnCheckpoint = returnCheckpoint;
                _bonusContentReturnCallDepth = _runtime.CallDepth;
                _autoPlayback.StopAll(_fastTraversal);
                _activeFragmentId = -1;
                _pendingFragment50ContinuationAutoSave = false;
                _tipsChapterAutoSaveTracker.ResetForNewStoryLifecycle();
                _tipsLibraryReturnCheckpoint = null;
                _tipsSuspendedTimeline = null;
                _standaloneTipsTitleCheckpoint = null;
                ClearTimelineForBoundary();
                ResetStoryChoiceState();
                _runtime.CallScriptFromUi(BonusContentScript);
                CloseAllModals();
                _suppressInputUntilFrame = Time.frameCount + 2;
                HigurashiDiagnosticLog.Info("Bonus",
                    "Started " + BonusContentScript + " " + RuntimeLocation());
                if (!DriveRuntime(false))
                {
                    return;
                }
                CaptureDialogueCheckpoint();
            }
            catch (Exception exception)
            {
                _bonusContentReturnCheckpoint = null;
                if (_titleCheckpoint != null)
                {
                    RestoreCheckpoint(_titleCheckpoint);
                }
                CloseAllModals();
                _extrasVisible = true;
                ShowToast(BonusContentName + "启动失败");
                HigurashiDiagnosticLog.Error("Bonus",
                    "Unable to start " + BonusContentScript, exception);
            }
        }

        private void StartGame()
        {
            if (_runtime == null || !_host.IsTitleInputReady ||
                !_host.StartFromTitle(_runtime.Memory, allowChapterPreview: true))
            {
                return;
            }

            _autoPlayback.StopAll(_fastTraversal);
            _activeFragmentId = -1;
            _pendingFragment50ContinuationAutoSave = false;
            _tipsChapterAutoSaveTracker.ResetForNewStoryLifecycle();
            _tipsLibraryReturnCheckpoint = null;
            _tipsSuspendedTimeline = null;
            _standaloneTipsTitleCheckpoint = null;
            _bonusContentReturnCheckpoint = null;
            ClearTimelineForBoundary();
            ResetStoryChoiceState();
            _runtime.ResumeInput();
            _suppressInputUntilFrame = Time.frameCount + 2;
            if (!DriveRuntime(false))
            {
                return;
            }
            CaptureDialogueCheckpoint();
            _showHelpWhenGameplayStarts = PlayerPrefs.GetInt(HelpSeenKey, 0) == 0;
        }

        private void EnterFragmentList()
        {
            if (_runtime == null || !_host.ResolveFragmentChapterToList(_runtime.Memory))
            {
                return;
            }

            _autoPlayback.StopAll(_fastTraversal);
            _activeFragmentId = -1;
            ClearTimelineForBoundary();
            _runtime.ResumeInput();
            _suppressInputUntilFrame = Time.frameCount + 2;
            HigurashiDiagnosticLog.Info("Fragment",
                "Opened fragment list read=" +
                _runtime.Memory.GetLocalFlag("LFragmentRead") + " " + RuntimeLocation());
            if (!DriveRuntime(false))
            {
                return;
            }
            CaptureDialogueCheckpoint();
        }

        private void ExitFragmentList()
        {
            if (_runtime == null || _host == null || !_host.FragmentListVisible)
            {
                return;
            }

            ClearTimelineForBoundary();
            AutoSaveFragmentProgress("fragment-list-return-overview");
            if (!_host.ExitFragmentList(_runtime.Memory))
            {
                return;
            }

            _autoPlayback.StopAll(_fastTraversal);
            _activeFragmentId = -1;
            _runtime.ResumeInput();
            _suppressInputUntilFrame = Time.frameCount + 2;
            HigurashiDiagnosticLog.Info("Fragment",
                "Closed fragment list read=" +
                _runtime.Memory.GetLocalFlag("LFragmentRead") + " " + RuntimeLocation());
            if (!DriveRuntime(false))
            {
                return;
            }
            CaptureDialogueCheckpoint();
        }

        private bool AutoSaveFragmentProgress(string reason)
        {
            if (_runtime == null || _host == null ||
                HigurashiActiveChapter.Profile.EpisodeNumber != 8)
            {
                return false;
            }

            var surface = CurrentSaveSurface();
            if (surface != SaveSurface.FragmentChapter &&
                surface != SaveSurface.FragmentList &&
                surface != SaveSurface.FragmentReading &&
                surface != SaveSurface.Story)
            {
                return false;
            }

            HigurashiDiagnosticLog.Info("AutoSave",
                "Fragment progress save reason=" + reason + " " + RuntimeLocation());
            var result = SaveGame(FindOldestOrEmptySlot(201, 203), showToast: false);
            if (result == SaveAttemptResult.SavedMirrorFailed)
            {
                ShowToast(SaveFlowPolicy.SaveResultToast(result, "碎片进度已自动保存"));
            }
            return SaveFlowPolicy.IsPrimaryPersisted(result);
        }

        private void StartSelectedFragment()
        {
            var selectedFragmentId = _host == null ? -1 : _host.SelectedFragmentId;
            if (_runtime == null ||
                !_host.TryStartSelectedFragment(_runtime.Memory, out var scriptName))
            {
                return;
            }

            _activeFragmentId = selectedFragmentId;
            _fragmentSessionId++;
            _timeline.Clear();
            _timelineChapterNumber = Math.Max(0, _runtime.Memory.GetLocalFlag("ChapterNumber"));
            _timelineScope = TimelineScope.Fragment(
                _timelineChapterNumber, selectedFragmentId, _fragmentSessionId);

            _autoPlayback.StopAll(_fastTraversal);
            // Clear the fragment browser BGM and any lingering SE/voice channels
            // so the selected fragment script starts with a clean audio slate.
            _host.StopAllAudio();
            _runtime.CallScriptFromUi(scriptName);
            _suppressInputUntilFrame = Time.frameCount + 2;
            HigurashiDiagnosticLog.Info("Fragment",
                "Started script=" + scriptName + " session=" + _fragmentSessionId +
                " read=" + _runtime.Memory.GetLocalFlag("LFragmentRead") + " page=" +
                _runtime.Memory.GetLocalFlag("LFragmentPage") +
                " clearedFragmentAudio=true " + RuntimeLocation());
            if (!DriveRuntime(false))
            {
                return;
            }
            CaptureDialogueCheckpoint();
        }

        private void EnterChapterTips(bool allUnlocked)
        {
            if (_runtime == null || !_host.ResolveTipsChapterToList(_runtime.Memory, allUnlocked))
            {
                return;
            }

            _runtime.ResumeInput();
            _suppressInputUntilFrame = Time.frameCount + 2;
            DriveRuntime(false);
        }

        private void ContinuePastTips()
        {
            var completedChapter = _host == null
                ? 0
                : ChapterProgressCount(_host.CurrentChapterNumber);
            if (_runtime == null || !_host.ContinuePastTips(_runtime.Memory))
            {
                return;
            }

            _tipsChapterAutoSaveTracker.ResetForNewStoryLifecycle();
            ClearTimelineForBoundary();
            TryPersistChapterJumpUnlockProgress(completedChapter + 1);
            UnlockTipsThroughChapter(Math.Max(0, completedChapter));

            _runtime.ResumeInput();
            _suppressInputUntilFrame = Time.frameCount + 2;
            if (!DriveRuntime(false))
            {
                return;
            }
            CaptureDialogueCheckpoint();
        }

        private void OpenTipsLibrary()
        {
            RefreshUnlockProgressFromSaves();
            if (_runtime == null || _host == null)
            {
                return;
            }

            var unlockedChapter = GetTipsUnlockedChapter();
            if (!_host.HasUnlockedTips(_runtime.Memory, unlockedChapter))
            {
                ShowToast("当前还没有已解锁的 TIPS");
                return;
            }

            var titleCheckpoint = CaptureCurrentCheckpoint();
            if (!_host.OpenTipsLibrary(_runtime.Memory, unlockedChapter))
            {
                return;
            }

            _standaloneTipsTitleCheckpoint = titleCheckpoint;
            CloseAllModals();
            _autoPlayback.StopAll(_fastTraversal);
            SuppressInput();
            HigurashiDiagnosticLog.Info("TIPS",
                "Opened standalone library; unlockedChapter=" + unlockedChapter);
        }

        private void ExitTipsLibrary()
        {
            if (_runtime == null || _host == null)
            {
                return;
            }
            var standalone = _host.TipsLibraryStandalone;
            if (!_host.ExitTips(_runtime.Memory))
            {
                return;
            }

            if (standalone)
            {
                var titleCheckpoint = _standaloneTipsTitleCheckpoint;
                _standaloneTipsTitleCheckpoint = null;
                if (titleCheckpoint != null)
                {
                    RestoreCheckpoint(titleCheckpoint);
                }
                ClearTimelineForBoundary();
                CloseAllModals();
                _extrasVisible = true;
            }
            else if (!_host.TipsChapterVisible)
            {
                // Standalone and in-flow TIPS use different return states. The
                // in-flow list closes back to the four-button chapter screen;
                // resuming the script here would skip that screen and enter the
                // next chapter.
                _runtime.ResumeInput();
                if (!DriveRuntime(false))
                {
                    return;
                }
            }
            SuppressInput();
            HigurashiDiagnosticLog.Info("TIPS",
                "Closed library; standalone=" + standalone);
        }

        private void StartSelectedTip()
        {
            if (_runtime == null || _host == null)
            {
                return;
            }

            var returnCheckpoint = CaptureCurrentCheckpoint();
            var suspendedItems = _timeline.CopyAll(out var suspendedCursor);
            var suspendedTimeline = new SuspendedTimelineState(
                suspendedItems,
                suspendedCursor,
                _timelineChapterNumber,
                _timelineScope,
                _activeFragmentId,
                _fragmentSessionId);
            if (!_host.TryStartSelectedTip(_runtime.Memory, out var scriptName))
            {
                return;
            }

            // Both the chapter-end TIPS flow and the main-menu standalone
            // library must return to the exact list that launched the tip,
            // and keep the caller's rewind timeline strictly isolated.
            _tipsLibraryReturnCheckpoint = returnCheckpoint;
            _tipsLibraryReturnCallDepth = _runtime.CallDepth;
            _tipsSuspendedTimeline = suspendedTimeline;
            _tipSessionId++;
            _timeline.Clear();
            _timelineChapterNumber = Math.Max(0, _runtime.Memory.GetLocalFlag("ChapterNumber"));
            _timelineScope = TimelineScope.Tip(_timelineChapterNumber, _tipSessionId);

            _autoPlayback.StopAll(_fastTraversal);
            _host.StopVoices();
            _runtime.CallScriptFromUi(scriptName);
            HigurashiDiagnosticLog.Info("TIPS",
                "Started script=" + scriptName + " session=" + _tipSessionId +
                " standalone=" + _host.TipsLibraryStandalone);
            _suppressInputUntilFrame = Time.frameCount + 2;
            if (!DriveRuntime(false))
            {
                return;
            }
            CaptureDialogueCheckpoint();
        }

        private void SelectChoice(int index)
        {
            if (_runtime == null || _host == null)
            {
                return;
            }
            var openingChoice = _host.IsOpeningChoice;
            var consoleChoiceMenu = _host.IsConsoleChoiceMenu;
            var badEndingChoice = !openingChoice && !consoleChoiceMenu &&
                                  BadEndingChoicePolicy.IsBadEndingChoice(
                HigurashiActiveChapter.Profile.EpisodeNumber, _runtime.CurrentScriptName, index);
            if (!_host.Choose(index, _runtime.Memory))
            {
                return;
            }

            _autoPlayback.StopAll(_fastTraversal);
            _badEndingState.OnChoiceSelected(badEndingChoice);
            if (badEndingChoice)
            {
                HigurashiDiagnosticLog.Info("Choice",
                    "Bad-ending choice selected; waiting for bad-end return " +
                    RuntimeLocation());
            }
            _runtime.ResumeInput();
            _suppressInputUntilFrame = Time.frameCount + 2;
            if (!DriveRuntime(false))
            {
                return;
            }
            if (openingChoice)
            {
                SaveOpeningPreference();
            }
            if (consoleChoiceMenu && SupportsChapterChoiceMode())
            {
                _settings.choiceMode = (MobileChoiceMode)Mathf.Clamp(index, 0, 2);
                SaveSettings();
            }
            CaptureDialogueCheckpoint();
        }

        private void HandleMovieFinished()
        {
            if (_runtime == null || _runtime.BlockReason != BurikoBlockReason.Host)
            {
                return;
            }

            _runtime.ResumeInput();
            _suppressInputUntilFrame = Time.frameCount + 2;
            if (!DriveRuntime(false))
            {
                return;
            }
            SaveOpeningPreference();
        }

        private HigurashiUserSettings LoadSettings()
        {
            try
            {
                var json = PlayerPrefs.GetString(SettingsKey, string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    var loaded = JsonUtility.FromJson<HigurashiUserSettings>(json) ?? new HigurashiUserSettings();
                    if (loaded.textScale < 50)
                    {
                        loaded.textScale = 100;
                    }
                    if (json.IndexOf("\"autoSave\"", StringComparison.Ordinal) < 0)
                    {
                        loaded.autoSave = true;
                    }
                    if (json.IndexOf("\"choiceMode\"", StringComparison.Ordinal) < 0)
                    {
                        loaded.choiceMode = MobileChoiceMode.AdditionalChoicesWithAnswer;
                    }
                    if (json.IndexOf("\"spriteStyleIndex\"", StringComparison.Ordinal) < 0)
                    {
                        // Migrate the former combined art/background choice into
                        // the new independent global style fields.
                        loaded.spriteStyleIndex = Mathf.Clamp(loaded.artSetIndex, 0, 2);
                        loaded.backgroundStyleIndex = loaded.spriteStyleIndex ==
                            VisualStylePolicy.OriginalPreset ? 1 : 0;
                    }
                    loaded.spriteStyleIndex = Mathf.Clamp(loaded.spriteStyleIndex, 0, 2);
                    loaded.backgroundStyleIndex = Mathf.Clamp(loaded.backgroundStyleIndex, 0, 1);
                    loaded.artSetIndex = loaded.spriteStyleIndex;
                    return loaded;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to load settings: " + exception.Message);
            }
            return new HigurashiUserSettings();
        }

        private void SaveSettings()
        {
            try
            {
                PlayerPrefs.SetString(SettingsKey, JsonUtility.ToJson(_settings));
                PlayerPrefs.Save();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to save settings: " + exception.Message);
            }
        }

        private void ToggleAutoMode()
        {
            if (_autoPlayback.ToggleAutoMode(_fastTraversal))
            {
                ShowToast("自动播放：开");
            }
            else
            {
                ShowToast("自动播放：关");
            }
        }

        private void SaveOpeningPreference()
        {
            if (_runtime == null)
            {
                return;
            }
            var preference = _runtime.Memory.GetGlobalFlag("GVideoOpening");
            if (preference <= 0)
            {
                return;
            }
            PlayerPrefs.SetInt(OpeningPreferenceKey, preference);
            PlayerPrefs.Save();
        }

        private bool CanSaveGame()
        {
            if (_runtime == null || _host == null)
            {
                return false;
            }

            var surface = CurrentSaveSurface();
            return SaveStatePolicy.CanWriteRegularSave(
                       surface, _host.SavingEnabled, _host.InterfaceEnabled) &&
                   SaveStatePolicy.HasStableResumeSummary(surface, SaveSummary());
        }

        private SaveAttemptResult SaveGame(int slot, bool showToast = true, bool updateLatest = true)
        {
            var surface = CurrentSaveSurface();
            HigurashiDiagnosticLog.Info("Save",
                "Requested slot=" + slot + " kind=" + SaveKind(slot) +
                " mirrorLatest=" + updateLatest + " surface=" + surface + " " +
                RuntimeLocation());
            if (!CanSaveGame())
            {
                HigurashiDiagnosticLog.Warning("Save",
                    "Rejected slot=" + slot + " surface=" + surface +
                    " savingEnabled=" + (_host != null && _host.SavingEnabled) +
                    " interfaceEnabled=" + (_host != null && _host.InterfaceEnabled) + " " +
                    RuntimeLocation());
                if (showToast)
                {
                    ShowToast(SaveFlowPolicy.SaveResultToast(SaveAttemptResult.Rejected, null));
                }
                return SaveAttemptResult.Rejected;
            }

            try
            {
                var result = WriteSaveWithLatestMirror(
                    slot, null, SaveKind(slot), "latest-mirror", updateLatest);
                if (showToast)
                {
                    ShowToast(SaveFlowPolicy.SaveResultToast(result, SaveCompletedMessage(slot)));
                }
                RefreshUnlockProgressFromSaves();
                HigurashiDiagnosticLog.Info("Save",
                    "Saved slot=" + slot + " updateLatest=" + updateLatest +
                    " result=" + result + " " + RuntimeLocation());
                return result;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to save game: " + exception);
                HigurashiDiagnosticLog.Warning("Save",
                    "Save failed slot=" + slot + " " + exception.Message);
                if (showToast)
                {
                    ShowToast(SaveFlowPolicy.SaveResultToast(SaveAttemptResult.Failed, null));
                }
                return SaveAttemptResult.Failed;
            }
        }

        /// <summary>
        /// Writes the primary slot, then mirrors it to Latest Save. A primary
        /// failure throws; a mirror failure is reported without touching the
        /// primary file that was already committed.
        /// </summary>
        private SaveAttemptResult WriteSaveWithLatestMirror(
            int slot,
            string summaryOverride,
            string saveReason,
            string mirrorReason,
            bool mirrorLatest)
        {
            WriteSaveGame(slot, summaryOverride, saveReason);
            if (!mirrorLatest || slot == LatestSaveSlot)
            {
                return SaveAttemptResult.Saved;
            }

            try
            {
                WriteSaveGame(LatestSaveSlot, summaryOverride, mirrorReason);
                return SaveAttemptResult.Saved;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to update latest save mirror: " + exception);
                HigurashiDiagnosticLog.Warning("Save",
                    "Latest mirror failed primarySlot=" + slot + " reason=" + mirrorReason +
                    " " + exception.Message);
                return SaveAttemptResult.SavedMirrorFailed;
            }
        }

        /// <summary>
        /// Startup repair of interrupted save commits (slot-N.hgs.bak / .tmp).
        /// Never touches a slot that still has its primary file except to remove
        /// an unvalidated temporary copy.
        /// </summary>
        private void RecoverInterruptedSaveFiles()
        {
            string[] files;
            try
            {
                var directory = Path.Combine(Application.persistentDataPath, "Saves");
                if (!Directory.Exists(directory))
                {
                    return;
                }
                files = Directory.GetFiles(directory);
            }
            catch (Exception exception)
            {
                HigurashiDiagnosticLog.Warning("SaveIO",
                    "Interrupted-save scan failed: " + exception.Message);
                return;
            }

            var targets = SaveFileReplacer.ExtractRecoverableTargets(files);
            SaveFileReplacer.RecoverInterruptedSlots(
                targets,
                onRecovered: (target, recovery) =>
                {
                    if (recovery.RestoredBackup || recovery.RemovedTemporary)
                    {
                        HigurashiDiagnosticLog.Info("SaveIO",
                            "Recovered interrupted save slot=" + Path.GetFileName(target) +
                            " restoredBackup=" + recovery.RestoredBackup +
                            " removedTemp=" + recovery.RemovedTemporary);
                    }
                },
                onError: (target, exception) =>
                {
                    HigurashiDiagnosticLog.Warning("SaveIO",
                        "Interrupted-save recovery failed slot=" + Path.GetFileName(target) +
                        " " + exception.Message);
                });
        }

        private void DeleteSaveSlot(int slot)
        {
            SaveFileReplacer.DeleteSlot(SaveSlotPath(slot));
        }

        private void WriteSaveGame(
            int slot,
            string summaryOverride = null,
            string saveReason = "unspecified")
        {
            if (!IsRecoverableStorySaveState())
            {
                var surface = CurrentSaveSurface();
                HigurashiDiagnosticLog.Warning("SaveIO",
                    "Blocked non-recoverable write slot=" + slot +
                    " reason=" + saveReason + " surface=" + surface + " " +
                    RuntimeLocation());
                throw new InvalidOperationException(
                    "Cannot write a save from non-recoverable surface " + surface + ".");
            }

            var directory = Path.Combine(Application.persistentDataPath, "Saves");
            Directory.CreateDirectory(directory);
            var path = SaveSlotPath(slot);
            var temporaryPath = SaveFileReplacer.TemporaryPathFor(path);
            try
            {
                // Heal any leftover from an interrupted earlier commit before the
                // temporary name is reused.
                SaveFileReplacer.RecoverInterrupted(path);
                using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
                {
                    writer.Write(SaveFileMagic);
                    writer.Write(SaveFileVersion);
                    writer.Write(DateTime.UtcNow.Ticks);
                    writer.Write(_runtime.CurrentScriptName ?? string.Empty);
                    writer.Write(_runtime.CurrentLine);
                    writer.Write(summaryOverride ?? SaveSummary());
                    _runtime.WritePersistentState(stream);
                    _host.WritePersistentState(stream);
                    WriteTimelineState(stream);
                    stream.Flush(true);
                }
                // Rename-only replacement: the previous valid file stays either
                // in place or as slot-N.hgs.bak until the new file is in place.
                SaveFileReplacer.Commit(temporaryPath, path);
            }
            catch
            {
                // A failed write or swap must never leave a partial temp file
                // behind (the previous save is untouched or restored by Commit).
                try
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                catch
                {
                    // Keep the original failure as the reported cause.
                }
                throw;
            }
            HigurashiDiagnosticLog.Info("SaveIO",
                "Write completed slot=" + slot + " reason=" + saveReason +
                " bytes=" + new FileInfo(path).Length + " " + RuntimeLocation());
        }

        private void LoadGame(int slot)
        {
            TryLoadGame(slot, allowInternalFallback: true, showFailureToast: true, successToastOverride: null);
        }

        /// <summary>
        /// Transactional slot load. Any failure rolls the running story, timeline,
        /// return checkpoints, and global progress back to the pre-load state and
        /// returns false, never modifying or deleting the slot file on disk.
        /// Manual loads preserve the existing in-place fallback semantics; quick
        /// load passes <paramref name="allowInternalFallback"/> = false so it walks
        /// its ordered candidate list without overwriting any damaged save file.
        /// </summary>
        private bool TryLoadGame(
            int slot,
            bool allowInternalFallback,
            bool showFailureToast,
            string successToastOverride)
        {
            var path = SaveSlotPath(slot);
            if (!File.Exists(path))
            {
                HigurashiDiagnosticLog.Warning("Load", "Requested empty slot=" + slot);
                if (showFailureToast)
                {
                    ShowToast("该槽位没有存档");
                }
                return false;
            }

            var previousGlobals = _runtime.Memory.CopyGlobalFlags();
            var rollback = new LoadRollbackSnapshot(
                CaptureCurrentCheckpoint(),
                _timeline.CopyAll(out var previousTimelineCursor),
                previousTimelineCursor,
                _timelineChapterNumber,
                _timelineScope,
                _tipsLibraryReturnCheckpoint,
                _tipsLibraryReturnCallDepth,
                _tipsSuspendedTimeline,
                _standaloneTipsTitleCheckpoint,
                _bonusContentReturnCheckpoint,
                _bonusContentReturnCallDepth,
                _tipsChapterAutoSaveTracker.SavedChapter,
                _activeFragmentId,
                _fragmentSessionId,
                _tipSessionId,
                _pendingFragment50ContinuationAutoSave);
            try
            {
                var requestedInfo = ReadSaveSlotInfo(slot);
                HigurashiDiagnosticLog.Info("Load",
                    "Requested slot=" + slot +
                    " savedAt=" + (requestedInfo == null
                        ? "unknown"
                        : requestedInfo.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")) +
                    " savedLocation=" + (requestedInfo == null
                        ? "unknown"
                        : requestedInfo.Script + ":" + requestedInfo.Line));
                RestoreSaveGame(path, out var loadedTimeline, out var loadedTimelineChapter);
                SaveSlotInfo recoveredInfo = null;
                if (IsKnownLegacyTipsBrowserSave(requestedInfo) ||
                    IsKnownInvalidControlFlowSave(requestedInfo) ||
                    !IsRecoverableStorySaveState())
                {
                    if (!allowInternalFallback)
                    {
                        RestoreLoadRollbackState(rollback);
                        HigurashiDiagnosticLog.Warning("Load",
                            "Rejected non-story candidate slot=" + slot);
                        return false;
                    }
                    recoveredInfo = TryRestoreLatestRecoverableStorySlot(
                        slot, out loadedTimeline, out loadedTimelineChapter);
                    if (recoveredInfo == null)
                    {
                        RestoreLoadRollbackState(rollback);
                        if (showFailureToast)
                        {
                            ShowToast("该存档不是可恢复的剧情状态，且没有其他有效存档");
                        }
                        HigurashiDiagnosticLog.Warning("Load",
                            "Rejected non-story save slot=" + slot);
                        return false;
                    }
                }
                // Merge session globals and capture the resumed checkpoint before
                // committing timeline/return-state mutations so any exception can
                // roll back cleanly without leaving half-committed state.
                _runtime.Memory.MergeSessionGlobalFlags(previousGlobals);
                var baseScope = ResolveCurrentTimelineScope(useZeroSessionId: true);
                var committedScope = baseScope;
                if (baseScope.Kind == TimelineScopeKind.FragmentReading)
                {
                    _fragmentSessionId++;
                    committedScope = baseScope.WithSessionId(_fragmentSessionId);
                }
                else if (baseScope.Kind == TimelineScopeKind.TipReading)
                {
                    _tipSessionId++;
                    committedScope = baseScope.WithSessionId(_tipSessionId);
                }
                var loadedCheckpoint = CaptureCurrentCheckpoint(committedScope);
                SyncGlobalTipsProgressWithMemory();
                PersistEpisodeFourBoxFlagsIfChanged();
                _tipsLibraryReturnCheckpoint = null;
                _tipsSuspendedTimeline = null;
                _standaloneTipsTitleCheckpoint = null;
                _bonusContentReturnCheckpoint = null;
                _timeline.Clear();
                _timelineChapterNumber = loadedTimelineChapter;
                if (committedScope.IsRewindable)
                {
                    if (loadedTimeline != null)
                    {
                        for (var i = 0; i < loadedTimeline.Count; i++)
                        {
                            _timeline.Push(loadedTimeline[i].WithScope(committedScope));
                        }
                    }
                    if (!_timeline.TryGetCurrent(out var restoredCurrent) ||
                        restoredCurrent.ChapterNumber != loadedCheckpoint.ChapterNumber ||
                        !string.Equals(restoredCurrent.ScriptName, loadedCheckpoint.ScriptName,
                            StringComparison.OrdinalIgnoreCase) ||
                        restoredCurrent.LineNumber != loadedCheckpoint.LineNumber)
                    {
                        if (restoredCurrent != null &&
                            restoredCurrent.ChapterNumber != loadedCheckpoint.ChapterNumber)
                        {
                            _timeline.Clear();
                        }
                        _timeline.Push(loadedCheckpoint);
                    }
                }
                _timelineChapterNumber = committedScope.ChapterNumber;
                _timelineScope = committedScope;
                if (_host.TipsChapterVisible)
                {
                    _tipsChapterAutoSaveTracker.Restore(ChapterProgressCount(_host.CurrentChapterNumber));
                }
                else
                {
                    _tipsChapterAutoSaveTracker.ResetForNewStoryLifecycle();
                }
                ResetStoryChoiceState();
                _capturedDialogueSerial = _host.DialogueSerial;
                if (recoveredInfo != null && slot == LatestSaveSlot)
                {
                    RepairLatestSaveAfterRecovery(path, recoveredInfo.Summary);
                }
                RefreshUnlockProgressFromSaves();
                _autoPlayback.StopFastTraversal(_fastTraversal);
                _showHelpWhenGameplayStarts = false;
                CloseAllModals();
                _suppressInputUntilFrame = Time.frameCount + 2;
                ShowToast(recoveredInfo != null
                    ? (slot == LatestSaveSlot
                        ? "最新保存异常，已恢复最近有效剧情存档"
                        : "该存档异常，已恢复最近有效剧情存档")
                    : (successToastOverride ?? LoadCompletedMessage(slot)));
                HigurashiDiagnosticLog.Info("Load",
                    "Loaded slot=" + slot + " recoveredSlot=" +
                    (recoveredInfo == null ? -1 : recoveredInfo.Slot) +
                    " scope=" + _timelineScope +
                    " timeline=" + _timeline.Count +
                    " cursor=" + _timeline.Cursor + " " + RuntimeLocation());
                return true;
            }
            catch (Exception exception)
            {
                try
                {
                    RestoreLoadRollbackState(rollback);
                }
                catch
                {
                    // Keep the original load error as the diagnostic root cause.
                }
                Debug.LogWarning("Unable to load game: " + exception);
                HigurashiDiagnosticLog.Warning("Load",
                    "Load failed slot=" + slot + " " + exception.Message);
                if (showFailureToast)
                {
                    ShowToast(LoadFailedToastMessage(exception));
                }
                return false;
            }
        }

        private void RestoreLoadRollbackState(LoadRollbackSnapshot rollback)
        {
            try
            {
                RestoreCheckpoint(rollback.ReturnCheckpoint, preserveSessionGlobals: false);
            }
            finally
            {
                // RestoreCheckpoint overwrites _timelineChapterNumber and _timelineScope
                // with the VM's state; reapply the caller's original timeline & return
                // snapshots afterwards so both rejection and mid-commit failures roll
                // back losslessly.
                _timeline.RestoreAll(rollback.TimelineItems, rollback.TimelineCursor);
                _timelineChapterNumber = rollback.TimelineChapter;
                _timelineScope = rollback.TimelineScope;
                _tipsLibraryReturnCheckpoint = rollback.TipsReturnCheckpoint;
                _tipsLibraryReturnCallDepth = rollback.TipsReturnCallDepth;
                _tipsSuspendedTimeline = rollback.TipsSuspendedTimeline;
                _standaloneTipsTitleCheckpoint = rollback.StandaloneTipsTitleCheckpoint;
                _bonusContentReturnCheckpoint = rollback.BonusContentReturnCheckpoint;
                _bonusContentReturnCallDepth = rollback.BonusContentReturnCallDepth;
                _tipsChapterAutoSaveTracker.Restore(rollback.TipsChapterAutoSaved);
                _activeFragmentId = rollback.ActiveFragmentId;
                _fragmentSessionId = rollback.FragmentSessionId;
                _tipSessionId = rollback.TipSessionId;
                _pendingFragment50ContinuationAutoSave = rollback.PendingFragment50ContinuationAutoSave;
            }
        }

        private static string LoadFailedToastMessage(Exception exception)
        {
            if (exception is SaveEpisodeMismatchException)
            {
                return "该存档不属于当前篇章或无法确认归属";
            }

            return "存档损坏或版本不兼容";
        }

        private void RestoreSaveGame(
            string path,
            out List<RuntimeCheckpoint> loadedTimeline,
            out int loadedTimelineChapter)
        {
            loadedTimeline = new List<RuntimeCheckpoint>();
            loadedTimelineChapter = 0;
            var activeEpisode = HigurashiActiveChapter.Profile.EpisodeNumber;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                var header = ReadSaveHeader(reader);
                if (!ScriptBelongsToCurrentEpisode(header.Script))
                {
                    throw new SaveEpisodeMismatchException(
                        "Save script does not belong to this episode: " + header.Script);
                }
                var vmStart = stream.Position;
                if (!BurikoRuntime.TryReadPersistentProgressFlags(
                        stream,
                        TipsVisibilityPolicy.GlobalProgressFlagName(activeEpisode),
                        out _, out _, out _, out _,
                        out var vmFrames, out _, out var vmGlobals))
                {
                    throw new InvalidDataException(
                        "Save VM state failed recoverability pre-check.");
                }
                if (HasForeignEpisodeProgressFlag(vmGlobals, activeEpisode))
                {
                    throw new SaveEpisodeMismatchException(
                        "Save VM global flags belong to another episode.");
                }
                if (!ValidateSavedFrames(vmFrames))
                {
                    throw new InvalidDataException(
                        "Save VM call stack frames do not match active episode scripts.");
                }
                stream.Position = vmStart;
                // Stop every old channel once VM pre-check passes so BGM/SE from
                // the pre-load scene cannot leak into the restored scene.
                _host.StopAllAudio();
                _runtime.ReadPersistentState(stream);
                RestoreLegacyEpisodeEightFragmentState();
                RestoreActiveEpisodeEightFragment();
                // Art/audio choices are app-wide preferences. Sync them into
                // memory before ReadPersistentState loads textures, and re-sync
                // flags/audio afterwards without calling ReloadVisualAssets
                // (which would discard the HHP4 _lastRealBackgroundAspect).
                _host.ApplySettings(_runtime.Memory, reloadVisualAssets: false);
                _host.ReadPersistentState(stream, _runtime.Memory);
                var hasProvenOwnership = HasProvenEpisodeOwnership(
                    vmFrames,
                    _host.LastRestoredStateHadEpisodeId,
                    activeEpisode,
                    _host.FragmentChapterVisible || _host.FragmentListVisible,
                    vmGlobals,
                    activeEpisode);
                if (!hasProvenOwnership &&
                    _runtime.Memory.GetGlobalFlag("GFlag_GameClear") != 0)
                {
                    throw new SaveEpisodeMismatchException(
                        "Legacy shared-script save without HHE0 cannot prove episode ownership for GFlag_GameClear.");
                }
                _host.ApplySettings(_runtime.Memory, reloadVisualAssets: false);
                loadedTimelineChapter = Math.Max(0, _runtime.Memory.GetLocalFlag("ChapterNumber"));
                var expectedScope = ResolveCurrentTimelineScope(useZeroSessionId: true);
                loadedTimeline = ReadPersistedTimeline(
                    stream,
                    loadedTimelineChapter,
                    expectedScope,
                    _runtime.Memory.GetLocalFlag("LFragmentRead"),
                    _runtime.Memory.GetLocalFlag("FragmentRead51"),
                    _runtime.Memory.GetLocalFlag("LFragment51NoticeShown"),
                    _runtime.Memory.GetLocalFlag("LFragmentMiss"));
            }
            HigurashiDiagnosticLog.Info("LoadIO",
                "State restored file=" + Path.GetFileName(path) + " surface=" +
                CurrentSaveSurface() + " " + RuntimeLocation());
        }

        private void RestoreLegacyEpisodeEightFragmentState()
        {
            if (_runtime == null ||
                !EpisodeEightFragmentContinuationPolicy.RestoreMissingFragmentDefaults(
                    HigurashiActiveChapter.Profile.EpisodeNumber, _runtime.Memory))
            {
                return;
            }

            HigurashiDiagnosticLog.Warning("Load",
                "Restored missing init globals for a legacy EP08 fragment save " +
                RuntimeLocation());
        }

        private void RestoreActiveEpisodeEightFragment()
        {
            _activeFragmentId = -1;
            _pendingFragment50ContinuationAutoSave = false;
            if (_runtime == null || HigurashiActiveChapter.Profile.EpisodeNumber != 8)
            {
                return;
            }

            var fragmentId = ResolveActiveFragmentIdFromRuntime();
            if (fragmentId > 0)
            {
                _activeFragmentId = fragmentId;
                HigurashiDiagnosticLog.Info("Load",
                    "Restored active fragment " + fragmentId + " " + RuntimeLocation());
            }
        }

        private bool IsRecoverableStorySaveState()
        {
            if (_runtime == null || _host == null)
            {
                return false;
            }

            var surface = CurrentSaveSurface();
            return SaveStatePolicy.IsRecoverableStorySave(
                       surface, _host.SavingEnabled, _host.InterfaceEnabled) &&
                   SaveStatePolicy.HasStableResumeSummary(surface, SaveSummary());
        }

        private SaveSurface CurrentSaveSurface()
        {
            if (_runtime == null || _host == null ||
                _runtime.BlockReason == BurikoBlockReason.Faulted)
            {
                return SaveSurface.Faulted;
            }
            if (_runtime.BlockReason == BurikoBlockReason.Completed)
            {
                return SaveSurface.Completed;
            }
            if (_host.TitleVisible) return SaveSurface.Title;
            if (_host.CreditsVisible) return SaveSurface.Credits;
            if (_host.MovieVisible) return SaveSurface.Movie;
            if (_host.TipsListVisible) return SaveSurface.TipsList;
            if (_host.TipReading) return SaveSurface.TipReading;
            if (_host.FragmentListVisible) return SaveSurface.FragmentList;
            if (_host.FragmentChapterVisible) return SaveSurface.FragmentChapter;
            if (_host.ChapterPreviewVisible) return SaveSurface.ChapterPreview;
            if (_host.TipsChapterVisible) return SaveSurface.TipsChapter;
            if (_host.ChoiceVisible) return SaveSurface.Choice;
            if (IsBonusContentScript(_runtime.CurrentScriptName)) return SaveSurface.BonusContent;
            if (IsFragmentReadingScript(_runtime.CurrentScriptName, _runtime.Memory))
            {
                return SaveSurface.FragmentReading;
            }
            if (SaveStatePolicy.IsRuntimeControlScript(_runtime.CurrentScriptName))
            {
                return SaveSurface.Title;
            }
            return SaveSurface.Story;
        }

        private bool IsBonusContentScript(string scriptName)
        {
            return !string.IsNullOrWhiteSpace(scriptName) &&
                   string.Equals(scriptName, BonusContentScript,
                       StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsFragmentReadingScript(string scriptName, BurikoMemory memory)
        {
            if (memory == null || memory.GetLocalFlag("LFragmentLoop") <= 0 ||
                string.IsNullOrWhiteSpace(scriptName))
            {
                return false;
            }

            return scriptName.StartsWith("_kakera", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(scriptName, "kakera_miss", StringComparison.OrdinalIgnoreCase);
        }

        private SaveSlotInfo TryRestoreLatestRecoverableStorySlot(
            int excludedSlot,
            out List<RuntimeCheckpoint> loadedTimeline,
            out int loadedTimelineChapter)
        {
            loadedTimeline = new List<RuntimeCheckpoint>();
            loadedTimelineChapter = 0;
            var candidates = new[]
            {
                0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
                101, 102, 103, 201, 202, 203
            };
            var saves = new List<SaveSlotInfo>();
            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (candidate == excludedSlot)
                {
                    continue;
                }

                var info = ReadSaveSlotInfo(candidate);
                if (info != null && info.Timestamp > DateTime.MinValue &&
                    !IsKnownLegacyTipsBrowserSave(info) &&
                    !IsKnownInvalidControlFlowSave(info))
                {
                    saves.Add(info);
                }
            }
            saves.Sort((left, right) => right.Timestamp.CompareTo(left.Timestamp));

            for (var i = 0; i < saves.Count; i++)
            {
                try
                {
                    HigurashiDiagnosticLog.Info("Load",
                        "Trying recovery candidate slot=" + saves[i].Slot +
                        " savedLocation=" + saves[i].Script + ":" + saves[i].Line);
                    RestoreSaveGame(
                        SaveSlotPath(saves[i].Slot),
                        out var candidateTimeline,
                        out var candidateChapter);
                    if (IsRecoverableStorySaveState())
                    {
                        loadedTimeline = candidateTimeline;
                        loadedTimelineChapter = candidateChapter;
                        HigurashiDiagnosticLog.Info("Load",
                            "Accepted recovery candidate slot=" + saves[i].Slot +
                            " surface=" + CurrentSaveSurface());
                        return saves[i];
                    }
                    HigurashiDiagnosticLog.Warning("Load",
                        "Rejected recovery candidate slot=" + saves[i].Slot +
                        " surface=" + CurrentSaveSurface());
                }
                catch (Exception exception)
                {
                    HigurashiDiagnosticLog.Warning("Load",
                        "Recovery candidate failed slot=" + saves[i].Slot + " " + exception.Message);
                }
            }
            return null;
        }

        private void RepairLatestSaveAfterRecovery(string invalidPath, string recoveredSummary)
        {
            try
            {
                var backup = invalidPath + ".invalid-" +
                             DateTime.UtcNow.Ticks + ".bak";
                if (File.Exists(invalidPath))
                {
                    File.Copy(invalidPath, backup, false);
                }
                WriteSaveGame(LatestSaveSlot, recoveredSummary, "recovery-repair");
                HigurashiDiagnosticLog.Info("Load",
                    "Repaired latest save; backup=" + Path.GetFileName(backup));
            }
            catch (Exception exception)
            {
                HigurashiDiagnosticLog.Warning("Load",
                    "Unable to repair latest save: " + exception.Message);
            }
        }

        private bool SaveChapterCompletionProgress(int chapter)
        {
            try
            {
                var summary = "第 " + Math.Max(1, chapter) + " 章完成（TIPS 已解锁）";
                // The primary auto-save slot is what protects the completed
                // chapter; a failed Latest mirror is logged and reported but the
                // committed primary is never rolled back or re-written.
                var completion = WriteSaveWithLatestMirror(
                    FindOldestOrEmptySlot(201, 203), summary, "chapter-complete",
                    "chapter-complete-latest", true);
                _lastChapterCompletionSaveResult = completion;
                RefreshUnlockProgressFromSaves();
                HigurashiDiagnosticLog.Info("Save",
                    "Saved chapter completion chapter=" + chapter + " result=" + completion +
                    " " + RuntimeLocation());
                return true;
            }
            catch (Exception exception)
            {
                _lastChapterCompletionSaveResult = SaveAttemptResult.Failed;
                Debug.LogWarning("Unable to save chapter completion: " + exception);
                HigurashiDiagnosticLog.Warning("Save",
                    "Chapter completion save failed chapter=" + chapter + " " + exception.Message);
                return false;
            }
        }

        private void WriteTimelineState(Stream output)
        {
            var all = _timeline.CopyThroughCurrent();
            var chapter = Math.Max(0, _runtime.Memory.GetLocalFlag("ChapterNumber"));
            var currentScope = ResolveCurrentTimelineScope();
            var sameScope = new List<RuntimeCheckpoint>(all.Length);
            if (currentScope.IsRewindable)
            {
                for (var i = 0; i < all.Length; i++)
                {
                    if (all[i] != null &&
                        all[i].ChapterNumber == chapter &&
                        TimelineIsolationPolicy.CanRewindTo(currentScope, all[i].Scope))
                    {
                        sameScope.Add(all[i]);
                    }
                }
            }

            var selected = new List<RuntimeCheckpoint>();
            if (sameScope.Count > 0)
            {
                // Always preserve the current scope's first dialogue, then keep
                // the most recent checkpoints up to the compact persistence limit.
                selected.Add(sameScope[0]);
                var start = Math.Max(1, sameScope.Count - (PersistedTimelineLimit - 1));
                for (var i = start; i < sameScope.Count; i++)
                {
                    selected.Add(sameScope[i]);
                }
            }

            using (var writer = new BinaryWriter(output, System.Text.Encoding.UTF8, true))
            {
                writer.Write(SaveTimelineMagic);
                writer.Write(chapter);
                writer.Write(selected.Count);
                for (var i = 0; i < selected.Count; i++)
                {
                    WritePersistedCheckpoint(writer, selected[i]);
                }
            }
        }

        private enum PersistedTimelineEntryDecision
        {
            Keep,
            SkipCrossScope,
            RejectTimeline
        }

        private List<RuntimeCheckpoint> ReadPersistedTimeline(
            Stream input,
            int expectedChapterNumber,
            TimelineScope expectedScope,
            int expectedFragmentReadCount,
            int expectedFragment51Read,
            int expectedFragment51NoticeShown,
            int expectedFragmentMiss)
        {
            var result = new List<RuntimeCheckpoint>();
            if (!input.CanSeek || input.Length - input.Position < sizeof(int) * 3)
            {
                return result;
            }

            var start = input.Position;
            try
            {
                var activeEpisode = HigurashiActiveChapter.Profile.EpisodeNumber;
                var globalFlagName = TipsVisibilityPolicy.GlobalProgressFlagName(activeEpisode);
                var inspectedEntries = new List<KeyValuePair<RuntimeCheckpoint, bool>>();
                using (var reader = new BinaryReader(input, System.Text.Encoding.UTF8, true))
                {
                    if (reader.ReadInt32() != SaveTimelineMagic)
                    {
                        input.Position = start;
                        return result;
                    }
                    var chapter = reader.ReadInt32();
                    var count = reader.ReadInt32();
                    if (chapter != expectedChapterNumber || count < 0 || count > PersistedTimelineLimit)
                    {
                        HigurashiDiagnosticLog.Warning("Load",
                            "Ignored mismatched saved rewind timeline chapter=" + chapter +
                            " expected=" + expectedChapterNumber + " count=" + count);
                        return result;
                    }
                    for (var i = 0; i < count; i++)
                    {
                        var checkpoint = ReadPersistedCheckpoint(reader, chapter);
                        var decision = InspectPersistedTimelineCheckpoint(
                            checkpoint,
                            expectedChapterNumber,
                            expectedScope,
                            expectedFragmentReadCount,
                            expectedFragment51Read,
                            expectedFragment51NoticeShown,
                            expectedFragmentMiss,
                            activeEpisode,
                            globalFlagName);
                        if (decision == PersistedTimelineEntryDecision.RejectTimeline)
                        {
                            HigurashiDiagnosticLog.Warning("Load",
                                "Ignored corrupted or cross-episode saved rewind timeline at index=" + i);
                            result.Clear();
                            return result;
                        }
                        inspectedEntries.Add(new KeyValuePair<RuntimeCheckpoint, bool>(
                            checkpoint,
                            decision == PersistedTimelineEntryDecision.Keep));
                    }
                }
                var keptPairs = TimelineIsolationPolicy.FilterLatestContiguousScopeSuffix(
                    inspectedEntries,
                    pair => pair.Value,
                    out var discardedCount);
                for (var i = 0; i < keptPairs.Count; i++)
                {
                    result.Add(keptPairs[i].Key);
                }
                if (discardedCount > 0)
                {
                    HigurashiDiagnosticLog.Info("Load",
                        "Filtered " + discardedCount +
                        " legacy cross-scope or pre-boundary timeline checkpoint(s) for scope=" +
                        expectedScope + " kept=" + result.Count);
                }
            }
            catch (Exception exception)
            {
                result.Clear();
                HigurashiDiagnosticLog.Warning("Load",
                    "Ignored unreadable saved rewind timeline: " + exception.Message);
            }
            return result;
        }

        private PersistedTimelineEntryDecision InspectPersistedTimelineCheckpoint(
            RuntimeCheckpoint checkpoint,
            int expectedChapterNumber,
            TimelineScope expectedScope,
            int expectedFragmentReadCount,
            int expectedFragment51Read,
            int expectedFragment51NoticeShown,
            int expectedFragmentMiss,
            int activeEpisode,
            string globalFlagName)
        {
            if (checkpoint == null || checkpoint.RuntimeState == null ||
                checkpoint.PresentationState == null)
            {
                return PersistedTimelineEntryDecision.RejectTimeline;
            }

            using (var runtimeStream = new MemoryStream(checkpoint.RuntimeState, false))
            using (var hostStream = new MemoryStream(checkpoint.PresentationState, false))
            {
                if (!BurikoRuntime.TryReadPersistentProgressFlags(
                        runtimeStream, globalFlagName,
                        out var innerChapter, out var hasInnerChapter, out _, out _,
                        out var frames, out _, out var globalFlags) ||
                    !ValidateSavedFrames(frames) ||
                    HasForeignEpisodeProgressFlag(globalFlags, activeEpisode))
                {
                    return PersistedTimelineEntryDecision.RejectTimeline;
                }

                var normalizedInnerChapter = Math.Max(0, hasInnerChapter ? innerChapter : 0);
                if (normalizedInnerChapter != expectedChapterNumber)
                {
                    return PersistedTimelineEntryDecision.RejectTimeline;
                }

                if (!UnityBurikoHost.TryInspectPersistentState(hostStream, out var hostSummary))
                {
                    return PersistedTimelineEntryDecision.RejectTimeline;
                }

                if (!HasProvenEpisodeOwnership(frames, hostSummary, globalFlags, activeEpisode))
                {
                    return PersistedTimelineEntryDecision.RejectTimeline;
                }

                var frameScripts = new string[frames.Count];
                for (var i = 0; i < frames.Count; i++)
                {
                    frameScripts[i] = frames[i].ScriptName;
                }

                var entryIsNonRewindable =
                    hostSummary.TitleVisible ||
                    hostSummary.ChapterPreviewVisible ||
                    hostSummary.TipsChapterVisible ||
                    hostSummary.TipsListVisible ||
                    hostSummary.FragmentChapterVisible ||
                    hostSummary.FragmentListVisible;
                var entryIsTipScript =
                    hostSummary.TipReading ||
                    TimelineIsolationPolicy.HasTipScriptInCallStack(frameScripts);
                var entryFragmentId = activeEpisode == 8 && !entryIsNonRewindable && !entryIsTipScript
                    ? EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(frameScripts)
                    : -1;
                var entryScope = TimelineIsolationPolicy.ResolveScope(
                    new TimelineSurfaceDescriptor(
                        activeEpisode,
                        normalizedInnerChapter,
                        entryFragmentId,
                        hostSummary.TipReading,
                        entryIsTipScript,
                        entryIsNonRewindable));

                var entryFragmentReadCount = 0;
                var entryFragment51Read = 0;
                var entryFragment51NoticeShown = 0;
                var entryFragmentMiss = 0;
                if (expectedScope.Kind == TimelineScopeKind.FragmentReading &&
                    entryScope.Kind == TimelineScopeKind.FragmentReading)
                {
                    runtimeStream.Position = 0;
                    BurikoRuntime.TryReadPersistentLocalFlag(
                        runtimeStream, "LFragmentRead", out entryFragmentReadCount);
                    runtimeStream.Position = 0;
                    BurikoRuntime.TryReadPersistentLocalFlag(
                        runtimeStream, "FragmentRead51", out entryFragment51Read);
                    runtimeStream.Position = 0;
                    BurikoRuntime.TryReadPersistentLocalFlag(
                        runtimeStream, "LFragment51NoticeShown", out entryFragment51NoticeShown);
                    runtimeStream.Position = 0;
                    BurikoRuntime.TryReadPersistentLocalFlag(
                        runtimeStream, "LFragmentMiss", out entryFragmentMiss);
                }

                return TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
                    expectedScope,
                    entryScope,
                    expectedFragmentReadCount,
                    entryFragmentReadCount,
                    expectedFragment51Read,
                    entryFragment51Read,
                    expectedFragment51NoticeShown,
                    entryFragment51NoticeShown,
                    expectedFragmentMiss,
                    entryFragmentMiss)
                    ? PersistedTimelineEntryDecision.Keep
                    : PersistedTimelineEntryDecision.SkipCrossScope;
            }
        }

        private static void WritePersistedCheckpoint(BinaryWriter writer, RuntimeCheckpoint checkpoint)
        {
            writer.Write(checkpoint.AppendNext);
            writer.Write(checkpoint.ScriptName ?? string.Empty);
            writer.Write(checkpoint.LineNumber);
            WriteCompressedCheckpointBytes(writer, checkpoint.RuntimeState);
            WriteCompressedCheckpointBytes(writer, checkpoint.PresentationState);
        }

        private static RuntimeCheckpoint ReadPersistedCheckpoint(BinaryReader reader, int chapter)
        {
            var appendNext = reader.ReadBoolean();
            var scriptName = reader.ReadString();
            var lineNumber = reader.ReadInt32();
            var runtimeState = ReadCheckpointBytes(reader, "runtime");
            var presentationState = ReadCheckpointBytes(reader, "presentation");
            return new RuntimeCheckpoint(chapter, appendNext, scriptName, lineNumber,
                runtimeState, presentationState);
        }

        private static byte[] ReadCheckpointBytes(BinaryReader reader, string description)
        {
            var originalLength = reader.ReadInt32();
            var compressedLength = reader.ReadInt32();
            if (originalLength < 0 || originalLength > 32 * 1024 * 1024 ||
                compressedLength < 0 || compressedLength > 32 * 1024 * 1024)
            {
                throw new InvalidDataException("Invalid saved " + description + " checkpoint size.");
            }
            var compressed = reader.ReadBytes(compressedLength);
            if (compressed.Length != compressedLength)
            {
                throw new EndOfStreamException("Incomplete saved " + description + " checkpoint.");
            }
            using (var input = new MemoryStream(compressed, false))
            using (var gzip = new GZipStream(input, CompressionMode.Decompress))
            using (var output = new MemoryStream(originalLength))
            {
                gzip.CopyTo(output);
                var bytes = output.ToArray();
                if (bytes.Length != originalLength)
                {
                    throw new InvalidDataException("Saved " + description + " checkpoint length mismatch.");
                }
                return bytes;
            }
        }

        private static void WriteCompressedCheckpointBytes(BinaryWriter writer, byte[] bytes)
        {
            bytes = bytes ?? Array.Empty<byte>();
            byte[] compressed;
            using (var output = new MemoryStream())
            {
                using (var gzip = new GZipStream(
                           output, System.IO.Compression.CompressionLevel.Fastest, true))
                {
                    gzip.Write(bytes, 0, bytes.Length);
                }
                compressed = output.ToArray();
            }
            writer.Write(bytes.Length);
            writer.Write(compressed.Length);
            writer.Write(compressed);
        }

        private SaveSlotInfo ReadSaveSlotInfo(int slot)
        {
            var path = SaveSlotPath(slot);
            if (!File.Exists(path))
            {
                return null;
            }
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, false))
                {
                    var info = ReadSaveHeader(reader);
                    return new SaveSlotInfo(slot, info.Timestamp, info.Script, info.Line, info.Summary);
                }
            }
            catch
            {
                return new SaveSlotInfo(slot, DateTime.MinValue, string.Empty, 0, "存档不可读取");
            }
        }

        private static SaveSlotInfo ReadSaveHeader(BinaryReader reader)
        {
            if (reader.ReadInt32() != SaveFileMagic || reader.ReadInt32() != SaveFileVersion)
            {
                throw new InvalidDataException("Unsupported Higurashi iOS save file.");
            }
            return new SaveSlotInfo(
                -1,
                new DateTime(reader.ReadInt64(), DateTimeKind.Utc).ToLocalTime(),
                reader.ReadString(),
                reader.ReadInt32(),
                reader.ReadString());
        }

        private static bool IsKnownLegacyTipsBrowserSave(SaveSlotInfo info)
        {
            return info != null && SaveStatePolicy.IsKnownLegacyTipsBrowserSave(
                info.Script, info.Summary);
        }

        private static bool IsKnownInvalidControlFlowSave(SaveSlotInfo info)
        {
            return info != null && SaveStatePolicy.IsKnownInvalidControlFlowSave(
                info.Script, info.Summary);
        }

        private int FindLatestSaveSlot()
        {
            var result = -1;
            var newest = DateTime.MinValue;
            for (var slot = 0; slot <= 10; slot++)
            {
                var info = ReadSaveSlotInfo(slot);
                if (info != null && info.Timestamp > newest)
                {
                    newest = info.Timestamp;
                    result = slot;
                }
            }
            var quick = FindLatestSlot(101, 103);
            var quickInfo = quick >= 0 ? ReadSaveSlotInfo(quick) : null;
            if (quickInfo != null && quickInfo.Timestamp > newest)
            {
                newest = quickInfo.Timestamp;
                result = quick;
            }
            var automatic = FindLatestSlot(201, 203);
            var automaticInfo = automatic >= 0 ? ReadSaveSlotInfo(automatic) : null;
            if (automaticInfo != null && automaticInfo.Timestamp > newest)
            {
                result = automatic;
            }
            return result;
        }

        private int FindLatestSlot(int first, int last)
        {
            var result = -1;
            var newest = DateTime.MinValue;
            for (var slot = first; slot <= last; slot++)
            {
                var info = ReadSaveSlotInfo(slot);
                if (info != null && info.Timestamp > newest)
                {
                    newest = info.Timestamp;
                    result = slot;
                }
            }
            return result;
        }

        private int FindOldestOrEmptySlot(int first, int last)
        {
            var result = first;
            var oldest = DateTime.MaxValue;
            for (var slot = first; slot <= last; slot++)
            {
                var info = ReadSaveSlotInfo(slot);
                if (info == null)
                {
                    return slot;
                }
                if (info.Timestamp < oldest)
                {
                    oldest = info.Timestamp;
                    result = slot;
                }
            }
            return result;
        }

        private void SaveQuickGame()
        {
            SaveGame(FindOldestOrEmptySlot(101, 103));
        }

        private void LoadLatestQuickGame()
        {
            // Readable headers only: a damaged, truncated, cross-episode, or
            // non-story newest slot must never shadow a valid older candidate,
            // and damaged player saves are never overwritten or deleted.
            var probe = new[]
            {
                QuickLoadCandidatePolicy.LatestSlot,
                QuickLoadCandidatePolicy.LegacyLatestSlot,
                QuickLoadCandidatePolicy.FirstQuickSlot,
                QuickLoadCandidatePolicy.FirstQuickSlot + 1,
                QuickLoadCandidatePolicy.LastQuickSlot,
                QuickLoadCandidatePolicy.FirstAutoSlot,
                QuickLoadCandidatePolicy.FirstAutoSlot + 1,
                QuickLoadCandidatePolicy.LastAutoSlot,
                2, 3, 4, 5, 6, 7, 8, 9, 10
            };
            var states = new List<QuickLoadSlotState>(probe.Length);
            for (var i = 0; i < probe.Length; i++)
            {
                var candidateSlot = probe[i];
                var exists = File.Exists(SaveSlotPath(candidateSlot));
                var info = exists ? ReadSaveSlotInfo(candidateSlot) : null;
                var readable = IsReadableSaveInfo(info) &&
                    !IsKnownLegacyTipsBrowserSave(info) &&
                    !IsKnownInvalidControlFlowSave(info);
                states.Add(new QuickLoadSlotState(
                    candidateSlot,
                    exists,
                    readable,
                    readable ? info.Timestamp.ToUniversalTime().Ticks : 0L));
            }

            var plan = QuickLoadCandidatePolicy.BuildPlan(states);
            if (!plan.HasAnyPrimarySave)
            {
                ShowToast(QuickLoadCandidatePolicy.NoUsableSaveToast(false));
                return;
            }

            for (var i = 0; i < plan.Candidates.Count; i++)
            {
                var slot = plan.Candidates[i];
                var announcement = QuickLoadCandidatePolicy.LoadedFallbackToast(
                    plan.PrimaryExpectedSlot, slot);
                HigurashiDiagnosticLog.Info("Load",
                    "Quick-load candidate " + (i + 1) + "/" + plan.Candidates.Count +
                    " slot=" + slot + " primaryExpected=" + plan.PrimaryExpectedSlot);
                if (TryLoadGame(
                        slot,
                        allowInternalFallback: false,
                        showFailureToast: false,
                        successToastOverride: announcement))
                {
                    if (announcement != null)
                    {
                        HigurashiDiagnosticLog.Warning("Load",
                            "Quick-load fell back from slot=" + plan.PrimaryExpectedSlot +
                            " to slot=" + slot);
                    }
                    return;
                }
            }

            // Every candidate failed; each attempt rolled back, so the running
            // story, timeline, global progress, and all save files stay intact.
            ShowToast(QuickLoadCandidatePolicy.NoUsableSaveToast(true));
        }

        private static bool IsReadableSaveInfo(SaveSlotInfo info)
        {
            return info != null && info.Timestamp > DateTime.MinValue;
        }

        private AutoSaveAttemptOutcome MaybeAutoSave(bool force)
        {
            var precheck = SaveFlowPolicy.ClassifyAutoSave(
                _settings != null && _settings.autoSave,
                CanSaveGame(),
                force,
                _dialoguesSinceAutoSave,
                Time.unscaledTime - _lastAutoSaveAt);
            if (precheck != AutoSaveAttemptOutcome.Saved)
            {
                if (force)
                {
                    HigurashiDiagnosticLog.Info("AutoSave",
                        "Forced auto-save outcome=" + precheck + " enabled=" +
                        (_settings != null && _settings.autoSave) +
                        " surface=" + CurrentSaveSurface() + " " + RuntimeLocation());
                }
                return precheck;
            }

            HigurashiDiagnosticLog.Info("AutoSave",
                "Triggered force=" + force + " dialogues=" + _dialoguesSinceAutoSave +
                " surface=" + CurrentSaveSurface() + " " + RuntimeLocation());
            var attempt = SaveGame(FindOldestOrEmptySlot(201, 203), showToast: false);
            var outcome = SaveFlowPolicy.FromSaveAttempt(attempt);
            if (SaveFlowPolicy.IsPrimaryPersisted(outcome))
            {
                _dialoguesSinceAutoSave = 0;
                _lastAutoSaveAt = Time.unscaledTime;
            }
            HigurashiDiagnosticLog.Info("AutoSave",
                "Completed force=" + force + " outcome=" + outcome + " " + RuntimeLocation());
            return outcome;
        }

        private void ReturnToTitle(bool autoSave = true, bool discardUnsavedProgress = false)
        {
            if (_titleCheckpoint == null)
            {
                ShowToast("主菜单状态尚未准备完成");
                return;
            }
            var mirrorWarningToast = (string)null;
            if (autoSave && !discardUnsavedProgress)
            {
                // Honor the auto-save setting and the real save capability, and
                // never leave the scene after a failed save unless the player
                // explicitly chose to discard the progress.
                var decision = ReturnToTitleSavePolicy.Decide(
                    _settings != null && _settings.autoSave, CanSaveGame());
                var attempt = SaveAttemptResult.Rejected;
                if (decision == ReturnToTitleSaveDecision.SaveBeforeReturn)
                {
                    attempt = SaveGame(FindOldestOrEmptySlot(201, 203), showToast: false);
                    if (SaveFlowPolicy.IsPrimaryPersisted(attempt))
                    {
                        _dialoguesSinceAutoSave = 0;
                        _lastAutoSaveAt = Time.unscaledTime;
                    }
                }
                var outcome = ReturnToTitleSavePolicy.ToOutcome(decision, attempt);
                HigurashiDiagnosticLog.Info("AutoSave",
                    "Return-to-title save decision=" + decision + " attempt=" + attempt +
                    " outcome=" + outcome + " " + RuntimeLocation());
                if (ReturnToTitleSavePolicy.Resolve(outcome, false) ==
                    ReturnToTitleAction.StayAndOfferRetryOrDiscard)
                {
                    _returnTitleSaveFailed = true;
                    ShowToast(ReturnToTitleSavePolicy.SaveFailedToast());
                    return;
                }
                if (outcome == ReturnToTitleSaveOutcome.SavedMirrorFailed)
                {
                    mirrorWarningToast = SaveFlowPolicy.SaveResultToast(
                        SaveAttemptResult.SavedMirrorFailed, "已自动保存进度");
                }
            }
            _returnTitleSaveFailed = false;
            _host.StopAllAudio();
            _showHelpWhenGameplayStarts = false;
            _autoPlayback.StopAll(_fastTraversal);
            _activeFragmentId = -1;
            _pendingFragment50ContinuationAutoSave = false;
            _tipsChapterAutoSaveTracker.ResetForNewStoryLifecycle();
            ClearTimelineForBoundary();
            ResetStoryChoiceState();
            _tipsLibraryReturnCheckpoint = null;
            _tipsSuspendedTimeline = null;
            _standaloneTipsTitleCheckpoint = null;
            _bonusContentReturnCheckpoint = null;
            RestoreCheckpoint(_titleCheckpoint);
            CloseAllModals();
            _suppressInputUntilFrame = Time.frameCount + 2;
            if (!string.IsNullOrEmpty(mirrorWarningToast))
            {
                ShowToast(mirrorWarningToast);
            }
        }

        private static string SaveCompletedMessage(int slot)
        {
            if (slot >= 201) return "自动保存完成";
            if (slot >= 101) return "快速保存完成";
            if (slot == 0 || slot == LatestSaveSlot) return "最新保存已更新";
            return "已保存到文件 " + (slot - 1).ToString("00");
        }

        private static string LoadCompletedMessage(int slot)
        {
            if (slot >= 201) return "已读取自动存档 " + (slot - 200);
            if (slot >= 101) return "已读取快速存档 " + (slot - 100);
            if (slot == 0 || slot == LatestSaveSlot) return "已读取最新保存";
            return "已读取文件 " + (slot - 1).ToString("00");
        }

        private static string SaveKind(int slot)
        {
            if (slot >= 201) return "auto";
            if (slot >= 101) return "quick";
            if (slot == LatestSaveSlot || slot == 0) return "latest";
            return "manual";
        }

        private string SaveSlotPath(int slot)
        {
            return Path.Combine(Application.persistentDataPath, "Saves", "slot-" + slot + ".hgs");
        }

        private string SaveSummary()
        {
            var fragmentProgress = HigurashiActiveChapter.Profile.EpisodeNumber == 8 && _runtime != null &&
                (_host.FragmentChapterVisible || _host.FragmentListVisible ||
                 _runtime.Memory.GetLocalFlag("LFragmentLoop") > 0 ||
                 _runtime.Memory.GetLocalFlag("LFragmentRead") > 0);

            var text = string.IsNullOrEmpty(_host.Speaker)
                ? _host.Dialogue
                : _host.Speaker + "　" + _host.Dialogue;
            text = (text ?? string.Empty).Replace('\n', ' ').Replace('\r', ' ').Trim();
            text = text.Length <= 80 ? text : text.Substring(0, 80) + "…";
            return fragmentProgress
                ? "已阅读碎片 " + Math.Max(0, _runtime.Memory.GetLocalFlag("LFragmentRead")) +
                  "个 " + (string.IsNullOrEmpty(text) ? "碎片编织中" : text)
                : text;
        }

        private void ExportDiagnosticLog()
        {
            try
            {
                var path = HigurashiDiagnosticLog.CreateExport(
                    Application.persistentDataPath,
                    BuildDiagnosticReport());
                if (IOSDiagnosticLogExporter.Share(path))
                {
                    ShowToast("系统日志已生成，请选择保存或分享");
                }
                else
                {
                    ShowToast("系统日志已保存到 Documents/logs");
                }
            }
            catch (Exception exception)
            {
                HigurashiDiagnosticLog.Warning("Export", exception.Message);
                ShowToast("系统日志导出失败");
            }
        }

        private string BuildDiagnosticReport()
        {
            var builder = new System.Text.StringBuilder(2048);
            builder.AppendLine("Higurashi iOS diagnostic report");
            builder.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
            builder.AppendLine("Episode: " + HigurashiActiveChapter.Profile.EpisodeCode);
            builder.AppendLine("Product: " + HigurashiActiveChapter.Profile.ProductName);
            builder.AppendLine("App version: " + Application.version);
            builder.AppendLine("Unity: " + Application.unityVersion);
            builder.AppendLine("Platform: " + Application.platform);
            builder.AppendLine("OS: " + SystemInfo.operatingSystem);
            builder.AppendLine("Device model: " + SystemInfo.deviceModel);
            builder.AppendLine("Device type: " + SystemInfo.deviceType);
            builder.AppendLine("CPU: " + SystemInfo.processorType + " x" + SystemInfo.processorCount);
            builder.AppendLine("Memory MB: " + SystemInfo.systemMemorySize);
            builder.AppendLine("Graphics: " + SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceVersion);
            builder.AppendLine("Screen: " + Screen.width + "x" + Screen.height + " @" + Screen.dpi + "dpi");
            builder.AppendLine("Safe area: " + Screen.safeArea);
            builder.AppendLine("Orientation: " + Screen.orientation);
            builder.AppendLine("Runtime: " + RuntimeLocation());
            builder.AppendLine("Save surface: " + CurrentSaveSurface() +
                               " savingEnabled=" + (_host != null && _host.SavingEnabled) +
                               " interfaceEnabled=" + (_host != null && _host.InterfaceEnabled));
            builder.AppendLine("Timeline: count=" + _timeline.Count + " cursor=" + _timeline.Cursor +
                               " chapterFloor=" + _timelineChapterNumber);
            builder.AppendLine("UI: title=" + (_host != null && _host.TitleVisible) +
                               " gameplay=" + (_host != null && _host.GameplayUiVisible) +
                               " window=" + (_host != null && _host.WindowVisible) +
                               " tipsList=" + (_host != null && _host.TipsListVisible) +
                               " tipReading=" + (_host != null && _host.TipReading) +
                               " chapterPreview=" + (_host != null && _host.ChapterPreviewVisible) +
                               " fragmentChapter=" + (_host != null && _host.FragmentChapterVisible) +
                               " fragmentList=" + (_host != null && _host.FragmentListVisible));
            builder.AppendLine("Fragments: active=" +
                               (_runtime != null && _runtime.Memory.GetLocalFlag("LFragmentLoop") > 0) +
                               " read=" + (_runtime == null
                                   ? 0
                                   : _runtime.Memory.GetLocalFlag("LFragmentRead")) +
                               " page=" + (_host == null ? 0 : _host.FragmentPage));
            if (_settings != null)
            {
                builder.AppendLine("Settings: artSet=" + _settings.artSetIndex +
                                   " lipSync=" + _settings.lipSync +
                                   " autoSave=" + _settings.autoSave +
                                   " bgmVolume=" + _settings.bgmVolume +
                                   " voiceVolume=" + _settings.voiceVolume +
                                   " presentation=" + _settings.presentationMode);
            }
            builder.AppendLine("Unlocks: chapterJump=" + PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0) +
                               " tips=" + PlayerPrefs.GetInt(TipsUnlockedChapterKey, 0) +
                               " tipsGlobal=" + ReadPersistedGlobalTipsProgress() +
                               " tipsMenu=" + IsTipsMenuUnlocked +
                               " bonus=" + IsBonusContentUnlocked +
                               " gameClear=" + (_runtime != null
                                   ? _runtime.Memory.GetGlobalFlag("GFlag_GameClear")
                                   : 0));
            builder.AppendLine("Data installed: " +
                               DataPackImportService.IsInstalled(Application.persistentDataPath));
            builder.AppendLine("Save slots:");
            AppendSaveDiagnostics(builder);
            return builder.ToString();
        }

        private void AppendSaveDiagnostics(System.Text.StringBuilder builder)
        {
            var groups = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
                101, 102, 103, 201, 202, 203 };
            for (var i = 0; i < groups.Length; i++)
            {
                var info = ReadSaveSlotInfo(groups[i]);
                if (info == null)
                {
                    continue;
                }
                builder.AppendLine("  slot=" + groups[i] + " time=" +
                                   info.Timestamp.ToString("yyyy-MM-dd HH:mm:ss") +
                                   " kind=" + SaveKind(groups[i]) +
                                   " script=" + info.Script + " line=" + info.Line +
                                   " legacyTipsBrowser=" + IsKnownLegacyTipsBrowserSave(info));
            }
        }

        private string RuntimeLocation()
        {
            if (_runtime == null)
            {
                return "runtime=null";
            }
            return "script=" + (_runtime.CurrentScriptName ?? string.Empty) +
                   " line=" + _runtime.CurrentLine +
                   " chapter=" + _runtime.Memory.GetLocalFlag("ChapterNumber") +
                   " block=" + _runtime.BlockReason;
        }

        private string BuildDiagnosticState(string reason)
        {
            return reason + " episode=" + HigurashiActiveChapter.Profile.EpisodeCode +
                   " app=" + Application.version + " unity=" + Application.unityVersion +
                   " device=" + SystemInfo.deviceModel + " os=" + SystemInfo.operatingSystem +
                   " screen=" + Screen.width + "x" + Screen.height + " " + RuntimeLocation();
        }

        private sealed class SaveSlotInfo
        {
            public SaveSlotInfo(int slot, DateTime timestamp, string script, int line, string summary)
            {
                Slot = slot;
                Timestamp = timestamp;
                Script = script;
                Line = line;
                Summary = summary;
            }

            public int Slot { get; }
            public DateTime Timestamp { get; }
            public string Script { get; }
            public int Line { get; }
            public string Summary { get; }
        }

        private string FormatRuntimeFault()
        {
            return "Buriko runtime fault at " + _runtime.CurrentScriptName + ":" +
                   _runtime.CurrentLine + "\n" + _runtime.LastError;
        }

        private sealed class RuntimeCheckpoint
        {
            public RuntimeCheckpoint(
                int chapterNumber,
                bool appendNext,
                string scriptName,
                int lineNumber,
                byte[] runtimeState,
                byte[] presentationState,
                TimelineScope scope = default)
            {
                ChapterNumber = Math.Max(0, chapterNumber);
                AppendNext = appendNext;
                ScriptName = scriptName ?? string.Empty;
                LineNumber = Math.Max(0, lineNumber);
                RuntimeState = runtimeState ?? Array.Empty<byte>();
                PresentationState = presentationState ?? Array.Empty<byte>();
                Scope = scope;
            }

            public int ChapterNumber { get; }
            public bool AppendNext { get; }
            public string ScriptName { get; }
            public int LineNumber { get; }
            public byte[] RuntimeState { get; }
            public byte[] PresentationState { get; }
            public TimelineScope Scope { get; }

            public RuntimeCheckpoint WithScope(TimelineScope scope)
            {
                return new RuntimeCheckpoint(
                    ChapterNumber, AppendNext, ScriptName, LineNumber,
                    RuntimeState, PresentationState, scope);
            }
        }

        private sealed class SuspendedTimelineState
        {
            public SuspendedTimelineState(
                RuntimeCheckpoint[] items,
                int cursor,
                int chapterNumber,
                TimelineScope scope,
                int activeFragmentId,
                int fragmentSessionId)
            {
                Items = items ?? Array.Empty<RuntimeCheckpoint>();
                Cursor = cursor;
                ChapterNumber = chapterNumber;
                Scope = scope;
                ActiveFragmentId = activeFragmentId;
                FragmentSessionId = fragmentSessionId;
            }

            public RuntimeCheckpoint[] Items { get; }
            public int Cursor { get; }
            public int ChapterNumber { get; }
            public TimelineScope Scope { get; }
            public int ActiveFragmentId { get; }
            public int FragmentSessionId { get; }
        }

        private sealed class LoadRollbackSnapshot
        {
            public LoadRollbackSnapshot(
                RuntimeCheckpoint returnCheckpoint,
                RuntimeCheckpoint[] timelineItems,
                int timelineCursor,
                int timelineChapter,
                TimelineScope timelineScope,
                RuntimeCheckpoint tipsReturnCheckpoint,
                int tipsReturnCallDepth,
                SuspendedTimelineState tipsSuspendedTimeline,
                RuntimeCheckpoint standaloneTipsTitleCheckpoint,
                RuntimeCheckpoint bonusContentReturnCheckpoint,
                int bonusContentReturnCallDepth,
                int tipsChapterAutoSaved,
                int activeFragmentId,
                int fragmentSessionId,
                int tipSessionId,
                bool pendingFragment50ContinuationAutoSave)
            {
                ReturnCheckpoint = returnCheckpoint;
                TimelineItems = timelineItems ?? Array.Empty<RuntimeCheckpoint>();
                TimelineCursor = timelineCursor;
                TimelineChapter = timelineChapter;
                TimelineScope = timelineScope;
                TipsReturnCheckpoint = tipsReturnCheckpoint;
                TipsReturnCallDepth = tipsReturnCallDepth;
                TipsSuspendedTimeline = tipsSuspendedTimeline;
                StandaloneTipsTitleCheckpoint = standaloneTipsTitleCheckpoint;
                BonusContentReturnCheckpoint = bonusContentReturnCheckpoint;
                BonusContentReturnCallDepth = bonusContentReturnCallDepth;
                TipsChapterAutoSaved = tipsChapterAutoSaved;
                ActiveFragmentId = activeFragmentId;
                FragmentSessionId = fragmentSessionId;
                TipSessionId = tipSessionId;
                PendingFragment50ContinuationAutoSave = pendingFragment50ContinuationAutoSave;
            }

            public RuntimeCheckpoint ReturnCheckpoint { get; }
            public RuntimeCheckpoint[] TimelineItems { get; }
            public int TimelineCursor { get; }
            public int TimelineChapter { get; }
            public TimelineScope TimelineScope { get; }
            public RuntimeCheckpoint TipsReturnCheckpoint { get; }
            public int TipsReturnCallDepth { get; }
            public SuspendedTimelineState TipsSuspendedTimeline { get; }
            public RuntimeCheckpoint StandaloneTipsTitleCheckpoint { get; }
            public RuntimeCheckpoint BonusContentReturnCheckpoint { get; }
            public int BonusContentReturnCallDepth { get; }
            public int TipsChapterAutoSaved { get; }
            public int ActiveFragmentId { get; }
            public int FragmentSessionId { get; }
            public int TipSessionId { get; }
            public bool PendingFragment50ContinuationAutoSave { get; }
        }
    }
}
