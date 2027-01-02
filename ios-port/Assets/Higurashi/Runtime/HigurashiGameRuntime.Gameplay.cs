using System;
using Higurashi.IOS.Playback;
using Higurashi.IOS.Runtime.Diagnostics;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    public sealed partial class HigurashiGameRuntime
    {
        private GUIStyle _hudStyle;

        private void DrawMessageWindow()
        {
            var content = GetContentRect();
            content.position += _host.WindowPresentationOffset * (content.height / 480f);
            var windowFade = _host.WindowOpacity;
            var dialogueWidth = content.width * .90f;
            var speaker = NormalizeSizeTagsForDraw(_host.Speaker ?? string.Empty, _speakerStyle);
            var speakerHeight = speaker.Length == 0 ? 0f :
                Mathf.Max(content.height * .041f, _speakerStyle.CalcHeight(new GUIContent(speaker), dialogueWidth));
            var topPadding = content.height * (speakerHeight > 0f ? .023f : .046f);
            var bottomPadding = content.height * .02f;
            var reserved = topPadding + speakerHeight + bottomPadding;
            var maximum = content.height * .55f;
            var body = MeasureAdvBody(dialogueWidth, maximum - reserved);
            var height = Mathf.Clamp(reserved + _advTextHeight, content.height * AdvBand, maximum);
            var rect = new Rect(content.x, content.yMax - height, content.width, height);
            _messageTop = rect.y;
            DrawMessageBackdrop(rect, content, windowFade);

            var left = rect.x + content.width * .05f;
            var top = rect.y + topPadding;
            var previousGuiColor = GUI.color;
            GUI.color = new Color(previousGuiColor.r, previousGuiColor.g,
                previousGuiColor.b, previousGuiColor.a * windowFade);
            if (speakerHeight > 0f)
            {
                DrawDialogueLabel(new Rect(left, top, dialogueWidth, speakerHeight),
                    speaker, _speakerStyle, true);
                top += speakerHeight;
            }
            var previousDialogueColor = body.normal.textColor;
            body.normal.textColor = _host.DialogueColor;
            DrawDialogueLabel(
                new Rect(left, top, dialogueWidth, rect.yMax - top - bottomPadding),
                NormalizeSizeTagsForDraw(
                    _host.VisibleDialogue + (_host.IsDialogueRevealComplete ? "　▼" : string.Empty),
                    body),
                body, true);
            body.normal.textColor = previousDialogueColor;
            GUI.color = previousGuiColor;
        }

        private GUIStyle _advStyle;
        private string _advFullText;
        private int _advRequestedSize;
        private float _advWidth, _advAvailableHeight, _advTextHeight;

        // Reserve the completion marker before reveal begins. Only shrink an oversized
        // block after exhausting the available height, without changing the user's setting.
        private GUIStyle MeasureAdvBody(float width, float availableHeight)
        {
            var requested = _dialogueStyle.fontSize;
            if (_advStyle != null && _advFullText == _host.Dialogue && _advRequestedSize == requested &&
                _advWidth == width && _advAvailableHeight == availableHeight)
                return _advStyle;

            if (_advStyle == null) _advStyle = new GUIStyle(_dialogueStyle);
            _advFullText = _host.Dialogue;
            _advRequestedSize = requested;
            _advWidth = width;
            _advAvailableHeight = availableHeight;
            var text = _advFullText + "　▼";
            var low = 1;
            var high = requested;
            // Try the requested size first. Search only if that would clip lines.
            _advTextHeight = MeasureAdvHeight(text, width, requested);
            if (_advTextHeight > availableHeight)
            {
                while (low < high)
                {
                    var size = (low + high + 1) / 2;
                    if (MeasureAdvHeight(text, width, size) <= availableHeight)
                        low = size;
                    else
                        high = size - 1;
                }
                _advTextHeight = MeasureAdvHeight(text, width, low);
            }
            return _advStyle;
        }

        private float MeasureAdvHeight(string text, float width, int size)
        {
            _advStyle.fontSize = size;
            var normalized = NormalizeSizeTagsForDraw(text, _advStyle);
            return _advStyle.CalcHeight(new GUIContent(normalized), width);
        }

        // All eight PC ADV filters are 1920x1080 with transparent rows 0..785.
        private const float AdvBand = 294f / 1080f;
        private float _messageTop;
        private Texture2D _defaultAdvFilter;

        private void DrawMessageBackdrop(Rect rect, Rect content, float fade)
        {
            var texture = _host.WindowBackgroundTexture;
            if (texture == null)
            {
                if (_defaultAdvFilter == null)
                    _defaultAdvFilter = _host.GetInterfaceTexture("windo_filter_adv");
                texture = _defaultAdvFilter;
            }
            var alpha = Mathf.Clamp01(_settings.windowOpacity / 100f) * fade;
            if (texture == null)
            {
                FillRect(rect, new Color(.03f, .03f, .03f, alpha));
                return;
            }
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (texture == _defaultAdvFilter ||
                string.Equals(texture.name, "windo_filter_adv", StringComparison.OrdinalIgnoreCase))
            {
                // At 4:3 take the central part of the 16:9 filter, never the scene.
                var fraction = Mathf.Min(1f, content.width / (content.height * (16f / 9f)));
                DrawTextureRegion(rect, texture, new Rect((1f - fraction) * .5f, 0f, fraction, AdvBand));
            }
            else
            {
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            }
            GUI.color = previous;
        }

        // Draw and touch routing must use identical rectangles. Measure the full dialogue,
        // not the revealed prefix, so the rail stays put while glyphs appear.
        private readonly struct HudLayout
        {
            private readonly Rect _stage;
            private readonly float _railTop;

            public HudLayout(Rect stage, float messageTop)
            {
                _stage = stage;
                _railTop = Mathf.Clamp(messageTop - .305f * stage.height,
                    stage.y + .11f * stage.height, stage.y + .42f * stage.height);
            }

            // Leave invisible padding around each face. Both input paths use the full
            // hit box, with the original target height even on a short phone screen.
            public Rect Rail(int row) => new Rect(_stage.x + .893f * _stage.width,
                _railTop + row * .0725f * _stage.height, .099f * _stage.width, .0675f * _stage.height);

            public Rect Quick(int index) => new Rect(_stage.x + (.749f + index * .124f) * _stage.width,
                _stage.y + .0185f * _stage.height, .119f * _stage.width, .065f * _stage.height);
        }

        private HudLayout GetHudLayout()
        {
            var stage = GetContentRect();
            return new HudLayout(stage, _host.WindowVisible && _messageTop > stage.y
                ? _messageTop : stage.yMax);
        }

        private bool GameplayControlsVisible => _host != null && _host.GameplayUiVisible &&
            (_host.SavingEnabled || _host.TipReading) && _host.InterfaceEnabled &&
            !IsModalVisible && !_host.ChoiceVisible && !_host.CreditsVisible &&
            !_host.ChapterPreviewVisible && !_host.HistoryVisible && !_host.TitleVisible &&
            !_host.TipsChapterVisible && !_host.TipsListVisible &&
            !_host.FragmentChapterVisible && !_host.FragmentListVisible;

        private void DrawGameplayControls()
        {
            if (!GameplayControlsVisible)
            {
                return;
            }

            var suppressForFastStop = _touchInput != null && _touchInput.SuppressUiForFastStop;
            var layout = GetHudLayout();
            if (HudButton(layout.Rail(0), _autoMode ? "自动中" : "自动", suppressForFastStop, _autoMode))
            {
                ToggleAutoMode();
                SuppressInput();
            }
            if (HudButton(layout.Rail(1),
                    _fastTraversal.IsActive ? "停止" : "快进", suppressForFastStop, _fastTraversal.IsActive))
            {
                if (_fastTraversal.IsActive)
                {
                    _autoPlayback.ToggleHudFastForward(_fastTraversal);
                }
                else if (ScriptInputValidityPolicy.CanStartFastForward(
                             _runtime.CanInput, _runtime.CanSkip, _host.EndrollVisible))
                {
                    if (_autoPlayback.ToggleHudFastForward(_fastTraversal))
                    {
                        _host.StopVoices();
                        _host.HistoryVisible = false;
                        SyncTouchInputTraversalState();
                        if (_touchInput != null)
                        {
                            _touchInput.NotifyExternalFastTraversalStarted();
                        }
                    }
                }
                else
                {
                    HigurashiDiagnosticLog.Info("Input",
                        "Blocked HUD fast-forward canInput=" + _runtime.CanInput +
                        " canSkip=" + _runtime.CanSkip + " " + RuntimeLocation());
                }
                SuppressInput();
            }
            if (HudButton(layout.Rail(2), "记录", suppressForFastStop))
            {
                _autoPlayback.StopAll(_fastTraversal);
                _host.HistoryVisible = !_host.HistoryVisible;
                if (_host.HistoryVisible)
                {
                    _historyAutoScrollPending = true;
                }
                SuppressInput();
            }
            if (HudButton(layout.Rail(3), "菜单", suppressForFastStop))
            {
                _systemMenuVisible = true;
                _autoPlayback.StopFastTraversal(_fastTraversal);
                _autoPlayback.OnOverlayOrPauseSuspended();
                SuppressInput();
            }

            if (_host.SavingEnabled)
            {
                if (HudButton(layout.Quick(0), "快速保存", suppressForFastStop))
                {
                    SaveQuickGame();
                    SuppressInput();
                }
                if (HudButton(layout.Quick(1), "快速读取", suppressForFastStop))
                {
                    LoadLatestQuickGame();
                    SuppressInput();
                }
            }
        }

        private bool HudButton(Rect rect, string text, bool suppressForFastStop, bool selected = false)
        {
            var face = Relative(rect, .065f, .1f, .87f, .8f);
            GUI.DrawTexture(face, selected ? _skin.HudActive : _skin.Hud);
            _hudStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(face.height * .42f));
            return GUI.Button(rect, text, _hudStyle) && !suppressForFastStop;
        }
    }
}
