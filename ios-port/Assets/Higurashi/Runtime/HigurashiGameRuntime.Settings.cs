using System;
using System.Globalization;
using Higurashi.IOS.Compatibility;
using Higurashi.IOS.Runtime.Diagnostics;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    public sealed partial class HigurashiGameRuntime
    {
        private GUIStyle _surfaceStyle;
        private GUIStyle _selectedSurfaceStyle;
        private GUIStyle _percentStyle;
        private GUIStyle _sampleStyle;
        private GUIStyle _emptySlotStyle;
        private GUIStyle _specialSlotStyle;

        private GUIStyle OverlayButtonStyle(FontStyle weight)
        {
            var style = MakeStyle(1, TextAnchor.MiddleCenter, weight, Color.white);
            style.padding = new RectOffset(0, 0, 0, 0);
            style.wordWrap = false;
            style.clipping = TextClipping.Clip;
            style.hover.textColor = style.active.textColor = style.focused.textColor = Color.white;
            style.active.background = _skin.CenterTitleHighlight;
            return style;
        }

        private void CreateControlStyles()
        {
            _hudStyle = OverlayButtonStyle(FontStyle.Bold);
            _specialSlotStyle = OverlayButtonStyle(FontStyle.Normal);
            _surfaceStyle = new GUIStyle(_pcSmallButtonStyle)
            {
                padding = new RectOffset(4, 4, 0, 0),
                clipping = TextClipping.Clip
            };
            _selectedSurfaceStyle = new GUIStyle(_surfaceStyle);
            _selectedSurfaceStyle.normal.background = _skin.Hover;
            _percentStyle = MakeStyle(1, TextAnchor.MiddleRight, FontStyle.Normal, Color.white);
            _sampleStyle = MakeStyle(1, TextAnchor.MiddleCenter, FontStyle.Normal, Color.white);
            _sampleStyle.wordWrap = true;
            _emptySlotStyle = MakeStyle(1, TextAnchor.MiddleLeft, FontStyle.Normal,
                new Color(.84f, .78f, .78f));
        }

        private bool SurfaceButton(Rect rect, string text, float fontSize, bool selected = false)
        {
            var style = selected ? _selectedSurfaceStyle : _surfaceStyle;
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(fontSize));
            return GUI.Button(rect, text, style);
        }

        private void DrawSettings()
        {
            var stage = GetContentRect();
            FillRect(stage, new Color(.051f, .043f, .043f, .94f));
            DrawMenuHeader(stage, "系统设置");
            var h = stage.height;
            var row = new Rect(stage.x + stage.width * .03f, stage.y + h * .14f,
                stage.width * .455f, h * .073f);
            var right = row;
            right.x = stage.xMax - stage.width * .03f - row.width;
            var step = h * .085f;
            _menuAccentStyle.fontSize = Mathf.RoundToInt(.0255f * h);
            var preset = VisualStylePolicy.PresetFor(
                _settings.spriteStyleIndex, _settings.backgroundStyleIndex);
            var presetName = preset < 0
                ? "自定义"
                : MobileOptionDisplayName.ArtSet(
                    preset == VisualStylePolicy.ConsolePreset ? "Console" :
                    preset == VisualStylePolicy.RemakePreset ? "Remake" : "Original");
            if (OptionRow(row, "风格预设", presetName))
            {
                var nextPreset = preset < 0 ? VisualStylePolicy.ConsolePreset :
                    (preset + 1) % 3;
                VisualStylePolicy.ApplyPreset(_settings, nextPreset);
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            row.y += step;

            var spriteName = _host.SpriteSets.Count == 0
                ? "主机版"
                : MobileOptionDisplayName.ArtSet(_host.SpriteSets[
                    Mathf.Clamp(_settings.spriteStyleIndex, 0, _host.SpriteSets.Count - 1)]
                    .DisplayName);
            if (OptionRow(row, "立绘风格", spriteName))
            {
                _settings.spriteStyleIndex = Next(_settings.spriteStyleIndex,
                    _host.SpriteSets.Count);
                _settings.artSetIndex = _settings.spriteStyleIndex;
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            row.y += step;

            var backgroundName = _settings.backgroundStyleIndex == 0
                ? "主机版／重制版"
                : "原版";
            if (OptionRow(row, "背景风格", backgroundName))
            {
                _settings.backgroundStyleIndex = (_settings.backgroundStyleIndex + 1) % 2;
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            row.y += step;

            var audioName = _host.AudioSets.Count == 0
                ? "脚本默认"
                : MobileOptionDisplayName.AudioSet(
                    _host.AudioSets[Mathf.Clamp(_settings.audioPresetIndex, 0,
                        _host.AudioSets.Count - 1)].DisplayName);
            if (OptionRow(row, "音乐与音效", audioName))
            {
                _settings.audioPresetIndex = Next(_settings.audioPresetIndex, _host.AudioSets.Count);
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            row.y += step;
            if (SupportsChapterChoiceMode())
            {
                if (OptionRow(row, "分支选项", ChoiceModeName(_settings.choiceMode)))
                {
                    _settings.choiceMode = NextChoiceMode(_settings.choiceMode);
                    _host.ApplySettings(_runtime.Memory);
                    SaveSettings();
                }
                row.y += step;
            }
            if (OptionRow(row, "主机立绘口型", _settings.lipSync ? "开" : "关", _settings.lipSync))
            {
                _settings.lipSync = !_settings.lipSync;
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            row.y += step;
            if (OptionRow(row, "自动保存", _settings.autoSave ? "开" : "关", _settings.autoSave))
            {
                _settings.autoSave = !_settings.autoSave;
                SaveSettings();
            }
            row.y += step;
            if (OptionRow(row, "诊断工具", "导出系统日志"))
            {
                ExportDiagnosticLog();
                SuppressInput();
            }

            var previousBgmVolume = _settings.bgmVolume;
            DrawSliderRow(ref right, step, "背景音乐音量", ref _settings.bgmVolume, 0, 100);
            if (_settings.bgmVolume != previousBgmVolume)
            {
                _host.ApplyAudioSettings();
            }
            DrawSliderRow(ref right, step, "语音音量", ref _settings.voiceVolume, 0, 100);
            DrawSliderRow(ref right, step, "文本框透明度", ref _settings.windowOpacity, 0, 100);
            DrawSliderRow(ref right, step, "文字大小", ref _settings.textScale, 80, 150);
            DrawSliderRow(ref right, step, "文本速度", ref _settings.textSpeed, 0, 100);
            DrawSliderRow(ref right, step, "自动播放速度", ref _settings.autoSpeed, 0, 100);

            var sample = new Rect(right.x, right.y, right.width, h * .135f);
            FillRect(sample, new Color(.37f, .14f, .14f, _settings.windowOpacity / 100f));
            _sampleStyle.fontSize = Mathf.RoundToInt(h * .026f * _settings.textScale / 100f);
            GUI.Label(sample, "雏见泽的夏天，蝉声依旧。", _sampleStyle);

            if (SurfaceButton(new Rect(stage.x + stage.width * .35f, stage.y + h * .87f,
                    stage.width * .30f, h * .09f), "保存并返回", .03f * h))
            {
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
                _settingsVisible = false;
                SuppressInput();
            }
        }

        private bool OptionRow(Rect row, string label, string value, bool selected = false)
        {
            DrawRowLabel(row, label);
            var area = new Rect(row.x + .39f * row.width, row.y + row.height * .095f,
                row.width * .61f, row.height * .81f);
            return SurfaceButton(area, value, row.height * .32f, selected);
        }

        private void DrawRowLabel(Rect row, string label)
        {
            GUI.DrawTexture(row, _skin.OptionRow);
            GUI.Label(new Rect(row.x + row.height * .16f, row.y, row.width * .36f, row.height),
                label, _menuAccentStyle);
        }

        private void DrawSliderRow(ref Rect row, float step, string label, ref int value,
            int minimum, int maximum)
        {
            DrawRowLabel(row, label);
            var height = row.height * .56f;
            var slider = new Rect(row.x + row.width * .39f, row.center.y - height * .5f,
                row.width * .46f, height);
            var track = new Rect(slider.x, row.center.y - height * .17f, slider.width, height * .34f);
            GUI.DrawTexture(track, _skin.Track);
            var normalized = Mathf.InverseLerp(minimum, maximum, value);
            if (normalized > 0f)
                GUI.DrawTexture(new Rect(track.x, track.y, track.width * normalized, track.height), _skin.Fill);
            _sliderStyle.fixedHeight = _sliderThumbStyle.fixedHeight = height;
            _sliderThumbStyle.fixedWidth = height * .55f;
            value = Mathf.RoundToInt(GUI.HorizontalSlider(slider, value, minimum, maximum,
                _sliderStyle, _sliderThumbStyle));
            _percentStyle.fontSize = Mathf.RoundToInt(row.height * .31f);
            GUI.Label(new Rect(slider.xMax, row.y, row.xMax - slider.xMax, row.height),
                value + "%", _percentStyle);
            row.y += step;
        }

        private void DrawSaveLoadScreen()
        {
            var panel = GetContentRect();
            FillRect(panel, new Color(.051f, .043f, .043f, .94f));
            DrawMenuHeader(panel, "保存与载入");
            var h = panel.height;
            var margin = panel.width * .03f;
            var gap = panel.width * .018f;
            var gridTop = panel.y + .11f * h;
            var cellWidth = (panel.width - margin * 2f - gap) * .5f;
            var cellHeight = h * .1136f;
            _menuAccentStyle.fontSize = Mathf.RoundToInt(.025f * h);
            _saveSummaryStyle.fontSize = Mathf.RoundToInt(.0175f * h);
            _saveSummaryStyle.clipping = TextClipping.Clip;
            _emptySlotStyle.fontSize = Mathf.RoundToInt(.0195f * h);
            for (var slot = 1; slot <= 10; slot++)
            {
                var column = (slot - 1) % 2;
                var row = (slot - 1) / 2;
                var rect = new Rect(panel.x + margin + column * (cellWidth + gap),
                    gridTop + row * (cellHeight + h * .008f), cellWidth, cellHeight);
                DrawSaveSlot(slot, rect);
            }

            DrawSpecialSaveRow(panel, panel.y + .73f * h, "快速存档", 101, cellHeight / 100f);
            DrawSpecialSaveRow(panel, panel.y + .81f * h, "自动存档", 201, cellHeight / 100f);

            if (SurfaceButton(new Rect(panel.x + .39f * panel.width, panel.y + .90f * h,
                    .22f * panel.width, .08f * h), "关闭", h * .03f))
            {
                CloseAllModals();
                SuppressInput();
            }
        }

        private void DrawSpecialSaveRow(Rect panel, float y, string label, int firstSlot, float scale)
        {
            var row = new Rect(panel.x + .03f * panel.width, y, .94f * panel.width, panel.height * .07f);
            var labelWidth = panel.height * .15f;
            var heading = new Rect(row.x, row.y, labelWidth, row.height);
            GUI.DrawTexture(heading, _skin.OptionRow);
            heading.x += .01f * panel.height;
            GUI.Label(heading, label, _menuAccentStyle);
            var gap = .02f * panel.height;
            var x = row.x + labelWidth;
            var width = (row.xMax - x - gap * 2f) / 3f;
            _specialSlotStyle.fontSize = Mathf.RoundToInt(panel.height * .022f);
            for (var index = 0; index < 3; index++)
            {
                var slot = firstSlot + index;
                var info = ReadSaveSlotInfo(slot);
                var text = (index + 1).ToString("00", CultureInfo.InvariantCulture) + "　" +
                           (info == null ? "— 无存档 —" : info.Timestamp.ToString("MM-dd HH:mm"));
                var card = new Rect(x + index * (width + gap), y, width, row.height);
                DrawSlotBackground(card, info != null, false, scale);
                using (new GuiEnabledScope(info != null))
                {
                    if (GUI.Button(card, text, _specialSlotStyle))
                    {
                        LoadGame(slot);
                        SuppressInput();
                    }
                }
            }
        }

        private void DrawSlotBackground(Rect rect, bool occupied, bool latest, float scale)
        {
            if (!occupied)
            {
                FillRect(rect, new Color(.56f, .38f, .40f, .48f));
                GUI.DrawTexture(Inset(rect, Mathf.Max(1f, scale)), _skin.EmptySlot);
            }
            else
            {
                GUI.DrawTexture(rect, latest ? _skin.LatestSlot : _skin.Slot);
            }
            FillRect(new Rect(rect.x, rect.y, 4f * scale, rect.height), occupied
                ? new Color(.73f, .21f, .21f) : new Color(.46f, .31f, .31f));
        }

        private void DrawSaveSlot(int slot, Rect rect)
        {
            var scale = rect.height / 100f;
            var info = ReadSaveSlotInfo(slot);
            DrawSlotBackground(rect, info != null, slot == LatestSaveSlot, scale);
            var canSave = CanSaveGame() && slot != LatestSaveSlot;
            var buttonWidth = Mathf.Min(82f * scale, rect.width * .16f);
            var buttonGap = 6f * scale;
            var buttonCount = info == null ? (canSave ? 1 : 0) : (canSave ? 3 : 2);
            var controlsWidth = buttonCount <= 0
                ? 0f
                : buttonCount * buttonWidth + (buttonCount - 1) * buttonGap;
            var textX = rect.x + 14f * scale;
            var textWidth = rect.width - 28f * scale - controlsWidth;
            var titleY = info == null ? rect.center.y - 33f * scale : rect.y + 4f * scale;
            GUI.Label(new Rect(textX, titleY, textWidth, 32f * scale),
                slot == LatestSaveSlot
                    ? "最新保存"
                    : "文件 " + (slot - 1).ToString("00", CultureInfo.InvariantCulture),
                _menuAccentStyle);
            if (info == null)
            {
                GUI.Label(new Rect(textX, rect.center.y + scale, textWidth, 32f * scale),
                    "— 空存档 —", _emptySlotStyle);
            }
            else
            {
                var summary = IsKnownLegacyTipsBrowserSave(info) || IsKnownInvalidControlFlowSave(info)
                    ? "检测到异常流程存档，载入时自动恢复" : info.Summary;
                GUI.Label(new Rect(textX, rect.y + 37f * scale, textWidth, rect.height - 40f * scale),
                    info.Timestamp.ToString("MM-dd HH:mm") + "  " + summary, _saveSummaryStyle);
            }

            var buttonX = rect.xMax - controlsWidth - 10f * scale;
            if (canSave && SurfaceButton(new Rect(buttonX, rect.center.y - 26f * scale,
                    buttonWidth, 52f * scale), info == null ? "保存" : "覆盖", 20f * scale))
            {
                SaveGame(slot);
                SuppressInput();
            }
            if (canSave)
            {
                buttonX += buttonWidth + buttonGap;
            }
            if (info != null && SurfaceButton(new Rect(buttonX, rect.center.y - 26f * scale,
                    buttonWidth, 52f * scale), "载入", 20f * scale))
            {
                LoadGame(slot);
                SuppressInput();
            }
            if (info != null)
            {
                buttonX += buttonWidth + buttonGap;
            }
            if (info != null && SurfaceButton(new Rect(buttonX, rect.center.y - 26f * scale,
                    buttonWidth, 52f * scale),
                    _deleteConfirmSlot == slot ? "确认" : "删除", 20f * scale, _deleteConfirmSlot == slot))
            {
                if (_deleteConfirmSlot == slot)
                {
                    try
                    {
                        DeleteSaveSlot(slot);
                        HigurashiDiagnosticLog.Info("Save",
                            "Deleted slot=" + slot + " kind=" + SaveKind(slot));
                        ShowToast(slot == LatestSaveSlot
                            ? "已删除最新保存"
                            : "已删除文件 " + (slot - 1).ToString("00", CultureInfo.InvariantCulture), ToastKind.Success);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning("Unable to delete save: " + exception.Message);
                        HigurashiDiagnosticLog.Warning("Save",
                            "Delete failed slot=" + slot + " " + exception.Message);
                        ShowToast("删除失败", ToastKind.Error);
                    }
                    _deleteConfirmSlot = -1;
                }
                else
                {
                    _deleteConfirmSlot = slot;
                }
                SuppressInput();
            }
        }
    }
}
