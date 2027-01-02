using Higurashi.IOS.Data;
using Higurashi.IOS.Input;
using Higurashi.IOS.Playback;
using Higurashi.IOS.Buriko;
using Higurashi.IOS.Compatibility;
using Higurashi.IOS.Persistence;
using System.Text;

internal static class Program
{
    private static int Main()
    {
        var tests = new Action[]
        {
            SingleTapAdvances,
            SingleFingerLeftSwipeAdvances,
            SingleFingerRightSwipeReturnsToPreviousTextBox,
            SingleFingerSwipeRecoversAfterMissingRelease,
            SwipeUpOpensHistory,
            ThreeFingerLeftStartsFastForward,
            ThreeFingerRightStartsFastRewind,
            NewTouchStopsFastTraversal,
            TimelineClearsFutureBranch,
            TimelineHonorsCapacity,
            TimelineCopiesOnlyThroughCurrent,
            TimelineCanPreserveChapterFloor,
            TimelineCanDiscardFutureForScriptReplay,
            AutoAdvanceDelayStartsAfterReveal,
            AutoAdvanceDelayResetsForNewDialogue,
            AutoAdvanceWaitsForVoiceCompletion,
            MessageSpeedOverrideMatchesPcIntegerSemantics,
            LayerFilterPolicyMatchesPcMatrices,
            SceneLayerBatchPreservesOnlyPreparedLayers,
            SavePolicyRejectsContentBrowsers,
            SavePolicyRejectsRuntimeControlScripts,
            SavePolicyKeepsExplicitResumePoints,
            FastTraversalRendersOneStepPerTick,
            SafePathRejectsTraversal,
            AssetCascadeFallsBackInOrder,
            CompiledScriptHeaderIsParsed,
            ChapterProfilesHaveWholeZipFingerprints,
            AllEpisodeChapterJumpMapsMatchOriginalFlows,
            EpisodeEightChapterProgressMapsToOriginalFlow,
            EpisodeEightFragmentContinuationRecoversOnlyUnexpectedFinalExit,
            EpisodeEightLegacyFragmentSaveRestoresMissingGlobals,
            OpeningChoiceLocalizationRecognizesEpisodeEight,
            HideConsoleCgPolicyMatchesPcModSkipImage,
            RichTextSizeNormalizeConvertsRelativeToAbsolute,
            PresentationAspectUsesDeclaredCanvasBeforeBackground,
            PresentationModeFollowsBackgroundStyle,
            FragmentMenusAndFadesFollowBackgroundStyle,
            PresentationAspectFollowsSceneTexture,
            RyukishiSpritePlacementMatchesPcRevert,
            TipsVisibilityMatchesPcTipsData,
            SharedDecorationLayersFitInsideFrame,
            EndrollStaffTexturesNeverShrinkAsDecoration,
            EpisodeEightSeriesLogoSkipsUntranslatedOriginal,
            ConsoleChoiceMenuLocalizationAndClassification,
            BadEndingChoicesMatchOriginalFlows,
            StoryChoiceLocalizationCoversAllStoryBranches,
            StoryChoiceResultMirrorsOriginalEngineFlags,
            MobileOptionNamesAreLocalized,
            VisualStylePresetsStayConsistent,
            PcUnifiedCascadeMatchesPcFormula,
            TitleAssetsResolveInEveryStyleCombo,
            RichTextRevealCountsSkipTags,
            RichTextRevealNeverSplitsTag,
            RichTextRevealHandlesLineContinueAppend,
            BurikoTextContinuationFollowsPreviousMode,
            Episode02OperationCatalogNormalizesShiftedModCodes,
            Episode03OperationCatalogNormalizesShiftedModCodes,
            Episode04OperationCatalogNormalizesShiftedCodes,
            Episode05OperationCatalogNormalizesShiftedCodes,
            Episode06OperationCatalogNormalizesShiftedCodes,
            Episode07OperationCatalogNormalizesShiftedCodes,
            Episode08OperationCatalogNormalizesFragmentCodes,
            NegativeFilmOperationsRemainAvailableForAllEpisodes,
            BurikoRuntimeExecutesDialogueAndFlags,
            BurikoRuntimeCommitsPresentationAtWaitBoundaries,
            BurikoRuntimeCallsAndReturnsFromScript,
            BurikoRuntimeCallsFragmentScriptFromUi,
            BurikoRuntimeSnapshotRestoresExecutionAndMemory,
            BurikoRuntimePersistentStateRoundTrips,
            FragmentProgressPersistentStateRoundTrips,
            BurikoPersistentStateMetadataReadsChapter,
            BurikoPersistentStateMetadataReadsGlobalTipsProgress,
            BurikoRuntimeHandlesModCrossScriptSectionCall,
            BurikoRuntimeHandlesEpisode04ReturnOperation,
            BurikoMemoryInitializesTextColorToWhite,
            EndrollWaitPolicyClampsPostFadeBlackAndRunawayWaits,
            UnexpectedChapterPreviewRedirectsToTitleOnlyWhenUnauthorized,
            TitleInteractionCooldownPreventsImmediateAccidentalTap,
            BurikoRuntimeTracksCurrentSectionAndClampsWait,
            BurikoRuntimeForwardsSetValidityOfSavingToHost,
            BurikoRuntimeJumpSectionClearsStackAndScopeWhileShiftSectionPreservesThem,
            BurikoRuntimeRestorePreservesSectionNameFromBytecodeOffset,
            BurikoMemoryMergeSessionGlobalFlagsPreservesMonotonicAndInitGlobals,
            BurikoMemoryMergeSessionGlobalFlagsAllowsRedBlueBoxReset,
            BurikoPersistentProgressMetadataExposesCallStackAndScriptMembership,
            BurikoPersistentProgressRejectsOutOfRangeFrameAndInvalidBlockReason,
            BurikoValidateFramesRejectsMidInstructionAndMismatchedLineOffsets,
            TipsVisibilityPolicyCountModelDomainsAreDisjointAcrossEpisodes,
            TipsVisibilityPolicyEpisodeOwnershipDistinguishesCrossAndSameEpisodeSaves,
            ChapterCompletionAutoSaveTrackerDedupesVisitAndResetsAcrossLifecycles,
            ChapterJumpUnlockProgressClampsAtEpisodeCountAcrossAllEpisodes,
            BadEndingTrackingStateResetsOnReturnRewindAndAllowsRepeatedRetries,
            LipSyncPersistencePolicyNormalizesTransientFramesAndRespectsRestExpressions,
            ChapterNewTipsButtonAlwaysUsesScopeNewOnlyRegardlessOfLegacyScope,
            MoviePlaybackSessionHandlesPrepareTimeoutStaleCallbacksAndPause,
            MoviePlaybackPolicyResolvesDirectAudioVolumeAndMuteSafely,
            SceneViewportResetAppliesOnlyToNonSkippedSceneChanges,
            SceneShakePolicyMatchesPcEarlyAndLateEpisodeFormulas,
            TimelineCopyAllAndRestoreAllPreserveItemsAndCursor,
            EpisodeEightFragmentCallStackResolutionCoversDirectContinuationHelperAndMiss,
            TimelineIsolationPolicySeparatesFragmentsRepeatsMainStoryAndTips,
            TimelineIsolationPolicyFiltersLegacyPersistedCheckpointsAcrossScopesAndSessions,
            AutoPlaybackControllerSuspendsDeadlineAcrossModalsSettingsHistoryAndPause,
            AutoPlaybackControllerEnforcesFastTraversalMutualExclusionAndRestoreReset,
            BurikoRuntimeExposesTopToBottomScriptNamesForCallStackResolution,
            AutoPlaybackControllerKeepsAutoAdvanceSuspendedAcrossFocusLossAndPause,
            TimelineIsolationPolicyKeepsOnlyLatestContiguousScopeSuffixInLegacyHistory,
            TouchGestureInterpreterSuppressesMultiTouchSinglePointerLeakAndLateThreeFingerJoin,
            SaveFileReplacerCreatesReplacesAndLeavesNoTemporaryFiles,
            SaveFileReplacerFaultInjectionNeverLosesThePreviousValidSave,
            SaveFileReplacerRecoversInterruptedCommitsWithoutDestroyingValidSaves,
            ReturnToTitleSavePolicyRespectsSettingAndNeverHidesFailedSave,
            DataPackInstallInspectorDetectsMissingIncompleteAndReadyInstalls,
            QuickLoadCandidatePolicySkipsUnreadableSlotsAndKeepsLatestPriority,
            StartupLifecycleControllerPreservesInitialFaultAndGatesReimportWithoutRetryLoop,
            StartupLifecycleControllerShortCircuitsInstallProbeAcrossRunningIdleAndImportFrames,
            RuntimeSessionOverlayStateClearsAllStaleCheckpointsAcrossFaultAndReimport,
            SaveFileReplacerSafeDeletePreventsOldBackupResurrectionAndIsolatesRecovery,
            BurikoValidityFlagsDefaultToAllowedAndRoundTripAcrossSavesAndResets,
            ScriptInputValidityPolicySeparatesCanInputCanSkipEndrollAndWaitForInput,
            TouchInputRouterSuppressesMixedHudStoryMultiTouchAndConsumesFastStopOnHud,
            HudFastForwardStopsImmediatelyOnFirstSecondAndThirdFramesUnderBothUpdateOrders,
            ExternalFastStartRejectsResidualMovedPreservesThreeFingerAndProtectsSuppressionAndOverlays,
            FastTraversalBoundaryPolicyStopsSameFrameAcrossAllOriginsAndMenusWithoutManualNotify,
            ThreeFingerReleaseAfterNaturalStopStaysDisarmedAcrossEndedCanceledFocusAndReuse,
            ChapterBundleIdentifierPolicyRejectsSingleOverrideForAllModeAndPreservesDefaults
        };

        foreach (var test in tests)
        {
            test();
            Console.WriteLine("PASS " + test.Method.Name);
        }

        Console.WriteLine($"{tests.Length} smoke tests passed.");
        return 0;
    }

    private static void SingleTapAdvances()
    {
        var input = new TouchGestureInterpreter();
        Equal(NovelInputAction.None, Frame(input, 0, false, P(1, 500, 300, PointerPhase.Began)));
        Equal(NovelInputAction.Advance, Frame(input, 0.1, false, P(1, 502, 301, PointerPhase.Ended)));
    }

    private static void MessageSpeedOverrideMatchesPcIntegerSemantics()
    {
        Equal(-1, MessageSpeedPolicy.ScriptOverride(false, 128));
        Equal(0, MessageSpeedPolicy.ScriptOverride(true, 16));
        Equal(50, MessageSpeedPolicy.ScriptOverride(true, 128));
        Equal(100, MessageSpeedPolicy.ScriptOverride(true, 255));
        Equal(54f, MessageSpeedPolicy.CharactersPerSecond(50, -1));
        Equal(18f, MessageSpeedPolicy.CharactersPerSecond(50, 0));
        Equal(54f, MessageSpeedPolicy.CharactersPerSecond(0, 50));
    }

    private static void LayerFilterPolicyMatchesPcMatrices()
    {
        True(LayerFilterPolicy.TryResolve("night", out var night));
        Equal(222, night.Rr);
        Equal(222, night.Gg);
        Equal(256, night.Bb);
        True(LayerFilterPolicy.TryResolve("grayscale", out var grayscale));
        Equal(55, grayscale.Rr);
        Equal(185, grayscale.Rg);
        Equal(18, grayscale.Rb);
        True(LayerFilterPolicy.TryResolve("128,64,32", out var diagonal));
        Equal(128, diagonal.Rr);
        Equal(64, diagonal.Gg);
        Equal(32, diagonal.Bb);
        True(!LayerFilterPolicy.TryResolve("unsupported", out _));
    }

    private static void NegativeFilmOperationsRemainAvailableForAllEpisodes()
    {
        for (var episode = 1; episode <= 8; episode++)
        {
            BurikoOperationCatalog.ConfigureForEpisode(episode);
            BurikoOperationSpecification negative = default;
            BurikoOperationSpecification fadeFilm = default;
            var foundNegative = false;
            var foundFadeFilm = false;
            for (short rawCode = 0; rawCode < 256; rawCode++)
            {
                try
                {
                    var specification = BurikoOperationCatalog.Get(rawCode);
                    if (specification.Name == "Negative")
                    {
                        negative = specification;
                        foundNegative = true;
                    }
                    else if (specification.Name == "FadeFilm")
                    {
                        fadeFilm = specification;
                        foundFadeFilm = true;
                    }
                }
                catch (ArgumentOutOfRangeException)
                {
                    // Sparse operation tables contain unused raw codes.
                }
            }
            True(foundNegative);
            Equal("Negative", negative.Name);
            Equal("ib", negative.Signature);
            True(foundFadeFilm);
            Equal("FadeFilm", fadeFilm.Name);
            Equal("ib", fadeFilm.Signature);
        }
        BurikoOperationCatalog.ConfigureForEpisode(1);
    }
    private static void Episode02OperationCatalogNormalizesShiftedModCodes()
    {
        BurikoOperationCatalog.ConfigureForEpisode(2);
        var loading = BurikoOperationCatalog.Get(122);
        Equal((short)148, loading.Code);
        Equal("SetValidityOfLoading", loading.Name);
        Equal("b", loading.Signature);

        var voice = BurikoOperationCatalog.Get(132);
        Equal((short)130, voice.Code);
        Equal("ModPlayVoiceLS", voice.Name);
        Equal("iisib", voice.Signature);

        BurikoOperationCatalog.ConfigureForEpisode(1);
        Equal("ModPlayVoiceLS", BurikoOperationCatalog.Get(130).Name);
    }

    private static void Episode03OperationCatalogNormalizesShiftedModCodes()
    {
        BurikoOperationCatalog.ConfigureForEpisode(3);
        var loading = BurikoOperationCatalog.Get(122);
        Equal((short)148, loading.Code);
        Equal("SetValidityOfLoading", loading.Name);

        var voice = BurikoOperationCatalog.Get(132);
        Equal((short)130, voice.Code);
        Equal("ModPlayVoiceLS", voice.Name);
        Equal("iisib", voice.Signature);

        BurikoOperationCatalog.ConfigureForEpisode(1);
    }

    private static void Episode04OperationCatalogNormalizesShiftedCodes()
    {
        BurikoOperationCatalog.ConfigureForEpisode(4);
        Equal((short)150, BurikoOperationCatalog.Get(10).Code);
        Equal("Return", BurikoOperationCatalog.Get(10).Name);
        Equal((short)10, BurikoOperationCatalog.Get(11).Code);
        Equal("Wait", BurikoOperationCatalog.Get(11).Name);
        Equal((short)16, BurikoOperationCatalog.Get(17).Code);
        Equal("OutputLine", BurikoOperationCatalog.Get(17).Name);
        Equal((short)148, BurikoOperationCatalog.Get(123).Code);
        Equal("SetValidityOfLoading", BurikoOperationCatalog.Get(123).Name);
        Equal((short)130, BurikoOperationCatalog.Get(133).Code);
        Equal("ModPlayVoiceLS", BurikoOperationCatalog.Get(133).Name);
        Equal((short)147, BurikoOperationCatalog.Get(150).Code);
        Equal("ModGenericCall", BurikoOperationCatalog.Get(150).Name);
        BurikoOperationCatalog.ConfigureForEpisode(1);
    }

    private static void Episode05OperationCatalogNormalizesShiftedCodes()
    {
        BurikoOperationCatalog.ConfigureForEpisode(5);
        Equal((short)150, BurikoOperationCatalog.Get(10).Code);
        Equal("Return", BurikoOperationCatalog.Get(10).Name);
        Equal((short)10, BurikoOperationCatalog.Get(11).Code);
        Equal("Wait", BurikoOperationCatalog.Get(11).Name);
        Equal((short)151, BurikoOperationCatalog.Get(23).Code);
        Equal("DisplayWindow", BurikoOperationCatalog.Get(23).Name);
        Equal((short)55, BurikoOperationCatalog.Get(57).Code);
        Equal("DrawBustshot", BurikoOperationCatalog.Get(57).Name);
        Equal((short)152, BurikoOperationCatalog.Get(60).Code);
        Equal("ChangeBustshot", BurikoOperationCatalog.Get(60).Name);
        Equal((short)148, BurikoOperationCatalog.Get(125).Code);
        Equal("SetValidityOfLoading", BurikoOperationCatalog.Get(125).Name);
        Equal((short)130, BurikoOperationCatalog.Get(135).Code);
        Equal("ModPlayVoiceLS", BurikoOperationCatalog.Get(135).Name);
        Equal((short)147, BurikoOperationCatalog.Get(152).Code);
        Equal("ModGenericCall", BurikoOperationCatalog.Get(152).Name);
        BurikoOperationCatalog.ConfigureForEpisode(1);
    }

    private static void Episode06OperationCatalogNormalizesShiftedCodes()
    {
        BurikoOperationCatalog.ConfigureForEpisode(6);
        Equal((short)150, BurikoOperationCatalog.Get(10).Code);
        Equal("Return", BurikoOperationCatalog.Get(10).Name);
        Equal((short)151, BurikoOperationCatalog.Get(23).Code);
        Equal("DisplayWindow", BurikoOperationCatalog.Get(23).Name);
        Equal((short)153, BurikoOperationCatalog.Get(24).Code);
        Equal("HideWindow", BurikoOperationCatalog.Get(24).Name);
        Equal((short)154, BurikoOperationCatalog.Get(26).Code);
        Equal("SetColorOfMessage", BurikoOperationCatalog.Get(26).Name);
        Equal((short)155, BurikoOperationCatalog.Get(54).Code);
        Equal("RotateBG", BurikoOperationCatalog.Get(54).Name);
        Equal((short)152, BurikoOperationCatalog.Get(63).Code);
        Equal("ChangeBustshot", BurikoOperationCatalog.Get(63).Name);
        Equal((short)156, BurikoOperationCatalog.Get(97).Code);
        Equal("GetRandomNumber", BurikoOperationCatalog.Get(97).Name);
        Equal((short)148, BurikoOperationCatalog.Get(129).Code);
        Equal("SetValidityOfLoading", BurikoOperationCatalog.Get(129).Name);
        Equal((short)130, BurikoOperationCatalog.Get(139).Code);
        Equal("ModPlayVoiceLS", BurikoOperationCatalog.Get(139).Name);
        Equal((short)147, BurikoOperationCatalog.Get(156).Code);
        Equal("ModGenericCall", BurikoOperationCatalog.Get(156).Name);
        BurikoOperationCatalog.ConfigureForEpisode(1);
    }

    private static void Episode07OperationCatalogNormalizesShiftedCodes()
    {
        BurikoOperationCatalog.ConfigureForEpisode(7);
        Equal((short)157, BurikoOperationCatalog.Get(131).Code);
        Equal("DrawFragment", BurikoOperationCatalog.Get(131).Name);
        Equal((short)158, BurikoOperationCatalog.Get(132).Code);
        Equal("StopFragment", BurikoOperationCatalog.Get(132).Name);
        Equal((short)159, BurikoOperationCatalog.Get(133).Code);
        Equal("DrawSpriteFixedSize", BurikoOperationCatalog.Get(133).Name);
        Equal((short)160, BurikoOperationCatalog.Get(134).Code);
        Equal("DrawSpriteWithFilteringFixedSize", BurikoOperationCatalog.Get(134).Name);
        Equal((short)161, BurikoOperationCatalog.Get(135).Code);
        Equal("Update", BurikoOperationCatalog.Get(135).Name);
        Equal((short)127, BurikoOperationCatalog.Get(141).Code);
        Equal("ModCallScriptSection", BurikoOperationCatalog.Get(141).Name);
        Equal((short)130, BurikoOperationCatalog.Get(144).Code);
        Equal("ModPlayVoiceLS", BurikoOperationCatalog.Get(144).Name);
        Equal((short)147, BurikoOperationCatalog.Get(161).Code);
        Equal("ModGenericCall", BurikoOperationCatalog.Get(161).Name);
        BurikoOperationCatalog.ConfigureForEpisode(1);
    }

    private static void SceneLayerBatchPreservesOnlyPreparedLayers()
    {
        var tracker = new SceneLayerBatchTracker();
        tracker.Prepare(2);
        tracker.Prepare(1);
        tracker.Prepare(2);
        Equal(2, tracker.Count);

        var prepared = tracker.ConsumeForSceneChange();
        Equal(2, prepared.Length);
        Equal(1, prepared[0]);
        Equal(2, prepared[1]);
        Equal(0, tracker.Count);

        tracker.Prepare(7);
        tracker.Prepare(8);
        tracker.Discard(7);
        var remaining = tracker.ConsumeForSceneChange();
        Equal(1, remaining.Length);
        Equal(8, remaining[0]);

        tracker.Prepare(7);
        tracker.Commit();
        Equal(0, tracker.Count);
        Equal(0, tracker.ConsumeForSceneChange().Length);
    }

    private static void SavePolicyRejectsContentBrowsers()
    {
        Equal(true, SaveStatePolicy.CanWriteRegularSave(SaveSurface.Story, true, true));
        Equal(false, SaveStatePolicy.CanWriteRegularSave(SaveSurface.TipsList, true, true));
        Equal(false, SaveStatePolicy.CanWriteRegularSave(SaveSurface.TipReading, true, true));
        Equal(true, SaveStatePolicy.CanWriteRegularSave(SaveSurface.FragmentChapter, true, true));
        Equal(true, SaveStatePolicy.CanWriteRegularSave(SaveSurface.FragmentList, true, true));
        Equal(true, SaveStatePolicy.CanWriteRegularSave(SaveSurface.FragmentReading, true, true));
        Equal(true, SaveStatePolicy.CanWriteRegularSave(SaveSurface.BonusContent, true, true));
        Equal(false, SaveStatePolicy.CanWriteRegularSave(SaveSurface.Story, false, true));
        Equal(true, SaveStatePolicy.IsKnownLegacyTipsBrowserSave(
            "flow", "OP 动画中包含剧透，是否要启用？"));
        Equal(true, SaveStatePolicy.IsKnownLegacyTipsBrowserSave(
            "flow", "开场动画包含剧透，要播放吗？"));
        Equal(false, SaveStatePolicy.IsKnownLegacyTipsBrowserSave(
            "onik_002", "OP 动画中包含剧透，是否要启用？"));
        Equal(false, SaveStatePolicy.IsKnownLegacyTipsBrowserSave(
            "flow", "第 1 章完成（TIPS 已解锁）"));
    }

    private static void SavePolicyKeepsExplicitResumePoints()
    {
        Equal(true, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.Story, true, true));
        Equal(true, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.Choice, true, true));
        Equal(true, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.TipsChapter, true, true));
        Equal(true, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.FragmentList, true, true));
        Equal(true, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.FragmentReading, true, true));
        Equal(true, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.BonusContent, true, true));
        Equal(false, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.Story, false, true));
        Equal(false, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.TipsList, true, true));
        Equal(false, SaveStatePolicy.IsRecoverableStorySave(SaveSurface.Title, true, true));
    }

    private static void SavePolicyRejectsRuntimeControlScripts()
    {
        Equal(true, SaveStatePolicy.IsRuntimeControlScript("flow"));
        Equal(true, SaveStatePolicy.IsRuntimeControlScript("FLOW"));
        Equal(true, SaveStatePolicy.IsRuntimeControlScript("init"));
        Equal(true, SaveStatePolicy.IsRuntimeControlScript("&opening"));
        Equal(false, SaveStatePolicy.IsRuntimeControlScript("onik_002"));
        Equal(true, SaveStatePolicy.IsKnownInvalidControlFlowSave("flow", string.Empty));
        Equal(true, SaveStatePolicy.IsKnownInvalidControlFlowSave("init", "   "));
        Equal(false, SaveStatePolicy.IsKnownInvalidControlFlowSave(
            "flow", "第 1 章完成（TIPS 已解锁）"));
        Equal(false, SaveStatePolicy.IsKnownInvalidControlFlowSave("onik_002", string.Empty));
        Equal(false, SaveStatePolicy.HasStableResumeSummary(SaveSurface.Story, string.Empty));
        Equal(false, SaveStatePolicy.HasStableResumeSummary(SaveSurface.Story, "   "));
        Equal(true, SaveStatePolicy.HasStableResumeSummary(SaveSurface.Story, "剧情台词"));
        Equal(true, SaveStatePolicy.HasStableResumeSummary(SaveSurface.Choice, string.Empty));
        Equal(true, SaveStatePolicy.HasStableResumeSummary(SaveSurface.TipsChapter, string.Empty));
    }

    private static void EpisodeEightChapterProgressMapsToOriginalFlow()
    {
        var jumpValues = new[] { 0, 3, 5, 7, 8, 11, 13, 15, 17, 19 };
        var completionValues = new[] { 2, 4, 6, 7, 10, 12, 14, 16, 18, 25 };
        Equal(jumpValues.Length, EpisodeEightChapterMap.Count);
        for (var i = 0; i < jumpValues.Length; i++)
        {
            Equal(true, EpisodeEightChapterMap.TryGetJumpValue(
                EpisodeEightChapterMap.Token(i), out var jump));
            Equal(jumpValues[i], jump);
            Equal(i, EpisodeEightChapterMap.CompletedChapterCount(completionValues[i] - 1));
            Equal(i + 1, EpisodeEightChapterMap.CompletedChapterCount(completionValues[i]));
        }

        // Chapter 5 starts at s_jump=8, immediately before StartFragmentLoop.
        Equal(true, EpisodeEightChapterMap.TryGetJumpValue(
            EpisodeEightChapterMap.Token(4), out var fragmentJump));
        Equal(8, fragmentJump);
        Equal(false, EpisodeEightChapterMap.TryGetJumpValue("Day1", out _));
        Equal(false, EpisodeEightChapterMap.TryGetJumpValue("EP08_CHAPTER_10", out _));
    }

    private static void AllEpisodeChapterJumpMapsMatchOriginalFlows()
    {
        var expectedCounts = new[] { 0, 12, 12, 13, 6, 14, 13, 12, 10 };
        for (var episode = 1; episode <= 8; episode++)
        {
            Equal(expectedCounts[episode], EpisodeChapterJumpMap.Count(episode));
            for (var chapter = 0; chapter < expectedCounts[episode]; chapter++)
            {
                Equal(false, string.IsNullOrWhiteSpace(
                    EpisodeChapterJumpMap.Token(episode, chapter)));
            }
        }

        Equal("Game", EpisodeChapterJumpMap.Token(1, 0));
        Equal("Day9", EpisodeChapterJumpMap.Token(1, 5));
        Equal("Day14", EpisodeChapterJumpMap.Token(1, 10));
        Equal("Day15", EpisodeChapterJumpMap.Token(1, 11));
        Equal(false, ContainsToken(1, "Day9_2"));
        Equal(false, ContainsToken(1, "Day14_2"));

        Equal("Day6", EpisodeChapterJumpMap.Token(2, 5));
        Equal("Day9", EpisodeChapterJumpMap.Token(2, 7));
        Equal("Day10", EpisodeChapterJumpMap.Token(2, 8));
        Equal("Day10_3", EpisodeChapterJumpMap.Token(2, 9));
        Equal("Day11", EpisodeChapterJumpMap.Token(2, 10));
        Equal("Day12", EpisodeChapterJumpMap.Token(2, 11));
        Equal(false, ContainsToken(2, "Day7"));
        Equal(false, ContainsToken(2, "Day9_2"));
        Equal(false, ContainsToken(2, "Day10_2"));
        Equal(false, ContainsToken(2, "Day10_4"));
        Equal(false, ContainsToken(2, "Day11_2"));

        Equal("Day8_2", EpisodeChapterJumpMap.Token(3, 6));
        Equal("Day9_2", EpisodeChapterJumpMap.Token(3, 7));
        Equal("Day10_3", EpisodeChapterJumpMap.Token(3, 8));
        Equal("Day11", EpisodeChapterJumpMap.Token(3, 9));
        Equal("Day13", EpisodeChapterJumpMap.Token(3, 11));
        Equal("Day14", EpisodeChapterJumpMap.Token(3, 12));
        Equal(false, ContainsToken(3, "Day9"));
        Equal(false, ContainsToken(3, "Day10_2"));
        Equal(false, ContainsToken(3, "Day10_4"));
        Equal(false, ContainsToken(3, "Day11_3"));
        Equal(false, ContainsToken(3, "Day13_2"));

        Equal("Day4", EpisodeChapterJumpMap.Token(4, 5));
        Equal("Day3", EpisodeChapterJumpMap.Token(4, 3));
        Equal("Day3_4", EpisodeChapterJumpMap.Token(4, 4));
        Equal(false, ContainsToken(4, "Day2_2"));
        Equal(false, ContainsToken(4, "Day3_2"));
        Equal(false, ContainsToken(4, "Day3_3"));
        Equal(false, ContainsToken(4, "Day3_5"));

        AssertFlowJumpValues(5, new[] { 1, 2, 4, 6, 8, 10, 12, 14, 15, 17, 19, 21, 23, 25 });
        AssertFlowJumpValues(6, new[] { 0, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24 });
        AssertFlowJumpValues(7, new[] { 0, 2, 3, 6, 9, 11, 13, 15, 17, 19, 21, 25 });

        // Mid-chapter script ChapterNumber values must not prematurely unlock later chapters.
        Equal(5, EpisodeChapterJumpMap.CompletedChapterCount(1, 6));
        Equal(6, EpisodeChapterJumpMap.CompletedChapterCount(1, 7));
        Equal(9, EpisodeChapterJumpMap.CompletedChapterCount(2, 12));
        Equal(11, EpisodeChapterJumpMap.CompletedChapterCount(2, 16));
        Equal(9, EpisodeChapterJumpMap.CompletedChapterCount(3, 13));
        Equal(3, EpisodeChapterJumpMap.CompletedChapterCount(4, 6));
        Equal(4, EpisodeChapterJumpMap.CompletedChapterCount(4, 7));
        Equal(8, EpisodeChapterJumpMap.CompletedChapterCount(5, 14));
        Equal(13, EpisodeChapterJumpMap.CompletedChapterCount(5, 24));
        Equal(6, EpisodeChapterJumpMap.CompletedChapterCount(7, 12));
        Equal(11, EpisodeChapterJumpMap.CompletedChapterCount(7, 24));
        Equal(12, EpisodeChapterJumpMap.CompletedChapterCount(7, 27));
        Equal(0, EpisodeChapterJumpMap.CompletedChapterCount(6, 0));
        Equal(1, EpisodeChapterJumpMap.CompletedChapterCount(6, 1));
        Equal(1, EpisodeChapterJumpMap.CompletedChapterCount(6, 2));
        Equal(2, EpisodeChapterJumpMap.CompletedChapterCount(6, 3));
        Equal(2, EpisodeChapterJumpMap.CompletedChapterCount(6, 4));
        Equal(3, EpisodeChapterJumpMap.CompletedChapterCount(6, 5));
        Equal(4, EpisodeChapterJumpMap.CompletedChapterCount(6, 7));
        Equal(7, EpisodeChapterJumpMap.CompletedChapterCount(6, 13));
        Equal(8, EpisodeChapterJumpMap.CompletedChapterCount(6, 15));
        Equal(12, EpisodeChapterJumpMap.CompletedChapterCount(6, 23));
        Equal(12, EpisodeChapterJumpMap.CompletedChapterCount(6, 25));
        Equal(13, EpisodeChapterJumpMap.CompletedChapterCount(6, 26));
        Equal(1, EpisodeChapterJumpMap.StartingScriptChapterNumber(6, 1));
        Equal(13, EpisodeChapterJumpMap.StartingScriptChapterNumber(6, 7));
        Equal(23, EpisodeChapterJumpMap.StartingScriptChapterNumber(6, 12));
        for (var episode = 1; episode <= 8; episode++)
        {
            for (var chapter = 0; chapter < expectedCounts[episode]; chapter++)
            {
                var startChapterNumber = EpisodeChapterJumpMap.StartingScriptChapterNumber(episode, chapter);
                Equal(chapter, EpisodeChapterJumpMap.CompletedChapterCount(episode, startChapterNumber));
            }
        }
    }

    private static bool ContainsToken(int episode, string token)
    {
        for (var chapter = 0; chapter < EpisodeChapterJumpMap.Count(episode); chapter++)
        {
            if (string.Equals(EpisodeChapterJumpMap.Token(episode, chapter), token,
                StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static void AssertFlowJumpValues(int episode, int[] expected)
    {
        Equal(expected.Length, EpisodeChapterJumpMap.Count(episode));
        for (var i = 0; i < expected.Length; i++)
        {
            Equal(true, EpisodeChapterJumpMap.TryGetFlowJumpValue(
                episode, EpisodeChapterJumpMap.Token(episode, i), out var actual));
            Equal(expected[i], actual);
        }
    }

    private static void EpisodeEightFragmentContinuationRecoversOnlyUnexpectedFinalExit()
    {
        Equal(9, EpisodeEightFragmentContinuationPolicy.ResumeStoryJumpValue);
        Equal(true, EpisodeEightFragmentContinuationPolicy.ShouldContinueStoryAfterFragment50(
            8, 50, 0, 1));
        Equal(false, EpisodeEightFragmentContinuationPolicy.ShouldContinueStoryAfterFragment50(
            8, 50, 1, 1));
        Equal(false, EpisodeEightFragmentContinuationPolicy.ShouldContinueStoryAfterFragment50(
            8, 50, 0, 0));
        Equal(false, EpisodeEightFragmentContinuationPolicy.ShouldContinueStoryAfterFragment50(
            8, 49, 0, 1));
        Equal(true, EpisodeEightFragmentContinuationPolicy.ShouldRecoverFromUnexpectedExit(
            8, 50, 0, 1, true, false));
        Equal(true, EpisodeEightFragmentContinuationPolicy.ShouldRecoverFromUnexpectedExit(
            8, 50, 0, 1, false, true));
        Equal(false, EpisodeEightFragmentContinuationPolicy.ShouldRecoverFromUnexpectedExit(
            8, 50, 1, 1, true, false));
        Equal(false, EpisodeEightFragmentContinuationPolicy.ShouldRecoverFromUnexpectedExit(
            8, 50, 0, 0, true, false));
        Equal(false, EpisodeEightFragmentContinuationPolicy.ShouldRecoverFromUnexpectedExit(
            8, 51, 0, 1, true, false));
        Equal(false, EpisodeEightFragmentContinuationPolicy.ShouldRecoverFromUnexpectedExit(
            7, 50, 0, 1, true, false));
        Equal(true, EpisodeEightFragmentContinuationPolicy.HasReachedStoryContinuation(
            8, 50, 0, "_mats_009"));
        Equal(false, EpisodeEightFragmentContinuationPolicy.HasReachedStoryContinuation(
            8, 50, 0, "_mats_010"));
        Equal(false, EpisodeEightFragmentContinuationPolicy.HasReachedStoryContinuation(
            8, 50, 1, "_mats_009"));

        Equal(8, EpisodeEightFragmentContinuationPolicy.CompletedFragmentChapterNumber);
        Equal(1, EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript("_kakera01"));
        Equal(50, EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript("_kakera50"));
        Equal(50, EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript("_kakera50_02"));
        Equal(51, EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript("_kakera51"));
        Equal(52, EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript("_kakera52"));
        Equal(-1, EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript("kakera_miss"));
        Equal(-1, EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript("_mats_009"));
        Equal(-1, EpisodeEightFragmentContinuationPolicy.TryParseFragmentIdFromScript("_kakera53"));

        // ResetLocalFlags clears per-run fragment/story flags while preserving globals.
        var memory = new BurikoMemory();
        memory.SetGlobalFlag("GFlag_GameClear", 1);
        memory.SetLocalFlag("LFragmentMiss", 1);
        memory.SetLocalFlag("LFragmentRead", 51);
        memory.SetLocalFlag("FragmentRead51", 1);
        memory.SetLocalFlag("LTextColor", 0x123456);
        memory.ResetLocalFlags();
        Equal(1, memory.GetGlobalFlag("GFlag_GameClear"));
        Equal(0, memory.GetLocalFlag("LFragmentMiss"));
        Equal(0, memory.GetLocalFlag("LFragmentRead"));
        Equal(0, memory.GetLocalFlag("FragmentRead51"));
        Equal(0xFFFFFF, memory.GetLocalFlag("LTextColor"));
    }

    private static void EpisodeEightLegacyFragmentSaveRestoresMissingGlobals()
    {
        var legacyFragmentMemory = new BurikoMemory();
        legacyFragmentMemory.SetLocalFlag("LFragmentLoop", 1);

        Equal(true, EpisodeEightFragmentContinuationPolicy.RestoreMissingFragmentDefaults(
            8, legacyFragmentMemory));
        Equal(1, legacyFragmentMemory.GetGlobalFlag("GADVMode"));
        Equal(0, legacyFragmentMemory.GetGlobalFlag("GLinemodeSp"));
        Equal(50, legacyFragmentMemory.GetGlobalFlag("GWindowOpacity"));
        Equal(75, legacyFragmentMemory.GetGlobalFlag("GVoiceVolume"));
        Equal(50, legacyFragmentMemory.GetGlobalFlag("GBGMVolume"));
        Equal(50, legacyFragmentMemory.GetGlobalFlag("GSEVolume"));
        Equal(0, legacyFragmentMemory.GetGlobalFlag("GLanguage"));
        Equal(3, legacyFragmentMemory.GetGlobalFlag("GMOD_SETTING_LOADER"));

        legacyFragmentMemory.SetGlobalFlag("GADVMode", 0);
        Equal(false, EpisodeEightFragmentContinuationPolicy.RestoreMissingFragmentDefaults(
            8, legacyFragmentMemory));

        var anotherEpisodeMemory = new BurikoMemory();
        anotherEpisodeMemory.SetLocalFlag("LFragmentLoop", 1);
        Equal(false, EpisodeEightFragmentContinuationPolicy.RestoreMissingFragmentDefaults(
            7, anotherEpisodeMemory));
    }

    private static void OpeningChoiceLocalizationRecognizesEpisodeEight()
    {
        var englishChoices = new[] { "Enable opening", "Disable opening" };
        True(OpeningChoicePolicy.IsOpeningPrompt("开场动画包含剧透，要播放吗？"));
        True(OpeningChoicePolicy.IsOpeningPrompt(
            "开场动画中包含了一些剧透的要素，要启用播放吗？"));
        True(OpeningChoicePolicy.IsOpeningPrompt(
            "Video opening might contain minor spoilers. Do you want to enable it anyway?"));
        True(OpeningChoicePolicy.IsOpeningPrompt(
            "オープニング動画は多少のネタバレ要素を含んでいますが、再生を有効にしますか？"));
        Equal(false, OpeningChoicePolicy.IsOpeningPrompt("The opening ceremony starts now."));
        True(OpeningChoicePolicy.IsOpeningChoice("开场动画包含剧透，要播放吗？", englishChoices));
        True(OpeningChoicePolicy.IsOpeningChoice("OP 动画中包含剧透，是否要启用？", englishChoices));
        True(OpeningChoicePolicy.IsOpeningChoice("Unrelated prompt", englishChoices));

        var japaneseChoices = new[] { "動画再生を有効化", "動画再生を無効化" };
        True(OpeningChoicePolicy.IsOpeningChoice("動画を再生しますか？", japaneseChoices));

        var laterChineseChoices = new[] { "启用播放", "禁用播放" };
        True(OpeningChoicePolicy.IsOpeningChoice(string.Empty, laterChineseChoices));

        var earlyChineseChoices = new[] { "启用 OP", "禁用 OP" };
        True(OpeningChoicePolicy.IsOpeningPrompt("OP 动画中包含剧透，是否要启用？"));
        True(OpeningChoicePolicy.IsOpeningChoice(string.Empty, earlyChineseChoices));

        var rewrittenChoices = new[]
        {
            OpeningChoicePolicy.LocalizedEnable, OpeningChoicePolicy.LocalizedDisable
        };
        True(OpeningChoicePolicy.IsOpeningChoice(string.Empty, rewrittenChoices));
        Equal(false, OpeningChoicePolicy.IsOpeningChoice("设置已更改。", new[] { "启用", "禁用" }));

        var storyChoices = new[] { "寻找机会", "向他求饶" };
        Equal(false, OpeningChoicePolicy.IsOpeningChoice("你要怎么做？", storyChoices));
        Equal("OP 动画中包含剧透，是否要启用？", OpeningChoicePolicy.LocalizedPrompt);
        Equal("启用 OP 动画", OpeningChoicePolicy.LocalizedEnable);
        Equal("禁用 OP 动画", OpeningChoicePolicy.LocalizedDisable);
    }

    private static void RichTextSizeNormalizeConvertsRelativeToAbsolute()
    {
        // 相对字号按"当前生效字号"换算为绝对像素：规避 IMGUI 渲染路径对
        // 相对字号支持不确定的问题；实际效果待构建后真机验证。
        Equal("<size=27>哎</size>", RichTextSizeNormalize.Normalize("<size=-2>哎</size>", 29));
        Equal("<size=33>哎</size>", RichTextSizeNormalize.Normalize("<size=+4>哎</size>", 29));
        // 绝对值保持原样。
        Equal("<size=20>abc</size>", RichTextSizeNormalize.Normalize("<size=20>abc</size>", 29));
        // 嵌套：相对值基于当前生效字号叠加，闭合后恢复外层。
        Equal("<size=20>a<size=18>b</size>c</size>",
            RichTextSizeNormalize.Normalize("<size=20>a<size=-2>b</size>c</size>", 29));
        Equal("<size=20><size=18><size=16>x</size></size></size>",
            RichTextSizeNormalize.Normalize("<size=20><size=-2><size=-2>x</size></size></size>", 20));
        // 与 color/i/b 组合：其他标签原样保留。
        Equal("<color=#ffffff><i><size=27>好</size></i></color>",
            RichTextSizeNormalize.Normalize("<color=#ffffff><i><size=-2>好</size></i></color>", 29));
        // 标签在开头/中间；Line_Continue 两段拼接后的整体归一化。
        Equal("<size=27>哎</size>呀", RichTextSizeNormalize.Normalize("<size=-2>哎</size>呀", 29));
        Equal("前<size=27>哎</size>后", RichTextSizeNormalize.Normalize("前<size=-2>哎</size>后", 29));
        Equal("<size=27>哎</size><size=33>呀</size>",
            RichTextSizeNormalize.Normalize("<size=-2>哎</size><size=+4>呀</size>", 29));
        // 空文本直通。
        Equal(string.Empty, RichTextSizeNormalize.Normalize(string.Empty, 29));
        // 未闭合开标签仍换算（IMGUI 允许标签作用到串尾）。
        Equal("<size=27>abc", RichTextSizeNormalize.Normalize("<size=-2>abc", 29));
        // 非法/未知 size 参数原样保留，不静默改写正文。
        Equal("<size=abc>啊", RichTextSizeNormalize.Normalize("<size=abc>啊", 29));
        Equal("<size>啊", RichTextSizeNormalize.Normalize("<size>啊", 29));
        // 残缺闭合（缺 '>'）原样透传；其前的完整开标签仍正常换算。
        Equal("<size=27>啊</size", RichTextSizeNormalize.Normalize("<size=-2>啊</size", 29));
        // 等号两侧空格：IMGUI 文档明确不支持该参数形式，保持原样。
        Equal("<size =-2>啊", RichTextSizeNormalize.Normalize("<size =-2>啊", 29));
        // 多余闭合原样保留；相对结果最小钳到 1。
        Equal("</size>啊", RichTextSizeNormalize.Normalize("</size>啊", 29));
        Equal("<size=1>啊</size>", RichTextSizeNormalize.Normalize("<size=-2>啊</size>", 2));
        // 无 size 标签零开销直通。
        Equal("普通正文", RichTextSizeNormalize.Normalize("普通正文", 29));
        // 与 RichTextReveal 互操作：逐字截断不切半标签，归一化不改变可见字符。
        var truncated = RichTextReveal.VisibleSubstring("<size=-2>abc</size>", 2);
        Equal("<size=-2>ab", truncated);
        Equal("<size=27>ab", RichTextSizeNormalize.Normalize(truncated, 29));
        // 原始字符串不被修改。
        var original = "<size=-2>哎</size>";
        RichTextSizeNormalize.Normalize(original, 29);
        Equal("<size=-2>哎</size>", original);

        // 描边层仅剥 <color> 标签，保留 <size>/<b>/<i>，确保描边与前景字号、换行完全重合。
        Equal("<i><size=27>好</size></i>",
            RichTextSizeNormalize.StripColorTags("<color=#ff3333><i><size=27>好</size></i></color>"));
        Equal("<size=33>大字</size>普通",
            RichTextSizeNormalize.StripColorTags("<size=33>大字</size><COLOR=red>普通</COLOR>"));
        Equal("<size=27>无颜色",
            RichTextSizeNormalize.StripColorTags("<size=27>无颜色"));
        Equal("纯文本", RichTextSizeNormalize.StripColorTags("纯文本"));
        Equal(string.Empty, RichTextSizeNormalize.StripColorTags(null));
    }

    private static void PresentationAspectUsesDeclaredCanvasBeforeBackground()
    {
        Equal(16f / 9f,
            PresentationAspectPolicy.Resolve("1.7777778", 640f, 480f));
        Equal(4f / 3f,
            PresentationAspectPolicy.Resolve(string.Empty, 640f, 480f));
        Equal(16f / 9f,
            PresentationAspectPolicy.Resolve("invalid", 1280f, 720f));
        Equal(16f / 9f,
            PresentationAspectPolicy.Resolve(null, 0f, 0f));
        Equal(16f / 9f,
            PresentationAspectPolicy.Resolve("0.5625", 640f, 480f));
    }

    private static void PresentationModeFollowsBackgroundStyle()
    {
        Equal(MobilePresentationMode.Fit,
            PresentationAspectPolicy.ModeForBackgroundStyle(0));
        Equal(MobilePresentationMode.OriginalFourByThree,
            PresentationAspectPolicy.ModeForBackgroundStyle(1));
        Equal(16f / 9f, PresentationAspectPolicy.AspectForBackgroundStyle(0));
        Equal(4f / 3f, PresentationAspectPolicy.AspectForBackgroundStyle(1));
        Equal(480f * 16f / 9f,
            PresentationAspectPolicy.LogicalCanvasWidthForBackgroundStyle(0));
        Equal(640f, PresentationAspectPolicy.LogicalCanvasWidthForBackgroundStyle(1));
    }

    private static void FragmentMenusAndFadesFollowBackgroundStyle()
    {
        foreach (var style in new[] { 0, 1 })
        {
            var expected = style == 1 ? 4f / 3f : 16f / 9f;
            var previous = style == 1 ? 16f / 9f : 4f / 3f;
            var configured = PresentationAspectPolicy.AspectForBackgroundStyle(style);
            Equal(expected, PresentationAspectPolicy.AspectForSceneTextures(
                "black", 8, 8, null, 0, 0, previous, configured, fragmentMenuVisible: true));
            for (var i = 1; i <= 6; i++)
                Equal(expected, PresentationAspectPolicy.AspectForSceneTextures(
                    "kakera_back_0" + i, 640, 480, "black", 8, 8, previous, configured));
            // A fragment script is an ordinary story scene once the menu is gone.
            Equal(previous, PresentationAspectPolicy.AspectForSceneTextures(
                "background/ji1", style == 1 ? 1920 : 1440, 1080,
                "kakera_back_01", 640, 480, expected, configured));
        }
        Equal(true, PresentationAspectPolicy.IsFragmentBackdrop("KAKERA_BACK_04"));
        foreach (var name in new[] { null, "", "black", "kakera_back_00", "kakera_back_07",
                     "kakera_back_010", "_kakera01", "kakera_back_01_mask" })
            Equal(false, PresentationAspectPolicy.IsFragmentBackdrop(name));
    }

    private static void PresentationAspectFollowsSceneTexture()
    {
        Equal(4f / 3f,
            PresentationAspectPolicy.AspectForSceneTextures("haikei", 640, 480, null, 0, 0));
        // EP06 OG art is 853x480 (1.77708), not exactly 16:9; the texture's own
        // ratio drives the canvas.
        Equal(853f / 480f,
            PresentationAspectPolicy.AspectForSceneTextures("g1", 853, 480, null, 0, 0));
        // black/white fills must not drive the canvas; keep the previous frame.
        Equal(4f / 3f,
            PresentationAspectPolicy.AspectForSceneTextures("black", 8, 8, "haikei", 640, 480));
        Equal(853f / 480f,
            PresentationAspectPolicy.AspectForSceneTextures("white.png", 8, 8, "g1", 853, 480));
        Equal(4f / 3f,
            PresentationAspectPolicy.AspectForSceneTextures("scene/black", 8, 8, "haikei", 640, 480));
        Equal(16f / 9f,
            PresentationAspectPolicy.AspectForSceneTextures("black", 8, 8, "black", 8, 8));
        Equal(16f / 9f,
            PresentationAspectPolicy.AspectForSceneTextures(null, 0, 0, null, 0, 0));
        Equal(853f / 480f,
            PresentationAspectPolicy.AspectForSceneTextures("haikei", 0, 0, "g1", 853, 480));
        // Consecutive black/white fills, duration-0 black fills, and skipped
        // transitions where PreviousBackgroundTexture is null/black keep the
        // last real background aspect instead of snapping back to 16:9.
        Equal(4f / 3f,
            PresentationAspectPolicy.AspectForSceneTextures(
                "black", 8, 8, null, 0, 0, 4f / 3f, 16f / 9f));
        Equal(4f / 3f,
            PresentationAspectPolicy.AspectForSceneTextures(
                "white", 8, 8, "black", 8, 8, 4f / 3f, 16f / 9f));
        Equal(853f / 480f,
            PresentationAspectPolicy.AspectForSceneTextures(
                "black", 8, 8, null, 0, 0, 853f / 480f, 4f / 3f));
        // Without any real background yet, fall back to the active style aspect.
        Equal(4f / 3f,
            PresentationAspectPolicy.AspectForSceneTextures(
                "black", 8, 8, null, 0, 0, 0f, 4f / 3f));
        // A real current texture always wins over the cached aspect.
        Equal(16f / 9f,
            PresentationAspectPolicy.AspectForSceneTextures(
                "bg_console", 1920, 1080, null, 0, 0, 4f / 3f, 4f / 3f));
        Equal(4f / 3f, PresentationAspectPolicy.RealTextureAspectFor("haikei", 640, 480));
        Equal(0f, PresentationAspectPolicy.RealTextureAspectFor("black", 8, 8));

        True(PresentationAspectPolicy.IsFullFrameSceneName("black"));
        True(PresentationAspectPolicy.IsFullFrameSceneName("WHITE.png"));
        Equal(false, PresentationAspectPolicy.IsFullFrameSceneName("blackboard"));
        Equal(false, PresentationAspectPolicy.IsFullFrameSceneName(null));
    }

    private static void RyukishiSpritePlacementMatchesPcRevert()
    {
        // PC MODRyukishiRevertSpritePosition: with OG backgrounds active, sprite/
        // portrait x positions written for console layout pull one step inward.
        Equal(160, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "sprite/me1a_def_", 240));
        Equal(-160, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "sprite/me1a_def_", -240));
        Equal(240, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "portrait/re1a_hig_def_", 320));
        Equal(-240, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "portrait/re1a_hig_def_", -320));
        // Other x values pass through untouched.
        Equal(0, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "sprite/me1a_def_", 0));
        Equal(160, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "sprite/me1a_def_", 160));
        Equal(290, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "sprite/me1a_def_", 290));
        // Console backgrounds (GBackgroundSet != 1) never remap.
        Equal(240, RyukishiSpritePlacementPolicy.RemapSpriteX(0, "sprite/me1a_def_", 240));
        Equal(320, RyukishiSpritePlacementPolicy.RemapSpriteX(2, "sprite/me1a_def_", 320));
        // Non-sprite layers (scene/, background/, effects) never remap.
        Equal(240, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "scene/014a", 240));
        Equal(240, RyukishiSpritePlacementPolicy.RemapSpriteX(1, "background/g1", 240));
        Equal(240, RyukishiSpritePlacementPolicy.RemapSpriteX(1, null, 240));

        // PC AssetManager.RelativePathIsSprite: sprite/ or portrait/ prefix only.
        True(RyukishiSpritePlacementPolicy.IsSpriteOrPortraitPath("sprite/kuma_def_"));
        True(RyukishiSpritePlacementPolicy.IsSpriteOrPortraitPath("portrait/me2_def_"));
        Equal(false, RyukishiSpritePlacementPolicy.IsSpriteOrPortraitPath("scene/maid"));
        Equal(false, RyukishiSpritePlacementPolicy.IsSpriteOrPortraitPath("sprites/x"));
        Equal(false, RyukishiSpritePlacementPolicy.IsSpriteOrPortraitPath(""));
        Equal(false, RyukishiSpritePlacementPolicy.IsSpriteOrPortraitPath(null));

        // Sprite scale anchor: same character size in every style combo. On an
        // iPad-ish base (2420x1668) a 4:3 frame shrinks sprites by
        // (16:9 fit height)/(4:3 fit height) = 1361.25/1668.
        Equal(1f, RyukishiSpritePlacementPolicy.ReferenceScaleFactor(
            2420f, 1361.25f, 2420f, 1668f));
        Equal(1361.25f / 1668f, RyukishiSpritePlacementPolicy.ReferenceScaleFactor(
            2224f, 1668f, 2420f, 1668f));
        // Tall (iPhone-ish) screens: both 4:3 and 16:9 frames are height-bound,
        // so no correction is needed.
        Equal(1f, RyukishiSpritePlacementPolicy.ReferenceScaleFactor(
            1480f, 1110f, 2420f, 1110f));
        // Frames wider than 16:9 may scale sprites slightly above frame height
        // (PC keeps sprites at full 16:9-canvas size while the bg letterboxes).
        Equal(1361.25f / (2420f / 1.84f), RyukishiSpritePlacementPolicy.ReferenceScaleFactor(
            2420f, 2420f / 1.84f, 2420f, 1668f));
        // Degenerate inputs never scale.
        Equal(1f, RyukishiSpritePlacementPolicy.ReferenceScaleFactor(0f, 480f, 640f, 480f));
        Equal(1f, RyukishiSpritePlacementPolicy.ReferenceScaleFactor(640f, 480f, 0f, 0f));
    }

    private static void TipsVisibilityMatchesPcTipsData()
    {
        // PC TipsManager.Show: 0=cumulative, 1=new-only, 2=global.
        // PC ChapterButton.cs: ViewAllTips -> TipsMode=3 (3-3=0 cumulative),
        // NewTips -> TipsMode=4 (4-3=1 new-only).
        Equal(0, TipsVisibilityPolicy.ScopeCumulative);
        Equal(1, TipsVisibilityPolicy.ScopeNewOnly);
        Equal(2, TipsVisibilityPolicy.ScopeGlobal);
        Equal(3, TipsVisibilityPolicy.TipsModeForChapterScreen(allUnlocked: true));
        Equal(4, TipsVisibilityPolicy.TipsModeForChapterScreen(allUnlocked: false));
        Equal(TipsVisibilityPolicy.ScopeCumulative,
            TipsVisibilityPolicy.TipsModeForChapterScreen(allUnlocked: true) - 3);
        Equal(TipsVisibilityPolicy.ScopeNewOnly,
            TipsVisibilityPolicy.TipsModeForChapterScreen(allUnlocked: false) - 3);

        // EP1-4 chapter model (PC TipsData EP01-04): == for new, <= otherwise,
        // global compares against the max-progress day flag.
        True(TipsVisibilityPolicy.ChapterModelIncludes(true, 7, 7));
        Equal(false, TipsVisibilityPolicy.ChapterModelIncludes(true, 6, 7));
        True(TipsVisibilityPolicy.ChapterModelIncludes(false, 7, 7));
        True(TipsVisibilityPolicy.ChapterModelIncludes(false, 3, 7));
        Equal(false, TipsVisibilityPolicy.ChapterModelIncludes(false, 8, 7));
        True(TipsVisibilityPolicy.ChapterModelGlobalIncludes(7, 9));
        Equal(false, TipsVisibilityPolicy.ChapterModelGlobalIncludes(10, 9));

        // Episode day-flag names (PC reads L/G<arc>Day).
        Equal("LOnikakushiDay", TipsVisibilityPolicy.LocalDayFlagName(1));
        Equal("GWatanagashiDay", TipsVisibilityPolicy.GlobalDayFlagName(2));
        Equal("LTatarigoroshiDay", TipsVisibilityPolicy.LocalDayFlagName(3));
        Equal("GHimatsubushiDay", TipsVisibilityPolicy.GlobalDayFlagName(4));

        // EP5-8 count model (PC TipsData EP05-08). Window basis: EP5 uses the
        // list index (Id-1), EP6+ use the global Id.
        Equal(false, TipsVisibilityPolicy.UsesCountModel(4));
        True(TipsVisibilityPolicy.UsesCountModel(5));
        True(TipsVisibilityPolicy.UsesCountModel(8));
        Equal(0, TipsVisibilityPolicy.WindowBasis(5, 1));
        Equal(22, TipsVisibilityPolicy.WindowBasis(5, 23));
        Equal(24, TipsVisibilityPolicy.WindowBasis(6, 24));
        Equal(51, TipsVisibilityPolicy.WindowBasis(8, 51));
        // onlyNew: basis inside [start, start+count); cumulative: basis < end.
        True(TipsVisibilityPolicy.CountModelIncludes(true, 3, 3, 2));
        True(TipsVisibilityPolicy.CountModelIncludes(true, 4, 3, 2));
        Equal(false, TipsVisibilityPolicy.CountModelIncludes(true, 5, 3, 2));
        Equal(false, TipsVisibilityPolicy.CountModelIncludes(true, 2, 3, 2));
        True(TipsVisibilityPolicy.CountModelIncludes(false, 4, 3, 2));
        Equal(false, TipsVisibilityPolicy.CountModelIncludes(false, 5, 3, 2));
        True(TipsVisibilityPolicy.CountModelIncludes(false, 0, 0, 1));
        // Global: Id < GTotalTips, and game-clear opens everything.
        True(TipsVisibilityPolicy.CountModelGlobalIncludes(20, 21, false));
        Equal(false, TipsVisibilityPolicy.CountModelGlobalIncludes(21, 21, false));
        True(TipsVisibilityPolicy.CountModelGlobalIncludes(51, 0, true));

        // Cheat support: day number parsed from EP1-4 jump tokens.
        Equal(1, TipsVisibilityPolicy.DayNumberFromToken("Day1"));
        Equal(9, TipsVisibilityPolicy.DayNumberFromToken("Day9_2"));
        Equal(14, TipsVisibilityPolicy.DayNumberFromToken("Day14_2"));
        Equal(-1, TipsVisibilityPolicy.DayNumberFromToken("EP05_CHAPTER_03"));
        Equal(-1, TipsVisibilityPolicy.DayNumberFromToken(null));

        // Cheat & persistence support: exact flow.mg ChapterNumber (EP1-4) and
        // global-domain GTotalTips (EP5-8) per 1-based jump chapter.
        Equal(0, TipsVisibilityPolicy.FlowDayThroughChapter(1, 0));
        Equal(7, TipsVisibilityPolicy.FlowDayThroughChapter(1, 6));
        Equal(15, TipsVisibilityPolicy.FlowDayThroughChapter(1, 12));
        Equal(16, TipsVisibilityPolicy.FlowDayThroughChapter(2, 11));
        Equal(20, TipsVisibilityPolicy.FlowDayThroughChapter(2, 12));
        Equal(6, TipsVisibilityPolicy.FlowDayThroughChapter(3, 6));
        Equal(19, TipsVisibilityPolicy.FlowDayThroughChapter(3, 12));
        Equal(21, TipsVisibilityPolicy.FlowDayThroughChapter(3, 13));
        Equal(3, TipsVisibilityPolicy.FlowDayThroughChapter(4, 2));
        Equal(9, TipsVisibilityPolicy.FlowDayThroughChapter(4, 5));
        Equal(0, TipsVisibilityPolicy.FlowDayThroughChapter(5, 1));

        Equal(0, TipsVisibilityPolicy.TipsThroughChapter(5, 0));
        Equal(1, TipsVisibilityPolicy.TipsThroughChapter(5, 1));
        Equal(5, TipsVisibilityPolicy.TipsThroughChapter(5, 4));
        Equal(23, TipsVisibilityPolicy.TipsThroughChapter(5, 14));
        Equal(23, TipsVisibilityPolicy.TipsThroughChapter(5, 99));
        // EP06 uses global IDs 24..37 (GTotalTips 25..38).
        Equal(25, TipsVisibilityPolicy.TipsThroughChapter(6, 1));
        Equal(28, TipsVisibilityPolicy.TipsThroughChapter(6, 3));
        Equal(38, TipsVisibilityPolicy.TipsThroughChapter(6, 13));
        True(TipsVisibilityPolicy.CountModelGlobalIncludes(
            TipsVisibilityPolicy.WindowBasis(6, 24),
            TipsVisibilityPolicy.TipsThroughChapter(6, 1), false));
        Equal(false, TipsVisibilityPolicy.CountModelGlobalIncludes(
            TipsVisibilityPolicy.WindowBasis(6, 25),
            TipsVisibilityPolicy.TipsThroughChapter(6, 1), false));
        // EP07 uses global IDs 38..50 (GTotalTips 39..51); chapter 9 adds 0 new tips.
        Equal(39, TipsVisibilityPolicy.TipsThroughChapter(7, 1));
        Equal(45, TipsVisibilityPolicy.TipsThroughChapter(7, 6));
        Equal(48, TipsVisibilityPolicy.TipsThroughChapter(7, 8));
        Equal(48, TipsVisibilityPolicy.TipsThroughChapter(7, 9));
        Equal(51, TipsVisibilityPolicy.TipsThroughChapter(7, 12));
        True(TipsVisibilityPolicy.CountModelGlobalIncludes(
            TipsVisibilityPolicy.WindowBasis(7, 38),
            TipsVisibilityPolicy.TipsThroughChapter(7, 1), false));
        // EP08 tip 51 unlocks only at the final chapter (10) or game clear.
        Equal(0, TipsVisibilityPolicy.TipsThroughChapter(8, 1));
        Equal(0, TipsVisibilityPolicy.TipsThroughChapter(8, 9));
        Equal(52, TipsVisibilityPolicy.TipsThroughChapter(8, 10));
        Equal(0, TipsVisibilityPolicy.TipsThroughChapter(1, 3));

        // Monotonic merge across restarts / ReturnToTitle / older saves.
        Equal("GOnikakushiDay", TipsVisibilityPolicy.GlobalProgressFlagName(1));
        Equal("GTotalTips", TipsVisibilityPolicy.GlobalProgressFlagName(6));
        Equal(28, TipsVisibilityPolicy.MergeGlobalProgress(6, 0, 28, 1, false));
        Equal(38, TipsVisibilityPolicy.MergeGlobalProgress(6, 0, 0, 0, true));
        Equal(28, TipsVisibilityPolicy.MergeGlobalProgress(6, 0, 0, 3, false));
        Equal(19, TipsVisibilityPolicy.MergeGlobalProgress(3, 0, 19, 0, false));
        Equal(21, TipsVisibilityPolicy.MergeGlobalProgress(3, 0, 0, 0, true));
        Equal(52, TipsVisibilityPolicy.MergeGlobalProgress(8, 0, 0, 0, true));
        Equal(0, TipsVisibilityPolicy.MergeGlobalProgress(8, 0, 0, 3, false));

        for (var ep = 1; ep <= 8; ep++)
        {
            var previous = 0;
            for (var chapter = 1; chapter <= 15; chapter++)
            {
                var current = TipsVisibilityPolicy.GlobalProgressThroughChapter(ep, chapter);
                True(current >= previous, "global TIPS progress must never decrease");
                previous = current;
            }
            Equal(TipsVisibilityPolicy.FullGlobalProgress(ep), previous);
        }
    }

    private static void SharedDecorationLayersFitInsideFrame()
    {
        // Shared title/decoration layers exist only as 16:9 console art. In a
        // 4:3 original-style frame (640 logical px wide) top-right menu art
        // keeps full size and pins its right edge to the frame; the
        // chapter-preview logo shrinks uniformly and pins to bottom-right;
        // centered full-screen art (text/, 16:9 boot logo) shrinks centered.
        Equal(DecorationLayerPlacement.AnchorRight,
            PresentationAspectPolicy.DecorationPlacementFor(5, "titlelogo"));
        Equal(DecorationLayerPlacement.AnchorRight,
            PresentationAspectPolicy.DecorationPlacementFor(8, "SGTitle900200"));
        Equal(DecorationLayerPlacement.FitBottomRight,
            PresentationAspectPolicy.DecorationPlacementFor(1, "Scenario/Logo"));
        Equal(DecorationLayerPlacement.FitBottomRight,
            PresentationAspectPolicy.DecorationPlacementFor(8, "scenario/logo"));
        Equal(DecorationLayerPlacement.FitInsideFrame,
            PresentationAspectPolicy.DecorationPlacementFor(5, "text/title_hinamizawa"));
        Equal(DecorationLayerPlacement.FitInsideFrame,
            PresentationAspectPolicy.DecorationPlacementFor(8, "logo"));
        // EP8 stripes only: its localized credits sit past the 4:3 crop.
        Equal(DecorationLayerPlacement.ShiftLeft,
            PresentationAspectPolicy.DecorationPlacementFor(8, "scenario/stripes"));
        Equal(DecorationLayerPlacement.None,
            PresentationAspectPolicy.DecorationPlacementFor(7, "scenario/stripes"));

        // Top-right menu art never shrinks; it moves left by the overflow half
        // so its right edge meets the frame's right edge.
        Equal(1f, PresentationAspectPolicy.DecorationLayerFitScale(
            5, "titlelogo", 853f, 480f, 640f, 480f));
        Equal(1f, PresentationAspectPolicy.DecorationLayerFitScale(
            8, "sgtitle900200", 853f, 480f, 640f, 480f));
        Equal((640f - 853f) * 0.5f, PresentationAspectPolicy.DecorationLayerOffsetX(
            8, "sgtitle900200", 853f, 640f));

        // Chapter-preview logo shrinks uniformly and pins to bottom-right in 4:3,
        // keeping clear of EP8's long description above and buttons on the left.
        Equal(640f / 853f, PresentationAspectPolicy.DecorationLayerFitScale(
            8, "scenario/logo", 853f, 480f, 640f, 480f));
        PresentationAspectPolicy.ResolveDecorationLayer(
            8, "scenario/logo", 853f, 480f, 640f, 480f,
            out var previewW, out var previewH, out var previewOffX, out var previewOffY);
        Equal(640f, previewW);
        True(Math.Abs(480f * 640f / 853f - previewH) < 0.001f);
        Equal(0f, previewOffX);
        True(Math.Abs((480f - previewH) * 0.5f - previewOffY) < 0.001f);
        // Right and bottom edges of centered+offset rect meet the 640x480 frame:
        True(Math.Abs(320f - (previewW * 0.5f + previewOffX)) < 0.001f);
        True(Math.Abs(240f - (previewH * 0.5f + previewOffY)) < 0.001f);

        // EP8 stripes shift 140/1920 of their width (credits end inside 4:3 crop).
        True(Math.Abs(-853f * 140f / 1920f - PresentationAspectPolicy.DecorationLayerOffsetX(
            8, "scenario/stripes", 853f, 640f)) < 0.001f);
        // Centered full-screen art shrinks and is not offset.
        Equal(640f / 853f, PresentationAspectPolicy.DecorationLayerFitScale(
            5, "text/title_hinamizawa", 853f, 480f, 640f, 480f));
        Equal(640f / 853f, PresentationAspectPolicy.DecorationLayerFitScale(
            8, "logo", 853f, 480f, 640f, 480f));
        Equal(0f, PresentationAspectPolicy.DecorationLayerOffsetX(
            5, "text/title_hinamizawa", 640f, 640f));
        // 16:9 frames already fit: no scale, no offset.
        Equal(1f, PresentationAspectPolicy.DecorationLayerFitScale(
            5, "text/title_hinamizawa", 853f, 480f, 853f, 480f));
        PresentationAspectPolicy.ResolveDecorationLayer(
            8, "scenario/logo", 853f, 480f, 853f, 480f,
            out var wideW, out var wideH, out var wideOffX, out var wideOffY);
        Equal(853f, wideW);
        Equal(480f, wideH);
        Equal(0f, wideOffX);
        Equal(0f, wideOffY);
        Equal(0f, PresentationAspectPolicy.DecorationLayerOffsetX(
            8, "sgtitle900200", 853f, 853f));
        Equal(0f, PresentationAspectPolicy.DecorationLayerOffsetX(
            8, "scenario/stripes", 853f, 853f));
        // 4:3 decoration art (OG logo, si_matsuri) never shrinks.
        Equal(1f, PresentationAspectPolicy.DecorationLayerFitScale(
            1, "Logo", 640f, 480f, 640f, 480f));
        Equal(1f, PresentationAspectPolicy.DecorationLayerFitScale(
            8, "text/si_matsuri_01", 640f, 480f, 640f, 480f));
        // Character sprites, scene CG and choice artwork keep their geometry
        // (choice hit bands are computed from the unshrunk rect).
        foreach (var name in new[] { "sprite/me1a_def_", "scene/014a", "2choices", "3choices",
                     "background/so2", "haikei", "scenario/background", null, "" })
        {
            Equal(DecorationLayerPlacement.None,
                PresentationAspectPolicy.DecorationPlacementFor(8, name));
            Equal(1f, PresentationAspectPolicy.DecorationLayerFitScale(
                8, name, 853f, 480f, 640f, 480f));
            Equal(0f, PresentationAspectPolicy.DecorationLayerOffsetX(8, name, 853f, 640f));
        }
        // Height-bound non-endroll text/ overlay still shrinks uniformly.
        Equal(0.5f, PresentationAspectPolicy.DecorationLayerFitScale(
            5, "text/tall", 853f, 960f, 640f, 480f));
    }

    private static void EndrollStaffTexturesNeverShrinkAsDecoration()
    {
        // EP5/6/8 scrolling staff rolls live under text/ (e.g. text/meak_staff_01,
        // text/tumi_staff_01, text/staff_maturi1a/1b/2) at 1600-4000 logical px tall.
        // They must never be classified as FitInsideFrame text/ overlays.
        var endrollNames = new[]
        {
            "text/meak_staff_01",
            "text/meak_staff_01.png",
            "text/tumi_staff_01",
            "staff_mina",
            "text/staff_maturi1a",
            "text/staff_maturi1b",
            "text/staff_maturi2",
            "TEXT/STAFF_MATURI2"
        };
        foreach (var name in endrollNames)
        {
            True(PresentationAspectPolicy.IsEndrollTexture(name), name);
            Equal(DecorationLayerPlacement.None,
                PresentationAspectPolicy.DecorationPlacementFor(8, name));
            Equal(1f, PresentationAspectPolicy.DecorationLayerFitScale(
                8, name, 640f, 4000f, 853f, 480f));
            Equal(1f, PresentationAspectPolicy.DecorationLayerFitScale(
                5, name, 640f, 2740f, 640f, 480f));
            PresentationAspectPolicy.ResolveDecorationLayer(
                8, name, 640f, 4000f, 640f, 480f,
                out var w, out var h, out var offX, out var offY);
            Equal(640f, w);
            Equal(4000f, h);
            Equal(0f, offX);
            Equal(0f, offY);
        }

        Equal(false, PresentationAspectPolicy.IsEndrollTexture("text/title_mea"));
        Equal(false, PresentationAspectPolicy.IsEndrollTexture("text/si_matsuri_01"));
        Equal(false, PresentationAspectPolicy.IsEndrollTexture(null));
    }

    private static void EpisodeEightSeriesLogoSkipsUntranslatedOriginal()
    {
        // EP8's OGBackgrounds/logo.png is the untranslated English original;
        // only that episode's "logo" drops OGBackgrounds so CG/logo.png wins.
        var original = new[] { "OGBackgrounds", "OGSprites", "CG" };
        Equal("OGSprites,CG", string.Join(",",
            VisualStyleFolderPolicy.FoldersForTexture(8, "logo", original)));
        Equal("OGSprites,CG", string.Join(",",
            VisualStyleFolderPolicy.FoldersForTexture(8, "Logo.png", original)));
        Equal("OGBackgrounds,OGSprites,CG", string.Join(",",
            VisualStyleFolderPolicy.FoldersForTexture(7, "logo", original)));
        Equal("OGBackgrounds,OGSprites,CG", string.Join(",",
            VisualStyleFolderPolicy.FoldersForTexture(8, "scenario/logo", original)));
        Equal("OGBackgrounds,OGSprites,CG", string.Join(",",
            VisualStyleFolderPolicy.FoldersForTexture(8, "logomask", original)));
        Equal("OGBackgrounds,OGSprites,CG", string.Join(",",
            VisualStyleFolderPolicy.FoldersForTexture(8, "background/moon", original)));
        Equal("CG", string.Join(",",
            VisualStyleFolderPolicy.FoldersForTexture(8, "logo", new[] { "CG" })));
    }

    private static void HideConsoleCgPolicyMatchesPcModSkipImage()
    {
        // PC SceneController.MODSkipImage: skip only when the texture resolves
        // into the CG folder, the name starts with "scene/", and GHideCG == 1.
        True(HideConsoleCgPolicy.ShouldSkip("CG", "scene/008", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", "scene/008", 0));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("OGBackgrounds", "scene/008", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CGAlt", "scene/008", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", "background/gk1", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", "title/foo", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", "mask6", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", "scenario_c", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", "scene/008", 2));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", string.Empty, 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip(null, "scene/008", 1));
        // 边界：与 PC 字面 StartsWith("scene/") 一致——反斜杠、大小写变体不命中。
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", "scene\\008", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("CG", "SCENE/008", 1));
        Equal(false, HideConsoleCgPolicy.ShouldSkip("cg", "scene/008", 1));
        // 子目录场景名（实存：EP1/EP6 scene/flashback/102）仍然命中。
        True(HideConsoleCgPolicy.ShouldSkip("CG", "scene/flashback/102", 1));

        // The folder fed to the policy must come from the same cascade
        // resolution the loader uses, including its first-hit folder order.
        var root = Path.Combine(Path.GetTempPath(), "higurashi-hidecg-" + Guid.NewGuid().ToString("N"));
        try
        {
            var consoleCg = Path.Combine(root, "StreamingAssets", "CG", "scene", "008.png");
            Directory.CreateDirectory(Path.GetDirectoryName(consoleCg)!);
            File.WriteAllText(consoleCg, "fixture");

            var folders = new[] { "OGBackgrounds", "OGSprites", "CG" };
            var resolver = new AssetCascadeResolver(root);
            True(resolver.TryResolveFolder("scene/008.png", folders, out var folder));
            Equal("CG", folder);
            True(resolver.TryResolve("scene/008.png", folders, out var path));
            Equal(Path.GetFullPath(consoleCg), path);

            var ogScene = Path.Combine(root, "StreamingAssets", "OGBackgrounds", "scene");
            Directory.CreateDirectory(ogScene);
            File.WriteAllText(Path.Combine(ogScene, "008.png"), "fixture");
            True(resolver.TryResolveFolder("scene/008.png", folders, out folder));
            Equal("OGBackgrounds", folder);
            Equal(false, HideConsoleCgPolicy.ShouldSkip(folder, "scene/008", 1));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private static void MobileOptionNamesAreLocalized()
    {
        Equal("主机版", MobileOptionDisplayName.ArtSet("Console"));
        Equal("重制版", MobileOptionDisplayName.ArtSet("Remake"));
        Equal("原版", MobileOptionDisplayName.ArtSet("Original"));
        Equal("新版", MobileOptionDisplayName.AudioSet("New BGM/SE"));
        Equal("原版改编", MobileOptionDisplayName.AudioSet("GIN's BGM/SE"));
        Equal("伊塔洛版", MobileOptionDisplayName.AudioSet("Italo BGM/SE"));
        Equal("原版", MobileOptionDisplayName.AudioSet("Original BGM/SE"));
        Equal("自定义", MobileOptionDisplayName.ArtSet("Custom"));
        Equal("自定义", MobileOptionDisplayName.ArtSet("自定义"));
    }

    private static void VisualStylePresetsStayConsistent()
    {
        Equal(VisualStylePolicy.ConsolePreset, VisualStylePolicy.PresetFor(0, 0));
        Equal(VisualStylePolicy.RemakePreset, VisualStylePolicy.PresetFor(1, 0));
        Equal(VisualStylePolicy.OriginalPreset, VisualStylePolicy.PresetFor(2, 1));
        Equal(VisualStylePolicy.CustomPreset, VisualStylePolicy.PresetFor(0, 1));
        Equal(VisualStylePolicy.CustomPreset, VisualStylePolicy.PresetFor(2, 0));

        var settings = new HigurashiUserSettings();
        Equal(MobileChoiceMode.AdditionalChoicesWithAnswer, settings.choiceMode);
        VisualStylePolicy.ApplyPreset(settings, VisualStylePolicy.OriginalPreset);
        Equal(2, settings.spriteStyleIndex);
        Equal(1, settings.backgroundStyleIndex);
        Equal(2, settings.artSetIndex);
        var remakeFolders = VisualStyleFolderPolicy.SpriteFoldersFor(1, 3,
            new[] { "CGAlt", "CG" });
        Equal(2, remakeFolders.Length);
        Equal("CGAlt", remakeFolders[0]);
        Equal("CG", remakeFolders[1]);
        var originalFolders = VisualStyleFolderPolicy.SpriteFoldersFor(2, 3,
            new[] { "OGBackgrounds", "OGSprites", "CG" });
        Equal(3, originalFolders.Length);
        Equal("OGBackgrounds", originalFolders[0]);
        Equal("OGSprites", originalFolders[1]);
        Equal("CG", originalFolders[2]);
    }

    // PC AssetManager.PathToAssetWithName 的统一级联：六章注册相同三套 artset。
    // 验证 6 种立绘×背景组合下的目录序列与 PC 公式逐条一致。
    private static void PcUnifiedCascadeMatchesPcFormula()
    {
        var artsets = new[]
        {
            new[] { "CG" },
            new[] { "CGAlt", "CG" },
            new[] { "OGBackgrounds", "OGSprites", "CG" },
        };
        const bool ogDeclared = true;

        void Check(int sprite, int bg, params string[] expected)
        {
            var folders = VisualStyleFolderPolicy.UnifiedLookupFolders(
                sprite, bg, 3, artsets[sprite], ogDeclared);
            Equal(expected.Length, folders.Length);
            for (var i = 0; i < expected.Length; i++)
            {
                Equal(expected[i], folders[i]);
            }
        }

        Check(0, 0, "CG");
        Check(0, 1, "OGBackgrounds", "CG");
        Check(1, 0, "CGAlt", "CG");
        Check(1, 1, "OGBackgrounds", "CGAlt", "CG");
        Check(2, 0, "OGSprites", "CG");
        Check(2, 1, "OGBackgrounds", "OGSprites", "CG");

        // 任意 artset 未声明 OGBackgrounds 时（PC MaybeOriginalBackgroundCascadePath==null），
        // 即使 GBackgroundSet==1 也不前置。
        var noOg = VisualStyleFolderPolicy.UnifiedLookupFolders(
            2, 1, 3, new[] { "OGSprites", "CG" }, false);
        Equal(2, noOg.Length);
        Equal("OGSprites", noOg[0]);
        Equal("CG", noOg[1]);
    }

    // 标题页素材（logo / haikei 树影图 / centerblind 滤镜蒙版 / white / scenario/title）
    // 在 6 种组合下全部命中，杜绝历史"切背景后标题页丢图"复发。
    private static void TitleAssetsResolveInEveryStyleCombo()
    {
        var root = Path.Combine(Path.GetTempPath(),
            "higurashi-title-cascade-" + Guid.NewGuid().ToString("N"));
        try
        {
            // 模拟 8 章实证的磁盘布局：标题页素材存在于 CG 与 OGBackgrounds，CGAlt 无。
            string[][] layout =
            {
                new[] { "CG", "logo.png" },
                new[] { "CG", "haikei.png" },
                new[] { "CG", "centerblind.png" },
                new[] { "CG", "white.png" },
                new[] { "CG", "scenario", "title.png" },
                new[] { "OGBackgrounds", "logo.png" },
                new[] { "OGBackgrounds", "haikei.png" },
                new[] { "OGBackgrounds", "centerblind.png" },
                new[] { "OGBackgrounds", "white.png" },
                new[] { "OGSprites", "sprite", "rena0.png" },
            };
            foreach (var parts in layout)
            {
                var fullPath = Path.Combine(root, "StreamingAssets");
                foreach (var part in parts)
                {
                    fullPath = Path.Combine(fullPath, part);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                File.WriteAllText(fullPath, "fixture");
            }

            var artsets = new[]
            {
                new[] { "CG" },
                new[] { "CGAlt", "CG" },
                new[] { "OGBackgrounds", "OGSprites", "CG" },
            };
            var resolver = new AssetCascadeResolver(root);
            var titleNames = new[] { "logo", "haikei", "centerblind", "white", "scenario/title" };

            for (var sprite = 0; sprite <= 2; sprite++)
            {
                for (var bg = 0; bg <= 1; bg++)
                {
                    var folders = VisualStyleFolderPolicy.UnifiedLookupFolders(
                        sprite, bg, 3, artsets[sprite], true);
                    foreach (var name in titleNames)
                    {
                        True(resolver.TryResolve(name + ".png", folders, out var resolved, false));
                        True(resolved != null);
                    }
                }
            }

            // 原版背景：标题页素材从 OGBackgrounds 命中（PC 原生行为）。
            var bgFolders = VisualStyleFolderPolicy.UnifiedLookupFolders(1, 1, 3, artsets[1], true);
            True(resolver.TryResolve("logo.png", bgFolders, out var fromOg, false));
            True(fromOg.Replace('\\', '/').Contains("/OGBackgrounds/logo.png"));

            // 主机背景：从 CG 命中。
            var consoleFolders = VisualStyleFolderPolicy.UnifiedLookupFolders(1, 0, 3, artsets[1], true);
            True(resolver.TryResolve("haikei.png", consoleFolders, out var fromCg, false));
            True(fromCg.Replace('\\', '/').Contains("/CG/haikei.png"));

            // 原版立绘 + 主机背景：sprite 走 OGSprites（OGBackgrounds 被跳过）。
            var origConsole = VisualStyleFolderPolicy.UnifiedLookupFolders(2, 0, 3, artsets[2], true);
            True(resolver.TryResolve("sprite/rena0.png", origConsole, out var fromOgs, false));
            True(fromOgs.Replace('\\', '/').Contains("/OGSprites/sprite/rena0.png"));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private static void StoryChoiceLocalizationCoversAllStoryBranches()
    {
        Equal("打开红色箱子", StoryChoiceLocalization.Localize("Open the red box"));
        Equal("打开蓝色箱子", StoryChoiceLocalization.Localize("Open the blue box"));
        Equal("打开红色箱子", StoryChoiceLocalization.Localize("赤い箱を開ける"));
        Equal("打开蓝色箱子", StoryChoiceLocalization.Localize("青い箱を開ける"));
        Equal("向他求饶", StoryChoiceLocalization.Localize("命乞いをする"));
        Equal("寻找机会", StoryChoiceLocalization.Localize("隙を窺う"));
        Equal("那时，我注意到了圭一的视线",
            StoryChoiceLocalization.Localize("その時、私は圭一の視線に気がついた"));
        Equal("然后，我回头看向圭一",
            StoryChoiceLocalization.Localize("そして私は、圭一に振り返った "));
        Equal("Ａ．建议圭一要把人偶交给谁",
            StoryChoiceLocalization.Localize("Ａ．圭一に人形を誰に渡すべきか助言した。"));
        Equal("Ｂ．什么都不做，在旁边看着",
            StoryChoiceLocalization.Localize("Ｂ．私は何もせず、成り行きを見守った。"));
        Equal("没事的（留在教室）", StoryChoiceLocalization.Localize("大丈夫だ"));
        Equal("……是啊（去办公室）", StoryChoiceLocalization.Localize("…そうだな"));
        Equal("沙都子，还没想到吗？！已经没有时间了！！",
            StoryChoiceLocalization.Localize("沙都子、まだかっ？！ もう時間がないぞ！！"));
        Equal("沙都子，还没想到吗？！已经没有时间了！！",
            StoryChoiceLocalization.Localize("沙都子、まだかっ？！\u3000もう時間がないぞ！！"));
        Equal("沙都子，怎么样？！你能做到的！！",
            StoryChoiceLocalization.Localize("沙都子、どうだっ？！ お前ならわかるはずだ！！"));
        Equal("沙都子，怎么样？！你能做到的！！",
            StoryChoiceLocalization.Localize("沙都子、どうだっ？！\u3000お前ならわかるはずだ！！"));
        Equal("未识别选项", StoryChoiceLocalization.Localize("未识别选项"));
    }

    private static void ConsoleChoiceMenuLocalizationAndClassification()
    {
        Equal("不要不要，我只想要好结局", ConsoleChoiceMenuPolicy.Localize(
            "Skip additional choices. Show only content from PC version"));
        Equal("我就是想看到坏选项", ConsoleChoiceMenuPolicy.Localize(
            "コンソール版に追加した選択を見せます"));
        Equal("可以哦，但请标记下正确选项", ConsoleChoiceMenuPolicy.Localize(
            "Prompt choices and highlight correct answers"));
        True(ConsoleChoiceMenuPolicy.IsConsoleChoicePrompt(
            "This arc includes choices that were added in the console version."));
        True(ConsoleChoiceMenuPolicy.IsConsoleChoiceMenu("无关提示", new[]
        {
            "不要不要，我只想要好结局",
            "我就是想看到坏选项",
            "可以哦，但请标记下正确选项"
        }));
        Equal(false, ConsoleChoiceMenuPolicy.IsConsoleChoiceMenu("你要怎么做？", new[]
        {
            "打开红色箱子", "打开蓝色箱子", "向他求饶"
        }));
    }

    private static void StoryChoiceResultMirrorsOriginalEngineFlags()
    {
        var memory = new BurikoMemory();

        memory.SetChoiceResult(0);
        Equal(0, memory.GetLocalFlag("SelectResult"));
        Equal(0, memory.GetLocalFlag("LOCALWORK_NO_RESULT"));

        memory.SetChoiceResult(1);
        Equal(1, memory.GetLocalFlag("SelectResult"));
        Equal(1, memory.GetLocalFlag("LOCALWORK_NO_RESULT"));
    }

    private static void BadEndingChoicesMatchOriginalFlows()
    {
        True(BadEndingChoicePolicy.IsBadEndingChoice(4, "hima_003_03", 1));
        True(BadEndingChoicePolicy.IsBadEndingChoice(4, "CompiledScripts/hima_003_03.txt", 1));
        Equal(false, BadEndingChoicePolicy.IsBadEndingChoice(4, "hima_003_03", 0));
        True(BadEndingChoicePolicy.IsBadEndingChoice(5, "_meak_024", 0));
        Equal(false, BadEndingChoicePolicy.IsBadEndingChoice(5, "_meak_024", 1));
        True(BadEndingChoicePolicy.IsBadEndingChoice(6, "_tsum_024_1", 1));
        True(BadEndingChoicePolicy.IsBadEndingChoice(6, "_tsum_026", 0));
        Equal(false, BadEndingChoicePolicy.IsBadEndingChoice(7, "_mina_002_1", 0));
    }

    private static void TimelineCopiesOnlyThroughCurrent()
    {
        var timeline = new CheckpointTimeline<int>(10);
        timeline.Push(1);
        timeline.Push(2);
        timeline.Push(3);
        Equal(true, timeline.TryMovePrevious(out var previous));
        Equal(2, previous);
        var copied = timeline.CopyThroughCurrent();
        Equal(2, copied.Length);
        Equal(1, copied[0]);
        Equal(2, copied[1]);
    }

    private static void TimelineCanPreserveChapterFloor()
    {
        var timeline = new CheckpointTimeline<int>(3, preserveFirst: true);
        timeline.Push(10);
        timeline.Push(20);
        timeline.Push(30);
        timeline.Push(40);
        var copied = timeline.CopyThroughCurrent();
        Equal(3, copied.Length);
        Equal(10, copied[0]);
        Equal(30, copied[1]);
        Equal(40, copied[2]);
    }

    private static void TimelineCanDiscardFutureForScriptReplay()
    {
        var timeline = new CheckpointTimeline<int>(10);
        timeline.Push(1);
        timeline.Push(2);
        timeline.Push(3);
        True(timeline.TryMovePrevious(out var previous) && previous == 2);
        timeline.DiscardFuture();
        Equal(2, timeline.Count);
        True(!timeline.CanMoveNext);
        True(timeline.TryGetCurrent(out var current) && current == 2);
    }

    private static void AutoAdvanceDelayStartsAfterReveal()
    {
        var scheduler = new AutoAdvanceScheduler();
        Equal(false, scheduler.ShouldAdvance(1, false, false, 0, 2, 0.7));
        Equal(false, scheduler.ShouldAdvance(1, false, false, 20, 2, 0.7));
        Equal(false, scheduler.ShouldAdvance(1, true, false, 20, 2, 0.7));
        Equal(false, scheduler.ShouldAdvance(1, true, false, 21.99, 2, 0.7));
        Equal(true, scheduler.ShouldAdvance(1, true, false, 22, 2, 0.7));
    }

    private static void AutoAdvanceDelayResetsForNewDialogue()
    {
        var scheduler = new AutoAdvanceScheduler();
        Equal(false, scheduler.ShouldAdvance(1, true, false, 0, 2, 0.7));
        Equal(false, scheduler.ShouldAdvance(2, true, false, 10, 2, 0.7));
        Equal(false, scheduler.ShouldAdvance(2, true, false, 11.99, 2, 0.7));
        Equal(true, scheduler.ShouldAdvance(2, true, false, 12, 2, 0.7));
    }

    private static void AutoAdvanceWaitsForVoiceCompletion()
    {
        var scheduler = new AutoAdvanceScheduler();
        Equal(false, scheduler.ShouldAdvance(1, true, true, 0, 2, 0.7));
        Equal(false, scheduler.ShouldAdvance(1, true, true, 3, 2, 0.7));
        Equal(false, scheduler.ShouldAdvance(1, true, false, 3, 2, 0.7));
        Equal(false, scheduler.ShouldAdvance(1, true, false, 3.69, 2, 0.7));
        Equal(true, scheduler.ShouldAdvance(1, true, false, 3.7, 2, 0.7));
    }

    private static void SingleFingerLeftSwipeAdvances()
    {
        var input = new TouchGestureInterpreter();
        Frame(input, 0, false, P(1, 800, 300, PointerPhase.Began));
        Equal(NovelInputAction.Advance,
            Frame(input, 0.2, false, P(1, 500, 310, PointerPhase.Ended)));
    }

    private static void SingleFingerRightSwipeReturnsToPreviousTextBox()
    {
        var input = new TouchGestureInterpreter();
        Frame(input, 0, false, P(1, 200, 300, PointerPhase.Began));
        Equal(NovelInputAction.PreviousTextBox,
            Frame(input, 0.2, false, P(1, 500, 290, PointerPhase.Ended)));
    }

    private static void SingleFingerSwipeRecoversAfterMissingRelease()
    {
        var input = new TouchGestureInterpreter();
        Equal(NovelInputAction.None,
            Frame(input, 0, false, P(11, 150, 300, PointerPhase.Began)));
        // Simulate iOS dropping Ended/Canceled while a system gesture takes over.
        Equal(NovelInputAction.None, Frame(input, 0.1, false));
        Equal(NovelInputAction.None,
            Frame(input, 0.2, false, P(12, 180, 300, PointerPhase.Began)));
        Equal(NovelInputAction.PreviousTextBox,
            Frame(input, 0.35, false, P(12, 520, 295, PointerPhase.Ended)));
    }

    private static void Episode08OperationCatalogNormalizesFragmentCodes()
    {
        BurikoOperationCatalog.ConfigureForEpisode(8);
        Equal((short)162, BurikoOperationCatalog.Get(136).Code);
        Equal("ShiftSection", BurikoOperationCatalog.Get(136).Name);
        Equal((short)163, BurikoOperationCatalog.Get(137).Code);
        Equal("FragmentViewChapterScreen", BurikoOperationCatalog.Get(137).Name);
        Equal((short)164, BurikoOperationCatalog.Get(138).Code);
        Equal("FragmentListScreen", BurikoOperationCatalog.Get(138).Name);
        Equal((short)165, BurikoOperationCatalog.Get(139).Code);
        Equal("SetWindowBackground", BurikoOperationCatalog.Get(139).Name);
        Equal((short)166, BurikoOperationCatalog.Get(140).Code);
        Equal("JumpScriptSection", BurikoOperationCatalog.Get(140).Name);
        Equal((short)127, BurikoOperationCatalog.Get(146).Code);
        Equal("ModCallScriptSection", BurikoOperationCatalog.Get(146).Name);
        Equal((short)147, BurikoOperationCatalog.Get(166).Code);
        Equal("ModGenericCall", BurikoOperationCatalog.Get(166).Name);
        BurikoOperationCatalog.ConfigureForEpisode(1);
    }

    private static void ChapterProfilesHaveWholeZipFingerprints()
    {
        var episode01 = HigurashiChapterProfiles.ForEpisode(1);
        Equal(1919394073L, episode01.LegacyDataPackSize);
        Equal(64, episode01.LegacyDataPackSha256.Length);
        Equal("82EA7368576B2EC1E313505E854C784B67D44FBD36472F70A54FD6BE480CEB4F",
            episode01.LegacyDataPackSha256);

        var episode02 = HigurashiChapterProfiles.ForEpisode(2);
        Equal(2269419044L, episode02.LegacyDataPackSize);
        Equal(64, episode02.LegacyDataPackSha256.Length);
        Equal("0481E9D02ED7A993BFC0CC4BEA378DC35E16621BEEBC09578057533FE0DC1CF0",
            episode02.LegacyDataPackSha256);

        var episode03 = HigurashiChapterProfiles.ForEpisode(3);
        Equal("HigurashiEp03", episode03.ProductName);
        Equal("com.bugjump.higurashi.ep03", episode03.BundleIdentifier);
        Equal("Higurashi-03-data.zip", episode03.DataPackFileName);
        Equal("higurashi-03", episode03.GameId);
        Equal("tatarigoroshi", episode03.ChapterSlug);
        Equal(2079546842L, episode03.LegacyDataPackSize);
        Equal("13F2957DC7D6F2A6A7A9DAE737E3C4029D30A20F4E34B200AE5499C79C3A5FEF",
            episode03.LegacyDataPackSha256);

        var episode04 = HigurashiChapterProfiles.ForEpisode(4);
        Equal("HigurashiEp04", episode04.ProductName);
        Equal("com.bugjump.higurashi.ep04", episode04.BundleIdentifier);
        Equal("Higurashi-04-data.zip", episode04.DataPackFileName);
        Equal("higurashi-04", episode04.GameId);
        Equal("himatsubushi", episode04.ChapterSlug);
        Equal(1416754682L, episode04.LegacyDataPackSize);
        Equal("473DA280F2F4D98BE3B961FAD4D871D369CB71CF4DA51DCF395A2D542AC557ED",
            episode04.LegacyDataPackSha256);

        var episode05 = HigurashiChapterProfiles.ForEpisode(5);
        Equal("HigurashiEp05", episode05.ProductName);
        Equal("com.bugjump.higurashi.ep05", episode05.BundleIdentifier);
        Equal("Higurashi-05-data.zip", episode05.DataPackFileName);
        Equal("higurashi-05", episode05.GameId);
        Equal("meakashi", episode05.ChapterSlug);
        Equal(1961020275L, episode05.LegacyDataPackSize);
        Equal("AFAAD2CCBF45C9BC6729C020DE6E86A58CB741EFD889280681181B243644A302",
            episode05.LegacyDataPackSha256);

        var episode06 = HigurashiChapterProfiles.ForEpisode(6);
        Equal("HigurashiEp06", episode06.ProductName);
        Equal("com.bugjump.higurashi.ep06", episode06.BundleIdentifier);
        Equal("Higurashi-06-data.zip", episode06.DataPackFileName);
        Equal("higurashi-06", episode06.GameId);
        Equal("tsumihoroboshi", episode06.ChapterSlug);
        Equal(2524592182L, episode06.LegacyDataPackSize);
        Equal("460C397D1F7B4B7FC756E3273A238DD1AC9FF2D4F89BFD417341038CD7B47869",
            episode06.LegacyDataPackSha256);

        var episode07 = HigurashiChapterProfiles.ForEpisode(7);
        Equal("HigurashiEp07", episode07.ProductName);
        Equal("com.bugjump.higurashi.ep07", episode07.BundleIdentifier);
        Equal("Higurashi-07-data.zip", episode07.DataPackFileName);
        Equal("higurashi-07", episode07.GameId);
        Equal("minagoroshi", episode07.ChapterSlug);
        Equal(2565499174L, episode07.LegacyDataPackSize);
        Equal("189A0538BE429C9C66CC5F3B74D20ED2E945A50C64F2C50CCF1600121D6C8318",
            episode07.LegacyDataPackSha256);

        var episode08 = HigurashiChapterProfiles.ForEpisode(8);
        Equal("HigurashiEp08", episode08.ProductName);
        Equal("com.bugjump.higurashi.ep08", episode08.BundleIdentifier);
        Equal("Higurashi-08-data.zip", episode08.DataPackFileName);
        Equal("higurashi-08", episode08.GameId);
        Equal("matsuribayashi", episode08.ChapterSlug);
        Equal(2866026480L, episode08.LegacyDataPackSize);
        Equal("63641448EEC692688370171DDCF7A7263E3C0534B7933B75C5B565DEB4487A35",
            episode08.LegacyDataPackSha256);
        Equal(1921860004L, episode01.ExpectedDataPackSize);
        Equal("A5F0E305941B0BB8546D300F524FF95403F1C095A898DE1DA5468A41A474E473",
            episode01.ExpectedDataPackSha256);

        Equal(2271915815L, episode02.ExpectedDataPackSize);
        Equal("45DF760BA8EEB3D32195539D8107DA8D148B7CFAA8C48589D3DA8A93B16E9070",
            episode02.ExpectedDataPackSha256);

        Equal(2081451737L, episode03.ExpectedDataPackSize);
        Equal("C06A1D1380C64B00D4E3DB8155098834051A45F302CFBE4D48EBA47A36EDECAB",
            episode03.ExpectedDataPackSha256);

        Equal(1418127972L, episode04.ExpectedDataPackSize);
        Equal("27FD8DBDC08828F07314DE55680278348579B3A25C81720BE1E9624D5EC58EB5",
            episode04.ExpectedDataPackSha256);

        Equal(1963150668L, episode05.ExpectedDataPackSize);
        Equal("4AFFA62E8542ACE6B916C5B20336B57F4EEB86845B11A1E3CA5BEC41704F8FDD",
            episode05.ExpectedDataPackSha256);

        Equal(2526063935L, episode06.ExpectedDataPackSize);
        Equal("DAFABFF6FE292D4697EC40770F8BFDC42FCE9D40AD980B62DAD856000D0260BB",
            episode06.ExpectedDataPackSha256);

        Equal(2566978656L, episode07.ExpectedDataPackSize);
        Equal("27F3388B4B7D06EF4C479ED4F1E93DC0EA3A3A260FF0FDDED238E749BC38FEDE",
            episode07.ExpectedDataPackSha256);

        Equal(2875046400L, episode08.ExpectedDataPackSize);
        Equal("64679830DAA4ED56480164CE6205F42E4305C38B5B9DDB695AC36A3951F8AB42",
            episode08.ExpectedDataPackSha256);

        for (var i = 1; i <= 8; i++)
        {
            var p = HigurashiChapterProfiles.ForEpisode(i);
            Equal(true, p.MatchesDataPack(p.ExpectedDataPackSize, p.ExpectedDataPackSha256.ToLowerInvariant()));
            Equal(true, p.MatchesDataPack(p.LegacyDataPackSize, p.LegacyDataPackSha256));
            Equal(true, !p.MatchesDataPack(p.LegacyDataPackSize, p.ExpectedDataPackSha256));
            Equal(true, !p.MatchesDataPack(p.ExpectedDataPackSize, p.LegacyDataPackSha256));
            Equal(true, !p.MatchesDataPack(p.ExpectedDataPackSize, new string('0', 64)));
            Equal(true, !p.AcceptsDataPackSize(0));
        }
    }

    // PC 07th-Mod 对话正文内联 <size=N>/<color=#hex>/<i>/<b> 等富文本标签；
    // 逐字显示必须只计可见字符、不切半标签（对齐 TMP maxVisibleCharacters）。
    private static void RichTextRevealCountsSkipTags()
    {
        Equal(0, RichTextReveal.CountVisible(""));
        Equal(0, RichTextReveal.CountVisible(null));
        Equal(5, RichTextReveal.CountVisible("abcde"));
        // 标签内字符不计
        Equal(2, RichTextReveal.CountVisible("a<size=-2>b</size>"));
        // 行首标签
        Equal(3, RichTextReveal.CountVisible("<size=-2>abc"));
        // 连续标签
        Equal(2, RichTextReveal.CountVisible("<size=-2><color=#fff>ab</color></size>"));
        Equal(2, RichTextReveal.CountVisible("<b><i>ab</i></b>"));
        // 非富文本尖括号正文（EP02/EP03 TIPS 标题，如 <关于御社神大人的报应>）按可见字符计数
        var tipHeading = "<关于御社神大人的报应>";
        Equal(tipHeading.Length, RichTextReveal.CountVisible(tipHeading));
        Equal("<", RichTextReveal.VisibleSubstring(tipHeading, 1));
        Equal(tipHeading, RichTextReveal.VisibleSubstring(tipHeading, tipHeading.Length));
        // 富文本标签包裹非富文本尖括号正文
        Equal(5, RichTextReveal.CountVisible("<size=-2><公由家></size>"));
        Equal("<size=-2><", RichTextReveal.VisibleSubstring("<size=-2><公由家></size>", 1));
        Equal("<size=-2><公由家></size>", RichTextReveal.VisibleSubstring("<size=-2><公由家></size>", 5));
        // 未闭合 '<' 与前导孤立 '<' 按 IMGUI 字面正文计为可见字符，但后续合法标签仍被跳过
        Equal(10, RichTextReveal.CountVisible("ab<size=-2"));
        Equal(3, RichTextReveal.CountVisible("a<b"));
        Equal(4, RichTextReveal.CountVisible("<a <color=#fff>b</color>"));
        Equal("<a <color=#fff>b</color>",
            RichTextReveal.VisibleSubstring("<a <color=#fff>b</color>", 4));
    }

    private static void RichTextRevealNeverSplitsTag()
    {
        var text = "<size=-2>本已狭窄的小路内</size>";
        // 全量
        Equal(text, RichTextReveal.VisibleSubstring(text, 100));
        // 0
        Equal("", RichTextReveal.VisibleSubstring(text, 0));
        // 1 个可见字符 = 标签 + 第一个字
        var one = RichTextReveal.VisibleSubstring(text, 1);
        True(one == "<size=-2>本", one);
        // 绝不出现半截 <size（没有配对 >）
        for (var n = 0; n <= 20; n++)
        {
            var sub = RichTextReveal.VisibleSubstring(text, n);
            // 截断点不在标签中间：每段里出现的 < 都要有对应的 >
            True(!sub.Contains("<size") || sub.Contains(">"), "split tag at n=" + n);
            // 不含 </size 的半截
            True(!sub.Contains("</size") || sub.Contains("</size>"), "split close tag at n=" + n);
        }
        // 标签在行中
        var mid = "ab<size=-2>cd</size>ef";
        Equal("ab<size=-2>c", RichTextReveal.VisibleSubstring(mid, 3));
        Equal("ab<size=-2>cd", RichTextReveal.VisibleSubstring(mid, 4));
        Equal("ab<size=-2>cd</size>e", RichTextReveal.VisibleSubstring(mid, 5));
        // 标签在末尾
        var tail = "abc</size>";
        Equal("abc</size>", RichTextReveal.VisibleSubstring(tail, 3));
        Equal("ab", RichTextReveal.VisibleSubstring(tail, 2));
        // IsRevealComplete
        True(RichTextReveal.IsRevealComplete(text, 100));
        True(!RichTextReveal.IsRevealComplete(text, 5));
    }

    // Line_Continue 追加：先输出 <size=-2>，再追加正文，组合后计数与截断仍正确。
    private static void RichTextRevealHandlesLineContinueAppend()
    {
        // 模拟 OutputLine("<size=-2>", Line_Continue) + OutputLine("正文", Line_Normal)
        var first = "<size=-2>";
        var second = "本已狭窄的小路内";
        var combined = first + second;
        // combined 的可见字符数 = second 的长度
        Equal(second.Length, RichTextReveal.CountVisible(combined));
        // 逐字揭示：第 1 个可见字符应包含前置标签 + 第一个字
        var reveal1 = RichTextReveal.VisibleSubstring(combined, 1);
        True(reveal1 == "<size=-2>" + second[..1], reveal1);
        // 全量 = 合并全文
        Equal(combined, RichTextReveal.VisibleSubstring(combined, second.Length));
        // 任意切片不切半标签
        for (var n = 0; n <= second.Length + 2; n++)
        {
            var sub = RichTextReveal.VisibleSubstring(combined, n);
            True(!sub.Contains("<size") || sub.Contains(">"), "split at n=" + n);
        }
    }

    private static void BurikoTextContinuationFollowsPreviousMode()
    {
        var appendNext = false;
        Equal(false, BeginTextLine(ref appendNext, 1)); // Continue starts a fresh line.
        Equal(true, BeginTextLine(ref appendNext, 0));  // Normal appends to that Continue.
        Equal(false, appendNext);                       // Normal clears continuation.

        Equal(false, BeginTextLine(ref appendNext, 2)); // WaitForInput starts a fresh line.
        Equal(true, BeginTextLine(ref appendNext, 0));  // After the click, retain it and append.
    }

    private static bool BeginTextLine(ref bool appendNext, int textMode)
    {
        var append = appendNext;
        appendNext = textMode != 0;
        return append;
    }

    private static void SwipeUpOpensHistory()
    {
        var input = new TouchGestureInterpreter();
        Frame(input, 0, false, P(1, 500, 100, PointerPhase.Began));
        Equal(NovelInputAction.OpenHistory, Frame(input, 0.2, false, P(1, 500, 500, PointerPhase.Ended)));
    }

    private static void ThreeFingerLeftStartsFastForward()
    {
        var input = new TouchGestureInterpreter();
        Frame(input, 0, false,
            P(1, 800, 300, PointerPhase.Began),
            P(2, 800, 400, PointerPhase.Began),
            P(3, 800, 500, PointerPhase.Began));
        Equal(NovelInputAction.StartFastForward, Frame(input, 0.05, false,
            P(1, 500, 300, PointerPhase.Moved),
            P(2, 500, 400, PointerPhase.Moved),
            P(3, 500, 500, PointerPhase.Moved)));
    }

    private static void ThreeFingerRightStartsFastRewind()
    {
        var input = new TouchGestureInterpreter();
        Frame(input, 0, false,
            P(1, 200, 300, PointerPhase.Began),
            P(2, 200, 400, PointerPhase.Began),
            P(3, 200, 500, PointerPhase.Began));
        Equal(NovelInputAction.StartFastRewind, Frame(input, 0.05, false,
            P(1, 500, 300, PointerPhase.Moved),
            P(2, 500, 400, PointerPhase.Moved),
            P(3, 500, 500, PointerPhase.Moved)));
    }

    private static void NewTouchStopsFastTraversal()
    {
        var input = new TouchGestureInterpreter();
        Frame(input, 0, false,
            P(1, 800, 300, PointerPhase.Began),
            P(2, 800, 400, PointerPhase.Began),
            P(3, 800, 500, PointerPhase.Began));
        Frame(input, 0.05, false,
            P(1, 500, 300, PointerPhase.Moved),
            P(2, 500, 400, PointerPhase.Moved),
            P(3, 500, 500, PointerPhase.Moved));
        Frame(input, 0.1, true,
            P(1, 500, 300, PointerPhase.Ended),
            P(2, 500, 400, PointerPhase.Ended),
            P(3, 500, 500, PointerPhase.Ended));

        Equal(NovelInputAction.StopFastTraversal,
            Frame(input, 0.2, true, P(4, 600, 300, PointerPhase.Began)));
    }

    private static void TimelineClearsFutureBranch()
    {
        var timeline = new CheckpointTimeline<int>(10);
        timeline.Push(1);
        timeline.Push(2);
        timeline.Push(3);
        True(timeline.TryMovePrevious(out var previous) && previous == 2);
        timeline.Push(9);
        Equal(3, timeline.Count);
        True(!timeline.CanMoveNext);
        True(timeline.TryGetCurrent(out var current) && current == 9);
    }

    private static void TimelineHonorsCapacity()
    {
        var timeline = new CheckpointTimeline<int>(3);
        timeline.Push(1);
        timeline.Push(2);
        timeline.Push(3);
        timeline.Push(4);
        Equal(3, timeline.Count);
        True(timeline.TryMovePrevious(out var previous) && previous == 3);
    }

    private static void FastTraversalRendersOneStepPerTick()
    {
        var driver = new CountingDriver();
        var traversal = new FastTraversalController(10);
        traversal.StartForward();
        True(traversal.Tick(1f, driver));
        Equal(1, driver.ForwardSteps);
    }

    private static void SafePathRejectsTraversal()
    {
        var root = Path.Combine(Path.GetTempPath(), "higurashi-safe-path-test");
        var safe = SafePath.ResolveUnderRoot(root, "StreamingAssets/CG/test.png");
        True(safe.StartsWith(Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase));

        var rejected = false;
        try
        {
            SafePath.ResolveUnderRoot(root, "../escape.txt");
        }
        catch (InvalidDataException)
        {
            rejected = true;
        }

        True(rejected);
    }

    private static void AssetCascadeFallsBackInOrder()
    {
        var root = Path.Combine(Path.GetTempPath(), "higurashi-cascade-" + Guid.NewGuid().ToString("N"));
        try
        {
            var expected = Path.Combine(root, "StreamingAssets", "CG", "sprite", "rena0.png");
            Directory.CreateDirectory(Path.GetDirectoryName(expected)!);
            File.WriteAllText(expected, "fixture");

            var resolver = new AssetCascadeResolver(root);
            True(resolver.TryResolve(
                "sprite/rena0.png",
                new[] { "CGAlt", "CG" },
                out var resolved));
            Equal(Path.GetFullPath(expected), resolved);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private static void CompiledScriptHeaderIsParsed()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
        {
            writer.Write(Encoding.ASCII.GetBytes("MGSC"));
            writer.Write(1);
            writer.Write(1);
            writer.Write(1);
            writer.Write(2);
            writer.Write("main");
            writer.Write(0);
            writer.Write(0);
            writer.Write((short)0);
        }

        stream.Position = 0;
        var script = CompiledScriptContainer.Read(stream);
        Equal(2, script.Data.Length);
        Equal(1, script.Blocks.Count);
        Equal(1, script.LineOffsets.Count);
    }

    private static void BurikoRuntimeExecutesDialogueAndFlags()
    {
        var data = BuildBytecode(writer =>
        {
            WriteLineNumber(writer, 0);
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GTest");
                WriteIntValue(writer, 7);
            });
            WriteOperation(writer, 17, () =>
            {
                WriteNullValue(writer);
                WriteStringValue(writer, "hello");
                WriteIntValue(writer, 0);
            });
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });

        var host = new CapturingHost();
        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("init", WrapScript(data))),
            host);
        runtime.Start();

        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());
        Equal(7, runtime.Memory.GetGlobalFlag("GTest"));
        Equal("hello", host.LastDialogue);

        runtime.ResumeInput();
        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
    }

    private static void BurikoRuntimeCallsAndReturnsFromScript()
    {
        var init = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "flow"));
            writer.Write((short)0);
        });
        var flow = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GFlowReached");
                WriteIntValue(writer, 1);
            });
            writer.Write((short)0);
        });

        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(
                ("init", WrapScript(init)),
                ("flow", WrapScript(flow))),
            new CapturingHost());
        runtime.Start();

        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
        Equal(1, runtime.Memory.GetGlobalFlag("GFlowReached"));
    }

    private static void BurikoRuntimeCallsFragmentScriptFromUi()
    {
        var init = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "flow"));
            writer.Write((short)0);
        });
        var flow = BuildBytecode(writer =>
        {
            WriteOperation(writer, 11, null);
            WriteOperation(writer, 6, () => WriteStringValue(writer, "nextchapter"));
            writer.Write((short)0);
        });
        var fragment = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "fragment02"));
            WriteOperation(writer, 2, () =>
            {
                WriteReferenceValue(writer, "LFragmentLoop");
                WriteIntValue(writer, 0);
            });
            writer.Write((short)0);
        });
        var fragment02 = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GFragmentRead");
                WriteIntValue(writer, 1);
            });
            writer.Write((short)0);
        });
        var nextChapter = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GChapterSixReached");
                WriteIntValue(writer, 1);
            });
            writer.Write((short)0);
        });

        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(
                ("init", WrapScript(init)),
                ("flow", WrapScript(flow)),
                ("fragment", WrapScript(fragment)),
                ("fragment02", WrapScript(fragment02)),
                ("nextchapter", WrapScript(nextChapter))),
            new CapturingHost());
        runtime.Start();
        runtime.Memory.SetLocalFlag("LFragmentLoop", 1);
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());
        runtime.CallScriptFromUi("fragment");

        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
        Equal(1, runtime.Memory.GetGlobalFlag("GFragmentRead"));
        Equal(0, runtime.Memory.GetLocalFlag("LFragmentLoop"));
        Equal(1, runtime.Memory.GetGlobalFlag("GChapterSixReached"));
    }

    private static void BurikoRuntimeSnapshotRestoresExecutionAndMemory()
    {
        var data = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GCheckpoint");
                WriteIntValue(writer, 1);
            });
            WriteOperation(writer, 11, null);
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GCheckpoint");
                WriteIntValue(writer, 2);
            });
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });

        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("init", WrapScript(data))),
            new CapturingHost());
        runtime.Start();
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());
        var snapshot = runtime.CaptureSnapshot();

        runtime.ResumeInput();
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());
        Equal(2, runtime.Memory.GetGlobalFlag("GCheckpoint"));

        runtime.RestoreSnapshot(snapshot);
        Equal(BurikoBlockReason.WaitForInput, runtime.BlockReason);
        Equal(1, runtime.Memory.GetGlobalFlag("GCheckpoint"));
        runtime.ResumeInput();
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());
        Equal(2, runtime.Memory.GetGlobalFlag("GCheckpoint"));
    }

    private static void BurikoRuntimeHandlesModCrossScriptSectionCall()
    {
        var init = BuildBytecode(writer =>
        {
            WriteOperation(writer, 127, () =>
            {
                WriteStringValue(writer, "flow");
                WriteStringValue(writer, "entry");
            });
            writer.Write((short)0);
        });
        var flowData = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GModSectionReached");
                WriteIntValue(writer, 1);
            });
            writer.Write((short)0);
        });
        var flow = WrapScriptWithBlock(flowData, "entry");

        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(
                ("init", WrapScript(init)),
                ("flow", flow)),
            new CapturingHost());
        runtime.Start();

        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
        Equal(1, runtime.Memory.GetGlobalFlag("GModSectionReached"));
    }

    private static void BurikoRuntimePersistentStateRoundTrips()
    {
        var data = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GPersistent");
                WriteIntValue(writer, 7);
            });
            WriteOperation(writer, 11, null);
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GPersistent");
                WriteIntValue(writer, 9);
            });
            writer.Write((short)0);
        });
        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("init", WrapScript(data))),
            new CapturingHost());
        runtime.Start();
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());

        using var state = new MemoryStream();
        runtime.WritePersistentState(state);
        runtime.ResumeInput();
        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
        Equal(9, runtime.Memory.GetGlobalFlag("GPersistent"));

        state.Position = 0;
        runtime.ReadPersistentState(state);
        Equal(BurikoBlockReason.WaitForInput, runtime.BlockReason);
        Equal(7, runtime.Memory.GetGlobalFlag("GPersistent"));
        runtime.ResumeInput();
        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
        Equal(9, runtime.Memory.GetGlobalFlag("GPersistent"));
    }

    private static void BurikoPersistentStateMetadataReadsChapter()
    {
        var data = BuildBytecode(writer =>
        {
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });
        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("init", WrapScript(data))),
            new CapturingHost());
        runtime.Start();
        runtime.Memory.SetLocalFlag("ChapterNumber", 4);
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());

        using var state = new MemoryStream();
        runtime.WritePersistentState(state);
        state.Position = 0;
        Equal(true, BurikoRuntime.TryReadPersistentLocalFlag(
            state, "ChapterNumber", out var chapter));
        Equal(4, chapter);
        Equal(BurikoBlockReason.WaitForInput, runtime.BlockReason);
        Equal(4, runtime.Memory.GetLocalFlag("ChapterNumber"));
    }

    private static void BurikoPersistentStateMetadataReadsGlobalTipsProgress()
    {
        var data = BuildBytecode(writer =>
        {
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });
        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("init", WrapScript(data))),
            new CapturingHost());
        runtime.Start();
        runtime.Memory.SetLocalFlag("ChapterNumber", 11);
        runtime.Memory.SetGlobalFlag("GTotalTips", 32);
        runtime.Memory.SetGlobalFlag("GFlag_GameClear", 1);
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());

        using var state = new MemoryStream();
        runtime.WritePersistentState(state);
        state.Position = 0;
        Equal(true, BurikoRuntime.TryReadPersistentProgressFlags(
            state, "GTotalTips",
            out var chapter, out var hasChapter,
            out var globalTips, out var gameClear));
        Equal(true, hasChapter);
        Equal(11, chapter);
        Equal(32, globalTips);
        Equal(true, gameClear);
    }

    private static void FragmentProgressPersistentStateRoundTrips()
    {
        var data = BuildBytecode(writer =>
        {
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });
        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("init", WrapScript(data))),
            new CapturingHost());
        runtime.Start();
        runtime.Memory.SetLocalFlag("LFragmentLoop", 1);
        runtime.Memory.SetLocalFlag("LFragmentRead", 6);
        runtime.Memory.SetLocalFlag("FragmentRead09", 1);
        runtime.Memory.SetLocalFlag("FragmentStatus09", 1);
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());

        using var state = new MemoryStream();
        runtime.WritePersistentState(state);
        runtime.Memory.SetLocalFlag("LFragmentRead", 20);
        runtime.Memory.SetLocalFlag("FragmentRead09", 0);
        runtime.Memory.SetLocalFlag("FragmentStatus09", 2);

        state.Position = 0;
        runtime.ReadPersistentState(state);
        Equal(1, runtime.Memory.GetLocalFlag("LFragmentLoop"));
        Equal(6, runtime.Memory.GetLocalFlag("LFragmentRead"));
        Equal(1, runtime.Memory.GetLocalFlag("FragmentRead09"));
        Equal(1, runtime.Memory.GetLocalFlag("FragmentStatus09"));
    }

    private static void BurikoRuntimeHandlesEpisode04ReturnOperation()
    {
        BurikoOperationCatalog.ConfigureForEpisode(4);
        var init = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "flow"));
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GAfterReturn");
                WriteIntValue(writer, 2);
            });
            writer.Write((short)0);
        });
        var flow = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GAfterReturn");
                WriteIntValue(writer, 1);
            });
            WriteOperation(writer, 10, null);
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GAfterReturn");
                WriteIntValue(writer, 99);
            });
            writer.Write((short)0);
        });

        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(
                ("init", WrapScript(init)),
                ("flow", WrapScript(flow))),
            new CapturingHost());
        runtime.Start();
        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
        Equal(2, runtime.Memory.GetGlobalFlag("GAfterReturn"));
        BurikoOperationCatalog.ConfigureForEpisode(1);
    }

    private static void BurikoMemoryInitializesTextColorToWhite()
    {
        var memory = new BurikoMemory();
        Equal(0xFFFFFF, memory.GetLocalFlag("LTextColor"));
    }

    private static void EndrollWaitPolicyClampsPostFadeBlackAndRunawayWaits()
    {
        True(EndrollAndFlowTransitionPolicy.IsEndrollScript("&endroll_staff6"));
        True(EndrollAndFlowTransitionPolicy.IsEndrollScript("&endroll_staff8"));
        True(!EndrollAndFlowTransitionPolicy.IsEndrollScript("_tsum_026a"));

        // Non-endroll scripts and pre-scroll waits stay untouched.
        Equal(10000, EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
            "_tsum_026a", 10000, true, false, 0));
        Equal(2500, EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
            "&endroll_staff6", 2500, false, false, 0));

        // EP06 post-scroll Wait(10000) concurrent with FadeSprite(5, 3000, false)
        // keeps the full 3s fade-out plus a 1s beat, and the final Wait(2000) clamps to 1s.
        Equal(4000, EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
            "&endroll_staff6", 10000, true, false, 3000));
        Equal(1000, EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
            "&endroll_staff6", 2000, true, false, 0));

        // EP05/EP07/EP08 visible scrolling & holding waits stay verbatim.
        Equal(4000, EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
            "&endroll_staff5", 4000, true, true, 0));
        Equal(80000, EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
            "&endroll_staff7", 80000, true, true, 80000));
        Equal(100000, EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
            "&endroll_staff8", 100000, true, true, 200000));

        // EP08 upstream typo Wait(1850000) (~30.8m) clamps to remaining scroll + 5s margin.
        Equal(105000, EndrollAndFlowTransitionPolicy.ResolveEndrollWaitMilliseconds(
            "&endroll_staff8", 1850000, true, true, 100000));
    }

    private static void UnexpectedChapterPreviewRedirectsToTitleOnlyWhenUnauthorized()
    {
        // Normal "Start Game" path authorizes ChapterPreview and must not redirect.
        True(!EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
            "flow", "ChapterPreview", false, chapterPreviewAuthorized: true, tipReading: false));
        True(!EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
            "flow", "ChapterPreview", true, chapterPreviewAuthorized: true, tipReading: false));

        // Returning from a direct-entry script into flow.ChapterPreview redirects to Title
        // before any preview animation plays (and also catches ChapterPreviewVisible fallback).
        True(EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
            "flow", "ChapterPreview", false, chapterPreviewAuthorized: false, tipReading: false));
        True(EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
            "flow", "main", true, chapterPreviewAuthorized: false, tipReading: false));

        // TIPS browser return path retains control instead of redirecting to Title.
        True(!EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
            "flow", "ChapterPreview", false, chapterPreviewAuthorized: false, tipReading: true));

        // Normal Title / Game / story scripts do not trigger redirect.
        True(!EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
            "flow", "Title", false, chapterPreviewAuthorized: false, tipReading: false));
        True(!EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
            "flow", "Game", false, chapterPreviewAuthorized: false, tipReading: false));
        True(!EndrollAndFlowTransitionPolicy.ShouldRedirectUnexpectedChapterPreviewToTitle(
            "_tsum_026a", "ChapterPreview", false, chapterPreviewAuthorized: false, tipReading: false));
    }

    private static void TitleInteractionCooldownPreventsImmediateAccidentalTap()
    {
        True(!EndrollAndFlowTransitionPolicy.IsTitleInteractionReady(false, 5f));
        True(!EndrollAndFlowTransitionPolicy.IsTitleInteractionReady(true, 0f));
        True(!EndrollAndFlowTransitionPolicy.IsTitleInteractionReady(true, 0.59f));
        True(EndrollAndFlowTransitionPolicy.IsTitleInteractionReady(
            true, EndrollAndFlowTransitionPolicy.TitleInputCooldownSeconds));
        True(EndrollAndFlowTransitionPolicy.IsTitleInteractionReady(true, 1.5f));
    }

    private static void BurikoRuntimeTracksCurrentSectionAndClampsWait()
    {
        var mainBytes = BuildBytecode(writer =>
        {
            WriteOperation(writer, 8, () => WriteStringValue(writer, "ChapterPreview"));
            writer.Write((short)0);
        });
        var previewBytes = BuildBytecode(writer =>
        {
            WriteOperation(writer, 10, () => WriteIntValue(writer, 10000));
            writer.Write((short)0);
        });
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
        {
            writer.Write(Encoding.ASCII.GetBytes("MGSC"));
            writer.Write(1);
            writer.Write(2);
            writer.Write(0);
            writer.Write(mainBytes.Length + previewBytes.Length);
            writer.Write("main");
            writer.Write(0);
            writer.Write("ChapterPreview");
            writer.Write(mainBytes.Length);
            writer.Write(mainBytes);
            writer.Write(previewBytes);
        }
        stream.Position = 0;
        var flow = CompiledScriptContainer.Read(stream);

        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("flow", flow)),
            new CapturingHost());
        runtime.Start("flow");
        Equal("main", runtime.CurrentSectionName);
        Equal(BurikoBlockReason.WaitForTime, runtime.RunUntilBlocked());
        Equal("ChapterPreview", runtime.CurrentSectionName);
        Equal(10000, runtime.RemainingWaitMilliseconds);

        runtime.ClampRemainingWaitMilliseconds(1000);
        Equal(BurikoBlockReason.WaitForTime, runtime.BlockReason);
        Equal(1000, runtime.RemainingWaitMilliseconds);

        runtime.ClampRemainingWaitMilliseconds(0);
        Equal(BurikoBlockReason.None, runtime.BlockReason);
        Equal(0, runtime.RemainingWaitMilliseconds);
        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
    }

    private static void BurikoRuntimeCommitsPresentationAtWaitBoundaries()
    {
        var data = BuildBytecode(writer =>
        {
            WriteOperation(writer, 10, () => WriteIntValue(writer, 1));
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });
        var host = new CapturingHost();
        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("init", WrapScript(data))), host);

        runtime.Start();
        Equal(BurikoBlockReason.WaitForTime, runtime.RunUntilBlocked());
        Equal(1, host.PresentationCommitCount);
        runtime.AdvanceTime(1);
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());
        Equal(2, host.PresentationCommitCount);
    }

    private static byte[] BuildBytecode(Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        write(writer);
        writer.Flush();
        return stream.ToArray();
    }

    private static CompiledScriptContainer WrapScript(byte[] data)
    {
        return WrapScriptWithBlock(data, "main");
    }

    private static CompiledScriptContainer WrapScriptWithBlock(byte[] data, string blockName)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
        {
            writer.Write(Encoding.ASCII.GetBytes("MGSC"));
            writer.Write(1);
            writer.Write(1);
            writer.Write(0);
            writer.Write(data.Length);
            writer.Write(blockName);
            writer.Write(0);
            writer.Write(data);
        }

        stream.Position = 0;
        return CompiledScriptContainer.Read(stream);
    }

    private static void WriteLineNumber(BinaryWriter writer, int line)
    {
        writer.Write((short)1);
        writer.Write(line);
    }

    private static void WriteOperation(BinaryWriter writer, short code, Action writeArguments)
    {
        writer.Write((short)2);
        writer.Write(code);
        writeArguments?.Invoke();
    }

    private static void WriteNullValue(BinaryWriter writer)
    {
        writer.Write((short)1);
    }

    private static void WriteIntValue(BinaryWriter writer, int value)
    {
        writer.Write((short)2);
        writer.Write(value);
    }

    private static void WriteStringValue(BinaryWriter writer, string value)
    {
        writer.Write((short)3);
        writer.Write(value);
    }

    private static void WriteBoolValue(BinaryWriter writer, bool value)
    {
        writer.Write((short)4);
        writer.Write(value);
    }

    private static void WriteReferenceValue(BinaryWriter writer, string name, int index = -1)
    {
        writer.Write((short)5);
        writer.Write(name);
        WriteIntValue(writer, index);
        writer.Write(false);
    }

    private static NovelInputAction Frame(
        TouchGestureInterpreter interpreter,
        double time,
        bool fast,
        params PointerSample[] pointers)
    {
        return interpreter.ProcessFrame(pointers, 1000, 700, time, fast);
    }

    private static PointerSample P(int id, float x, float y, PointerPhase phase)
    {
        return new PointerSample(id, x, y, phase);
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
        }
    }

    private static void Equal<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}. {message}");
        }
    }

    private static void True(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Assertion failed.");
        }
    }

    private static void True(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Assertion failed. " + message);
        }
    }

    private static void BurikoRuntimeForwardsSetValidityOfSavingToHost()
    {
        var data = BuildBytecode(writer =>
        {
            WriteOperation(writer, 13, () => WriteBoolValue(writer, false));
            WriteOperation(writer, 11, null);
            WriteOperation(writer, 13, () => WriteBoolValue(writer, true));
            writer.Write((short)0);
        });
        var host = new CapturingHost();
        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("init", WrapScript(data))),
            host);
        runtime.Start();
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());
        Equal(1, host.SavingValidityEvents.Count);
        Equal(false, host.SavingValidityEvents[0]);

        runtime.ResumeInput();
        Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
        Equal(2, host.SavingValidityEvents.Count);
        Equal(true, host.SavingValidityEvents[1]);
    }

    private static void BurikoRuntimeJumpSectionClearsStackAndScopeWhileShiftSectionPreservesThem()
    {
        BurikoOperationCatalog.ConfigureForEpisode(8);
        try
        {
            // main calls Caller -> Caller declares local var x and JumpSection("Target") -> Target re-declares x and returns (must Complete, not return to main).
            var mainBytes = BuildBytecode(writer =>
            {
                WriteOperation(writer, 8, () => WriteStringValue(writer, "Caller"));
                WriteOperation(writer, 3, () =>
                {
                    WriteReferenceValue(writer, "GCallerResumed");
                    WriteIntValue(writer, 1);
                });
                writer.Write((short)0);
            });
            var callerBytes = BuildBytecode(writer =>
            {
                // Declare int local "x" (command 4: type, name, member count)
                writer.Write((short)4);
                writer.Write("int");
                writer.Write("x");
                WriteNullValue(writer);
                WriteOperation(writer, 9, () => WriteStringValue(writer, "Target"));
                writer.Write((short)0);
            });
            var targetBytes = BuildBytecode(writer =>
            {
                // Re-declaring "x" succeeds only if JumpSection reset Memory scope.
                writer.Write((short)4);
                writer.Write("int");
                writer.Write("x");
                WriteNullValue(writer);
                writer.Write((short)0); // Return
            });
            var shiftCallerBytes = BuildBytecode(writer =>
            {
                // EP08 raw opcode 136 -> canonical ShiftSection (162)
                WriteOperation(writer, 136, () => WriteStringValue(writer, "ShiftTarget"));
                writer.Write((short)0);
            });
            var shiftTargetBytes = BuildBytecode(writer =>
            {
                writer.Write((short)0); // Return -> must pop back to ShiftMain
            });
            var shiftMainBytes = BuildBytecode(writer =>
            {
                WriteOperation(writer, 8, () => WriteStringValue(writer, "ShiftCaller"));
                WriteOperation(writer, 3, () =>
                {
                    WriteReferenceValue(writer, "GShiftReturned");
                    WriteIntValue(writer, 1);
                });
                writer.Write((short)0);
            });

            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                var blocks = new (string Name, byte[] Bytes)[]
                {
                    ("main", mainBytes),
                    ("Caller", callerBytes),
                    ("Target", targetBytes),
                    ("ShiftMain", shiftMainBytes),
                    ("ShiftCaller", shiftCallerBytes),
                    ("ShiftTarget", shiftTargetBytes)
                };
                writer.Write(Encoding.ASCII.GetBytes("MGSC"));
                writer.Write(1);
                writer.Write(blocks.Length);
                writer.Write(0);
                writer.Write(blocks.Sum(b => b.Bytes.Length));
                var offset = 0;
                foreach (var block in blocks)
                {
                    writer.Write(block.Name);
                    writer.Write(offset);
                    offset += block.Bytes.Length;
                }
                foreach (var block in blocks)
                {
                    writer.Write(block.Bytes);
                }
            }
            stream.Position = 0;
            var flow = CompiledScriptContainer.Read(stream);

            var runtime = new BurikoRuntime(
                new DictionaryScriptRepository(("flow", flow)),
                new CapturingHost());
            runtime.Start("flow");
            Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
            Equal(1, runtime.CallDepth);
            Equal(0, runtime.Memory.GetGlobalFlag("GCallerResumed"));

            // ShiftSection must preserve the call stack so Return resumes ShiftMain.
            runtime.JumpToSectionFromUi("ShiftMain");
            Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
            Equal(1, runtime.Memory.GetGlobalFlag("GShiftReturned"));

            // JumpToSectionFromUi from inside a CallSection with a declared local must reset scope.
            runtime.Start("flow");
            runtime.Memory.PushScope();
            runtime.Memory.Declare("int", "x", 1);
            runtime.JumpToSectionFromUi("Target");
            Equal(BurikoBlockReason.Completed, runtime.RunUntilBlocked());
        }
        finally
        {
            BurikoOperationCatalog.ConfigureForEpisode(1);
        }
    }

    private static void BurikoRuntimeRestorePreservesSectionNameFromBytecodeOffset()
    {
        var mainBytes = BuildBytecode(writer =>
        {
            WriteOperation(writer, 8, () => WriteStringValue(writer, "ChapterPreview"));
            writer.Write((short)0);
        });
        var previewBytes = BuildBytecode(writer =>
        {
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });
        using var containerStream = new MemoryStream();
        using (var writer = new BinaryWriter(containerStream, Encoding.UTF8, true))
        {
            writer.Write(Encoding.ASCII.GetBytes("MGSC"));
            writer.Write(1);
            writer.Write(2);
            writer.Write(0);
            writer.Write(mainBytes.Length + previewBytes.Length);
            writer.Write("main");
            writer.Write(0);
            writer.Write("ChapterPreview");
            writer.Write(mainBytes.Length);
            writer.Write(mainBytes);
            writer.Write(previewBytes);
        }
        containerStream.Position = 0;
        var flow = CompiledScriptContainer.Read(containerStream);

        var runtime = new BurikoRuntime(
            new DictionaryScriptRepository(("flow", flow)),
            new CapturingHost());
        runtime.Start("flow");
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());
        Equal("ChapterPreview", runtime.CurrentSectionName);

        var snapshot = runtime.CaptureSnapshot();
        using var state = new MemoryStream();
        runtime.WritePersistentState(state);

        runtime.Start("flow");
        Equal("main", runtime.CurrentSectionName);

        runtime.RestoreSnapshot(snapshot);
        Equal("ChapterPreview", runtime.CurrentSectionName);

        runtime.Start("flow");
        state.Position = 0;
        runtime.ReadPersistentState(state);
        Equal("ChapterPreview", runtime.CurrentSectionName);
    }

    private static void BurikoMemoryMergeSessionGlobalFlagsPreservesMonotonicAndInitGlobals()
    {
        var memory = new BurikoMemory();
        memory.SetGlobalFlag("redbox", 1);
        memory.SetGlobalFlag("GFlag_GameClear", 1);
        memory.SetGlobalFlag("GHighestChapter", 18);
        memory.SetGlobalFlag("GVideoOpening", 2);
        memory.SetGlobalFlag("GMOD_SETTING_LOADER", 3);
        var before = memory.CopyGlobalFlags();

        // Simulate loading an older save where redbox=0, GFlag_GameClear=0,
        // GHighestChapter=4, GTotalTips=22 (higher!), and GMOD_SETTING_LOADER is missing.
        var olderSave = new BurikoMemory();
        olderSave.SetGlobalFlag("redbox", 0);
        olderSave.SetGlobalFlag("bluebox", 1);
        olderSave.SetGlobalFlag("GFlag_GameClear", 0);
        olderSave.SetGlobalFlag("GHighestChapter", 4);
        olderSave.SetGlobalFlag("GTotalTips", 22);
        olderSave.SetGlobalFlag("GVideoOpening", 0);

        memory.RestoreSnapshot(olderSave.CaptureSnapshot());
        memory.MergeSessionGlobalFlags(before);

        Equal(1, memory.GetGlobalFlag("redbox"));
        Equal(1, memory.GetGlobalFlag("bluebox"));
        Equal(1, memory.GetGlobalFlag("GFlag_GameClear"));
        Equal(18, memory.GetGlobalFlag("GHighestChapter"));
        Equal(22, memory.GetGlobalFlag("GTotalTips"));
        Equal(2, memory.GetGlobalFlag("GVideoOpening"));
        Equal(3, memory.GetGlobalFlag("GMOD_SETTING_LOADER"));
    }

    private static void BurikoMemoryMergeSessionGlobalFlagsAllowsRedBlueBoxReset()
    {
        // Case 1: EP04 hima_tips_09 finishes dual-box ending and explicitly clears
        // redbox=0, bluebox=0, then exits back to a TIPS list checkpoint where redbox=1.
        var memory = new BurikoMemory();
        memory.SetGlobalFlag("redbox", 0);
        memory.SetGlobalFlag("bluebox", 0);
        var afterReset = memory.CopyGlobalFlags();

        var preResetCheckpoint = new BurikoMemory();
        preResetCheckpoint.SetGlobalFlag("redbox", 1);
        preResetCheckpoint.SetGlobalFlag("bluebox", 1);

        memory.RestoreSnapshot(preResetCheckpoint.CaptureSnapshot());
        memory.MergeSessionGlobalFlags(afterReset);

        Equal(0, memory.GetGlobalFlag("redbox"));
        Equal(0, memory.GetGlobalFlag("bluebox"));

        // Case 2: Fresh session that has never touched redbox/bluebox loads a save
        // where redbox=1; the loaded save value must survive.
        var fresh = new BurikoMemory();
        var freshGlobals = fresh.CopyGlobalFlags();
        var saveWithRedBox = new BurikoMemory();
        saveWithRedBox.SetGlobalFlag("redbox", 1);
        fresh.RestoreSnapshot(saveWithRedBox.CaptureSnapshot());
        fresh.MergeSessionGlobalFlags(freshGlobals);
        Equal(1, fresh.GetGlobalFlag("redbox"));
    }

    private static void BurikoPersistentProgressMetadataExposesCallStackAndScriptMembership()
    {
        var flowBytes = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "_tsum_005"));
            writer.Write((short)0);
        });
        var sceneBytes = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GFlag_GameClear");
                WriteIntValue(writer, 1);
            });
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GTotalTips");
                WriteIntValue(writer, 30);
            });
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });

        var tempDir = Path.Combine(Path.GetTempPath(), "higurashi-script-repo-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            WriteSingleBlockScript(Path.Combine(tempDir, "flow.mg"), flowBytes);
            WriteSingleBlockScript(Path.Combine(tempDir, "_tsum_005.mg"), sceneBytes);

            var repo = new DirectoryBurikoScriptRepository(tempDir);
            True(repo.ContainsScript("flow"));
            True(repo.ContainsScript("_tsum_005"));
            True(!repo.ContainsScript("_mina_005"));
            True(!repo.ContainsScript("../flow"));

            var runtime = new BurikoRuntime(repo, new CapturingHost());
            runtime.Start("flow");
            Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());

            using var state = new MemoryStream();
            runtime.WritePersistentState(state);
            state.Position = 0;

            True(BurikoRuntime.TryReadPersistentProgressFlags(
                state,
                "GTotalTips",
                out _,
                out _,
                out var tipsProgress,
                out var gameClear,
                out var frames,
                out var fragmentLoop,
                out var globalFlags));
            Equal(30, tipsProgress);
            True(gameClear);
            Equal(0, fragmentLoop);
            Equal(2, frames.Count);
            Equal("_tsum_005", frames[0].ScriptName);
            Equal("flow", frames[1].ScriptName);
            Equal(1, globalFlags["GFlag_GameClear"]);
            True(BurikoRuntime.ValidateFramesAgainstRepository(frames, repo));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    private static void BurikoPersistentProgressRejectsOutOfRangeFrameAndInvalidBlockReason()
    {
        var sceneBytes = BuildBytecode(writer =>
        {
            WriteOperation(writer, 3, () =>
            {
                WriteReferenceValue(writer, "GFlag_GameClear");
                WriteIntValue(writer, 1);
            });
            WriteOperation(writer, 11, null);
            writer.Write((short)0);
        });

        var tempDir = Path.Combine(Path.GetTempPath(), "higurashi-corrupt-vm-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            WriteSingleBlockScript(Path.Combine(tempDir, "_mats_025.mg"), sceneBytes);
            var repo = new DirectoryBurikoScriptRepository(tempDir);
            var runtime = new BurikoRuntime(repo, new CapturingHost());
            runtime.Start("_mats_025");
            Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());

            using var baseline = new MemoryStream();
            runtime.WritePersistentState(baseline);
            var validBytes = baseline.ToArray();

            // 1. Out-of-range frame position must fail repository frame validation.
            var badPos = new BurikoFrameSnapshot("_mats_025", sceneBytes.Length + 10, 0);
            True(!BurikoRuntime.ValidateFramesAgainstRepository(new[] { badPos }, repo));

            // 2. Invalid BlockReason (999) must be rejected by both scanner and runtime loader.
            var badReasonBytes = (byte[])validBytes.Clone();
            BitConverter.GetBytes(999).CopyTo(badReasonBytes, badReasonBytes.Length - 8);
            using (var stream = new MemoryStream(badReasonBytes, false))
            {
                True(!BurikoRuntime.TryReadPersistentProgressFlags(
                    stream, "GTotalTips", out _, out _, out _, out _, out _, out _, out _));
            }
            var threwInvalidReason = false;
            try
            {
                var loader = new BurikoRuntime(repo, new CapturingHost());
                using var stream = new MemoryStream(badReasonBytes, false);
                loader.ReadPersistentState(stream);
            }
            catch (InvalidDataException)
            {
                threwInvalidReason = true;
            }
            True(threwInvalidReason);

            // 3. Completed / Faulted BlockReason must be rejected by progress scanner.
            foreach (var nonRecoverable in new[] { (int)BurikoBlockReason.Completed, (int)BurikoBlockReason.Faulted })
            {
                var copy = (byte[])validBytes.Clone();
                BitConverter.GetBytes(nonRecoverable).CopyTo(copy, copy.Length - 8);
                using var stream = new MemoryStream(copy, false);
                True(!BurikoRuntime.TryReadPersistentProgressFlags(
                    stream, "GTotalTips", out _, out _, out _, out _, out _, out _, out _));
            }

            // 4. Negative remaining wait duration must be rejected by both scanner and loader.
            var badWaitBytes = (byte[])validBytes.Clone();
            BitConverter.GetBytes(-5).CopyTo(badWaitBytes, badWaitBytes.Length - 4);
            using (var stream = new MemoryStream(badWaitBytes, false))
            {
                True(!BurikoRuntime.TryReadPersistentProgressFlags(
                    stream, "GTotalTips", out _, out _, out _, out _, out _, out _, out _));
            }
            var threwInvalidWait = false;
            try
            {
                var loader = new BurikoRuntime(repo, new CapturingHost());
                using var stream = new MemoryStream(badWaitBytes, false);
                loader.ReadPersistentState(stream);
            }
            catch (InvalidDataException)
            {
                threwInvalidWait = true;
            }
            True(threwInvalidWait);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    private static void BurikoValidateFramesRejectsMidInstructionAndMismatchedLineOffsets()
    {
        BurikoOperationCatalog.ConfigureForEpisode(1);
        // Build two distinct "flow" scripts representing different episode ViewTipsDisplay bytecode.
        var ep08FlowBytes = BuildBytecode(writer =>
        {
            writer.Write((short)1); // SetLine 75
            writer.Write(75);
            WriteOperation(writer, 10, () => WriteIntValue(writer, 500)); // Wait(500)
            writer.Write((short)1); // SetLine 76
            writer.Write(76);
            WriteOperation(writer, 11, () => { }); // WaitForInput
            writer.Write((short)0); // Return
        });
        var ep07FlowBytes = BuildBytecode(writer =>
        {
            writer.Write((short)1); // SetLine 12
            writer.Write(12);
            // Longer string operation so EP08's pause offset lands mid-instruction in EP07.
            WriteOperation(writer, 17, () =>
            {
                WriteStringValue(writer, "Narrator");
                WriteStringValue(writer, "EP07 different instruction layout padding text");
                WriteStringValue(writer, "Narrator");
                WriteStringValue(writer, "EP07 different instruction layout padding text");
                WriteIntValue(writer, 0);
            });
            writer.Write((short)0);
        });

        var ep08Repo = new DictionaryScriptRepository(("flow", BuildSingleBlockContainer(ep08FlowBytes)));
        var ep07Repo = new DictionaryScriptRepository(("flow", BuildSingleBlockContainer(ep07FlowBytes)));

        var host = new CapturingHost();
        var runtime = new BurikoRuntime(ep08Repo, host);
        runtime.Start("flow");
        Equal(BurikoBlockReason.WaitForTime, runtime.RunUntilBlocked());
        runtime.AdvanceTime(500);
        Equal(BurikoBlockReason.WaitForInput, runtime.RunUntilBlocked());

        byte[] persisted;
        using (var ms = new MemoryStream())
        {
            runtime.WritePersistentState(ms);
            persisted = ms.ToArray();
        }

        using (var readMs = new MemoryStream(persisted, false))
        {
            True(BurikoRuntime.TryReadPersistentProgressFlags(
                readMs, "GTotalTips",
                out _, out _, out _, out _,
                out var frames, out _, out _));

            // Same episode passes exact instruction-boundary + line check.
            True(BurikoRuntime.ValidateFramesAgainstRepository(frames, ep08Repo));

            // Cross-episode flow where offset falls mid-instruction is rejected.
            True(!BurikoRuntime.ValidateFramesAgainstRepository(frames, ep07Repo));

            // Mid-instruction offset within same script is rejected.
            var midInstruction = new[]
            {
                new BurikoFrameSnapshot("flow", frames[0].Position - 1, frames[0].LineNumber)
            };
            True(!BurikoRuntime.ValidateFramesAgainstRepository(midInstruction, ep08Repo));

            // Valid instruction boundary with a line number never seen in the block is rejected.
            var wrongLine = new[]
            {
                new BurikoFrameSnapshot("flow", frames[0].Position, 999)
            };
            True(!BurikoRuntime.ValidateFramesAgainstRepository(wrongLine, ep08Repo));

            // Block entry (position == blockStart) allows a previous section's line number.
            var blockEntry = new[]
            {
                new BurikoFrameSnapshot("flow", 0, 999)
            };
            True(BurikoRuntime.ValidateFramesAgainstRepository(blockEntry, ep08Repo));
        }
    }

    private static CompiledScriptContainer BuildSingleBlockContainer(byte[] bytecode)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
        {
            writer.Write(Encoding.ASCII.GetBytes("MGSC"));
            writer.Write(1);
            writer.Write(1);
            writer.Write(0);
            writer.Write(bytecode.Length);
            writer.Write("main");
            writer.Write(0);
            writer.Write(bytecode);
        }
        stream.Position = 0;
        return CompiledScriptContainer.Read(stream);
    }

    private static void TipsVisibilityPolicyCountModelDomainsAreDisjointAcrossEpisodes()
    {
        Equal(0, TipsVisibilityPolicy.MinNonZeroGlobalProgress(1));
        Equal(0, TipsVisibilityPolicy.MinNonZeroGlobalProgress(4));
        Equal(1, TipsVisibilityPolicy.MinNonZeroGlobalProgress(5));
        Equal(23, TipsVisibilityPolicy.FullGlobalProgress(5));
        Equal(25, TipsVisibilityPolicy.MinNonZeroGlobalProgress(6));
        Equal(38, TipsVisibilityPolicy.FullGlobalProgress(6));
        Equal(39, TipsVisibilityPolicy.MinNonZeroGlobalProgress(7));
        Equal(51, TipsVisibilityPolicy.FullGlobalProgress(7));
        Equal(52, TipsVisibilityPolicy.MinNonZeroGlobalProgress(8));
        Equal(52, TipsVisibilityPolicy.FullGlobalProgress(8));

        // Verify reverse cross-episode boundaries are disjoint:
        // EP05 (23) < EP06 min (25), EP06 (38) < EP07 min (39), EP07 (51) < EP08 min (52).
        True(TipsVisibilityPolicy.FullGlobalProgress(5) < TipsVisibilityPolicy.MinNonZeroGlobalProgress(6));
        True(TipsVisibilityPolicy.FullGlobalProgress(6) < TipsVisibilityPolicy.MinNonZeroGlobalProgress(7));
        True(TipsVisibilityPolicy.FullGlobalProgress(7) < TipsVisibilityPolicy.MinNonZeroGlobalProgress(8));
    }

    private static void TipsVisibilityPolicyEpisodeOwnershipDistinguishesCrossAndSameEpisodeSaves()
    {
        // Forward and reverse cross-episode legacy shared-script saves are rejected.
        var ep05Cleared = new Dictionary<string, int> { ["GTotalTips"] = 23, ["GFlag_GameClear"] = 1 };
        var ep06Cleared = new Dictionary<string, int> { ["GTotalTips"] = 38, ["GFlag_GameClear"] = 1 };
        var ep07Cleared = new Dictionary<string, int> { ["GTotalTips"] = 51, ["GFlag_GameClear"] = 1 };
        var ep08Cleared = new Dictionary<string, int> { ["GTotalTips"] = 52, ["GFlag_GameClear"] = 1 };

        True(TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep05Cleared, 6));
        True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep05Cleared, 6));
        True(TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep06Cleared, 7));
        True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep06Cleared, 7));
        True(TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep07Cleared, 8));
        True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep07Cleared, 8));
        True(TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep07Cleared, 6));
        True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep07Cleared, 6));
        True(TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep05Cleared, 1));
        True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep05Cleared, 1));

        // Same-episode legacy saves carry positive unique progress evidence.
        True(!TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep05Cleared, 5));
        True(TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep05Cleared, 5));
        True(!TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep06Cleared, 6));
        True(TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep06Cleared, 6));
        True(!TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep07Cleared, 7));
        True(TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep07Cleared, 7));
        True(!TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep08Cleared, 8));
        True(TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep08Cleared, 8));

        // EP01-04 day flags identify their own episode and reject other episodes.
        var ep01Progress = new Dictionary<string, int> { ["GOnikakushiDay"] = 15, ["GFlag_GameClear"] = 1 };
        True(!TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep01Progress, 1));
        True(TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep01Progress, 1));
        True(TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep01Progress, 2));
        True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep01Progress, 2));
        True(TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ep01Progress, 6));
        True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ep01Progress, 6));

        // Mixed foreign + active flags are rejected even if the active flag is in range.
        var mixedFlags = new Dictionary<string, int> { ["GOnikakushiDay"] = 5, ["GTotalTips"] = 38 };
        True(TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(mixedFlags, 6));
        True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(mixedFlags, 6));

        // Zero-evidence GFlag_GameClear saves cannot prove ownership for any episode.
        var ambiguousClear = new Dictionary<string, int> { ["GTotalTips"] = 0, ["GFlag_GameClear"] = 1 };
        for (var ep = 1; ep <= 8; ep++)
        {
            True(!TipsVisibilityPolicy.HasForeignEpisodeProgressFlag(ambiguousClear, ep));
            True(!TipsVisibilityPolicy.HasActiveEpisodeUniqueProgressFlag(ambiguousClear, ep));
        }
    }

    private static void ChapterCompletionAutoSaveTrackerDedupesVisitAndResetsAcrossLifecycles()
    {
        var tracker = new ChapterCompletionAutoSaveTracker();
        var savedChapters = new List<int>();
        var failNextSave = false;
        var optionalRegularAutoSaveEnabled = false;
        Func<int, bool> saveChapterEnd = chapter =>
        {
            // Chapter-end completion save is forced even when regular auto-save is off.
            if (failNextSave)
            {
                return false;
            }
            savedChapters.Add(chapter);
            return true;
        };

        // 1. First arrival at Chapter 1 end (with regular auto-save disabled) saves once.
        True(!optionalRegularAutoSaveEnabled);
        True(tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(1, savedChapters.Count);
        Equal(1, savedChapters[0]);
        Equal(1, tracker.SavedChapter);

        // 2. 100 consecutive OnGUI draws on the same Chapter 1 end screen do not duplicate.
        for (var draw = 0; draw < 100; draw++)
        {
            True(!tracker.TryRecordAutoSave(1, saveChapterEnd));
        }
        Equal(1, savedChapters.Count);

        // 3. Entering TIPS list, reading a tip, and returning to same chapter-end screen
        //    leaves tracker state intact and does not duplicate.
        True(!tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(1, savedChapters.Count);

        // 4. Failed / rejected load rollback preserves previous tracker state.
        var snapshotBeforeFailedLoad = tracker.SavedChapter;
        tracker.Restore(snapshotBeforeFailedLoad);
        True(!tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(1, savedChapters.Count);

        // 5. Return to title and restart Chapter 1 -> reaching Chapter 1 end saves again.
        tracker.ResetForNewStoryLifecycle();
        Equal(-1, tracker.SavedChapter);
        True(tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(2, savedChapters.Count);
        Equal(1, savedChapters[1]);

        // 6. Chapter jump into Chapter 1 and completing it again saves again.
        tracker.ResetForNewStoryLifecycle();
        True(tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(3, savedChapters.Count);
        Equal(1, savedChapters[2]);

        // 7. Successfully loading an earlier story save in Chapter 1 and reaching Chapter 1 end saves again.
        tracker.ResetForNewStoryLifecycle();
        True(tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(4, savedChapters.Count);
        Equal(1, savedChapters[3]);

        // 8. Save failure allows subsequent retry to succeed once, then dedupes.
        tracker.ResetForNewStoryLifecycle();
        failNextSave = true;
        True(!tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(4, savedChapters.Count);
        Equal(-1, tracker.SavedChapter);
        failNextSave = false;
        True(tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(5, savedChapters.Count);
        True(!tracker.TryRecordAutoSave(1, saveChapterEnd));
        Equal(5, savedChapters.Count);

        // 9. Continuing to and completing the next chapter saves Chapter 2.
        tracker.ResetForNewStoryLifecycle();
        True(tracker.TryRecordAutoSave(2, saveChapterEnd));
        Equal(6, savedChapters.Count);
        Equal(2, savedChapters[5]);
    }

    private static void ChapterJumpUnlockProgressClampsAtEpisodeCountAcrossAllEpisodes()
    {
        var expectedCounts = new[] { 0, 12, 12, 13, 6, 14, 13, 12, 10 };
        for (var ep = 1; ep <= 8; ep++)
        {
            var maxCount = expectedCounts[ep];
            Equal(maxCount, EpisodeChapterJumpMap.Count(ep));

            // Initial gameplay state (ChapterNumber=0, GameplayUiVisible=true) unlocks Chapter 1.
            Equal(1, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                ep, 0, gameplayUiVisible: true, tipsChapterVisible: false, tipsListVisible: false, tipReading: false));
            Equal(0, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                ep, 0, gameplayUiVisible: false, tipsChapterVisible: false, tipsListVisible: false, tipReading: false));

            // Chapter 1 completed: chapter-end screen holds 1, entering Ch.2 gameplay advances to 2.
            var ch1End = EpisodeChapterJumpMap.StartingScriptChapterNumber(ep, 1);
            Equal(1, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                ep, ch1End, gameplayUiVisible: true, tipsChapterVisible: true, tipsListVisible: false, tipReading: false));
            Equal(2, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                ep, ch1End, gameplayUiVisible: true, tipsChapterVisible: false, tipsListVisible: false, tipReading: false));

            // Mid-story chapter advances completed + 1.
            var midLogical = Math.Max(2, maxCount / 2);
            var midEnd = EpisodeChapterJumpMap.StartingScriptChapterNumber(ep, midLogical);
            Equal(Math.Min(midLogical + 1, maxCount), EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                ep, midEnd, gameplayUiVisible: true, tipsChapterVisible: false, tipsListVisible: false, tipReading: false));

            // Penultimate chapter completed enters final chapter (maxCount).
            var penultimateEnd = EpisodeChapterJumpMap.StartingScriptChapterNumber(ep, maxCount - 1);
            Equal(maxCount, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                ep, penultimateEnd, gameplayUiVisible: true, tipsChapterVisible: false, tipsListVisible: false, tipReading: false));

            // Final chapter / post-clear epilogue at or beyond completion cap must NEVER exceed maxCount.
            var finalEnd = EpisodeChapterJumpMap.StartingScriptChapterNumber(ep, maxCount);
            Equal(maxCount, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                ep, finalEnd, gameplayUiVisible: true, tipsChapterVisible: false, tipsListVisible: false, tipReading: false));
            Equal(maxCount, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(
                ep, finalEnd + 5, gameplayUiVisible: true, tipsChapterVisible: false, tipsListVisible: false, tipReading: false));

            // Monotonicity: early save (candidate=2) must never regress higher stored progress (maxCount-1).
            True(!EpisodeChapterJumpMap.TryAdvanceChapterJumpUnlockCount(
                ep, storedUnlockedCount: maxCount - 1, candidateUnlockedCount: 2, out var unchanged));
            Equal(maxCount - 1, unchanged);

            // Hidden unlock / game-clear / cleared-save scan reaches full maxCount and never maxCount + 1.
            True(EpisodeChapterJumpMap.TryAdvanceChapterJumpUnlockCount(
                ep, storedUnlockedCount: maxCount - 1, candidateUnlockedCount: maxCount + 1, out var fullUnlocked));
            Equal(maxCount, fullUnlocked);
            True(!EpisodeChapterJumpMap.TryAdvanceChapterJumpUnlockCount(
                ep, storedUnlockedCount: maxCount, candidateUnlockedCount: maxCount + 1, out var capped));
            Equal(maxCount, capped);

            // Legacy over-cap stored preference (maxCount + 1) is preserved non-destructively
            // without losing full unlock when clamped for display.
            True(!EpisodeChapterJumpMap.TryAdvanceChapterJumpUnlockCount(
                ep, storedUnlockedCount: maxCount + 1, candidateUnlockedCount: maxCount, out var legacyKept));
            Equal(maxCount + 1, legacyKept);
            Equal(maxCount, EpisodeChapterJumpMap.ClampUnlockedChapterJumpCount(ep, legacyKept));
        }

        // EP06 raw ChapterNumber 23, 24, 25, 26 exact boundaries (maxCount = 13).
        Equal(13, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(6, 23, true, false, false, false));
        Equal(12, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(6, 23, true, true, false, false));
        Equal(13, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(6, 24, true, false, false, false));
        Equal(13, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(6, 25, true, false, false, false));
        Equal(13, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(6, 26, true, false, false, false));
        Equal(13, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(6, 26, true, true, false, false));

        // EP08 raw ChapterNumber 18, 19, 25 exact boundaries (maxCount = 10).
        Equal(10, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(8, 18, true, false, false, false));
        Equal(9, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(8, 18, true, true, false, false));
        Equal(10, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(8, 19, true, false, false, false));
        Equal(10, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(8, 25, true, false, false, false));
        Equal(10, EpisodeChapterJumpMap.TargetChapterJumpUnlockCount(8, 25, true, true, false, false));
    }

    private static void BadEndingTrackingStateResetsOnReturnRewindAndAllowsRepeatedRetries()
    {
        // Verify all four bad-ending branches + EP07 converging branch.
        var badCases = new[]
        {
            (Episode: 4, Script: "hima_003_03", BadIndex: 1, GoodIndex: 0, BadScript: "hima_badend"),
            (Episode: 5, Script: "_meak_024", BadIndex: 0, GoodIndex: 1, BadScript: "_meak_badend"),
            (Episode: 6, Script: "_tsum_024_1", BadIndex: 1, GoodIndex: 0, BadScript: "tsum_badend1"),
            (Episode: 6, Script: "_tsum_026", BadIndex: 0, GoodIndex: 1, BadScript: "tsum_badend2")
        };

        foreach (var c in badCases)
        {
            True(BadEndingChoicePolicy.IsBadEndingChoice(c.Episode, c.Script, c.BadIndex));
            True(!BadEndingChoicePolicy.IsBadEndingChoice(c.Episode, c.Script, c.GoodIndex));
            True(BadEndingChoicePolicy.IsBadEndingScript(c.BadScript));

            var state = new BadEndingTrackingState();
            state.OnStoryChoiceCaptured(c.Script, 120);
            True(state.MatchesCapturedStoryChoice(c.Script, 120));

            // 1. Wrong choice -> bad ending -> return -> wait multiple frames -> right choice -> normal clear.
            state.OnChoiceSelected(true);
            state.Update(c.Script, hasStoryChoiceCheckpoint: true, reachedEndOfBranch: false,
                out var entered, out var src, out var showDialog, out _);
            True(entered);
            Equal("choice", src);
            True(!showDialog);

            state.Update(c.BadScript, hasStoryChoiceCheckpoint: true, reachedEndOfBranch: true,
                out _, out _, out showDialog, out _);
            True(showDialog);
            True(state.BadEndingDecisionVisible);

            // Return to story choice must clear ALL bad-ending flags while preserving choice identity.
            state.OnReturnToStoryChoice();
            True(!state.BadEndingChoiceSelected);
            True(!state.BadEndingPlaybackActive);
            True(!state.BadEndingDecisionVisible);
            True(state.MatchesCapturedStoryChoice(c.Script, 120));

            // Multiple Update frames while idle on the choice screen must NOT re-arm playback.
            for (var frame = 0; frame < 5; frame++)
            {
                state.Update(c.Script, hasStoryChoiceCheckpoint: true, reachedEndOfBranch: false,
                    out entered, out _, out showDialog, out _);
                True(!entered);
                True(!showDialog);
                True(!state.BadEndingPlaybackActive);
            }

            // Pick wrong a SECOND time -> bad ending -> return still works.
            state.OnChoiceSelected(true);
            state.Update(c.BadScript, hasStoryChoiceCheckpoint: true, reachedEndOfBranch: true,
                out _, out _, out showDialog, out _);
            True(showDialog);
            state.OnReturnToStoryChoice();
            True(!state.BadEndingChoiceSelected && !state.BadEndingPlaybackActive && !state.BadEndingDecisionVisible);

            // Now pick the GOOD choice and finish normally -> must NOT pop bad-ending dialog.
            state.OnChoiceSelected(false);
            state.Update(c.Script, hasStoryChoiceCheckpoint: true, reachedEndOfBranch: false,
                out entered, out _, out showDialog, out _);
            True(!entered && !showDialog);
            state.Update("flow", hasStoryChoiceCheckpoint: true, reachedEndOfBranch: true,
                out entered, out _, out showDialog, out _);
            True(!entered && !showDialog && !state.BadEndingDecisionVisible);

            // 2. Rewind back to choice (or before choice) clears bad-ending flags;
            //    rewind while still past choice on bad-end path preserves tracking.
            state.OnChoiceSelected(true);
            state.Update(c.Script, hasStoryChoiceCheckpoint: true, reachedEndOfBranch: false,
                out _, out _, out _, out _);
            state.OnRewindRestored(c.Script, currentLine: 135, choiceVisible: false, hasStoryChoiceCheckpoint: true);
            True(state.BadEndingChoiceSelected && state.BadEndingPlaybackActive);

            state.OnRewindRestored(c.Script, currentLine: 120, choiceVisible: true, hasStoryChoiceCheckpoint: true);
            True(!state.BadEndingChoiceSelected && !state.BadEndingPlaybackActive && !state.BadEndingDecisionVisible);

            // Rewind to earlier line before choice without choiceVisible also clears.
            state.OnChoiceSelected(true);
            state.Update(c.Script, hasStoryChoiceCheckpoint: true, reachedEndOfBranch: false,
                out _, out _, out _, out _);
            state.OnRewindRestored(c.Script, currentLine: 110, choiceVisible: false, hasStoryChoiceCheckpoint: true);
            True(!state.BadEndingChoiceSelected && !state.BadEndingPlaybackActive && !state.BadEndingDecisionVisible);

            // 3. Accept bad ending / load save resets everything cleanly.
            state.OnChoiceSelected(true);
            state.ResetAll();
            True(!state.BadEndingChoiceSelected && !state.BadEndingPlaybackActive && !state.BadEndingDecisionVisible);
            True(!state.MatchesCapturedStoryChoice(c.Script, 120));
        }

        // EP07 converging branch never triggers bad-ending choice logic.
        True(!BadEndingChoicePolicy.IsBadEndingChoice(7, "_mina_002_1", 0));
        True(!BadEndingChoicePolicy.IsBadEndingChoice(7, "_mina_002_1", 1));
    }

    private static void LipSyncPersistencePolicyNormalizesTransientFramesAndRespectsRestExpressions()
    {
        // Resting frame 0 stays unchanged.
        Equal("sprite/re1a_def_a1_0", LipSyncPersistencePolicy.ResolvePersistedTextureName(
            "sprite/re1a_def_a1_0", "sprite/re1a_def_a1_", "sprite/re1a_def_a1_0",
            lipSyncFrame: 0, lipSyncEnabled: true));

        // Transient mouth-open frames 1 and 2 persist back to stable frame 0 when lip-sync is on.
        Equal("sprite/re1a_def_a1_0", LipSyncPersistencePolicy.ResolvePersistedTextureName(
            "sprite/re1a_def_a1_1", "sprite/re1a_def_a1_", "sprite/re1a_def_a1_0",
            lipSyncFrame: 1, lipSyncEnabled: true));
        Equal("sprite/re1a_def_a1_0", LipSyncPersistencePolicy.ResolvePersistedTextureName(
            "sprite/re1a_def_a1_2", "sprite/re1a_def_a1_", "sprite/re1a_def_a1_0",
            lipSyncFrame: 2, lipSyncEnabled: true));

        // Disabling lip-sync mid-speech respects the script's original resting expression (e.g. "2").
        Equal("sprite/re1a_def_a1_2", LipSyncPersistencePolicy.ResolveRestTextureName(
            "sprite/re1a_def_a1_1", "sprite/re1a_def_a1_", "sprite/re1a_def_a1_2",
            lipSyncEnabled: false));
        Equal("sprite/re1a_def_a1_0", LipSyncPersistencePolicy.ResolveRestTextureName(
            "sprite/re1a_def_a1_2", "sprite/re1a_def_a1_", "sprite/re1a_def_a1_0",
            lipSyncEnabled: false));
        // Re-enabling lip-sync in silence resets back to base + "0", so immediate save persists frame 0
        // (covers EP03 tata_001:841 sprite/re1b_bikkuri_b1_ expression=2 toggle off -> silent toggle on -> save).
        var restWhenDisabled = LipSyncPersistencePolicy.ResolveRestTextureName(
            "sprite/re1b_bikkuri_b1_1", "sprite/re1b_bikkuri_b1_", "sprite/re1b_bikkuri_b1_2",
            lipSyncEnabled: false);
        Equal("sprite/re1b_bikkuri_b1_2", restWhenDisabled);
        var restWhenReEnabled = LipSyncPersistencePolicy.ResolveRestTextureName(
            restWhenDisabled, "sprite/re1b_bikkuri_b1_", "sprite/re1b_bikkuri_b1_2",
            lipSyncEnabled: true);
        Equal("sprite/re1b_bikkuri_b1_0", restWhenReEnabled);
        Equal("sprite/re1b_bikkuri_b1_0", LipSyncPersistencePolicy.ResolvePersistedTextureName(
            restWhenReEnabled, "sprite/re1b_bikkuri_b1_", "sprite/re1b_bikkuri_b1_2",
            lipSyncFrame: 0, lipSyncEnabled: true));

        // Non-lip-sync layers (ChangeBustshot / EP08 _mats_015 swap / OG sprites) are never rewritten.
        Equal("sprite/si1a_def_a1_2", LipSyncPersistencePolicy.ResolvePersistedTextureName(
            "sprite/si1a_def_a1_2", null, null, lipSyncFrame: 2, lipSyncEnabled: true));
        Equal("sprite/si1a_def_a1_2", LipSyncPersistencePolicy.ResolveRestTextureName(
            "sprite/si1a_def_a1_2", string.Empty, "sprite/re1a_def_a1_0", lipSyncEnabled: false));
    }

    private static void ChapterNewTipsButtonAlwaysUsesScopeNewOnlyRegardlessOfLegacyScope()
    {
        // Chapter-end "New TIPS" button always queries ScopeNewOnly (1), never legacy scope 0.
        var buttonScope = TipsVisibilityPolicy.ScopeForChapterNewTipsButton();
        Equal(TipsVisibilityPolicy.ScopeNewOnly, buttonScope);
        True(buttonScope != TipsVisibilityPolicy.ScopeCumulative);

        // Codex EP07 Chapter 9 evidence: NewTipsStart=48, NewTipsCount=0 ->
        // cumulative (scope 0) yields 10 tips (ids 38..47), while new-only (scope 1) yields 0.
        var ep07CumulativeCount = 0;
        var ep07NewCount = 0;
        for (var tipId = 38; tipId <= 50; tipId++)
        {
            var basis = TipsVisibilityPolicy.WindowBasis(7, tipId);
            if (TipsVisibilityPolicy.CountModelIncludes(onlyNew: false, basis, 48, 0))
            {
                ep07CumulativeCount++;
            }
            if (TipsVisibilityPolicy.CountModelIncludes(
                    onlyNew: buttonScope == TipsVisibilityPolicy.ScopeNewOnly, basis, 48, 0))
            {
                ep07NewCount++;
            }
        }
        Equal(10, ep07CumulativeCount);
        Equal(0, ep07NewCount);

        // Chapter with actual new tips (e.g. EP07 Ch.1: start=38, count=1) lights up.
        True(TipsVisibilityPolicy.CountModelIncludes(
            onlyNew: buttonScope == TipsVisibilityPolicy.ScopeNewOnly,
            TipsVisibilityPolicy.WindowBasis(7, 38), 38, 1));

        // EP08 mid-story chapter-end with no new tips (start=51, count=0) stays disabled.
        True(!TipsVisibilityPolicy.CountModelIncludes(
            onlyNew: buttonScope == TipsVisibilityPolicy.ScopeNewOnly,
            TipsVisibilityPolicy.WindowBasis(8, 51), 51, 0));

        // Standalone global gallery remains unaffected by chapter-end button scope.
        True(TipsVisibilityPolicy.CountModelGlobalIncludes(
            TipsVisibilityPolicy.WindowBasis(7, 38), totalTips: 48, gameClear: false));
    }

    private static void MoviePlaybackSessionHandlesPrepareTimeoutStaleCallbacksAndPause()
    {
        var session = new MoviePlaybackSession(prepareTimeoutSeconds: 1.0f);

        // 1. Normal prepare -> play -> long playback never times out -> single finish.
        var s1 = session.BeginPrepare("movies/op1.mp4");
        Equal(1, s1);
        True(session.IsActive && session.IsPreparing && !session.IsPrepared);
        True(!session.TickPrepare(0.2f));
        True(session.TryMarkPrepared(s1, "movies/op1.mp4"));
        True(!session.IsPreparing && session.IsPrepared);
        True(session.TryMarkStarted(s1, "movies/op1.mp4"));
        for (var i = 0; i < 100; i++)
        {
            True(!session.TickPrepare(0.25f));
        }
        True(session.TryAcceptPlaybackEvent(s1, "movies/op1.mp4"));
        True(session.TryFinish(s1));
        // Duplicate finish / late callbacks after finish are ignored.
        True(!session.TryFinish(s1));
        True(!session.TryMarkPrepared(s1, "movies/op1.mp4"));
        True(!session.TryMarkStarted(s1, "movies/op1.mp4"));
        True(!session.TryAcceptPlaybackEvent(s1, "movies/op1.mp4"));

        // 2. Prepare hangs -> foreground timer triggers timeout once -> late callbacks ignored.
        var s2 = session.BeginPrepare("movies/op2.mp4");
        Equal(2, s2);
        True(!session.TickPrepare(0.25f));
        True(!session.TickPrepare(0.25f));
        True(!session.TickPrepare(0.25f));
        True(session.TickPrepare(0.25f));
        True(session.TryFinish(s2));
        True(!session.TryFinish(s2));
        True(!session.TryMarkPrepared(s2, "movies/op2.mp4"));
        True(!session.TryAcceptPlaybackEvent(s2, "movies/op2.mp4"));

        // 3. Background pause freezes prepare timer; huge resume delta is clamped.
        var s3 = session.BeginPrepare("movies/op3.mp4");
        Equal(3, s3);
        session.SetAppPaused(true);
        for (var i = 0; i < 20; i++)
        {
            True(!session.TickPrepare(0.25f));
        }
        session.SetAppPaused(false);
        True(!session.TickPrepare(30.0f)); // Clamped to 0.25s, not immediate timeout!
        True(session.PrepareElapsedSeconds < 0.5f);
        // Skip during prepare finishes once cleanly.
        True(session.TryFinish(s3));
        True(!session.TryFinish(s3));

        // 4. Consecutive playbacks with SAME URL: late prepared/started/error/ended from A
        //    must NEVER terminate B or disarm B's prepare watchdog.
        var s4a = session.BeginPrepare("movies/op_same.mp4");
        True(session.TryFinish(s4a));
        var s4b = session.BeginPrepare("movies/op_same.mp4");
        True(s4b > s4a);
        True(!session.TryMarkPrepared(s4a, "movies/op_same.mp4"));
        True(!session.TryMarkStarted(s4a, "movies/op_same.mp4"));
        True(!session.TryAcceptPlaybackEvent(s4a, "movies/op_same.mp4"));
        True(!session.TryFinish(s4a));
        True(session.IsActive && session.IsPreparing);
        // B's prepare watchdog must still fire cleanly after stale A events.
        True(!session.TickPrepare(0.25f));
        True(!session.TickPrepare(0.25f));
        True(!session.TickPrepare(0.25f));
        True(session.TickPrepare(0.25f));
        True(session.TryFinish(s4b));

        // 5. Consecutive playbacks with DIFFERENT URLs (and even if callback reads B's URL):
        //    stale session ID from A is rejected for all 4 callback kinds.
        var s5a = session.BeginPrepare("movies/op_a.mp4");
        session.Cancel();
        var s5b = session.BeginPrepare("movies/op_b.mp4");
        True(!session.TryMarkPrepared(s5a, "movies/op_b.mp4"));
        True(!session.TryMarkStarted(s5a, "movies/op_b.mp4"));
        True(!session.TryAcceptPlaybackEvent(s5a, "movies/op_b.mp4"));
        True(!session.TryFinish(s5a));
        True(session.IsActive && session.IsPreparing);
        True(session.TryMarkPrepared(s5b, "movies/op_b.mp4"));
        True(session.TryFinish(s5b));

        // 6. Cancel (on load save / return to title) clears active state without firing finish.
        var s6 = session.BeginPrepare("movies/op6.mp4");
        session.Cancel();
        True(!session.IsActive && !session.IsPreparing);
        True(!session.TryFinish(s6));
    }

    private static void MoviePlaybackPolicyResolvesDirectAudioVolumeAndMuteSafely()
    {
        // BGM 0%, 25%, 50%, 100% with Direct output, prepared, 1 audio track, volume supported.
        True(MoviePlaybackPolicy.TryResolveDirectAudioControl(
            true, true, 1, true, 0, out var v0, out var m0, out var a0));
        Equal(0f, v0);
        True(m0 && a0);

        True(MoviePlaybackPolicy.TryResolveDirectAudioControl(
            true, true, 1, true, 25, out var v25, out var m25, out var a25));
        Equal(0.25f, v25);
        True(!m25 && a25);

        True(MoviePlaybackPolicy.TryResolveDirectAudioControl(
            true, true, 1, true, 50, out var v50, out var m50, out var a50));
        Equal(0.50f, v50);
        True(!m50 && a50);

        True(MoviePlaybackPolicy.TryResolveDirectAudioControl(
            true, true, 1, true, 100, out var v100, out var m100, out var a100));
        Equal(1.0f, v100);
        True(!m100 && a100);

        // No audio track or unprepared video safely skips adjustment.
        True(!MoviePlaybackPolicy.TryResolveDirectAudioControl(
            true, true, 0, true, 50, out _, out _, out _));
        True(!MoviePlaybackPolicy.TryResolveDirectAudioControl(
            true, false, 1, true, 50, out _, out _, out _));
        True(!MoviePlaybackPolicy.TryResolveDirectAudioControl(
            false, true, 1, true, 50, out _, out _, out _));

        // Platform without canSetDirectAudioVolume still allows mute=true at BGM=0 and skips SetDirectAudioVolume.
        True(MoviePlaybackPolicy.TryResolveDirectAudioControl(
            true, true, 1, false, 0, out var vNoVol, out var mNoVol, out var aNoVol));
        Equal(0f, vNoVol);
        True(mNoVol && !aNoVol);
    }

    private static void SceneViewportResetAppliesOnlyToNonSkippedSceneChanges()
    {
        // DrawScene / DrawSceneWithMask / ChangeScene / FadeScene (clearLayers=true) reset viewport when not skipped.
        True(PresentationAspectPolicy.ShouldResetViewportOnSceneChange(
            clearLayers: true, skippedByGHideCg: false));
        // GHideCG-skipped DrawScene must NOT reset an active viewport enlarge.
        True(!PresentationAspectPolicy.ShouldResetViewportOnSceneChange(
            clearLayers: true, skippedByGHideCg: true));
        // DrawBG / FadeBG / DrawBGWithMask (clearLayers=false) never implicitly reset viewport.
        True(!PresentationAspectPolicy.ShouldResetViewportOnSceneChange(
            clearLayers: false, skippedByGHideCg: false));
        True(!PresentationAspectPolicy.ShouldResetViewportOnSceneChange(
            clearLayers: false, skippedByGHideCg: true));
    }

    private static void SceneShakePolicyMatchesPcEarlyAndLateEpisodeFormulas()
    {
        // EP01-04 use early PC speed = raw / 1000f; EP05-08 use late PC speed = (256 - raw) * 5 / 1000f.
        for (var ep = 1; ep <= 4; ep++)
        {
            True(SceneShakePolicy.UsesEarlySpeedFormula(ep));
        }
        for (var ep = 5; ep <= 8; ep++)
        {
            True(!SceneShakePolicy.UsesEarlySpeedFormula(ep));
        }

        // EP01 real script samples: zonik_003_vm0x_n01:36, onik_011:2092, onik_015:2344 ->
        // StartShakingOfAllObjects(1, 50, 10, 4, 20, ...) must compute 0.30s, not ~26.34s.
        var ep01Speed = SceneShakePolicy.SpeedSeconds(1, 1);
        True(Math.Abs(ep01Speed - 0.001f) < 1e-6f);
        var ep01Duration = SceneShakePolicy.DurationSeconds(1, ep01Speed, 20);
        True(Math.Abs(ep01Duration - 0.30f) < 1e-5f);

        // EP01-04 non-clamped speed (raw=50 -> 0.05s, loops=10 -> 0.55s).
        var ep04Speed = SceneShakePolicy.SpeedSeconds(4, 50);
        True(Math.Abs(ep04Speed - 0.05f) < 1e-6f);
        var ep04Duration = SceneShakePolicy.DurationSeconds(4, ep04Speed, 10);
        True(Math.Abs(ep04Duration - 0.55f) < 1e-5f);

        // EP05-08 late formula: raw=240 -> (256-240)*5/1000 = 0.08s; loops=10 -> 0.08*10 + 10*0.01 + 0.04 = 0.94s.
        var ep05Speed = SceneShakePolicy.SpeedSeconds(5, 240);
        True(Math.Abs(ep05Speed - 0.08f) < 1e-6f);
        var ep05Duration = SceneShakePolicy.DurationSeconds(5, ep05Speed, 10);
        True(Math.Abs(ep05Duration - 0.94f) < 1e-5f);

        // EP05-08 clamped speed edge (raw=256 -> speed=0, swing=0.01s, timetoswitch=0; loops=10 -> 0.20s).
        var ep08Speed = SceneShakePolicy.SpeedSeconds(8, 256);
        True(Math.Abs(ep08Speed - 0f) < 1e-6f);
        var ep08Duration = SceneShakePolicy.DurationSeconds(8, ep08Speed, 10);
        True(Math.Abs(ep08Duration - 0.20f) < 1e-5f);

        // Zero or negative loop counts always return 0 duration.
        Equal(0f, SceneShakePolicy.DurationSeconds(1, ep01Speed, 0));
        Equal(0f, SceneShakePolicy.DurationSeconds(8, ep05Speed, 0));
        Equal(0f, SceneShakePolicy.DurationSeconds(1, ep01Speed, -3));
    }

    private static void TimelineCopyAllAndRestoreAllPreserveItemsAndCursor()
    {
        var timeline = new CheckpointTimeline<int>(10, preserveFirst: true);
        timeline.Push(10);
        timeline.Push(20);
        timeline.Push(30);
        True(timeline.TryMovePrevious(out var at20) && at20 == 20);
        Equal(1, timeline.Cursor);

        var snapshot = timeline.CopyAll(out var savedCursor);
        Equal(3, snapshot.Length);
        Equal(1, savedCursor);

        timeline.Clear();
        timeline.Push(999);
        Equal(1, timeline.Count);

        timeline.RestoreAll(snapshot, savedCursor);
        Equal(3, timeline.Count);
        Equal(1, timeline.Cursor);
        True(timeline.TryGetCurrent(out var current) && current == 20);
        True(timeline.TryMoveNext(out var next) && next == 30);
    }

    private static void EpisodeEightFragmentCallStackResolutionCoversDirectContinuationHelperAndMiss()
    {
        Equal(9, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
            new[] { "_kakera09", "flow" }));
        Equal(18, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
            new[] { "_kakera18", "flow" }));
        // Fragment 50 natural continuation into _kakera50_02 keeps fragment id 50.
        Equal(50, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
            new[] { "_kakera50_02", "_kakera50", "flow" }));
        // Hidden fragment 52 keeps id 52.
        Equal(52, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
            new[] { "_kakera52", "flow" }));
        // Helper script called inside a fragment retains parent fragment identity.
        Equal(18, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
            new[] { "helper_effect", "_kakera18", "flow" }));
        // kakera_miss gets dedicated FragmentMissId (0), distinct from main story (-1).
        Equal(EpisodeEightFragmentContinuationPolicy.FragmentMissId,
            EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
                new[] { "kakera_miss", "flow" }));
        // Main story and browser stacks resolve to -1.
        Equal(-1, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
            new[] { "_mats_008", "flow" }));
        Equal(-1, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
            new[] { "_mats_009", "flow" }));
        Equal(-1, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(
            new[] { "flow" }));
    }

    private static void TimelineIsolationPolicySeparatesFragmentsRepeatsMainStoryAndTips()
    {
        // EP08 chapter 7 shares ChapterNumber=7 across _mats_008, fragments, and repeat reads.
        var mats008 = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(8, 7, -1, false, false, false));
        var frag09 = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(8, 7, 9, false, false, false),
            activeFragmentSessionId: 1);
        var frag18 = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(8, 7, 18, false, false, false),
            activeFragmentSessionId: 2);
        var frag50First = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(8, 7, 50, false, false, false),
            activeFragmentSessionId: 3);
        var frag50Second = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(8, 7, 50, false, false, false),
            activeFragmentSessionId: 4);
        var frag50Part2SameSession = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(8, 7, 50, false, false, false),
            activeFragmentSessionId: 4);
        var fragList = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(8, 7, -1, false, false, true));

        // Within same fragment session (including _kakera50 -> _kakera50_02): rewind allowed.
        True(TimelineIsolationPolicy.CanRewindTo(frag18, frag18));
        True(TimelineIsolationPolicy.CanRewindTo(frag50Part2SameSession, frag50Second));
        // Cross-fragment, fragment-to-main-story, and repeat-read cross-session: forbidden.
        True(!TimelineIsolationPolicy.CanRewindTo(frag18, frag09));
        True(!TimelineIsolationPolicy.CanRewindTo(frag18, mats008));
        True(!TimelineIsolationPolicy.CanRewindTo(frag50Second, mats008));
        True(!TimelineIsolationPolicy.CanRewindTo(frag50Second, frag50First));
        True(!TimelineIsolationPolicy.CanRewindTo(fragList, frag18));
        True(!TimelineIsolationPolicy.CanRewindTo(fragList, fragList));

        // EP01 chapter 1: onik_002:9 (Story ch=1) vs onik_tips_01 (Tip ch=1) vs second tip.
        var ep01StoryCh1 = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(1, 1, -1, false, false, false));
        var ep01Tip1 = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(1, 1, -1, true, true, false),
            activeTipSessionId: 1);
        var ep01Tip2 = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(1, 1, -1, true, true, false),
            activeTipSessionId: 2);

        True(TimelineIsolationPolicy.CanRewindTo(ep01Tip1, ep01Tip1));
        True(!TimelineIsolationPolicy.CanRewindTo(ep01StoryCh1, ep01Tip1));
        True(!TimelineIsolationPolicy.CanRewindTo(ep01Tip1, ep01StoryCh1));
        True(!TimelineIsolationPolicy.CanRewindTo(ep01Tip2, ep01Tip1));
        True(TimelineIsolationPolicy.IsTipScriptName("onik_tips_01"));
        True(TimelineIsolationPolicy.IsTipScriptName("_mats_tips_01"));
        True(!TimelineIsolationPolicy.IsTipScriptName("onik_002"));
        True(!TimelineIsolationPolicy.IsTipScriptName("_kakera18"));
    }

    private static void TimelineIsolationPolicyFiltersLegacyPersistedCheckpointsAcrossScopesAndSessions()
    {
        var ep08Story = TimelineScope.Story(7);
        var ep08Frag09 = TimelineScope.Fragment(7, 9, 0);
        var ep08Frag18 = TimelineScope.Fragment(7, 18, 0);
        var ep08Frag50 = TimelineScope.Fragment(7, 50, 0);
        var ep08Browser = TimelineScope.NonRewindable(7);

        // Fragment 18 save keeps same-fragment same-progress entries, filters _mats_008 & _kakera09 & browser.
        True(TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep08Frag18, ep08Frag18, 2, 2, 0, 0, 0, 0, 0, 0));
        True(!TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep08Frag18, ep08Frag09, 2, 1, 0, 0, 0, 0, 0, 0));
        True(!TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep08Frag18, ep08Story, 2, 0, 0, 0, 0, 0, 0, 0));
        True(!TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep08Frag18, ep08Browser, 2, 2, 0, 0, 0, 0, 0, 0));

        // Re-reading fragment 50 after completing 51 fragments filters an older fragment 50 session
        // (LFragmentRead=20, FragmentRead51=0) while keeping current session (LFragmentRead=51, FragmentRead51=1).
        True(TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep08Frag50, ep08Frag50, 51, 51, 1, 1, 1, 1, 0, 0));
        True(!TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep08Frag50, ep08Frag50, 51, 20, 1, 0, 1, 0, 0, 0));
        True(!TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep08Frag50, ep08Story, 51, 0, 1, 0, 1, 0, 0, 0));

        // Browser saves (overview/list) never keep stale dialogue checkpoints.
        True(!TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep08Browser, ep08Frag18, 2, 2, 0, 0, 0, 0, 0, 0));

        // EP01 Story ch=1 filters legacy leaked TipReading checkpoints (both HTR1 and script-name fallback).
        var ep01Story = TimelineScope.Story(1);
        var ep01Tip = TimelineIsolationPolicy.ResolveScope(
            new TimelineSurfaceDescriptor(1, 1, -1, false,
                TimelineIsolationPolicy.IsTipScriptName("onik_tips_01"), false));
        True(TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep01Story, ep01Story, 0, 0, 0, 0, 0, 0, 0, 0));
        True(!TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
            ep01Story, ep01Tip, 0, 0, 0, 0, 0, 0, 0, 0));
    }

    private static void AutoPlaybackControllerSuspendsDeadlineAcrossModalsSettingsHistoryAndPause()
    {
        var fast = new FastTraversalController(10f);
        var playback = new AutoPlaybackController();
        True(playback.ToggleAutoMode(fast));

        // 1. Reveal not yet complete -> never schedules deadline.
        True(!playback.TryEvaluateAdvance(true, fast, 42, revealComplete: false, voicePlaying: false, now: 1.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        // Reveal finishes at t=2.0 -> schedules deadline at t=5.0, returns false on scheduling frame.
        True(!playback.TryEvaluateAdvance(true, fast, 42, revealComplete: true, voicePlaying: false, now: 2.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 42, revealComplete: true, voicePlaying: false, now: 3.0, readingDelay: 3.0, postVoiceDelay: 0.7));

        // 2. Open menu at t=3.0 and stay for 10 seconds -> must NOT immediately advance on close at t=13.0!
        playback.OnOverlayOrPauseSuspended();
        True(!playback.TryEvaluateAdvance(false, fast, 42, revealComplete: true, voicePlaying: false, now: 8.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(playback.AutoMode);
        // Close menu at t=13.0 with same DialogueSerial=42 -> starts fresh 3.0s wait (deadline=16.0).
        True(!playback.TryEvaluateAdvance(true, fast, 42, revealComplete: true, voicePlaying: false, now: 13.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 42, revealComplete: true, voicePlaying: false, now: 15.9, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 42, revealComplete: true, voicePlaying: false, now: 16.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        // Same frame / immediate retry must not double-advance.
        True(!playback.TryEvaluateAdvance(true, fast, 42, revealComplete: true, voicePlaying: false, now: 16.0, readingDelay: 3.0, postVoiceDelay: 0.7));

        // 3. Changing autoSpeed in settings modal (readingDelay 3.0s -> 5.0s) applies fresh 5.0s delay on resume.
        True(!playback.TryEvaluateAdvance(true, fast, 43, revealComplete: true, voicePlaying: false, now: 20.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(false, fast, 43, revealComplete: true, voicePlaying: false, now: 21.0, readingDelay: 5.0, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 43, revealComplete: true, voicePlaying: false, now: 25.0, readingDelay: 5.0, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 43, revealComplete: true, voicePlaying: false, now: 29.9, readingDelay: 5.0, postVoiceDelay: 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 43, revealComplete: true, voicePlaying: false, now: 30.0, readingDelay: 5.0, postVoiceDelay: 0.7));

        // 4. Menu opened while voice is playing:
        // 4a) Voice finishes while in menu -> returning starts a fresh readingDelay wait.
        True(!playback.TryEvaluateAdvance(true, fast, 44, revealComplete: true, voicePlaying: true, now: 40.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(false, fast, 44, revealComplete: true, voicePlaying: false, now: 45.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 44, revealComplete: true, voicePlaying: false, now: 50.0, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 44, revealComplete: true, voicePlaying: false, now: 52.9, readingDelay: 3.0, postVoiceDelay: 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 44, revealComplete: true, voicePlaying: false, now: 53.0, readingDelay: 3.0, postVoiceDelay: 0.7));

        // 4b) Voice still playing when returning from menu -> still waits for voice end + postVoiceDelay.
        True(!playback.TryEvaluateAdvance(true, fast, 45, revealComplete: true, voicePlaying: true, now: 60.0, readingDelay: 1.5, postVoiceDelay: 0.7));
        playback.OnOverlayOrPauseSuspended();
        True(!playback.TryEvaluateAdvance(true, fast, 45, revealComplete: true, voicePlaying: true, now: 61.0, readingDelay: 1.5, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 45, revealComplete: true, voicePlaying: true, now: 64.0, readingDelay: 1.5, postVoiceDelay: 0.7));
        // Voice stops at t=64.2 -> postVoiceDelay 0.7s keeps waiting until 64.9.
        True(!playback.TryEvaluateAdvance(true, fast, 45, revealComplete: true, voicePlaying: false, now: 64.2, readingDelay: 1.5, postVoiceDelay: 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 45, revealComplete: true, voicePlaying: false, now: 64.8, readingDelay: 1.5, postVoiceDelay: 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 45, revealComplete: true, voicePlaying: false, now: 64.9, readingDelay: 1.5, postVoiceDelay: 0.7));
    }

    private static void AutoPlaybackControllerEnforcesFastTraversalMutualExclusionAndRestoreReset()
    {
        var fast = new FastTraversalController(10f);
        var playback = new AutoPlaybackController();

        // 1. HUD fast-forward turns off auto mode; stopping HUD fast-forward does NOT re-enable auto mode.
        True(playback.ToggleAutoMode(fast));
        True(playback.AutoMode);
        True(playback.ToggleHudFastForward(fast));
        True(!playback.AutoMode);
        True(fast.IsActive);
        True(!playback.TryEvaluateAdvance(true, fast, 10, true, false, 10.0, 2.0, 0.7));
        True(!playback.ToggleHudFastForward(fast));
        True(!fast.IsActive);
        True(!playback.AutoMode);

        // 2. Three-finger fast-forward / fast-rewind disable auto mode and clear timer.
        True(playback.ToggleAutoMode(fast));
        playback.StartFastForward(fast);
        True(!playback.AutoMode);
        True(fast.Mode == FastTraversalMode.Forward);
        playback.StopFastTraversal(fast);
        True(!fast.IsActive);
        True(!playback.AutoMode);

        True(playback.ToggleAutoMode(fast));
        playback.StartFastRewind(fast);
        True(!playback.AutoMode);
        True(fast.Mode == FastTraversalMode.Rewind);
        playback.StopFastTraversal(fast);
        True(!fast.IsActive);
        True(!playback.AutoMode);

        // 3. Loading a save with the SAME DialogueSerial clears the stale deadline.
        True(playback.ToggleAutoMode(fast));
        True(!playback.TryEvaluateAdvance(true, fast, 77, true, false, 100.0, 3.0, 0.7));
        // Simulate successful load at t=110.0 (past old deadline 103.0) with same DialogueSerial=77.
        playback.StopFastTraversal(fast);
        True(playback.AutoMode);
        True(!playback.TryEvaluateAdvance(true, fast, 77, true, false, 110.0, 3.0, 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 77, true, false, 112.9, 3.0, 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 77, true, false, 113.0, 3.0, 0.7));

        // 4. Loading a save with a DIFFERENT DialogueSerial starts a fresh readingDelay wait.
        playback.StopFastTraversal(fast);
        True(!playback.TryEvaluateAdvance(true, fast, 99, true, false, 120.0, 3.0, 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 99, true, false, 122.9, 3.0, 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 99, true, false, 123.0, 3.0, 0.7));

        // 5. Manual rewind / history / new game / title StopAll disables auto mode and clears timer.
        playback.StopAll(fast);
        True(!playback.AutoMode);
        True(!fast.IsActive);
        True(!playback.TryEvaluateAdvance(true, fast, 99, true, false, 200.0, 3.0, 0.7));
    }

    private static void BurikoRuntimeExposesTopToBottomScriptNamesForCallStackResolution()
    {
        BurikoOperationCatalog.ConfigureForEpisode(1);
        // Helper script blocks on Wait(100) so we can inspect the live call stack.
        var helper = BuildBytecode(writer =>
        {
            WriteOperation(writer, 10, () => WriteIntValue(writer, 100));
            writer.Write((short)0);
        });
        var kakera18 = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "helper_fx"));
            writer.Write((short)0);
        });
        var kakera50Part2 = BuildBytecode(writer =>
        {
            WriteOperation(writer, 10, () => WriteIntValue(writer, 100));
            writer.Write((short)0);
        });
        var kakera50 = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "_kakera50_02"));
            writer.Write((short)0);
        });
        var mats008 = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "helper_fx"));
            writer.Write((short)0);
        });
        var tipScript = BuildBytecode(writer =>
        {
            WriteOperation(writer, 6, () => WriteStringValue(writer, "helper_fx"));
            writer.Write((short)0);
        });
        var flow = BuildBytecode(writer =>
        {
            WriteOperation(writer, 10, () => WriteIntValue(writer, 100));
            writer.Write((short)0);
        });

        var repo = new DictionaryScriptRepository(
            ("flow", WrapScript(flow)),
            ("_kakera18", WrapScript(kakera18)),
            ("_kakera50", WrapScript(kakera50)),
            ("_kakera50_02", WrapScript(kakera50Part2)),
            ("_mats_008", WrapScript(mats008)),
            ("onik_tips_01", WrapScript(tipScript)),
            ("helper_fx", WrapScript(helper)));
        var runtime = new BurikoRuntime(repo, new CapturingHost());

        // 1. Before Start(): empty stack.
        Equal(0, runtime.GetScriptNamesTopToBottom().Count);

        // 2. Single-frame stack: ["flow"].
        runtime.Start("flow");
        var single = runtime.GetScriptNamesTopToBottom();
        Equal(1, single.Count);
        Equal("flow", single[0]);

        // 3. Multi-frame helper inside fragment: ["helper_fx", "_kakera18", "flow"] -> fragment 18.
        runtime.CallScriptFromUi("_kakera18");
        Equal(BurikoBlockReason.WaitForTime, runtime.RunUntilBlocked());
        var fragHelperStack = runtime.GetScriptNamesTopToBottom();
        Equal(3, fragHelperStack.Count);
        Equal("helper_fx", fragHelperStack[0]);
        Equal("_kakera18", fragHelperStack[1]);
        Equal("flow", fragHelperStack[2]);
        Equal(18, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(fragHelperStack));

        // 4. _kakera50 -> _kakera50_02 continuation stack -> fragment 50.
        runtime.Start("flow");
        runtime.CallScriptFromUi("_kakera50");
        Equal(BurikoBlockReason.WaitForTime, runtime.RunUntilBlocked());
        var frag50Stack = runtime.GetScriptNamesTopToBottom();
        Equal(3, frag50Stack.Count);
        Equal("_kakera50_02", frag50Stack[0]);
        Equal("_kakera50", frag50Stack[1]);
        Equal("flow", frag50Stack[2]);
        Equal(50, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(frag50Stack));

        // 5. Story script calling helper must NOT be misclassified as a fragment.
        runtime.Start("flow");
        runtime.CallScriptFromUi("_mats_008");
        Equal(BurikoBlockReason.WaitForTime, runtime.RunUntilBlocked());
        var storyHelperStack = runtime.GetScriptNamesTopToBottom();
        Equal(-1, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(storyHelperStack));
        True(!TimelineIsolationPolicy.HasTipScriptInCallStack(storyHelperStack));

        // 6. TIPS script calling helper must be identified as TIPS and NOT as a fragment.
        runtime.Start("flow");
        runtime.CallScriptFromUi("onik_tips_01");
        Equal(BurikoBlockReason.WaitForTime, runtime.RunUntilBlocked());
        var tipHelperStack = runtime.GetScriptNamesTopToBottom();
        Equal(-1, EpisodeEightFragmentContinuationPolicy.TryResolveFragmentIdFromCallStack(tipHelperStack));
        True(TimelineIsolationPolicy.HasTipScriptInCallStack(tipHelperStack));
    }

    private static void AutoPlaybackControllerKeepsAutoAdvanceSuspendedAcrossFocusLossAndPause()
    {
        var fast = new FastTraversalController(10f);
        var playback = new AutoPlaybackController();
        True(playback.ToggleAutoMode(fast));

        // Initial schedule at t=10.0 (deadline would be 13.0).
        True(!playback.TryEvaluateAdvance(true, fast, 55, true, false, 10.0, 3.0, 0.7));

        // 1. Focus lost only: continuous Update frames for 30s must NEVER re-arm or advance.
        playback.SetApplicationFocus(false);
        True(playback.IsApplicationFocusLost);
        True(playback.IsApplicationSuspended);
        for (var t = 11.0; t <= 41.0; t += 1.0)
        {
            True(!playback.TryEvaluateAdvance(true, fast, 55, true, false, t, 3.0, 0.7));
        }
        // Regaining focus at t=42.0 starts a fresh 3.0s wait; first frame must NOT advance.
        playback.SetApplicationFocus(true);
        True(!playback.IsApplicationSuspended);
        True(!playback.TryEvaluateAdvance(true, fast, 55, true, false, 42.0, 3.0, 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 55, true, false, 44.9, 3.0, 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 55, true, false, 45.0, 3.0, 0.7));

        // 2. Paused + extra Update frame while paused, then resume at t=100.0 -> first frame must NOT advance.
        True(!playback.TryEvaluateAdvance(true, fast, 56, true, false, 50.0, 3.0, 0.7));
        playback.SetApplicationPaused(true);
        True(playback.IsApplicationPaused);
        True(!playback.TryEvaluateAdvance(true, fast, 56, true, false, 52.0, 3.0, 0.7));
        playback.SetApplicationPaused(false);
        True(!playback.IsApplicationSuspended);
        True(!playback.TryEvaluateAdvance(true, fast, 56, true, false, 100.0, 3.0, 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 56, true, false, 102.9, 3.0, 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 56, true, false, 103.0, 3.0, 0.7));

        // 3. Ordering A: focus lost + paused -> regain focus FIRST, then unpause SECOND.
        True(!playback.TryEvaluateAdvance(true, fast, 57, true, false, 110.0, 3.0, 0.7));
        playback.SetApplicationFocus(false);
        playback.SetApplicationPaused(true);
        playback.SetApplicationFocus(true);
        True(playback.IsApplicationSuspended);
        True(!playback.TryEvaluateAdvance(true, fast, 57, true, false, 120.0, 3.0, 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 57, true, false, 130.0, 3.0, 0.7));
        playback.SetApplicationPaused(false);
        True(!playback.IsApplicationSuspended);
        True(!playback.TryEvaluateAdvance(true, fast, 57, true, false, 131.0, 3.0, 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 57, true, false, 133.9, 3.0, 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 57, true, false, 134.0, 3.0, 0.7));

        // 4. Ordering B: paused + focus lost -> unpause FIRST, then regain focus SECOND.
        True(!playback.TryEvaluateAdvance(true, fast, 58, true, false, 140.0, 3.0, 0.7));
        playback.SetApplicationPaused(true);
        playback.SetApplicationFocus(false);
        playback.SetApplicationPaused(false);
        True(playback.IsApplicationSuspended);
        True(!playback.TryEvaluateAdvance(true, fast, 58, true, false, 150.0, 3.0, 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 58, true, false, 160.0, 3.0, 0.7));
        playback.SetApplicationFocus(true);
        True(!playback.IsApplicationSuspended);
        True(!playback.TryEvaluateAdvance(true, fast, 58, true, false, 161.0, 3.0, 0.7));
        True(!playback.TryEvaluateAdvance(true, fast, 58, true, false, 163.9, 3.0, 0.7));
        True(playback.TryEvaluateAdvance(true, fast, 58, true, false, 164.0, 3.0, 0.7));

        // 5. HUD fast-forward mutual exclusion remains intact after lifecycle transitions.
        True(playback.ToggleHudFastForward(fast));
        True(!playback.AutoMode);
        True(fast.IsActive);
        True(!playback.ToggleHudFastForward(fast));
        True(!playback.AutoMode);
        True(!fast.IsActive);
    }

    private static void TimelineIsolationPolicyKeepsOnlyLatestContiguousScopeSuffixInLegacyHistory()
    {
        var frag18 = TimelineScope.Fragment(7, 18, 0);
        var frag23 = TimelineScope.Fragment(7, 23, 0);
        var frag50 = TimelineScope.Fragment(7, 50, 0);
        var story7 = TimelineScope.Story(7);

        // 1. Same fragment -> another fragment -> same fragment: never stitch across frag23!
        var acrossFragment = new[]
        {
            (Id: "f18-old-1", Scope: frag18, Read: 3, F51: 0, Notice: 0, Miss: 0),
            (Id: "f18-old-2", Scope: frag18, Read: 3, F51: 0, Notice: 0, Miss: 0),
            (Id: "f23-mid",   Scope: frag23, Read: 3, F51: 0, Notice: 0, Miss: 0),
            (Id: "f18-new-1", Scope: frag18, Read: 3, F51: 0, Notice: 0, Miss: 0),
            (Id: "f18-new-2", Scope: frag18, Read: 3, F51: 0, Notice: 0, Miss: 0)
        };
        var kept1 = TimelineIsolationPolicy.FilterLatestContiguousScopeSuffix(
            acrossFragment,
            e => TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
                frag18, e.Scope, 3, e.Read, 0, e.F51, 0, e.Notice, 0, e.Miss),
            out var discarded1);
        Equal(2, kept1.Count);
        Equal(3, discarded1);
        Equal("f18-new-1", kept1[0].Id);
        Equal("f18-new-2", kept1[1].Id);

        // 2. Same fragment -> main story -> same fragment: never stitch across _mats_008!
        var acrossStory = new[]
        {
            (Id: "f18-old",   Scope: frag18, Read: 3, F51: 0, Notice: 0, Miss: 0),
            (Id: "mats008",   Scope: story7, Read: 0, F51: 0, Notice: 0, Miss: 0),
            (Id: "f18-new",   Scope: frag18, Read: 3, F51: 0, Notice: 0, Miss: 0)
        };
        var kept2 = TimelineIsolationPolicy.FilterLatestContiguousScopeSuffix(
            acrossStory,
            e => TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
                frag18, e.Scope, 3, e.Read, 0, e.F51, 0, e.Notice, 0, e.Miss),
            out var discarded2);
        Equal(1, kept2.Count);
        Equal(2, discarded2);
        Equal("f18-new", kept2[0].Id);

        // 3. Valid contiguous _kakera50 -> _kakera50_02 after progress change: keeps only new session suffix.
        var frag50Continuation = new[]
        {
            (Id: "f50-old",     Scope: frag50, Read: 20, F51: 0, Notice: 0, Miss: 0),
            (Id: "f50-new-1",   Scope: frag50, Read: 51, F51: 1, Notice: 1, Miss: 0),
            (Id: "f50_02-new",  Scope: frag50, Read: 51, F51: 1, Notice: 1, Miss: 0)
        };
        var kept3 = TimelineIsolationPolicy.FilterLatestContiguousScopeSuffix(
            frag50Continuation,
            e => TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
                frag50, e.Scope, 51, e.Read, 1, e.F51, 1, e.Notice, 0, e.Miss),
            out var discarded3);
        Equal(2, kept3.Count);
        Equal(1, discarded3);
        Equal("f50-new-1", kept3[0].Id);
        Equal("f50_02-new", kept3[1].Id);

        // 4. Trailing cross-scope entry leaves empty suffix (load will push current checkpoint as new floor).
        var trailingCross = new[]
        {
            (Id: "f18-old", Scope: frag18, Read: 3, F51: 0, Notice: 0, Miss: 0),
            (Id: "f23-end", Scope: frag23, Read: 3, F51: 0, Notice: 0, Miss: 0)
        };
        var kept4 = TimelineIsolationPolicy.FilterLatestContiguousScopeSuffix(
            trailingCross,
            e => TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
                frag18, e.Scope, 3, e.Read, 0, e.F51, 0, e.Notice, 0, e.Miss),
            out var discarded4);
        Equal(0, kept4.Count);
        Equal(2, discarded4);

        // 5. Valid contiguous same-fragment checkpoints all preserved.
        var contiguous = new[]
        {
            (Id: "f18-1", Scope: frag18, Read: 2, F51: 0, Notice: 0, Miss: 0),
            (Id: "f18-2", Scope: frag18, Read: 2, F51: 0, Notice: 0, Miss: 0),
            (Id: "f18-3", Scope: frag18, Read: 2, F51: 0, Notice: 0, Miss: 0)
        };
        var kept5 = TimelineIsolationPolicy.FilterLatestContiguousScopeSuffix(
            contiguous,
            e => TimelineIsolationPolicy.ShouldKeepPersistedCheckpoint(
                frag18, e.Scope, 2, e.Read, 0, e.F51, 0, e.Notice, 0, e.Miss),
            out var discarded5);
        Equal(3, kept5.Count);
        Equal(0, discarded5);

        // 6. Live runtime sessionId isolation remains strict for same fragmentId & identical flags.
        var liveSess1 = TimelineScope.Fragment(7, 18, sessionId: 1);
        var liveSess2 = TimelineScope.Fragment(7, 18, sessionId: 2);
        True(!TimelineIsolationPolicy.CanRewindTo(liveSess2, liveSess1));
        True(TimelineIsolationPolicy.CanRewindTo(liveSess2, liveSess2));
    }

    private static void WriteSingleBlockScript(string path, byte[] bytecode)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write(Encoding.ASCII.GetBytes("MGSC"));
        writer.Write(1);
        writer.Write(1);
        writer.Write(0);
        writer.Write(bytecode.Length);
        writer.Write("main");
        writer.Write(0);
        writer.Write(bytecode);
    }

    private static void TouchGestureInterpreterSuppressesMultiTouchSinglePointerLeakAndLateThreeFingerJoin()
    {
        // Repro A: 2-finger simultaneous tap must not fire Advance.
        var input = new TouchGestureInterpreter();
        Equal(NovelInputAction.None, Frame(input, 0.00, false,
            P(0, 400, 350, PointerPhase.Began),
            P(1, 600, 350, PointerPhase.Began)));
        Equal(NovelInputAction.None, Frame(input, 0.05, false,
            P(0, 400, 350, PointerPhase.Ended),
            P(1, 600, 350, PointerPhase.Ended)));

        // Subsequent normal 1-finger tap works after all fingers released.
        Equal(NovelInputAction.None, Frame(input, 0.20, false, P(2, 400, 350, PointerPhase.Began)));
        Equal(NovelInputAction.Advance, Frame(input, 0.25, false, P(2, 401, 350, PointerPhase.Ended)));

        // Repro B: tapping a second finger while holding the first must not fire Advance.
        Equal(NovelInputAction.None, Frame(input, 0.40, false, P(3, 300, 350, PointerPhase.Began)));
        Equal(NovelInputAction.None, Frame(input, 0.45, false,
            P(3, 300, 350, PointerPhase.Stationary),
            P(4, 700, 350, PointerPhase.Began)));
        Equal(NovelInputAction.None, Frame(input, 0.50, false,
            P(3, 300, 350, PointerPhase.Stationary),
            P(4, 700, 350, PointerPhase.Ended)));
        Equal(NovelInputAction.None, Frame(input, 0.55, false, P(3, 300, 350, PointerPhase.Ended)));

        // Repro C: holding 1 finger past the 0.20s join window then adding 2 fingers
        // must not re-arm the 3-finger join window and trigger fast traversal.
        Equal(NovelInputAction.None, Frame(input, 1.00, false, P(5, 800, 350, PointerPhase.Began)));
        Equal(NovelInputAction.None, Frame(input, 1.30, false, P(5, 800, 350, PointerPhase.Stationary)));
        Equal(NovelInputAction.None, Frame(input, 1.35, false,
            P(5, 800, 350, PointerPhase.Stationary),
            P(6, 840, 350, PointerPhase.Began),
            P(7, 880, 350, PointerPhase.Began)));
        Equal(NovelInputAction.None, Frame(input, 1.45, false,
            P(5, 500, 350, PointerPhase.Moved),
            P(6, 540, 350, PointerPhase.Moved),
            P(7, 580, 350, PointerPhase.Moved)));
    }

    private sealed class CountingDriver : INovelTraversalDriver
    {
        public int ForwardSteps { get; private set; }

        public bool StepForward()
        {
            ForwardSteps++;
            return true;
        }

        public bool StepBackward()
        {
            return false;
        }
    }

    private static string NewIsolatedTestDirectory(string label)
    {
        var directory = Path.Combine(
            Path.GetTempPath(), "hgs-smoke-" + label + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static void SaveFileReplacerCreatesReplacesAndLeavesNoTemporaryFiles()
    {
        var directory = NewIsolatedTestDirectory("replace");
        try
        {
            var target = Path.Combine(directory, "slot-201.hgs");
            var temporary = SaveFileReplacer.TemporaryPathFor(target);
            var backup = SaveFileReplacer.BackupPathFor(target);

            // First save: no target yet.
            File.WriteAllText(temporary, "v1");
            Equal(SaveCommitOutcome.CreatedNew, SaveFileReplacer.Commit(temporary, target));
            Equal("v1", File.ReadAllText(target));
            True(!File.Exists(temporary) && !File.Exists(backup));

            // Overwrite with a stale backup left from an earlier crash.
            File.WriteAllText(backup, "stale");
            File.WriteAllText(temporary, "v2");
            Equal(SaveCommitOutcome.ReplacedExisting, SaveFileReplacer.Commit(temporary, target));
            Equal("v2", File.ReadAllText(target));
            True(!File.Exists(temporary) && !File.Exists(backup));

            // Repeated overwrites keep working.
            for (var i = 3; i <= 6; i++)
            {
                File.WriteAllText(temporary, "v" + i);
                SaveFileReplacer.Commit(temporary, target);
                Equal("v" + i, File.ReadAllText(target));
            }
            True(Directory.GetFiles(directory).Length == 1);

            // A missing temporary file is rejected without touching the target.
            var threw = false;
            try
            {
                SaveFileReplacer.Commit(temporary, target);
            }
            catch (FileNotFoundException)
            {
                threw = true;
            }
            True(threw);
            Equal("v6", File.ReadAllText(target));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private sealed class FaultInjectingSaveFiles : ISaveFileOperations
    {
        private readonly HashSet<string> _failMoves;
        private readonly bool _failBackupDelete;
        private int _moveCount;

        // Fail the Nth Move calls (1-based), optionally fail Delete on *.bak.
        public FaultInjectingSaveFiles(bool failBackupDelete, params int[] failMoveNumbers)
        {
            _failBackupDelete = failBackupDelete;
            _failMoves = new HashSet<string>();
            foreach (var number in failMoveNumbers)
            {
                _failMoves.Add(number.ToString());
            }
        }

        public int Moves => _moveCount;

        public bool Exists(string path)
        {
            return File.Exists(path);
        }

        public void Delete(string path)
        {
            if (_failBackupDelete && path.EndsWith(SaveFileReplacer.BackupSuffix, StringComparison.Ordinal))
            {
                throw new IOException("injected delete failure");
            }
            File.Delete(path);
        }

        public void Move(string source, string destination)
        {
            _moveCount++;
            if (_failMoves.Contains(_moveCount.ToString()))
            {
                throw new IOException("injected move failure #" + _moveCount);
            }
            File.Move(source, destination);
        }
    }

    private static void SaveFileReplacerFaultInjectionNeverLosesThePreviousValidSave()
    {
        var directory = NewIsolatedTestDirectory("fault");
        try
        {
            var target = Path.Combine(directory, "slot-1.hgs");
            var temporary = SaveFileReplacer.TemporaryPathFor(target);
            var backup = SaveFileReplacer.BackupPathFor(target);

            void Seed()
            {
                foreach (var path in new[] { target, temporary, backup })
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }
                File.WriteAllText(target, "old");
                File.WriteAllText(temporary, "new");
            }

            bool Throws(Action action)
            {
                try
                {
                    action();
                    return false;
                }
                catch (IOException)
                {
                    return true;
                }
            }

            // (a) target -> backup fails: the old file is still the live target.
            Seed();
            True(Throws(() => SaveFileReplacer.Commit(
                temporary, target, new FaultInjectingSaveFiles(false, 1))));
            Equal("old", File.ReadAllText(target));
            True(!File.Exists(backup));

            // (b) temp -> target fails (the exact original defect): backup is
            // rolled back into place, the old save survives.
            Seed();
            True(Throws(() => SaveFileReplacer.Commit(
                temporary, target, new FaultInjectingSaveFiles(false, 2))));
            Equal("old", File.ReadAllText(target));
            True(!File.Exists(backup));

            // (c) temp -> target AND the rollback fail: target is missing but the
            // backup holds the old save and the startup repair restores it.
            Seed();
            True(Throws(() => SaveFileReplacer.Commit(
                temporary, target, new FaultInjectingSaveFiles(false, 2, 3))));
            True(!File.Exists(target));
            Equal("old", File.ReadAllText(backup));
            var recovery = SaveFileReplacer.RecoverInterrupted(target);
            True(recovery.RestoredBackup);
            True(recovery.RemovedTemporary);
            Equal("old", File.ReadAllText(target));
            True(!File.Exists(backup) && !File.Exists(temporary));

            // (d) stale backup cannot be cleared: refuse before touching target.
            Seed();
            File.WriteAllText(backup, "stale");
            True(Throws(() => SaveFileReplacer.Commit(
                temporary, target, new FaultInjectingSaveFiles(true))));
            Equal("old", File.ReadAllText(target));

            // (e) new file is committed but the backup cannot be deleted: the
            // new save is live, the leftover backup is harmless and replaced next time.
            Seed();
            SaveFileReplacer.Commit(temporary, target, new FaultInjectingSaveFiles(true));
            Equal("new", File.ReadAllText(target));
            Equal("old", File.ReadAllText(backup));
            File.WriteAllText(temporary, "newer");
            SaveFileReplacer.Commit(temporary, target);
            Equal("newer", File.ReadAllText(target));
            True(!File.Exists(backup));

            // (f) first save whose rename fails leaves no target (nothing to lose)
            // and the temporary file for the caller to clean up.
            File.Delete(target);
            File.WriteAllText(temporary, "first");
            True(Throws(() => SaveFileReplacer.Commit(
                temporary, target, new FaultInjectingSaveFiles(false, 1))));
            True(!File.Exists(target));
            True(File.Exists(temporary));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static void SaveFileReplacerRecoversInterruptedCommitsWithoutDestroyingValidSaves()
    {
        var directory = NewIsolatedTestDirectory("recover");
        try
        {
            var target = Path.Combine(directory, "slot-102.hgs");
            var temporary = SaveFileReplacer.TemporaryPathFor(target);
            var backup = SaveFileReplacer.BackupPathFor(target);

            // Process died in the swap window: no target, backup + complete temp.
            File.WriteAllText(backup, "old");
            File.WriteAllText(temporary, "new");
            var interrupted = SaveFileReplacer.RecoverInterrupted(target);
            True(interrupted.RestoredBackup && interrupted.RemovedTemporary);
            Equal("old", File.ReadAllText(target));
            True(!File.Exists(temporary) && !File.Exists(backup));

            // Partial first write: no target, no backup -> only the partial temp is removed.
            File.Delete(target);
            File.WriteAllText(temporary, "partial");
            var partial = SaveFileReplacer.RecoverInterrupted(target);
            True(!partial.RestoredBackup && partial.RemovedTemporary);
            True(!File.Exists(target) && !File.Exists(temporary));

            // Mid-write crash on an overwrite: the live target must not be touched.
            File.WriteAllText(target, "live");
            File.WriteAllText(temporary, "partial");
            SaveFileReplacer.RecoverInterrupted(target);
            Equal("live", File.ReadAllText(target));
            True(!File.Exists(temporary));

            // Commit finished but the backup delete never ran: keep the live file
            // and do not destroy the backup during recovery.
            File.WriteAllText(backup, "older");
            var finished = SaveFileReplacer.RecoverInterrupted(target);
            True(!finished.RestoredBackup);
            Equal("live", File.ReadAllText(target));
            Equal("older", File.ReadAllText(backup));

            // Nothing to repair.
            File.Delete(backup);
            var idle = SaveFileReplacer.RecoverInterrupted(target);
            True(!idle.RestoredBackup && !idle.RemovedTemporary);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static void ReturnToTitleSavePolicyRespectsSettingAndNeverHidesFailedSave()
    {
        Equal(ReturnToTitleSaveDecision.SaveBeforeReturn,
            ReturnToTitleSavePolicy.Decide(true, true));
        Equal(ReturnToTitleSaveDecision.SkipAutoSaveDisabled,
            ReturnToTitleSavePolicy.Decide(false, true));
        Equal(ReturnToTitleSaveDecision.SkipAutoSaveDisabled,
            ReturnToTitleSavePolicy.Decide(false, false));
        Equal(ReturnToTitleSaveDecision.SkipCannotSave,
            ReturnToTitleSavePolicy.Decide(true, false));

        // The prompt only promises a save when one will really happen.
        var saves = ReturnToTitleSavePolicy.ConfirmPrompt(ReturnToTitleSaveDecision.SaveBeforeReturn);
        var disabled = ReturnToTitleSavePolicy.ConfirmPrompt(ReturnToTitleSaveDecision.SkipAutoSaveDisabled);
        var cannot = ReturnToTitleSavePolicy.ConfirmPrompt(ReturnToTitleSaveDecision.SkipCannotSave);
        True(saves.Contains("将自动保存"));
        True(!disabled.Contains("将自动保存") && disabled.Contains("不会保存") && disabled.Contains("已关闭"));
        True(!cannot.Contains("将自动保存") && cannot.Contains("不会保存") && cannot.Contains("无法保存"));

        // Save succeeded / mirror-failed / skipped / failed are distinct outcomes.
        Equal(ReturnToTitleSaveOutcome.Saved, ReturnToTitleSavePolicy.ToOutcome(
            ReturnToTitleSaveDecision.SaveBeforeReturn, SaveAttemptResult.Saved));
        Equal(ReturnToTitleSaveOutcome.SavedMirrorFailed, ReturnToTitleSavePolicy.ToOutcome(
            ReturnToTitleSaveDecision.SaveBeforeReturn, SaveAttemptResult.SavedMirrorFailed));
        Equal(ReturnToTitleSaveOutcome.Failed, ReturnToTitleSavePolicy.ToOutcome(
            ReturnToTitleSaveDecision.SaveBeforeReturn, SaveAttemptResult.Failed));
        Equal(ReturnToTitleSaveOutcome.Failed, ReturnToTitleSavePolicy.ToOutcome(
            ReturnToTitleSaveDecision.SaveBeforeReturn, SaveAttemptResult.Rejected));
        Equal(ReturnToTitleSaveOutcome.SkippedAutoSaveDisabled, ReturnToTitleSavePolicy.ToOutcome(
            ReturnToTitleSaveDecision.SkipAutoSaveDisabled, SaveAttemptResult.Rejected));
        Equal(ReturnToTitleSaveOutcome.SkippedCannotSave, ReturnToTitleSavePolicy.ToOutcome(
            ReturnToTitleSaveDecision.SkipCannotSave, SaveAttemptResult.Rejected));

        // Only a failed save keeps the player in the scene, and only an explicit
        // discard lets them leave afterwards; mirror failure proceeds with warning.
        Equal(ReturnToTitleAction.Proceed,
            ReturnToTitleSavePolicy.Resolve(ReturnToTitleSaveOutcome.Saved, false));
        Equal(ReturnToTitleAction.Proceed,
            ReturnToTitleSavePolicy.Resolve(ReturnToTitleSaveOutcome.SavedMirrorFailed, false));
        Equal(ReturnToTitleAction.Proceed,
            ReturnToTitleSavePolicy.Resolve(ReturnToTitleSaveOutcome.SkippedAutoSaveDisabled, false));
        Equal(ReturnToTitleAction.Proceed,
            ReturnToTitleSavePolicy.Resolve(ReturnToTitleSaveOutcome.SkippedCannotSave, false));
        Equal(ReturnToTitleAction.StayAndOfferRetryOrDiscard,
            ReturnToTitleSavePolicy.Resolve(ReturnToTitleSaveOutcome.Failed, false));
        Equal(ReturnToTitleAction.ProceedDiscardingProgress,
            ReturnToTitleSavePolicy.Resolve(ReturnToTitleSaveOutcome.Failed, true));

        // Periodic / forced auto-save classification distinguishes saved, skipped, and failed.
        Equal(AutoSaveAttemptOutcome.SkippedDisabled,
            SaveFlowPolicy.ClassifyAutoSave(false, true, true, 99, 999));
        Equal(AutoSaveAttemptOutcome.SkippedCannotSave,
            SaveFlowPolicy.ClassifyAutoSave(true, false, true, 99, 999));
        Equal(AutoSaveAttemptOutcome.SkippedThrottled,
            SaveFlowPolicy.ClassifyAutoSave(true, true, false, 5, 10));
        Equal(AutoSaveAttemptOutcome.Saved,
            SaveFlowPolicy.ClassifyAutoSave(true, true, true, 0, 0));
        Equal(AutoSaveAttemptOutcome.Saved,
            SaveFlowPolicy.ClassifyAutoSave(true, true, false, 12, 0));
        Equal(AutoSaveAttemptOutcome.Saved,
            SaveFlowPolicy.ClassifyAutoSave(true, true, false, 0, 45));
        Equal(AutoSaveAttemptOutcome.SavedMirrorFailed,
            SaveFlowPolicy.FromSaveAttempt(SaveAttemptResult.SavedMirrorFailed));
        Equal(AutoSaveAttemptOutcome.Failed,
            SaveFlowPolicy.FromSaveAttempt(SaveAttemptResult.Failed));

        True(SaveFlowPolicy.IsPrimaryPersisted(SaveAttemptResult.Saved));
        True(SaveFlowPolicy.IsPrimaryPersisted(SaveAttemptResult.SavedMirrorFailed));
        True(!SaveFlowPolicy.IsPrimaryPersisted(SaveAttemptResult.Failed));
        True(!SaveFlowPolicy.IsPrimaryPersisted(SaveAttemptResult.Rejected));
        True(SaveFlowPolicy.IsPrimaryPersisted(AutoSaveAttemptOutcome.Saved));
        True(SaveFlowPolicy.IsPrimaryPersisted(AutoSaveAttemptOutcome.SavedMirrorFailed));
        True(!SaveFlowPolicy.IsPrimaryPersisted(AutoSaveAttemptOutcome.Failed));
        True(!SaveFlowPolicy.IsPrimaryPersisted(AutoSaveAttemptOutcome.SkippedDisabled));
        Equal("自动保存完成", SaveFlowPolicy.SaveResultToast(SaveAttemptResult.Saved, "自动保存完成"));
        True(SaveFlowPolicy.SaveResultToast(SaveAttemptResult.SavedMirrorFailed, "已自动保存本章节进度")
            .Contains("最新保存镜像更新失败"));
        True(SaveFlowPolicy.SaveResultToast(SaveAttemptResult.Failed, "x").Contains("失败"));
        True(ReturnToTitleSavePolicy.SaveFailedToast().Contains("重试") &&
             ReturnToTitleSavePolicy.SaveFailedToast().Contains("放弃"));
    }

    private static void DataPackInstallInspectorDetectsMissingIncompleteAndReadyInstalls()
    {
        var root = NewIsolatedTestDirectory("install");
        try
        {
            Equal(DataPackInstallState.Missing, DataPackInstallInspector.Inspect(root));
            Equal(DataPackInstallState.Missing, DataPackInstallInspector.Inspect(null));
            Equal(DataPackInstallState.Missing, DataPackInstallInspector.Inspect(""));

            // Startup script without a manifest is not an install.
            var chinese = Path.Combine(root, "StreamingAssets", "CompiledChineseScripts");
            Directory.CreateDirectory(chinese);
            File.WriteAllBytes(Path.Combine(chinese, "init.mg"), new byte[] { 1 });
            Equal(DataPackInstallState.Missing, DataPackInstallInspector.Inspect(root));
            File.Delete(Path.Combine(chinese, "init.mg"));

            // Manifest present, init.mg missing -> must NOT count as ready.
            File.WriteAllText(Path.Combine(root, "manifest.json"), "{}");
            Equal(DataPackInstallState.Incomplete, DataPackInstallInspector.Inspect(root));
            Equal(false, DataPackInstallInspector.Inspect(root) == DataPackInstallState.Ready);

            // Any directory of the cascade providing init.mg is enough (EP08 ships
            // CompiledScripts/CompiledUpdateScripts only).
            var update = Path.Combine(root, "StreamingAssets", "CompiledUpdateScripts");
            Directory.CreateDirectory(update);
            File.WriteAllBytes(Path.Combine(update, "init.mg"), new byte[] { 1 });
            Equal(DataPackInstallState.Ready, DataPackInstallInspector.Inspect(root));
            File.Delete(Path.Combine(update, "init.mg"));
            var original = Path.Combine(root, "StreamingAssets", "CompiledScripts");
            Directory.CreateDirectory(original);
            File.WriteAllBytes(Path.Combine(original, "init.mg"), new byte[] { 1 });
            Equal(DataPackInstallState.Ready, DataPackInstallInspector.Inspect(root));

            // The probe only checks file existence (no hashing, no reads).
            var probes = new List<string>();
            Equal(DataPackInstallState.Ready, DataPackInstallInspector.Inspect(root, path =>
            {
                probes.Add(path);
                return File.Exists(path);
            }));
            True(probes.Count <= 4);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static void QuickLoadCandidatePolicySkipsUnreadableSlotsAndKeepsLatestPriority()
    {
        QuickLoadSlotState S(int slot, bool exists, bool readable, long ticks)
        {
            return new QuickLoadSlotState(slot, exists, readable, ticks);
        }

        // Codex repro 1: damaged slot-1 header must not shadow valid slot-102,
        // and fallback announcement must tell the player slot-1 was skipped for quick slot 2.
        var damagedLatest = QuickLoadCandidatePolicy.BuildPlan(new[]
        {
            S(1, true, false, 0), S(0, false, false, 0), S(101, false, false, 0),
            S(102, true, true, 500), S(103, false, false, 0)
        });
        True(damagedLatest.HasAnyPrimarySave);
        Equal(1, damagedLatest.PrimaryExpectedSlot);
        Equal("102", string.Join(",", damagedLatest.Candidates));
        var damagedToast = QuickLoadCandidatePolicy.LoadedFallbackToast(
            damagedLatest.PrimaryExpectedSlot, damagedLatest.Candidates[0]);
        True(damagedToast.Contains("最新保存") && damagedToast.Contains("快速存档 2"));

        // Codex repro 2: missing slot-1 still selects 102 without claiming slot-1 broke.
        var missingLatest = QuickLoadCandidatePolicy.BuildPlan(new[]
        {
            S(1, false, false, 0), S(102, true, true, 500)
        });
        True(missingLatest.HasAnyPrimarySave);
        Equal(102, missingLatest.PrimaryExpectedSlot);
        Equal("102", string.Join(",", missingLatest.Candidates));
        Equal(null, QuickLoadCandidatePolicy.LoadedFallbackToast(
            missingLatest.PrimaryExpectedSlot, missingLatest.Candidates[0]));

        // Healthy Latest Save keeps top priority even when quick slots are newer.
        var healthy = QuickLoadCandidatePolicy.BuildPlan(new[]
        {
            S(1, true, true, 100), S(101, true, true, 200), S(102, true, true, 900),
            S(103, true, true, 500), S(0, true, true, 50), S(201, true, true, 950),
            S(2, true, true, 980)
        });
        Equal(1, healthy.PrimaryExpectedSlot);
        Equal("1,102,103,101,0,2,201", string.Join(",", healthy.Candidates));
        Equal(null, QuickLoadCandidatePolicy.LoadedFallbackToast(1, 1));

        // Header-valid-but-VM/Host-corrupted slot-1 stays first so runtime can
        // reject/rollback and fall through to 102, 101, 0, then auto/manual saves.
        var bodyBrokenLatest = QuickLoadCandidatePolicy.BuildPlan(new[]
        {
            S(1, true, true, 1000), S(201, true, true, 800), S(3, true, true, 700)
        });
        Equal("1,201,3", string.Join(",", bodyBrokenLatest.Candidates));
        True(QuickLoadCandidatePolicy.LoadedFallbackToast(1, 201).Contains("自动存档 1"));
        True(QuickLoadCandidatePolicy.LoadedFallbackToast(1, 3).Contains("文件 02"));
        True(QuickLoadCandidatePolicy.LoadedFallbackToast(1, 0).Contains("旧版最新保存"));

        // Missing primary quick/latest slots never pull in unrelated manual/auto slots.
        var manualOnly = QuickLoadCandidatePolicy.BuildPlan(new[]
        {
            S(2, true, true, 10), S(201, true, true, 20)
        });
        True(!manualOnly.HasAnyPrimarySave);
        Equal(0, manualOnly.Candidates.Count);
        Equal("没有快速存档", QuickLoadCandidatePolicy.NoUsableSaveToast(false));

        // All primary candidates exist but are damaged -> preserves current progress.
        var allDamaged = QuickLoadCandidatePolicy.BuildPlan(new[]
        {
            S(1, true, false, 0), S(101, true, false, 0)
        });
        True(allDamaged.HasAnyPrimarySave);
        Equal(0, allDamaged.Candidates.Count);
        True(QuickLoadCandidatePolicy.NoUsableSaveToast(true).Contains("保持不变"));

        // Ties prefer the lower quick slot; fallback from broken 102 to 101 names both.
        var tie = QuickLoadCandidatePolicy.BuildPlan(new[]
        {
            S(0, true, true, 1), S(102, true, true, 300), S(101, true, true, 300)
        });
        Equal("101,102,0", string.Join(",", tie.Candidates));
        var quickFallback = QuickLoadCandidatePolicy.LoadedFallbackToast(102, 101);
        True(quickFallback.Contains("快速存档 2") && quickFallback.Contains("快速存档 1"));
    }

    private static void StartupLifecycleControllerPreservesInitialFaultAndGatesReimportWithoutRetryLoop()
    {
        var lifecycle = new StartupLifecycleController();
        True(!lifecycle.ShouldInitializeOnUpdate(false, false, false, () => true));
        True(lifecycle.ShouldInitializeOnUpdate(false, false, true, () => true));
        True(!lifecycle.ShouldInitializeOnUpdate(false, true, true, () => true));

        // 1. Synchronous startup Faulted: first abandonment records root-cause VM fault;
        // a second call with no live runtime/host MUST NOT overwrite the original fault.
        lifecycle.BeginInitialization();
        True(lifecycle.IsInitializationStatusVisible);
        True(lifecycle.TryRecordAbandonment("Buriko runtime fault at init:12\nFileNotFoundException: flow.mg", true));
        True(lifecycle.InitializationFailed);
        True(lifecycle.InitializationAttempted);
        True(!lifecycle.ShouldInitializeOnUpdate(false, false, true, () => true));

        True(!lifecycle.TryRecordAbandonment("Runtime initialization failed: System.NullReferenceException", false));
        True(lifecycle.RuntimeStatus.Contains("Buriko runtime fault at init:12"));
        True(!lifecycle.RuntimeStatus.Contains("NullReferenceException"));

        // 2. Re-import selection hides stale init status while import runs or fails,
        // never triggering per-frame auto-retry until a replacement pack actually succeeds.
        lifecycle.OnReimportSelectionStarted();
        True(lifecycle.ReimportPending);
        True(!lifecycle.IsInitializationStatusVisible);
        True(!lifecycle.TryConsumeCompletedReimport(true, false));
        True(!lifecycle.TryConsumeCompletedReimport(false, false));
        True(!lifecycle.ShouldInitializeOnUpdate(false, false, true, () => true));

        // 3. Replacement pack finishes full verification -> unlocks single re-init attempt.
        True(lifecycle.TryConsumeCompletedReimport(false, true));
        True(!lifecycle.InitializationFailed);
        True(!lifecycle.InitializationAttempted);
        True(!lifecycle.ReimportPending);
        True(lifecycle.ShouldInitializeOnUpdate(false, false, true, () => true));

        // 4. Subsequent startup succeeds -> Ready, then mid-game fault triggers re-import cleanly.
        lifecycle.BeginInitialization();
        lifecycle.MarkReady();
        Equal("Ready", lifecycle.RuntimeStatus);
        True(!lifecycle.InitializationFailed);
        True(lifecycle.TryRecordAbandonment("Buriko runtime fault at onik_002:44", true));
        True(lifecycle.InitializationFailed);
        True(lifecycle.RuntimeStatus.Contains("onik_002:44"));
    }

    private static void StartupLifecycleControllerShortCircuitsInstallProbeAcrossRunningIdleAndImportFrames()
    {
        var probeCalls = 0;
        var fileExistsCalls = 0;
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Path.Combine("GameData", "manifest.json"),
            Path.Combine("GameData", "StreamingAssets", "CompiledScripts", "init.mg")
        };

        bool CountedInstallProbe()
        {
            probeCalls++;
            return DataPackInstallInspector.Inspect("GameData", path =>
            {
                fileExistsCalls++;
                return existing.Contains(path);
            }) == DataPackInstallState.Ready;
        }

        var lifecycle = new StartupLifecycleController();

        // 1. Idle on import screen before any import completes (60 frames): 0 probes.
        for (var f = 0; f < 60; f++)
        {
            True(!lifecycle.ShouldInitializeOnUpdate(
                hasLiveRuntime: false,
                isImportRunning: false,
                lastImportSucceeded: false,
                checkInstalled: CountedInstallProbe));
        }
        Equal(0, probeCalls);
        Equal(0, fileExistsCalls);

        // 2. Import actively running (60 frames): 0 probes.
        for (var f = 0; f < 60; f++)
        {
            True(!lifecycle.ShouldInitializeOnUpdate(
                hasLiveRuntime: false,
                isImportRunning: true,
                lastImportSucceeded: true,
                checkInstalled: CountedInstallProbe));
        }
        Equal(0, probeCalls);
        Equal(0, fileExistsCalls);

        // 3. Import just succeeded -> probes exactly once, then initializes.
        True(lifecycle.ShouldInitializeOnUpdate(
            hasLiveRuntime: false,
            isImportRunning: false,
            lastImportSucceeded: true,
            checkInstalled: CountedInstallProbe));
        Equal(1, probeCalls);
        True(fileExistsCalls > 0);
        var afterFirstInitFileCalls = fileExistsCalls;

        // 4. Normal running gameplay (60 frames, even with lastImportSucceeded still true): 0 probes.
        lifecycle.BeginInitialization();
        lifecycle.MarkReady();
        for (var f = 0; f < 60; f++)
        {
            True(!lifecycle.ShouldInitializeOnUpdate(
                hasLiveRuntime: true,
                isImportRunning: false,
                lastImportSucceeded: true,
                checkInstalled: CountedInstallProbe));
        }
        Equal(1, probeCalls);
        Equal(afterFirstInitFileCalls, fileExistsCalls);

        // 5. Failed startup waiting for player to re-import (60 frames): 0 probes.
        True(lifecycle.TryRecordAbandonment("fault", true));
        for (var f = 0; f < 60; f++)
        {
            True(!lifecycle.ShouldInitializeOnUpdate(
                hasLiveRuntime: false,
                isImportRunning: false,
                lastImportSucceeded: true,
                checkInstalled: CountedInstallProbe));
        }
        Equal(1, probeCalls);
        Equal(afterFirstInitFileCalls, fileExistsCalls);

        // 6. Re-import completes -> probes once and allows exactly one restart.
        lifecycle.OnReimportSelectionStarted();
        True(lifecycle.TryConsumeCompletedReimport(false, true));
        True(lifecycle.ShouldInitializeOnUpdate(
            hasLiveRuntime: false,
            isImportRunning: false,
            lastImportSucceeded: true,
            checkInstalled: CountedInstallProbe));
        Equal(2, probeCalls);
        lifecycle.BeginInitialization();
        True(!lifecycle.ShouldInitializeOnUpdate(
            hasLiveRuntime: false,
            isImportRunning: false,
            lastImportSucceeded: true,
            checkInstalled: CountedInstallProbe));
        Equal(2, probeCalls);
    }

    private static void RuntimeSessionOverlayStateClearsAllStaleCheckpointsAcrossFaultAndReimport()
    {
        var session = new RuntimeSessionOverlayState<string, string>();
        var timeline = new CheckpointTimeline<string>(16, preserveFirst: true);
        var badEnding = new BadEndingTrackingState();
        var chapterAutoSave = new ChapterCompletionAutoSaveTracker();

        // Scenario A: Fault during TIPS reading (call depth 1) -> reset -> new VM at depth 1
        // must NEVER treat the old TIPS return checkpoint as eligible.
        session.TitleCheckpoint = "title-old";
        session.TipsLibraryReturnCheckpoint = "tips-list-old";
        session.TipsLibraryReturnCallDepth = 1;
        session.TipsSuspendedTimeline = "suspended-main-timeline";
        session.StandaloneTipsTitleCheckpoint = "standalone-title-old";
        session.TipSessionId = 4;
        True(session.ShouldRestoreTipsLibrary(1, false, false, false, false));

        // Scenario B: Fault during bonus content (call depth 1), bad-ending choice,
        // and EP08 fragment 50 continuation.
        session.BonusContentReturnCheckpoint = "extras-old";
        session.BonusContentReturnCallDepth = 1;
        session.StoryChoiceCheckpoint = "choice-old";
        session.LastStoryChoiceRefusalKey = "refusal-old";
        session.ActiveFragmentId = 50;
        session.FragmentSessionId = 7;
        session.PendingFragment50ContinuationAutoSave = true;
        session.TimelineChapterNumber = 7;
        session.TimelineScope = TimelineScope.Fragment(7, 50, 7);
        session.CapturedDialogueSerial = 99;
        session.DialoguesSinceAutoSave = 11;
        timeline.Push("frag50-line1");
        badEnding.OnStoryChoiceCaptured("hima_003_03", 10);
        badEnding.OnChoiceSelected(true);
        badEnding.Update("hima_badend", true, false, out _, out _, out _, out _);
        True(badEnding.BadEndingPlaybackActive);
        chapterAutoSave.Restore(3);

        True(session.ShouldRestoreBonusContent(1, false, false));

        // Centralized transient reset (as executed by AbandonFailedInitialization & InitializeRuntime).
        session.ResetAll();
        timeline.Clear();
        badEnding.ResetAll();
        chapterAutoSave.ResetForNewStoryLifecycle();

        // New VM starts at depth 1: zero stale return eligibility across all four scenarios.
        Equal(null, session.TitleCheckpoint);
        Equal(null, session.TipsLibraryReturnCheckpoint);
        Equal(0, session.TipsLibraryReturnCallDepth);
        Equal(null, session.TipsSuspendedTimeline);
        Equal(null, session.StandaloneTipsTitleCheckpoint);
        Equal(null, session.BonusContentReturnCheckpoint);
        Equal(0, session.BonusContentReturnCallDepth);
        Equal(null, session.StoryChoiceCheckpoint);
        Equal(string.Empty, session.LastStoryChoiceRefusalKey);
        Equal(-1, session.ActiveFragmentId);
        Equal(0, session.FragmentSessionId);
        Equal(0, session.TipSessionId);
        True(!session.PendingFragment50ContinuationAutoSave);
        Equal(-1, session.TimelineChapterNumber);
        Equal(default(TimelineScope), session.TimelineScope);
        Equal(0, session.CapturedDialogueSerial);
        Equal(0, session.DialoguesSinceAutoSave);
        Equal(0, timeline.Count);
        True(!badEnding.BadEndingChoiceSelected);
        True(!badEnding.BadEndingPlaybackActive);
        True(!badEnding.BadEndingDecisionVisible);
        Equal(-1, chapterAutoSave.SavedChapter);

        True(!session.ShouldRestoreTipsLibrary(1, true, true, true, true));
        True(!session.ShouldRestoreBonusContent(1, true, true));
    }

    private sealed class PathFaultSaveFiles : ISaveFileOperations
    {
        private readonly HashSet<string> _failDeletes;
        private readonly HashSet<string> _failMoves;

        public PathFaultSaveFiles(IEnumerable<string> failDeletes = null, IEnumerable<string> failMoves = null)
        {
            _failDeletes = new HashSet<string>(failDeletes ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            _failMoves = new HashSet<string>(failMoves ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        }

        public bool Exists(string path) => File.Exists(path);

        public void Delete(string path)
        {
            if (_failDeletes.Contains(path))
            {
                throw new IOException("injected delete failure: " + Path.GetFileName(path));
            }
            File.Delete(path);
        }

        public void Move(string source, string destination)
        {
            if (_failMoves.Contains(source) || _failMoves.Contains(destination))
            {
                throw new IOException("injected move failure: " + Path.GetFileName(source));
            }
            File.Move(source, destination);
        }
    }

    private static void SaveFileReplacerSafeDeletePreventsOldBackupResurrectionAndIsolatesRecovery()
    {
        var directory = NewIsolatedTestDirectory("safe-delete");
        try
        {
            var slot1 = Path.Combine(directory, "slot-1.hgs");
            var slot1Tmp = SaveFileReplacer.TemporaryPathFor(slot1);
            var slot1Bak = SaveFileReplacer.BackupPathFor(slot1);
            var slot2 = Path.Combine(directory, "slot-2.hgs");
            var slot2Bak = SaveFileReplacer.BackupPathFor(slot2);
            var slot1Archive = slot1 + ".invalid-638000.bak";

            // 1. Codex repro: overwrite old -> new succeeds, .bak delete fails leaving old in .bak.
            // Safe DeleteSlot removes .bak, .tmp, and .hgs; restart NEVER resurrects old.
            File.WriteAllText(slot1, "old");
            File.WriteAllText(slot1Tmp, "new");
            File.WriteAllText(slot2, "other-slot");
            File.WriteAllText(slot1Archive, "diagnostic-archive");
            SaveFileReplacer.Commit(slot1Tmp, slot1, new FaultInjectingSaveFiles(failBackupDelete: true));
            Equal("new", File.ReadAllText(slot1));
            Equal("old", File.ReadAllText(slot1Bak));

            SaveFileReplacer.DeleteSlot(slot1);
            True(!File.Exists(slot1) && !File.Exists(slot1Bak) && !File.Exists(slot1Tmp));
            // Unrelated slots and .invalid-*.bak archives remain untouched.
            Equal("other-slot", File.ReadAllText(slot2));
            Equal("diagnostic-archive", File.ReadAllText(slot1Archive));

            // Simulate consecutive restarts -> old MUST NOT resurrect.
            for (var restart = 0; restart < 2; restart++)
            {
                var targets = SaveFileReplacer.ExtractRecoverableTargets(Directory.GetFiles(directory));
                Equal(0, targets.Count);
                SaveFileReplacer.RecoverInterruptedSlots(targets);
                True(!File.Exists(slot1));
            }

            // 2. If deleting .bak fails during explicit DeleteSlot, abort BEFORE deleting
            // the live .hgs so the live save is preserved cleanly and caller shows failure.
            File.WriteAllText(slot1, "new");
            File.WriteAllText(slot1Bak, "old");
            var deleteFailed = false;
            try
            {
                SaveFileReplacer.DeleteSlot(slot1, new PathFaultSaveFiles(failDeletes: new[] { slot1Bak }));
            }
            catch (IOException)
            {
                deleteFailed = true;
            }
            True(deleteFailed);
            Equal("new", File.ReadAllText(slot1));
            Equal("old", File.ReadAllText(slot1Bak));

            // 3. Normal delete (no sidecars) succeeds cleanly.
            SaveFileReplacer.DeleteSlot(slot2);
            True(!File.Exists(slot2));

            // 4. Per-slot exception isolation in RecoverInterruptedSlots:
            // slot-101 recovery fails, but slot-102 interrupted write STILL recovers cleanly,
            // and .invalid-*.bak is never treated as a recovery target.
            var slot101 = Path.Combine(directory, "slot-101.hgs");
            var slot101Bak = SaveFileReplacer.BackupPathFor(slot101);
            var slot102 = Path.Combine(directory, "slot-102.hgs");
            var slot102Bak = SaveFileReplacer.BackupPathFor(slot102);
            var slot102Tmp = SaveFileReplacer.TemporaryPathFor(slot102);
            File.WriteAllText(slot101Bak, "broken-slot-101");
            File.WriteAllText(slot102Bak, "interrupted-slot-102");
            File.WriteAllText(slot102Tmp, "partial-slot-102");

            var discovered = SaveFileReplacer.ExtractRecoverableTargets(Directory.GetFiles(directory));
            True(discovered.Contains(slot101));
            True(discovered.Contains(slot102));
            True(!discovered.Any(path => path.Contains("invalid-638000")));

            var errors = new List<string>();
            var recovered = new List<string>();
            SaveFileReplacer.RecoverInterruptedSlots(
                discovered,
                new PathFaultSaveFiles(failMoves: new[] { slot101Bak }),
                onRecovered: (t, r) => { if (r.RestoredBackup) recovered.Add(t); },
                onError: (t, _) => errors.Add(t));

            Equal(1, errors.Count);
            Equal(slot101, errors[0]);
            True(recovered.Contains(slot102));
            Equal("interrupted-slot-102", File.ReadAllText(slot102));
            True(!File.Exists(slot102Bak) && !File.Exists(slot102Tmp));
            Equal("broken-slot-101", File.ReadAllText(slot101Bak));
            Equal("diagnostic-archive", File.ReadAllText(slot1Archive));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static void BurikoValidityFlagsDefaultToAllowedAndRoundTripAcrossSavesAndResets()
    {
        BurikoOperationCatalog.ConfigureForEpisode(1);
        byte[] bytecode;
        using (var data = new MemoryStream())
        using (var writer = new BinaryWriter(data, Encoding.UTF8, true))
        {
            writer.Write((short)1);
            writer.Write(10);
            WriteOperation(writer, 14, () => WriteBoolValue(writer, false)); // SetValidityOfInput(FALSE)
            WriteOperation(writer, 10, () => WriteIntValue(writer, 1000));   // Wait(1000)
            WriteOperation(writer, 14, () => WriteBoolValue(writer, true));  // SetValidityOfInput(TRUE)
            WriteOperation(writer, 12, () => WriteBoolValue(writer, false)); // SetValidityOfSkipping(FALSE)
            WriteOperation(writer, 10, () => WriteIntValue(writer, 5000));   // Wait(5000)
            WriteOperation(writer, 12, () => WriteBoolValue(writer, true));  // SetValidityOfSkipping(TRUE)
            writer.Write((short)0);
            bytecode = data.ToArray();
        }
        var script = WrapScript(bytecode);

        var repo = new DictionaryScriptRepository(("init", script));
        var runtime = new BurikoRuntime(repo, new CapturingHost());

        // Absent local flags in a fresh runtime MUST default to allowed (true).
        True(!runtime.Memory.HasLocalFlag("__CanInput"));
        True(!runtime.Memory.HasLocalFlag("__CanSkip"));
        True(runtime.CanInput);
        True(runtime.CanSkip);

        runtime.Start("init");
        Equal(BurikoBlockReason.WaitForTime, runtime.RunUntilBlocked());
        Equal(1000, runtime.RemainingWaitMilliseconds);
        True(runtime.Memory.HasLocalFlag("__CanInput"));
        True(!runtime.CanInput);
        True(runtime.CanSkip);

        // Persistent state preserves explicit 0 across save/load without altering format.
        byte[] persisted;
        using (var ms = new MemoryStream())
        {
            runtime.WritePersistentState(ms);
            persisted = ms.ToArray();
        }
        var restored = new BurikoRuntime(repo, new CapturingHost());
        using (var ms = new MemoryStream(persisted))
        {
            restored.ReadPersistentState(ms);
        }
        True(!restored.CanInput);
        True(restored.CanSkip);
        Equal(1000, restored.RemainingWaitMilliseconds);

        // Natural timer progression advances into SetValidityOfInput(TRUE) + SetValidityOfSkipping(FALSE) + Wait(5000).
        restored.AdvanceTime(1000);
        Equal(BurikoBlockReason.WaitForTime, restored.RunUntilBlocked());
        Equal(5000, restored.RemainingWaitMilliseconds);
        True(restored.CanInput);
        True(!restored.CanSkip);

        // ResetLocalFlags (new game / chapter jump / title) restores default-allowed state.
        restored.Memory.ResetLocalFlags();
        True(!restored.Memory.HasLocalFlag("__CanInput"));
        True(!restored.Memory.HasLocalFlag("__CanSkip"));
        True(restored.CanInput);
        True(restored.CanSkip);
    }

    private static void ScriptInputValidityPolicySeparatesCanInputCanSkipEndrollAndWaitForInput()
    {
        // 1. EP01 onik_000:255 (CanInput=false, CanSkip=true, WaitForTime):
        // Manual tap/advance and starting fast-forward/rewind/history/toggle are blocked,
        // while stopping traversal remains allowed and WaitForInput never softlocks.
        True(!ScriptInputValidityPolicy.CanManualAdvance(BurikoBlockReason.WaitForTime, false, false));
        True(!ScriptInputValidityPolicy.CanManualAdvance(BurikoBlockReason.Host, false, false));
        True(ScriptInputValidityPolicy.CanManualAdvance(BurikoBlockReason.WaitForInput, false, false));
        True(!ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.Advance, BurikoBlockReason.WaitForTime, false, true));
        True(!ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.StartFastForward, BurikoBlockReason.WaitForTime, false, true));
        True(!ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.StartFastRewind, BurikoBlockReason.WaitForTime, false, true));
        True(!ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.PreviousTextBox, BurikoBlockReason.WaitForTime, false, true));
        True(!ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.OpenHistory, BurikoBlockReason.WaitForTime, false, true));
        True(!ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.ToggleTextWindow, BurikoBlockReason.WaitForTime, false, true));
        True(ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.StopFastTraversal, BurikoBlockReason.WaitForTime, false, false));

        // 2. EP06 _tsum_001:4082 (CanInput=true, CanSkip=false, WaitForTime 5000ms):
        // Fast-forward stops and cannot skip timed waits, while manual tap stays allowed (PC semantics).
        True(ScriptInputValidityPolicy.ShouldStopActiveFastForward(FastTraversalMode.Forward, false, false));
        True(!ScriptInputValidityPolicy.ShouldStopActiveFastForward(FastTraversalMode.Rewind, false, false));
        True(!ScriptInputValidityPolicy.ShouldSkipTimedWaitInDrive(true, false, false));
        True(!ScriptInputValidityPolicy.CanStartFastForward(true, false, false));
        True(ScriptInputValidityPolicy.CanManualAdvance(BurikoBlockReason.WaitForTime, true, false));
        True(ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.Advance, BurikoBlockReason.WaitForTime, true, false));
        True(!ScriptInputValidityPolicy.CanHandleNormalGameplayAction(
            NovelInputAction.StartFastForward, BurikoBlockReason.WaitForTime, true, false));

        // 3. EP04 hima_002:1551-1608 (CanInput=false, CanSkip=false):
        // Both manual advance and fast-forward/timed-wait skip are blocked.
        True(!ScriptInputValidityPolicy.CanManualAdvance(BurikoBlockReason.WaitForTime, false, false));
        True(!ScriptInputValidityPolicy.CanManualAdvance(BurikoBlockReason.Host, false, false));
        True(!ScriptInputValidityPolicy.ShouldSkipTimedWaitInDrive(true, false, false));
        True(ScriptInputValidityPolicy.ShouldStopActiveFastForward(FastTraversalMode.Forward, false, false));

        // 4. Confirmed iOS endroll skip experience (06c1267) remains preserved during EndrollVisible.
        True(ScriptInputValidityPolicy.CanSkip(false, endrollVisible: true));
        True(ScriptInputValidityPolicy.CanStartFastForward(false, false, endrollVisible: true));
        True(ScriptInputValidityPolicy.CanManualAdvance(BurikoBlockReason.WaitForTime, false, endrollVisible: true));
        True(ScriptInputValidityPolicy.ShouldSkipTimedWaitInDrive(true, false, endrollVisible: true));
        True(!ScriptInputValidityPolicy.ShouldStopActiveFastForward(FastTraversalMode.Forward, false, endrollVisible: true));
    }

    private static void TouchInputRouterSuppressesMixedHudStoryMultiTouchAndConsumesFastStopOnHud()
    {
        const float W = 1600f;
        const float H = 900f;
        // HUD quick-save / rail sits on the right/bottom (x >= 1250 or y <= 60 in Unity touch coords).
        Func<PointerSample, bool> isHud = s => s.X >= 1250f || s.Y <= 60f;
        var router = new TouchInputRouter();

        // 1. Codex repro: finger 0 holds HUD Quick Save, finger 1 taps story and lifts first -> MUST NOT Advance.
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Began) }, isHud, W, H, 1.00, false, true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Stationary), P(1, 600, 450, PointerPhase.Began) },
            isHud, W, H, 1.05, false, true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Stationary), P(1, 602, 451, PointerPhase.Ended) },
            isHud, W, H, 1.12, false, true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Ended) }, isHud, W, H, 1.20, false, true));
        True(!router.SuppressUiForFastStop);

        // 2. Reverse order: finger 1 presses story first, finger 0 joins on HUD, finger 1 releases -> MUST NOT Advance.
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(1, 600, 450, PointerPhase.Began) }, isHud, W, H, 2.00, false, true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(1, 600, 450, PointerPhase.Stationary), P(0, 1520, 300, PointerPhase.Began) },
            isHud, W, H, 2.05, false, true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(1, 601, 450, PointerPhase.Ended), P(0, 1520, 300, PointerPhase.Stationary) },
            isHud, W, H, 2.10, false, true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1520, 300, PointerPhase.Ended) }, isHud, W, H, 2.18, false, true));

        // 3. Same-frame simultaneous HUD + story press -> suppressed until both release.
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Began), P(1, 500, 400, PointerPhase.Began) },
            isHud, W, H, 3.00, false, true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Ended), P(1, 500, 400, PointerPhase.Ended) },
            isHud, W, H, 3.08, false, true));

        // 4. Normal single-finger story tap still advances after all fingers released.
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 600, 450, PointerPhase.Began) }, isHud, W, H, 4.00, false, true));
        Equal(NovelInputAction.Advance, router.ProcessRawFrame(
            new[] { P(0, 601, 450, PointerPhase.Ended) }, isHud, W, H, 4.08, false, true));

        // 5. Fast traversal armed -> touching HUD Quick Save stops immediately AND suppresses HUD button through Ended!
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            Array.Empty<PointerSample>(), isHud, W, H, 5.00, fastTraversalActive: true, canInterceptUiForFastStop: true));
        True(router.FastStopArmed);
        Equal(NovelInputAction.StopFastTraversal, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Began) }, isHud, W, H, 5.10, fastTraversalActive: true, canInterceptUiForFastStop: true));
        True(router.SuppressUiForFastStop);
        // Holding still suppresses HUD and does not emit story actions.
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Stationary) }, isHud, W, H, 5.15, fastTraversalActive: false, canInterceptUiForFastStop: true));
        True(router.SuppressUiForFastStop);
        // Exact release frame STILL suppresses HUD MouseUp so Quick Save is NOT triggered!
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 1320, 25, PointerPhase.Ended) }, isHud, W, H, 5.20, fastTraversalActive: false, canInterceptUiForFastStop: true));
        True(router.SuppressUiForFastStop);
        // Next frame clears suppression so normal HUD clicks resume cleanly.
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            Array.Empty<PointerSample>(), isHud, W, H, 5.25, fastTraversalActive: false, canInterceptUiForFastStop: true));
        True(!router.SuppressUiForFastStop);

        // 6. Fast traversal armed -> touching story stops immediately and release does NOT trigger extra Advance.
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            Array.Empty<PointerSample>(), isHud, W, H, 6.00, fastTraversalActive: true, canInterceptUiForFastStop: true));
        True(router.FastStopArmed);
        Equal(NovelInputAction.StopFastTraversal, router.ProcessRawFrame(
            new[] { P(2, 600, 450, PointerPhase.Began) }, isHud, W, H, 6.05, fastTraversalActive: true, canInterceptUiForFastStop: true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(2, 600, 450, PointerPhase.Ended) }, isHud, W, H, 6.10, fastTraversalActive: false, canInterceptUiForFastStop: true));

        // 7. Legitimate 3-finger fast-forward in story area still works, and Canceled + fingerId reuse + Reset stay clean.
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 900, 450, PointerPhase.Began), P(1, 920, 450, PointerPhase.Began), P(2, 940, 450, PointerPhase.Began) },
            isHud, W, H, 7.00, false, true));
        Equal(NovelInputAction.StartFastForward, router.ProcessRawFrame(
            new[] { P(0, 600, 450, PointerPhase.Moved), P(1, 620, 450, PointerPhase.Moved), P(2, 640, 450, PointerPhase.Moved) },
            isHud, W, H, 7.08, false, true));
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 600, 450, PointerPhase.Canceled), P(1, 620, 450, PointerPhase.Canceled), P(2, 640, 450, PointerPhase.Canceled) },
            isHud, W, H, 7.12, true, true));
        True(router.FastStopArmed);

        // Finger ID 0 reused immediately after focus reset -> works cleanly as a single tap.
        router.Reset();
        True(!router.FastStopArmed);
        True(!router.SuppressUiForFastStop);
        Equal(NovelInputAction.None, router.ProcessRawFrame(
            new[] { P(0, 500, 450, PointerPhase.Began) }, isHud, W, H, 8.00, false, true));
        Equal(NovelInputAction.Advance, router.ProcessRawFrame(
            new[] { P(0, 500, 450, PointerPhase.Ended) }, isHud, W, H, 8.08, false, true));
    }

    private static void HudFastForwardStopsImmediatelyOnFirstSecondAndThirdFramesUnderBothUpdateOrders()
    {
        const float W = 1600f;
        const float H = 900f;
        // Bottom-right quick buttons + right rail HUD matching DrawGameplayControls at 1600x900.
        Func<PointerSample, bool> isHud = s =>
            (s.X >= 1270f && s.Y <= 60f) ||
            (s.X >= 1470f && s.Y >= 170f && s.Y <= 440f);

        var targets = new (string Name, float X, float Y, bool IsHudTarget)[]
        {
            ("Story", 600f, 450f, false),
            ("QuickSave", 1320f, 25f, true),
            ("QuickLoad", 1500f, 25f, true),
            ("Auto", 1530f, 400f, true),
            ("Stop", 1530f, 345f, true),
            ("Menu", 1530f, 240f, true),
        };

        var updateOrders = new[] { true, false }; // true = TouchInput.Update before Runtime.Update
        var stopFrameOffsets = new[] { 1, 2, 3 }; // F101, F102, F103 after F100 HUD start

        foreach (var touchRunsFirst in updateOrders)
        {
            foreach (var offset in stopFrameOffsets)
            {
                foreach (var target in targets)
                {
                    var router = new TouchInputRouter();
                    var fastTraversal = new FastTraversalController();
                    var autoPlayback = new AutoPlaybackController();
                    var fastTraversalActiveSynced = false;
                    var canInterceptUi = true;
                    var suppressUntilFrame = 0;
                    var extraAdvances = 0;

                    fastTraversal.ModeChanged += mode =>
                    {
                        if (mode == FastTraversalMode.Normal)
                        {
                            fastTraversalActiveSynced = false;
                            router.NotifyFastTraversalStopped();
                        }
                        else
                        {
                            fastTraversalActiveSynced = true;
                        }
                    };

                    void HandleInputLikeRuntime(NovelInputAction action, int frameCount)
                    {
                        if (action == NovelInputAction.None)
                        {
                            return;
                        }
                        var suppressed = frameCount <= suppressUntilFrame;
                        if (suppressed &&
                            !ScriptInputValidityPolicy.ShouldBypassInputSuppression(
                                action, fastTraversal.IsActive, canInterceptUi))
                        {
                            return;
                        }
                        if (action == NovelInputAction.StopFastTraversal)
                        {
                            autoPlayback.StopFastTraversal(fastTraversal);
                        }
                        else if (action == NovelInputAction.Advance)
                        {
                            extraAdvances++;
                        }
                    }

                    // F99 -> F100: finger 0 taps HUD Fast Forward and lifts in F100 Update; F100 OnGUI starts traversal.
                    Equal(NovelInputAction.None, router.ProcessRawFrame(
                        new[] { P(0, 1530f, 345f, PointerPhase.Began) }, isHud, W, H, 1.00,
                        fastTraversalActiveSynced, canInterceptUi));
                    Equal(NovelInputAction.None, router.ProcessRawFrame(
                        new[] { P(0, 1530f, 345f, PointerPhase.Ended) }, isHud, W, H, 1.05,
                        fastTraversalActiveSynced, canInterceptUi));

                    // F100 OnGUI HUD "快进" click -> immediate sync + external arm + SuppressInput(100 + 2).
                    True(autoPlayback.ToggleHudFastForward(fastTraversal));
                    True(fastTraversal.IsActive);
                    fastTraversalActiveSynced = fastTraversal.IsActive;
                    router.NotifyExternalFastTraversalStarted();
                    suppressUntilFrame = 102;
                    True(router.FastStopArmed);

                    // Intervening empty frames before stopFrame = 100 + offset.
                    var stopFrame = 100 + offset;
                    for (var f = 101; f < stopFrame; f++)
                    {
                        if (!touchRunsFirst)
                        {
                            fastTraversalActiveSynced = fastTraversal.IsActive;
                        }
                        var emptyAction = router.ProcessRawFrame(
                            Array.Empty<PointerSample>(), isHud, W, H, 1.05 + (f - 100) * 0.02,
                            fastTraversalActiveSynced, canInterceptUi);
                        Equal(NovelInputAction.None, emptyAction);
                        if (touchRunsFirst)
                        {
                            fastTraversalActiveSynced = fastTraversal.IsActive;
                        }
                        True(fastTraversal.IsActive);
                    }

                    // Stop frame (F101, F102, or F103): fresh Began on target MUST stop fast traversal.
                    if (!touchRunsFirst)
                    {
                        fastTraversalActiveSynced = fastTraversal.IsActive;
                    }
                    var stopAction = router.ProcessRawFrame(
                        new[] { P(0, target.X, target.Y, PointerPhase.Began) },
                        isHud, W, H, 1.05 + offset * 0.02,
                        fastTraversalActiveSynced, canInterceptUi);
                    Equal(NovelInputAction.StopFastTraversal, stopAction);
                    HandleInputLikeRuntime(stopAction, stopFrame);
                    if (touchRunsFirst)
                    {
                        fastTraversalActiveSynced = fastTraversal.IsActive;
                    }

                    True(!fastTraversal.IsActive);
                    True(!fastTraversalActiveSynced);
                    True(router.SuppressUiForFastStop);

                    // Release frame (Ended): MUST NOT emit story Advance AND MUST still suppress HUD button click!
                    var releaseAction = router.ProcessRawFrame(
                        new[] { P(0, target.X, target.Y, PointerPhase.Ended) },
                        isHud, W, H, 1.05 + (offset + 1) * 0.02,
                        fastTraversalActiveSynced, canInterceptUi);
                    Equal(NovelInputAction.None, releaseAction);
                    HandleInputLikeRuntime(releaseAction, stopFrame + 1);
                    var releaseClickAllowed = !router.SuppressUiForFastStop;
                    True(!releaseClickAllowed);
                    Equal(0, extraAdvances);

                    // Next idle frame clears suppression; ordinary non-fast-traversal HUD click works normally.
                    Equal(NovelInputAction.None, router.ProcessRawFrame(
                        Array.Empty<PointerSample>(), isHud, W, H, 1.05 + (offset + 2) * 0.02,
                        fastTraversalActiveSynced, canInterceptUi));
                    True(!router.SuppressUiForFastStop);

                    if (target.IsHudTarget)
                    {
                        Equal(NovelInputAction.None, router.ProcessRawFrame(
                            new[] { P(0, target.X, target.Y, PointerPhase.Began) },
                            isHud, W, H, 2.00, false, true));
                        Equal(NovelInputAction.None, router.ProcessRawFrame(
                            new[] { P(0, target.X, target.Y, PointerPhase.Ended) },
                            isHud, W, H, 2.05, false, true));
                        True(!router.SuppressUiForFastStop);
                    }
                }
            }
        }
    }

    private static void ExternalFastStartRejectsResidualMovedPreservesThreeFingerAndProtectsSuppressionAndOverlays()
    {
        const float W = 1600f;
        const float H = 900f;
        Func<PointerSample, bool> isHud = s =>
            (s.X >= 1270f && s.Y <= 60f) ||
            (s.X >= 1470f && s.Y >= 170f && s.Y <= 440f);

        // 1. Residual launch touch Moved/Stationary/Ended on F101 after HUD start MUST NOT stop traversal.
        {
            var router = new TouchInputRouter();
            var fastTraversal = new FastTraversalController();
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(0, 1530f, 345f, PointerPhase.Began) }, isHud, W, H, 1.00, false, true));
            fastTraversal.StartForward();
            router.NotifyExternalFastTraversalStarted();

            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(0, 1532f, 345f, PointerPhase.Moved) }, isHud, W, H, 1.02, true, true));
            True(fastTraversal.IsActive);
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(0, 1532f, 345f, PointerPhase.Stationary) }, isHud, W, H, 1.04, true, true));
            True(fastTraversal.IsActive);
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(0, 1532f, 345f, PointerPhase.Ended) }, isHud, W, H, 1.06, true, true));
            True(fastTraversal.IsActive);
            True(router.FastStopArmed);

            // A subsequent new Began stops immediately.
            Equal(NovelInputAction.StopFastTraversal, router.ProcessRawFrame(
                new[] { P(0, 600f, 450f, PointerPhase.Began) }, isHud, W, H, 1.10, true, true));
            fastTraversal.Stop();
            router.NotifyFastTraversalStopped();
            True(!fastTraversal.IsActive);
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(0, 600f, 450f, PointerPhase.Ended) }, isHud, W, H, 1.14, false, true));
        }

        // 2. Multi-finger stop + Canceled release + fingerId reuse + focus Reset recovery.
        {
            var router = new TouchInputRouter();
            router.NotifyExternalFastTraversalStarted();
            Equal(NovelInputAction.StopFastTraversal, router.ProcessRawFrame(
                new[] { P(1, 600f, 450f, PointerPhase.Began), P(2, 1320f, 25f, PointerPhase.Began) },
                isHud, W, H, 2.00, true, true));
            True(router.SuppressUiForFastStop);
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(1, 600f, 450f, PointerPhase.Ended), P(2, 1320f, 25f, PointerPhase.Stationary) },
                isHud, W, H, 2.04, false, true));
            True(router.SuppressUiForFastStop);
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(2, 1320f, 25f, PointerPhase.Canceled) },
                isHud, W, H, 2.08, false, true));
            True(router.SuppressUiForFastStop);
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                Array.Empty<PointerSample>(), isHud, W, H, 2.12, false, true));
            True(!router.SuppressUiForFastStop);

            // Immediate reuse of fingerId 1 after stop works normally.
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(1, 600f, 450f, PointerPhase.Began) }, isHud, W, H, 2.20, false, true));
            Equal(NovelInputAction.Advance, router.ProcessRawFrame(
                new[] { P(1, 600f, 450f, PointerPhase.Ended) }, isHud, W, H, 2.25, false, true));

            // Focus loss during external arm clears state cleanly and recovers on next frame.
            router.NotifyExternalFastTraversalStarted();
            True(router.FastStopArmed);
            router.Reset();
            True(!router.FastStopArmed);
            True(!router.SuppressUiForFastStop);
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                Array.Empty<PointerSample>(), isHud, W, H, 3.00, true, true));
            True(router.FastStopArmed);
        }

        // 3. Three-finger start (Forward & Rewind) preserves release protection even if external arm is called.
        foreach (var isForward in new[] { true, false })
        {
            var router = new TouchInputRouter();
            var fastTraversal = new FastTraversalController();
            var startX = isForward ? 900f : 400f;
            var endX = isForward ? 550f : 750f;
            var expectedStart = isForward ? NovelInputAction.StartFastForward : NovelInputAction.StartFastRewind;

            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[]
                {
                    P(0, startX, 450f, PointerPhase.Began),
                    P(1, startX + 20f, 450f, PointerPhase.Began),
                    P(2, startX + 40f, 450f, PointerPhase.Began)
                }, isHud, W, H, 4.00, false, true));
            Equal(expectedStart, router.ProcessRawFrame(
                new[]
                {
                    P(0, endX, 450f, PointerPhase.Moved),
                    P(1, endX + 20f, 450f, PointerPhase.Moved),
                    P(2, endX + 40f, 450f, PointerPhase.Moved)
                }, isHud, W, H, 4.06, false, true));
            if (isForward) fastTraversal.StartForward(); else fastTraversal.StartRewind();
            router.NotifyExternalFastTraversalStarted(); // Must NOT override _waitingForThreeFingerRelease!
            True(!router.FastStopArmed);

            // Launching fingers still held/moving MUST NOT stop traversal.
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[]
                {
                    P(0, endX - 10f, 450f, PointerPhase.Moved),
                    P(1, endX + 10f, 450f, PointerPhase.Stationary),
                    P(2, endX + 30f, 450f, PointerPhase.Ended)
                }, isHud, W, H, 4.10, true, true));
            True(fastTraversal.IsActive);
            True(!router.FastStopArmed);

            // All 3 fingers release -> now armed.
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[]
                {
                    P(0, endX - 10f, 450f, PointerPhase.Ended),
                    P(1, endX + 10f, 450f, PointerPhase.Ended)
                }, isHud, W, H, 4.15, true, true));
            True(router.FastStopArmed);
            Equal(NovelInputAction.StopFastTraversal, router.ProcessRawFrame(
                new[] { P(0, 600f, 450f, PointerPhase.Began) }, isHud, W, H, 4.20, true, true));
            fastTraversal.Stop();
            True(!fastTraversal.IsActive);
        }

        // 4. Natural stop on Choice / TIPS / Fragment / OP disarms router immediately so overlay taps are never swallowed.
        {
            var router = new TouchInputRouter();
            router.NotifyExternalFastTraversalStarted();
            True(router.FastStopArmed);
            router.NotifyFastTraversalStopped();
            True(!router.FastStopArmed);
            // OP full-screen tap (canInterceptUi=false, isHud=false) works as normal Advance after stop.
            Func<PointerSample, bool> opHit = _ => false;
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[] { P(0, 600f, 450f, PointerPhase.Began) }, opHit, W, H, 5.00, false, false));
            Equal(NovelInputAction.Advance, router.ProcessRawFrame(
                new[] { P(0, 600f, 450f, PointerPhase.Ended) }, opHit, W, H, 5.05, false, false));
            True(!router.SuppressUiForFastStop);
        }

        // 5. ScriptInputValidityPolicy.ShouldBypassInputSuppression keeps SuppressInput protection for everything except active gameplay/endroll StopFastTraversal.
        True(ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.StopFastTraversal, fastTraversalActive: true, canStopGameplayFastTraversal: true));
        True(!ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.StopFastTraversal, fastTraversalActive: false, canStopGameplayFastTraversal: true));
        // OP / Choice / TIPS / Fragment / Modal / Title -> canStopGameplayFastTraversal=false -> NEVER bypass!
        True(!ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.StopFastTraversal, fastTraversalActive: true, canStopGameplayFastTraversal: false));
        True(!ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.Advance, fastTraversalActive: true, canStopGameplayFastTraversal: true));
        True(!ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.PreviousTextBox, fastTraversalActive: true, canStopGameplayFastTraversal: true));
        True(!ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.OpenHistory, fastTraversalActive: true, canStopGameplayFastTraversal: true));
        True(!ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.ToggleTextWindow, fastTraversalActive: true, canStopGameplayFastTraversal: true));
        True(!ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.StartFastForward, fastTraversalActive: true, canStopGameplayFastTraversal: true));
        True(!ScriptInputValidityPolicy.ShouldBypassInputSuppression(
            NovelInputAction.StartFastRewind, fastTraversalActive: true, canStopGameplayFastTraversal: true));
    }

    private static void FastTraversalBoundaryPolicyStopsSameFrameAcrossAllOriginsAndMenusWithoutManualNotify()
    {
        // 1. Direct policy truth table: normal dialogue/waits/host-animations/endroll keep running;
        //    non-traversable overlays, Completed, and Faulted stop both Forward and Rewind.
        True(!ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Normal, BurikoBlockReason.Completed, canTraverseGameplay: false));
        True(!ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Forward, BurikoBlockReason.WaitForInput, canTraverseGameplay: true));
        True(!ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Forward, BurikoBlockReason.WaitForTime, canTraverseGameplay: true));
        True(!ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Forward, BurikoBlockReason.Host, canTraverseGameplay: true));
        True(!ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Rewind, BurikoBlockReason.WaitForInput, canTraverseGameplay: true));
        True(ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Forward, BurikoBlockReason.Host, canTraverseGameplay: false));
        True(ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Rewind, BurikoBlockReason.Host, canTraverseGameplay: false));
        True(ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Forward, BurikoBlockReason.Completed, canTraverseGameplay: true));
        True(ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
            FastTraversalMode.Forward, BurikoBlockReason.Faulted, canTraverseGameplay: true));

        // 2. Full 3 x 4 natural-stop matrix:
        //    (WaitForInput / WaitForTime / BlockingAnimation) x (Choice / TIPS / Fragment / OP)
        //    WITHOUT the test manually calling Stop() or NotifyFastTraversalStopped().
        //    The runtime-equivalent driver itself stops FastTraversalController via ModeChanged.
        const float W = 1600f;
        const float H = 900f;
        Func<PointerSample, bool> isHud = _ => false;
        var origins = new[] { "WaitForInput", "WaitForTime", "BlockingAnimation" };
        var menus = new[] { "Choice", "TIPS", "Fragment", "OP" };

        foreach (var origin in origins)
        {
            foreach (var menu in menus)
            {
                var router = new TouchInputRouter();
                var fastTraversal = new FastTraversalController(10f);
                var autoPlayback = new AutoPlaybackController();
                var touchFastActive = false;

                fastTraversal.ModeChanged += mode =>
                {
                    if (mode == FastTraversalMode.Normal)
                    {
                        touchFastActive = false;
                        router.NotifyFastTraversalStopped();
                    }
                    else
                    {
                        touchFastActive = true;
                    }
                };

                var driver = new BoundaryTransitionDriver(
                    origin,
                    menu,
                    fastTraversal,
                    autoPlayback);

                // Start fast-forward from HUD and arm touch router.
                True(autoPlayback.ToggleHudFastForward(fastTraversal));
                router.NotifyExternalFastTraversalStarted();
                True(fastTraversal.IsActive);
                True(router.FastStopArmed);
                True(touchFastActive);

                // Single Tick drives from origin into menu; runtime boundary guard MUST stop on this same frame!
                fastTraversal.Tick(0.016f, driver);
                True(driver.MenuVisible);
                True(!fastTraversal.IsActive);
                True(!touchFastActive);
                True(!router.FastStopArmed);

                // Operating the menu on the very next frame (e.g. SelectChoice / continue) MUST NOT inherit fast traversal.
                driver.OperateMenuAndAdvanceToNextWaitForInput();
                True(!driver.MenuVisible);
                var lineAfterMenu = driver.PostMenuDialogueIndex;
                for (var f = 0; f < 10; f++)
                {
                    fastTraversal.Tick(0.05f, driver);
                }
                True(!fastTraversal.IsActive);
                Equal(lineAfterMenu, driver.PostMenuDialogueIndex);

                // Subsequent tap in OP / story works normally without any stale fast-stop consumption.
                Equal(NovelInputAction.None, router.ProcessRawFrame(
                    new[] { P(0, 600f, 450f, PointerPhase.Began) }, isHud, W, H, 1.00, touchFastActive, false));
                Equal(NovelInputAction.Advance, router.ProcessRawFrame(
                    new[] { P(0, 600f, 450f, PointerPhase.Ended) }, isHud, W, H, 1.05, touchFastActive, false));
                True(!router.SuppressUiForFastStop);
            }
        }
    }

    private sealed class BoundaryTransitionDriver : INovelTraversalDriver
    {
        private readonly string _origin;
        private readonly string _menu;
        private readonly FastTraversalController _fastTraversal;
        private readonly AutoPlaybackController _autoPlayback;
        private bool _inMenu;
        private bool _postMenu;
        private BurikoBlockReason _blockReason;

        public BoundaryTransitionDriver(
            string origin,
            string menu,
            FastTraversalController fastTraversal,
            AutoPlaybackController autoPlayback)
        {
            _origin = origin;
            _menu = menu;
            _fastTraversal = fastTraversal;
            _autoPlayback = autoPlayback;
            _blockReason = origin == "WaitForTime"
                ? BurikoBlockReason.WaitForTime
                : origin == "BlockingAnimation"
                    ? BurikoBlockReason.Host
                    : BurikoBlockReason.WaitForInput;
        }

        public bool MenuVisible => _inMenu;
        public int PostMenuDialogueIndex { get; private set; }

        public bool StepForward()
        {
            if (_inMenu)
            {
                _autoPlayback.StopAll(_fastTraversal);
                return false;
            }

            if (_postMenu)
            {
                PostMenuDialogueIndex++;
                return true;
            }

            // Mirror HigurashiGameRuntime.StepForward + DriveRuntime boundary stop:
            // Transition from WaitForInput / WaitForTime / BlockingAnimation into Choice / TIPS / Fragment / OP.
            var skippedTimedWait = _blockReason == BurikoBlockReason.WaitForTime;
            var skippedBlockingAnimation = _origin == "BlockingAnimation" && _blockReason == BurikoBlockReason.Host;
            _inMenu = true;
            _blockReason = BurikoBlockReason.Host;

            var canTraverseGameplay = !_inMenu && !string.IsNullOrEmpty(_menu);
            if (ScriptInputValidityPolicy.ShouldStopActiveFastTraversalAtBoundary(
                    _fastTraversal.Mode, _blockReason, canTraverseGameplay))
            {
                _autoPlayback.StopAll(_fastTraversal);
                return false;
            }

            return skippedBlockingAnimation || skippedTimedWait;
        }

        public bool StepBackward() => false;

        public void OperateMenuAndAdvanceToNextWaitForInput()
        {
            _inMenu = false;
            _postMenu = true;
            _blockReason = BurikoBlockReason.WaitForInput;
            PostMenuDialogueIndex = 1;
        }
    }

    private static void ThreeFingerReleaseAfterNaturalStopStaysDisarmedAcrossEndedCanceledFocusAndReuse()
    {
        const float W = 1600f;
        const float H = 900f;
        Func<PointerSample, bool> isHud = _ => false;

        foreach (var isForward in new[] { true, false })
        {
            foreach (var releasePhase in new[] { PointerPhase.Ended, PointerPhase.Canceled })
            {
                var router = new TouchInputRouter();
                var fastTraversal = new FastTraversalController();
                var fastActive = false;
                fastTraversal.ModeChanged += mode =>
                {
                    if (mode == FastTraversalMode.Normal)
                    {
                        fastActive = false;
                        router.NotifyFastTraversalStopped();
                    }
                    else
                    {
                        fastActive = true;
                    }
                };

                var startX = isForward ? 900f : 400f;
                var endX = isForward ? 550f : 750f;
                var expectedAction = isForward ? NovelInputAction.StartFastForward : NovelInputAction.StartFastRewind;

                // 3-finger swipe starts fast traversal (_waitingForThreeFingerRelease = true).
                Equal(NovelInputAction.None, router.ProcessRawFrame(
                    new[]
                    {
                        P(0, startX, 450f, PointerPhase.Began),
                        P(1, startX + 20f, 450f, PointerPhase.Began),
                        P(2, startX + 40f, 450f, PointerPhase.Began)
                    }, isHud, W, H, 1.00, fastActive, true));
                Equal(expectedAction, router.ProcessRawFrame(
                    new[]
                    {
                        P(0, endX, 450f, PointerPhase.Moved),
                        P(1, endX + 20f, 450f, PointerPhase.Moved),
                        P(2, endX + 40f, 450f, PointerPhase.Moved)
                    }, isHud, W, H, 1.05, fastActive, true));
                if (isForward) fastTraversal.StartForward(); else fastTraversal.StartRewind();
                True(fastActive);
                True(!router.FastStopArmed);

                // Before the 3 fingers lift, traversal stops naturally (menu / boundary).
                fastTraversal.Stop();
                True(!fastActive);
                True(!router.FastStopArmed);

                // Partial release: 2 fingers lift, 1 remains -> still disarmed.
                Equal(NovelInputAction.None, router.ProcessRawFrame(
                    new[]
                    {
                        P(0, endX, 450f, releasePhase),
                        P(1, endX + 20f, 450f, releasePhase),
                        P(2, endX + 40f, 450f, PointerPhase.Stationary)
                    }, isHud, W, H, 1.08, fastActive, true));
                True(!router.FastStopArmed);

                // Final finger releases while fastTraversalActive == false -> MUST stay disarmed (P3-R1)!
                Equal(NovelInputAction.None, router.ProcessRawFrame(
                    new[] { P(2, endX + 40f, 450f, releasePhase) },
                    isHud, W, H, 1.12, fastActive, true));
                True(!router.FastStopArmed);
                True(!fastTraversal.IsActive);

                // Next frame: immediate fingerId reuse (0) works cleanly as a single tap.
                Equal(NovelInputAction.None, router.ProcessRawFrame(
                    new[] { P(0, 600f, 450f, PointerPhase.Began) },
                    isHud, W, H, 1.20, fastActive, true));
                Equal(NovelInputAction.Advance, router.ProcessRawFrame(
                    new[] { P(0, 600f, 450f, PointerPhase.Ended) },
                    isHud, W, H, 1.25, fastActive, true));
            }
        }

        // Focus loss while waiting for 3-finger release after natural stop stays clean.
        {
            var router = new TouchInputRouter();
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                new[]
                {
                    P(0, 900f, 450f, PointerPhase.Began),
                    P(1, 920f, 450f, PointerPhase.Began),
                    P(2, 940f, 450f, PointerPhase.Began)
                }, isHud, W, H, 2.00, false, true));
            Equal(NovelInputAction.StartFastForward, router.ProcessRawFrame(
                new[]
                {
                    P(0, 550f, 450f, PointerPhase.Moved),
                    P(1, 570f, 450f, PointerPhase.Moved),
                    P(2, 590f, 450f, PointerPhase.Moved)
                }, isHud, W, H, 2.05, false, true));
            router.NotifyFastTraversalStopped();
            router.Reset();
            True(!router.FastStopArmed);
            Equal(NovelInputAction.None, router.ProcessRawFrame(
                Array.Empty<PointerSample>(), isHud, W, H, 2.10, false, true));
            True(!router.FastStopArmed);
        }
    }

    private static void ChapterBundleIdentifierPolicyRejectsSingleOverrideForAllModeAndPreservesDefaults()
    {
        // 1. "all" with empty or whitespace custom ID resolves 8 distinct default Bundle IDs.
        var allDefaults = new HashSet<string>(StringComparer.Ordinal);
        for (var ep = 1; ep <= 8; ep++)
        {
            var idEmpty = HigurashiChapterProfiles.ResolveBuildBundleIdentifier("all", ep, string.Empty);
            var idSpaces = HigurashiChapterProfiles.ResolveBuildBundleIdentifier("all", ep, "   ");
            Equal($"com.bugjump.higurashi.ep{ep:00}", idEmpty);
            Equal(idEmpty, idSpaces);
            True(allDefaults.Add(idEmpty));
        }
        Equal(8, allDefaults.Count);

        // 2. "all" with a non-empty custom Bundle ID MUST throw before building.
        var rejected = false;
        try
        {
            HigurashiChapterProfiles.ResolveBuildBundleIdentifier("all", 1, "com.example.shared");
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        True(rejected);

        // 3. Single-chapter builds keep both default IDs and custom override support.
        Equal("com.bugjump.higurashi.ep07",
            HigurashiChapterProfiles.ResolveBuildBundleIdentifier("07", 7, null));
        Equal("com.custom.ep07",
            HigurashiChapterProfiles.ResolveBuildBundleIdentifier("07", 7, " com.custom.ep07 "));
    }

    private sealed class DictionaryScriptRepository : IBurikoScriptRepository
    {
        private readonly Dictionary<string, CompiledScriptContainer> _scripts;

        public DictionaryScriptRepository(params (string Name, CompiledScriptContainer Script)[] scripts)
        {
            _scripts = scripts.ToDictionary(item => item.Name, item => item.Script, StringComparer.OrdinalIgnoreCase);
        }

        public CompiledScriptContainer Load(string scriptName)
        {
            return _scripts.TryGetValue(scriptName, out var script)
                ? script
                : throw new FileNotFoundException(scriptName);
        }
    }

    private sealed class CapturingHost : IBurikoHost
    {
        public string LastDialogue { get; private set; }
        public int PresentationCommitCount { get; private set; }
        public List<bool> SavingValidityEvents { get; } = new List<bool>();

        public BurikoHostResponse Execute(BurikoOperationInvocation invocation, BurikoMemory memory)
        {
            if (invocation.Specification.Code == 13)
            {
                SavingValidityEvents.Add(invocation.Arguments[0].AsBool(memory));
            }
            else if (invocation.Specification.Code == 17)
            {
                LastDialogue = invocation.Arguments[1].AsString(memory);
            }

            return BurikoHostResponse.Continue;
        }

        public void CommitPendingPresentation()
        {
            PresentationCommitCount++;
        }
    }
}
