using Higurashi.IOS.Persistence;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    public sealed partial class HigurashiGameRuntime
    {
        private GUIStyle _centerTitleBandStyle;
        private GUIStyle _titleBandStyle;
        private GUIStyle _titleBandLabel;
        private GUIStyle _guideActionStyle;
        private GUIStyle _guideResultStyle;
        private GUIStyle _guideHeadingStyle;
        private GUIStyle _failureStyle;
        private int _measuredCreditSize;
        private float _creditWidth;

        private static GUIStyle TitleBandStyle(Texture2D highlight)
        {
            return new GUIStyle
            {
                hover = { background = highlight },
                active = { background = highlight },
                focused = { background = highlight }
            };
        }

        private void CreateMenuStyles()
        {
            _centerTitleBandStyle = null;
            _titleBandStyle = TitleBandStyle(_skin.TitleHighlight);
            _titleBandLabel = MakeStyle(1, TextAnchor.MiddleRight, FontStyle.Bold, Color.white);
            _guideActionStyle = MakeStyle(1, TextAnchor.MiddleRight, FontStyle.Normal,
                new Color(1f, .92f, .90f));
            _guideResultStyle = MakeStyle(1, TextAnchor.MiddleLeft, FontStyle.Normal, Color.white);
            _guideHeadingStyle = MakeStyle(1, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _failureStyle = MakeStyle(1, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color(1f, .85f, .82f));
            _failureStyle.wordWrap = true;
            _measuredCreditSize = 0;
        }

        private void DrawTitleScreen()
        {
            if (_chapterJumpVisible)
            {
                DrawChapterJumpScreen();
                return;
            }
            if (_extrasVisible)
            {
                DrawExtrasScreen();
                return;
            }
            if (_settingsVisible)
            {
                DrawSettings();
                return;
            }
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }
            if (_helpVisible)
            {
                DrawHelpScreen();
                return;
            }

            // DrawPresentation already rendered flow.mg's Logo or SGTitle + titlelogo.
            // Anchor controls to the fitted scene, without applying transient camera motion.
            var stage = GetContentRect();
            var canvas = MenuCanvas(stage);
            var late = HigurashiActiveChapter.Profile.EpisodeNumber >= 5;
            var extras = IsTipsMenuUnlocked;
            if (!late)
            {
                DrawEarlyTitleShade(canvas, extras);
            }
            var row = 0;
            var titleReady = _host.IsTitleInputReady;
            if (TitleButton(canvas, late, row++, "开 始 游 戏") && titleReady)
            {
                StartGame();
            }
            if (TitleButton(canvas, late, row++, "继 续 游 戏") && titleReady)
            {
                _saveLoadVisible = true;
                SuppressInput();
            }
            if (TitleButton(canvas, late, row++, "系 统 设 置") && titleReady)
            {
                _settingsVisible = true;
                SuppressInput();
            }
            if (extras &&
                TitleButton(canvas, late, row++, "追 加 内 容") && titleReady)
            {
                RefreshUnlockProgressFromSaves();
                _extrasVisible = true;
                SuppressInput();
            }
            if (TitleButton(canvas, late, row, "操 作 说 明") && titleReady)
            {
                _helpVisible = true;
                SuppressInput();
            }
            DrawTitleCredits(stage);
        }

        private static Rect MenuCanvas(Rect stage)
        {
            var height = Mathf.Min(stage.height, stage.width * .75f);
            var width = height * 4f / 3f;
            return new Rect(stage.center.x - width * .5f, stage.center.y - height * .5f, width, height);
        }

        private void DrawEarlyTitleShade(Rect canvas, bool extras)
        {
            GUI.DrawTexture(Relative(canvas, .245f, .498f, .51f, extras ? .502f : .423f),
                _skin.EarlyTitleShade);

            // Extend only the painted highlight. GUI.Button and the five-tap
            // credit keep their separate input rectangles, including at 4:3.
            if (_centerTitleBandStyle == null)
                _centerTitleBandStyle = TitleBandStyle(_skin.EarlyTitleHighlight);
            var extension = Mathf.RoundToInt(canvas.width * (.63f - .30f) * .5f);
            var overflow = _centerTitleBandStyle.overflow;
            overflow.left = overflow.right = extension;
        }

        private bool TitleButton(Rect canvas, bool late, int row, string label)
        {
            var h = canvas.height;
            // The fifth early-arc row shares its vertical range with the credits.
            // Keep its tap target between the two footer columns even at 4:3.
            var band = late
                ? Relative(canvas, .03f, .313f + .079f * row, .94f, .078f)
                : Relative(canvas, .35f, .539f + .0835f * row, .30f, .0765f);
            var clicked = GUI.Button(band, GUIContent.none, late ? _titleBandStyle : _centerTitleBandStyle);
            if (late) band.width -= canvas.width * .005f;
            _titleBandLabel.alignment = late ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            _titleBandLabel.fontSize = Mathf.RoundToInt(h * (late ? .0265f : .03f));
            if (!late)
                GUI.DrawTexture(Relative(band, .16f, .02f, .68f, 1f), _skin.EarlyTitleShadow);
            DrawOutlinedLabel(band, label, _titleBandLabel, late ? 1f : 1.12f);
            return clicked;
        }

        private void DrawTitleCredits(Rect stage)
        {
            var width = stage.width * .32f;
            var y = stage.y + stage.height * .895f;
            var left = new Rect(stage.x + stage.width * .02f, y, width, stage.height * .09f);
            var right = new Rect(stage.xMax - stage.width * .02f - width, y, width, left.height);
            _portTitleStyle.fontSize = Mathf.RoundToInt(stage.height * .0225f);
            _portSubtitleStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(stage.height * .0195f));
            const string authors = "贴吧@bugjump　bilibili@Hyperion233";
            if (_measuredCreditSize != _portSubtitleStyle.fontSize)
            {
                _measuredCreditSize = _portSubtitleStyle.fontSize;
                _creditWidth = _portSubtitleStyle.CalcSize(new GUIContent(authors)).x;
            }
            if (_creditWidth > width)
                _portSubtitleStyle.fontSize = Mathf.Max(1, (int)(_measuredCreditSize * width / _creditWidth));
            DrawCreditPair(left, TextAnchor.MiddleLeft, "iOS版移植", authors);
            DrawCreditPair(right, TextAnchor.MiddleRight, "© 龙骑士07", "07th Expansion");
            if (GUI.Button(left, GUIContent.none, GUIStyle.none))
                RegisterPortCreditTap();
        }

        private void DrawCreditPair(Rect area, TextAnchor alignment, string title, string subtitle)
        {
            _portTitleStyle.alignment = _portSubtitleStyle.alignment = alignment;
            var line = new Rect(area.x, area.y + area.height * .17f, area.width, area.height * .34f);
            DrawOutlinedLabel(line, title, _portTitleStyle);
            line.y += area.height * .34f;
            DrawOutlinedLabel(line, subtitle, _portSubtitleStyle, .65f);
        }

        private bool MenuButton(Rect rect, PcSkin.Icon icon, string label)
        {
            // The reference row is 8% of the canvas height. Keep both columns fixed
            // when the six-character home label becomes a nine-character confirmation.
            var unit = rect.height / 8f;
            var size = unit * 3.65f;
            var left = unit * 11f;
            var inset = left + size + unit * 2.55f;
            var font = Mathf.Min(unit * (icon == PcSkin.Icon.Home && _returnTitleConfirm ? 2.68f : 3f),
                (rect.width - inset - 10f) / 9f);
            _menuButtonStyle.fontSize = Mathf.Max(1, (int)font);
            _menuButtonStyle.padding.left = Mathf.RoundToInt(inset);
            var clicked = GUI.Button(rect, label, _menuButtonStyle);
            GUI.DrawTexture(new Rect(rect.x + left, rect.center.y - size * .5f, size, size),
                _skin.GetIcon(icon));
            return clicked;
        }

        private void DrawSystemMenu()
        {
            var stage = GetContentRect();
            var canvas = MenuCanvas(stage);
            DrawPcModalPanel(stage);
            DrawMenuHeader(stage, "系统菜单");
            DrawGestureGuide(canvas, true);

            var width = canvas.width * .36f;
            var x = canvas.x + canvas.width * .62f;
            var y = canvas.y + canvas.height * .21f;
            var h = canvas.height * .08f;
            var step = canvas.height * .10f;
            if (MenuButton(new Rect(x, y, width, h), PcSkin.Icon.Save, "保存与载入"))
            {
                _systemMenuVisible = false;
                _returnTitleConfirm = false;
                _returnTitleSaveFailed = false;
                _saveLoadVisible = true;
                SuppressInput();
            }
            y += step;
            if (MenuButton(new Rect(x, y, width, h), PcSkin.Icon.Settings, "系统设置"))
            {
                _systemMenuVisible = false;
                _returnTitleConfirm = false;
                _returnTitleSaveFailed = false;
                _settingsVisible = true;
                SuppressInput();
            }
            y += step;
            if (MenuButton(new Rect(x, y, width, h), PcSkin.Icon.Hide, "隐藏文本框"))
            {
                _host.ToggleWindow();
                CloseAllModals();
                SuppressInput();
            }
            y += step;
            if (_returnTitleSaveFailed)
            {
                // Auto-save failed before leaving: stay in the story and let
                // the player explicitly choose to retry saving or discard.
                var splitGap = .012f * canvas.width;
                var halfWidth = (width - splitGap) * 0.5f;
                if (FittedPcButton(new Rect(x, y, halfWidth, h), "重试保存", 11))
                {
                    _returnTitleConfirm = false;
                    ReturnToTitle(autoSave: true, discardUnsavedProgress: false);
                    SuppressInput();
                }
                if (FittedPcButton(new Rect(x + halfWidth + splitGap, y, halfWidth, h), "放弃进度", 11))
                {
                    _returnTitleConfirm = false;
                    ReturnToTitle(autoSave: false, discardUnsavedProgress: true);
                    SuppressInput();
                }
            }
            else if (MenuButton(new Rect(x, y, width, h), PcSkin.Icon.Home,
                    _returnTitleConfirm ? "再次点击返回主菜单" : "返回到主菜单"))
            {
                if (_returnTitleConfirm)
                {
                    _returnTitleConfirm = false;
                    ReturnToTitle();
                }
                else
                {
                    _returnTitleConfirm = true;
                    ShowToast(ReturnToTitleSavePolicy.ConfirmPrompt(
                        ReturnToTitleSavePolicy.Decide(
                            _settings != null && _settings.autoSave, CanSaveGame())));
                }
                SuppressInput();
            }
            y += step;
            if (MenuButton(new Rect(x, y, width, h), PcSkin.Icon.Help, "操作说明"))
            {
                _systemMenuVisible = false;
                _returnTitleConfirm = false;
                _returnTitleSaveFailed = false;
                _helpVisible = true;
                SuppressInput();
            }
            y += step;
            if (MenuButton(new Rect(x, y, width, h), PcSkin.Icon.Close, "关闭菜单"))
            {
                CloseAllModals();
                SuppressInput();
            }

            if (_returnTitleSaveFailed)
            {
                _failureStyle.fontSize = Mathf.RoundToInt(canvas.height * .022f);
                GUI.Label(new Rect(x, canvas.y + .82f * canvas.height, width, .14f * canvas.height),
                    "保存失败。放弃将丢失未保存的进度。", _failureStyle);
            }
        }

        private void DrawHelpScreen()
        {
            var stage = GetContentRect();
            FillRect(stage, new Color(.051f, .043f, .043f, .94f));
            DrawMenuHeader(stage, "操作说明");
            DrawGestureGuide(MenuCanvas(stage), false);
            if (PcButton(new Rect(stage.x + .36f * stage.width, stage.y + .83f * stage.height,
                    .28f * stage.width, .10f * stage.height), "我知道了", true))
            {
                PlayerPrefs.SetInt(HelpSeenKey, 1);
                PlayerPrefs.Save();
                _helpVisible = false;
                SuppressInput();
            }
        }

        private static readonly (string Action, string Result)[] GestureRows =
        {
            ("单指轻触或向左划", "推进剧情"),
            ("单指向右划", "回到上一文本框"),
            ("上划", "查看记录"),
            ("下划", "隐藏或显示文本框"),
            ("三指向右划", "快速回退"),
            ("三指向左划", "快速前进"),
            ("快进或回退中触摸", "立即停止")
        };

        private void DrawMenuHeader(Rect stage, string title)
        {
            var band = new Rect(stage.x, stage.y + stage.height * .03f,
                stage.width * .33f, stage.height * .06f);
            GUI.DrawTexture(band, _skin.Header);
            band.x += stage.height * .02f;
            _guideHeadingStyle.alignment = TextAnchor.MiddleLeft;
            _guideHeadingStyle.fontSize = Mathf.RoundToInt(stage.height * .032f);
            GUI.Label(band, title, _guideHeadingStyle);
        }

        private void DrawGestureGuide(Rect canvas, bool compact)
        {
            var h = canvas.height;
            var center = compact ? canvas.x + canvas.width * .30f : canvas.center.x;
            var half = compact ? canvas.width * .28f : h * .44f;
            var gap = h * (compact ? .026f : .043f);
            var y = canvas.y + h * (compact ? .21f : .16f);
            var row = h * (compact ? .58f / (GestureRows.Length + 1.35f) : .60f / GestureRows.Length);
            var size = Mathf.RoundToInt(h * (compact ? .0288f : .0325f));
            _guideActionStyle.fontSize = _guideResultStyle.fontSize = size;
            if (compact)
            {
                _guideHeadingStyle.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(center - half, y, half * 2f, row * 1.35f),
                    "— 触控快捷操作 —", _guideHeadingStyle);
                y += row * 1.35f;
            }
            var dot = Mathf.Max(4f, .01f * h);
            for (var i = 0; i < GestureRows.Length; i++)
            {
                if (i != 0)
                    GUI.DrawTexture(new Rect(center - half, y, half * 2f, Mathf.Max(1f, h / 900f)),
                        _skin.GuideLine);
                GUI.Label(new Rect(center - half, y, half - gap, row),
                    GestureRows[i].Action, _guideActionStyle);
                GUI.DrawTexture(new Rect(center - dot / 2f, y + (row - dot) / 2f, dot, dot),
                    _skin.GuideDiamond);
                GUI.Label(new Rect(center + gap, y, half - gap, row),
                    GestureRows[i].Result, _guideResultStyle);
                y += row;
            }
        }
    }
}
