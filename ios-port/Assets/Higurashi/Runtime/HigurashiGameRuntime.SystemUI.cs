using System;
using System.Collections.Generic;
using Higurashi.IOS.Buriko;
using Higurashi.IOS.Persistence;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    public sealed partial class HigurashiGameRuntime
    {
        private enum ToastKind { Status, Success, Error }

        private ToastKind _toastKind;
        private GUIStyle _headerNoticeStyle;
        private GUIStyle _scrollTrack;
        private GUIStyle _scrollThumb;
        private GUIStyle _systemText;
        private GUIStyle _systemDetail;
        private GUIStyle _systemStep;
        private GUIStyle _systemMeta;
        private readonly PanelScroll _historyScroll = new PanelScroll();
        private readonly PanelScroll _errorScroll = new PanelScroll();
        private readonly List<HistoryRow> _historyRows = new List<HistoryRow>();
        private int _historyFont;
        private float _historyWidth, _historyHeight;
        private string _lastDiagnostic;
        private static readonly string[] ImportSteps = { "选择文件", "验证数据包", "解压与校验", "准备启动" };
        private static readonly Color SystemRed = new Color(.87f, .17f, .15f);
        private static readonly Color SystemMuted = new Color(.82f, .74f, .74f);
        private static readonly Color SystemPaper = new Color(.055f, .033f, .038f, .88f);

        private void CreateSystemStyles()
        {
            _scrollTrack = new GUIStyle();
            _scrollThumb = new GUIStyle
            {
                normal = { background = _skin.ScrollThumb },
                hover = { background = _skin.ScrollThumb },
                active = { background = _skin.ScrollThumb }
            };
            _systemText = MakeStyle(1, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _systemText.wordWrap = true;
            _systemDetail = MakeStyle(1, TextAnchor.UpperLeft, FontStyle.Normal, SystemMuted);
            _systemDetail.wordWrap = true;
            _systemDetail.richText = false;
            _systemStep = MakeStyle(1, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _systemMeta = MakeStyle(1, TextAnchor.MiddleRight, FontStyle.Normal, SystemMuted);
            _toastStyle = MakeStyle(GetGuiSafeArea().height * .025f, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _toastStyle.wordWrap = true;
            _toastStyle.richText = false;
            _headerNoticeStyle = new GUIStyle(_toastStyle) { wordWrap = true, richText = false };
        }

        // The text surface and the slider have separate hit areas. A drag starting
        // on the slider is handled only by IMGUI, never by the touch delta path.
        private sealed class PanelScroll
        {
            public Rect View;
            public float Offset;
            public bool Dragged;
            private int _finger = -1;
            private float _travel;

            public void Reset()
            {
                View = new Rect();
                Offset = _travel = 0f;
                _finger = -1;
                Dragged = false;
            }

            public void UpdateTouch()
            {
                if (UnityEngine.Input.touchCount != 1)
                {
                    _finger = -1;
                    return;
                }
                var touch = UnityEngine.Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    var point = new Vector2(touch.position.x, Screen.height - touch.position.y);
                    _finger = View.Contains(point) ? touch.fingerId : -1;
                    Dragged = false;
                    _travel = 0f;
                }
                if (_finger != touch.fingerId || touch.phase != TouchPhase.Moved) return;
                _travel += Mathf.Abs(touch.deltaPosition.y);
                if (_travel > Mathf.Max(4f, View.height * .012f)) Dragged = true;
                if (Dragged) Offset = Mathf.Max(0f, Offset + touch.deltaPosition.y);
            }
        }

        private void UpdatePanelTouchScroll()
        {
            if (_runtime == null || _runtime.BlockReason == BurikoBlockReason.Faulted)
                _errorScroll.UpdateTouch();
            else if (_host != null && _host.HistoryVisible)
                _historyScroll.UpdateTouch();
        }

        private void BeginTextPanel(PanelScroll scroll, Rect viewport, float height, bool atEnd = false)
        {
            scroll.View = viewport;
            var max = Mathf.Max(0f, height - viewport.height);
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && viewport.Contains(ev.mousePosition) && max > 0f)
            {
                scroll.Offset += ev.delta.y * viewport.height * .06f;
                ev.Use();
            }
            scroll.Offset = atEnd ? max : Mathf.Clamp(scroll.Offset, 0f, max);
            if (max > 0f)
            {
                var width = viewport.height * .062f;
                var rail = new Rect(viewport.xMax, viewport.y, width, viewport.height);
                FillRect(Relative(rail, .45f, 0f, .10f, 1f), new Color(.66f, .43f, .45f, .66f));
                _scrollTrack.fixedWidth = width;
                _scrollThumb.fixedWidth = width;
                _scrollThumb.fixedHeight = Mathf.Max(width * 1.5f, rail.height * rail.height / height);
                scroll.Offset = GUI.VerticalSlider(rail, scroll.Offset, 0f, max, _scrollTrack, _scrollThumb);
            }
            GUI.BeginGroup(viewport);
        }

        private readonly struct HistoryRow
        {
            public readonly string Source;
            public readonly string Text;
            public readonly float Height;

            public HistoryRow(string source, GUIStyle style, float width, float minimum)
            {
                Source = source;
                Text = NormalizeSizeTagsForDraw(source, style);
                Height = Mathf.Max(minimum, style.CalcHeight(new GUIContent(Text), width));
            }
        }

        private void DrawHistory()
        {
            var stage = ContentPage("剧情记录", "轻触有语音的记录可重播");
            var paper = Relative(stage, .09f, .19f, .82f, .64f);
            FillRect(paper, SystemPaper);
            var viewport = Relative(paper, .025f, .035f, .90f, .93f);
            var gap = stage.height * .018f;
            var lines = _host.History;
            // Re-measure only changed entries. The host also shifts its 500-line buffer
            // and restores complete histories on rewind without changing the count.
            if (_historyWidth != viewport.width || _historyHeight != viewport.height ||
                _historyFont != _historyStyle.fontSize)
            {
                _historyWidth = viewport.width;
                _historyHeight = viewport.height;
                _historyFont = _historyStyle.fontSize;
                _historyRows.Clear();
            }
            if (_historyRows.Count > lines.Count)
                _historyRows.RemoveRange(lines.Count, _historyRows.Count - lines.Count);
            var height = 0f;
            for (var i = 0; i < lines.Count; i++)
            {
                if (i == _historyRows.Count) _historyRows.Add(default);
                if (_historyRows[i].Source != lines[i] || _historyRows[i].Height <= 0f)
                    _historyRows[i] = new HistoryRow(lines[i] ?? string.Empty, _historyStyle,
                        viewport.width, stage.height * .055f);
                height += _historyRows[i].Height + gap;
            }
            BeginTextPanel(_historyScroll, viewport, height, _historyAutoScrollPending);
            _historyAutoScrollPending = false;
            var y = gap * .5f - _historyScroll.Offset;
            for (var i = 0; i < _historyRows.Count && y < viewport.height; i++)
            {
                var row = _historyRows[i];
                if (y + row.Height >= 0f)
                {
                    var rect = new Rect(0f, y, viewport.width, row.Height);
                    if (GUI.Button(rect, GUIContent.none, GUIStyle.none) &&
                        !_historyScroll.Dragged && _host.ReplayHistoryVoice(i))
                        ShowToast("正在重播该句语音");
                    GUI.Label(rect, row.Text, _historyStyle);
                    GUI.DrawTexture(new Rect(0f, rect.yMax + gap * .5f, rect.width,
                        Mathf.Max(1f, stage.height / 900f)), _skin.GuideLine);
                }
                y += row.Height + gap;
            }
            GUI.EndGroup();
            if (lines.Count == 0)
                SystemLabel(paper, "暂无剧情记录", stage.height * .029f, SystemMuted);
            if (SurfaceButton(Relative(stage, .375f, .88f, .25f, .08f), "关闭", stage.height * .027f))
            {
                _host.HistoryVisible = false;
                _historyAutoScrollPending = false;
                SuppressInput();
            }
        }

        private void ShowSaveToast(SaveAttemptResult result, string success)
        {
            ShowToast(SaveFlowPolicy.SaveResultToast(result, success),
                result == SaveAttemptResult.Saved ? ToastKind.Success : ToastKind.Error);
        }

        private void ShowToast(string message, ToastKind kind = ToastKind.Status)
        {
            _toast = message ?? string.Empty;
            _toastKind = kind;
            _toastUntil = Time.unscaledTime + 2.4f;
        }

        private void DrawHeaderNotice(Rect stage)
        {
            var h = stage.height;
            var size = .024f * h;
            _headerNoticeStyle.fontSize = Mathf.RoundToInt(size);
            var measured = _headerNoticeStyle.CalcSize(new GUIContent(_toast)).x;
            var width = Mathf.Clamp(measured + .18f * h, .33f * stage.width, .64f * stage.width);
            var band = new Rect(stage.xMax - width, stage.y + .03f * h, width, .06f * h);
            GUI.DrawTexture(band, _toastKind == ToastKind.Error ? _skin.NoticeError : _skin.Notice);
            var area = new Rect(band.x + .13f * h, band.y, width - .15f * h, band.height);
            FitContent(_headerNoticeStyle, _toast, area, size);
            GUI.Label(area, _toast, _headerNoticeStyle);
        }

        private void DrawToast()
        {
            if (string.IsNullOrEmpty(_toast) || Time.unscaledTime >= _toastUntil) return;
            var stage = _host == null ? GetGuiSafeArea() : GetContentRect();
            if (_saveLoadVisible || _settingsVisible)
            {
                DrawHeaderNotice(stage);
                return;
            }
            var h = stage.height;
            var width = Mathf.Min(stage.width * .82f, .84f * h);
            // Keep the notification within the fitted picture, off all interactive rows.
            var rect = new Rect(stage.center.x - width / 2f, stage.y + .106f * h, width, .072f * h);
            if (_host != null && _host.TipsListVisible)
            {
                rect = Relative(stage, .05f, .835f, .90f, .04f);
            }
            else if (_host != null && _host.FragmentListVisible)
            {
                rect = Relative(MenuCanvas(stage), .105f, .833f, .79f, .05f);
            }
            else if (GameplayControlsVisible)
            {
                var layout = GetHudLayout();
                var right = layout.Rail(0).x - .01f * h;
                rect.x = Mathf.Min(rect.x, right - rect.width);
            }
            var accent = _toastKind == ToastKind.Success ? new Color(.45f, .86f, .67f) :
                _toastKind == ToastKind.Error ? new Color(1f, .26f, .22f) : new Color(.94f, .71f, .48f);
            FillRect(rect, new Color(.045f, .025f, .027f, .96f));
            FillRect(new Rect(rect.x, rect.y, .005f * h, rect.height), accent);
            var text = Relative(rect, .025f, .035f, .95f, .93f);
            FitContent(_toastStyle, _toast, text, h * .025f);
            GUI.Label(text, _toast, _toastStyle);
        }

        private void SystemLabel(Rect area, string text, float size, Color color)
        {
            _systemText.normal.textColor = color;
            FitContent(_systemText, text, area, size);
            GUI.Label(area, text, _systemText);
        }

        private Rect DrawSystemPage(string title)
        {
            var stage = GetGuiSafeArea();
            FillRect(stage, new Color(.035f, .024f, .031f));
            DrawMenuHeader(stage, title);
            _systemMeta.fontSize = Mathf.RoundToInt(stage.height * .024f);
            GUI.Label(Relative(stage, .36f, .03f, .60f, .06f),
                HigurashiActiveChapter.Profile.FullChineseTitle + "　／　移植版", _systemMeta);
            return stage;
        }

        private void DrawFaultScreen(bool startup)
        {
            var stage = DrawSystemPage(startup ? "游戏启动异常" : "游戏运行异常");
            var h = stage.height;
            SystemLabel(Relative(stage, .07f, .16f, .86f, .10f),
                startup ? "当前章节无法启动" : "当前章节无法继续运行", h * .04f, Color.white);
            SystemLabel(Relative(stage, .06f, .27f, .88f, .07f),
                "请检查数据包是否与当前章节一致。重新导入不会删除存档。", h * .025f, SystemMuted);
            DrawDiagnostic(Relative(stage, .12f, .37f, .76f, .34f), _runtimeStatus);
            if (SurfaceButton(Relative(stage, .34f, .78f, .32f, .09f), "重新选择数据包", .029f * h))
            {
                if (!startup) AbandonFailedInitialization(_runtimeStatus);
                BeginDataPackSelection();
            }
        }

        private void DrawDiagnostic(Rect panel, string status)
        {
            if (status != _lastDiagnostic)
            {
                _errorScroll.Reset();
                _lastDiagnostic = status;
            }
            FillRect(panel, SystemPaper);
            FillRect(Relative(panel, 0f, 0f, .005f, 1f), SystemRed);
            var view = Relative(panel, .026f, .08f, .92f, .84f);
            _systemDetail.fontSize = Mathf.RoundToInt(GetGuiSafeArea().height * .023f);
            var text = string.IsNullOrWhiteSpace(status) ? "没有更多诊断信息" : status;
            var height = Mathf.Max(view.height, _systemDetail.CalcHeight(new GUIContent(text), view.width));
            BeginTextPanel(_errorScroll, view, height);
            GUI.Label(new Rect(0f, -_errorScroll.Offset, view.width, height), text, _systemDetail);
            GUI.EndGroup();
        }

        private void DrawImportScreen()
        {
            var starting = _startupLifecycle.IsInitializationStatusVisible;
            if (starting && _initializationFailed)
            {
                DrawFaultScreen(true);
                return;
            }

            var stage = DrawSystemPage("数据包导入");
            var h = stage.height;
            var state = _dataPack.ReadDisplayState();
            var status = state.Status;
            var running = state.Running;
            var ready = starting || state.Succeeded;
            var failed = !ready && !running && IsImportFailure(status);
            var picking = _dataPackFilePicker != null && _dataPackFilePicker.IsPresenting;
            var extracting = ContainsImportText(status, "解压");
            var step = ready ? 3 : extracting || (failed && state.Total > 0) ? 2 :
                running || ContainsImportText(status, "导入失败") ? 1 : 0;
            // The byte counter can reach 100% before verification and the atomic swap.
            var progress = ready ? 1f : running ? Mathf.Clamp(state.Progress, 0f, .99f) : 0f;
            var headline = ready ? "正在启动游戏" :
                failed ? "导入失败，请重新选择本篇数据包" :
                extracting ? "正在解压并校验" :
                ContainsImportText(status, "读取文件清单") ? "正在读取文件清单" :
                running ? "正在验证数据包" :
                picking ? "正在等待文件选择" :
                ContainsImportText(status, "已取消") ? "已取消选择，可重新选择数据包" :
                "请选择对应章节的数据包";

            SystemLabel(Relative(stage, .05f, .135f, .9f, .08f),
                HigurashiActiveChapter.Profile.DataPackFileName, h * .031f, Color.white);
            DrawImportSteps(Relative(stage, .09f, .255f, .82f, .14f), step);
            if (running || ready)
                headline += "　" + Mathf.RoundToInt(progress * 100f) + "%";
            SystemLabel(Relative(stage, .05f, .43f, .90f, .10f), headline,
                .034f * h, failed ? new Color(1f, .58f, .55f) : Color.white);
            DrawImportProgressBar(Relative(stage, .10f, .565f, .80f, .029f), progress);

            if (failed)
                DrawDiagnostic(Relative(stage, .10f, .625f, .80f, .145f), status);
            else if (running && extracting && state.Total > 0)
            {
                var file = state.File ?? string.Empty;
                if (file.Length > 58)
                {
                    var start = file.Length - 57;
                    if (char.IsLowSurrogate(file[start])) start++;
                    file = "…" + file.Substring(start);
                }
                SystemLabel(Relative(stage, .09f, .63f, .82f, .075f), file, .021f * h, SystemMuted);
                SystemLabel(Relative(stage, .08f, .74f, .84f, .075f),
                    state.Index.ToString("N0") + " / " + state.Total.ToString("N0") + " 个文件",
                    .026f * h, Color.white);
            }
            else
            {
                var detail = ready ? "正在准备游戏资源" :
                    running && state.Progress >= .1f ? "整包校验已通过，正在读取清单" :
                    running ? "正在核对整包 SHA-256 指纹" :
                    "请选择完整的本章 ZIP 文件，导入时将校验整包与每个文件。";
                SystemLabel(Relative(stage, .06f, .64f, .88f, .09f), detail, .024f * h, SystemMuted);
            }

            if (!ready && !running && !picking &&
                SurfaceButton(Relative(stage, .34f, .81f, .32f, .09f),
                    failed ? "重新选择数据包" : "选择数据包", h * .029f, failed))
                BeginDataPackSelection();
        }

        private void DrawImportSteps(Rect area, int active)
        {
            var size = area.height * .48f;
            var line = new Rect(area.x + area.width * .125f, area.y + size * .5f,
                area.width * .75f, Mathf.Max(1f, size * .04f));
            FillRect(line, new Color(.38f, .29f, .30f));
            if (active > 0) FillRect(Relative(line, 0f, 0f, active / 3f, 1f), SystemRed);
            for (var i = 0; i < ImportSteps.Length; i++)
            {
                var box = Relative(area, i * .25f, 0f, .25f, 1f);
                var marker = new Rect(box.center.x - size * .5f, box.y, size, size);
                FillRect(marker, i <= active ? SystemRed : new Color(.37f, .30f, .31f));
                FillRect(Inset(marker, Mathf.Max(1f, size * .035f)),
                    i == active ? SystemRed : i < active ? new Color(.45f, .05f, .05f) : SystemPaper);
                _systemStep.normal.textColor = i <= active ? Color.white : SystemMuted;
                _systemStep.fontSize = Mathf.RoundToInt(size * .42f);
                GUI.Label(marker, (i + 1).ToString("00"), _systemStep);
                _systemStep.fontSize = Mathf.RoundToInt(size * .35f);
                GUI.Label(Relative(box, 0f, .53f, 1f, .47f), ImportSteps[i], _systemStep);
            }
        }

        private void DrawImportProgressBar(Rect rect, float progress)
        {
            FillRect(rect, new Color(.55f, .37f, .38f));
            var inner = Inset(rect, Mathf.Max(1f, rect.height * .07f));
            FillRect(inner, new Color(.12f, .07f, .08f));
            if (progress > 0f)
                GUI.DrawTexture(Relative(inner, 0f, 0f, progress, 1f), _skin.ImportFill);
        }

        private static bool IsImportFailure(string status)
        {
            return ContainsImportText(status, "导入失败") ||
                   ContainsImportText(status, "未找到所选数据包") ||
                   ContainsImportText(status, "复制数据包失败") ||
                   ContainsImportText(status, "无法打开 iOS 文件选择器") ||
                   ContainsImportText(status, "不支持 iOS 文件选择器") ||
                   ContainsImportText(status, "未能读取所选文件") ||
                   ContainsImportText(status, "没有选中数据包");
        }

        private static bool ContainsImportText(string value, string expected)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
