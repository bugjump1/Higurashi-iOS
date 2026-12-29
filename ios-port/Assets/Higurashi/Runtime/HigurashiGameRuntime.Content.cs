using Higurashi.IOS.Compatibility;
using Higurashi.IOS.Persistence;
using Higurashi.IOS.Runtime.Buriko;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    public sealed partial class HigurashiGameRuntime
    {
        private GUIStyle _choiceBand;
        private GUIStyle _previewRibbon;
        private GUIStyle _chapterTile;
        private GUIStyle _contentHeading;
        private GUIStyle _contentMeta;
        private GUIStyle _contentText;

        private void CreateContentStyles()
        {
            _choiceBand = FlatButton(_skin.Choice, _skin.ChoiceHover, TextAnchor.MiddleCenter);
            _choiceBand.wordWrap = true;
            _previewRibbon = FlatButton(_skin.Ribbon, _skin.RibbonHover, TextAnchor.MiddleLeft);
            _chapterTile = FlatButton(_skin.Chapter, _skin.RibbonHover, TextAnchor.MiddleLeft);
            _contentHeading = MakeStyle(1, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _contentHeading.wordWrap = true;
            _contentMeta = MakeStyle(1, TextAnchor.MiddleRight, FontStyle.Normal,
                new Color(.95f, .84f, .80f));
            _contentText = MakeStyle(1, TextAnchor.MiddleLeft, FontStyle.Normal, Color.white);
            _contentText.wordWrap = true;
            _contentText.clipping = TextClipping.Clip;
        }

        private GUIStyle FlatButton(Texture2D normal, Texture2D hover, TextAnchor alignment)
        {
            var style = new GUIStyle(_pcButtonStyle)
            {
                alignment = alignment,
                border = new RectOffset(),
                padding = new RectOffset(),
                clipping = TextClipping.Clip
            };
            style.normal.background = normal;
            style.hover.background = style.active.background = style.focused.background = hover;
            style.active.textColor = Color.white;
            return style;
        }

        private static Rect Relative(Rect parent, float x, float y, float width, float height)
        {
            return new Rect(parent.x + x * parent.width, parent.y + y * parent.height,
                parent.width * width, parent.height * height);
        }

        private static void FitContent(GUIStyle style, string text, Rect area, float size)
        {
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
            var content = new GUIContent(text);
            while (style.fontSize > 1 && style.CalcHeight(content, area.width) > area.height)
                style.fontSize--;
        }

        private void DrawChoices()
        {
            // Scripted artwork owns both its visual bands and its hit targets.
            if (TryDrawConsoleChoiceOverlay() || TryDrawScriptedChoiceOverlay()) return;
            var stage = GetContentRect();
            GUI.DrawTexture(stage, _skin.ContentShade);
            var count = _host.Choices.Count;
            var opening = count == 2 && _host.IsOpeningChoice;
            var prompt = opening ? "开场动画中包含剧透，是否要启用？" : _host.Dialogue;
            var question = Relative(stage, .05f, .19f, .90f, .18f);
            FitContent(_contentHeading, prompt, question, stage.height * .0345f);
            DrawShadowLabel(question, prompt, _contentHeading);

            var step = Mathf.Min(.13f, .57f / Mathf.Max(1, count));
            for (var i = 0; i < count; i++)
            {
                var rect = Relative(stage, .17f, .41f + step * i, .66f, step * .746f);
                var label = opening ? (i == 0 ? "启用动画" : "禁用动画") : _host.Choices[i];
                var pad = Mathf.RoundToInt(rect.width * .09f);
                _choiceBand.padding.left = _choiceBand.padding.right = pad;
                FitContent(_choiceBand, label, rect, stage.height * .033f);
                if (GUI.Button(rect, label, _choiceBand))
                {
                    SelectChoice(i);
                    return;
                }
            }
        }

        private void DrawBadEndingDecision()
        {
            var stage = GetContentRect();
            DrawModalShade(stage);
            var panel = Relative(stage, .15f, .22f, .70f, .56f);
            FillRect(panel, new Color(.74f, .54f, .50f));
            GUI.DrawTexture(Inset(panel, Mathf.Max(1f, stage.height / 700f)), _skin.DecisionPanel);
            var header = Relative(panel, 0f, .08f, .76f, .14f);
            GUI.DrawTexture(header, _skin.Header);
            _contentText.fontSize = Mathf.RoundToInt(.034f * stage.height);
            header.x += stage.height * .03f;
            GUI.Label(header, "坏结局", _contentText);
            const string message = "本路线已结束。\n可以回到刚才的选项重新选择，或返回主菜单。";
            var area = Relative(panel, .05f, .23f, .9f, .48f);
            FitContent(_contentHeading, message, area, stage.height * .029f);
            GUI.Label(area, message, _contentHeading);
            if (SurfaceButton(Relative(panel, .17f, .78f, .31f, .14f), "回到选项", stage.height * .026f))
                ReturnToStoryChoice();
            else if (SurfaceButton(Relative(panel, .52f, .78f, .31f, .14f), "返回主菜单", stage.height * .026f))
                AcceptBadEndingAndReturnToTitle();
        }

        private void DrawChapterPreviewControls()
        {
            // Keep the scenario layers and D10 placement unchanged.
            var stage = GetContentRect();
            _previewRibbon.fontSize = Mathf.RoundToInt(.034f * stage.height);
            _previewRibbon.padding.left = Mathf.RoundToInt(.07f * stage.height);
            if (GUI.Button(Relative(stage, 0f, .785f, .40f, .075f), "开 始", _previewRibbon))
                ResolveChapterPreview(true);
            else if (GUI.Button(Relative(stage, 0f, .885f, .40f, .075f), "退 出", _previewRibbon))
                ResolveChapterPreview(false);
        }

        private Rect ContentPage(string heading, string meta)
        {
            var stage = GetContentRect();
            GUI.DrawTexture(stage, _skin.ContentShade);
            DrawMenuHeader(stage, heading);
            _contentMeta.fontSize = Mathf.RoundToInt(.025f * stage.height);
            GUI.Label(Relative(stage, .42f, .03f, .54f, .06f), meta, _contentMeta);
            return stage;
        }

        private static string ChapterLabel(int number)
        {
            var profile = HigurashiActiveChapter.Profile;
            return profile.ChineseChapterTitle + "　 第 " + number.ToString("00") +
                (profile.EpisodeNumber >= 5 ? " 章" : " 天");
        }

        private int UnlockedJumpCount()
        {
            if (_chapterJumpSections.Count == 0)
                _chapterJumpSections.AddRange(_host.GetChapterJumpSections());
            return Mathf.Clamp(Mathf.Max(ChapterProgressCount(_host.CurrentChapterNumber),
                PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0)), 0, _chapterJumpSections.Count);
        }

        private bool ContentButton(Rect stage, float y, string label, bool enabled = true, bool highlight = false)
        {
            using (new GuiEnabledScope(GUI.enabled && enabled))
                return SurfaceButton(Relative(stage, .33f, y, .34f, .086f), label,
                    stage.height * .0267f, highlight);
        }

        private void DrawExtrasScreen()
        {
            var unlocked = UnlockedJumpCount();
            var stage = ContentPage("追加内容", unlocked > 0 ? ChapterLabel(unlocked) :
                HigurashiActiveChapter.Profile.ChineseChapterTitle);
            var bonus = IsBonusContentUnlocked;
            var y = bonus ? .25f : .31f;
            if (ContentButton(stage, y, "章节跳跃", unlocked > 0))
            {
                _chapterJumpVisible = true;
                SuppressInput();
            }
            var hasTips = _host.HasUnlockedTips(_runtime.Memory, GetTipsUnlockedChapter());
            if (ContentButton(stage, y + .12f, hasTips ? "查看 TIPS" : "查看 TIPS（未解锁）", hasTips))
                OpenTipsLibrary();
            if (bonus && ContentButton(stage, y + .24f, BonusContentName))
                StartBonusContent();
            if (ContentButton(stage, y + (bonus ? .36f : .24f), "返回"))
            {
                _extrasVisible = false;
                _chapterJumpVisible = false;
                SuppressInput();
            }
        }

        private void DrawChapterJumpScreen()
        {
            var unlocked = UnlockedJumpCount();
            var count = _chapterJumpSections.Count;
            var stage = ContentPage("章节跳跃", HigurashiActiveChapter.Profile.ChineseChapterTitle +
                "　 已解锁 " + unlocked + " / " + count);
            var grid = Relative(stage, .12f, .16f, .76f, .64f);
            var rows = Mathf.Max(1, (count + 1) / 2);
            var step = Mathf.Min(grid.height / rows, stage.height * .115f);
            var height = step * .86f;
            var top = grid.center.y - rows * step * .5f;
            _chapterTile.fontSize = Mathf.RoundToInt(.026f * stage.height);
            _chapterTile.padding.left = Mathf.RoundToInt(.025f * stage.height);
            _contentText.fontSize = _chapterTile.fontSize;
            _contentMeta.fontSize = Mathf.RoundToInt(.021f * stage.height);
            for (var i = 0; i < count; i++)
            {
                var rect = new Rect(grid.x + i % 2 * grid.width * .51f, top + (i / 2 + .07f) * step,
                    grid.width * .49f, height);
                var label = ChapterLabel(i + 1);
                if (i < unlocked)
                {
                    if (GUI.Button(rect, label, _chapterTile))
                    {
                        StartChapterJump(_chapterJumpSections[i]);
                        return;
                    }
                }
                else
                {
                    FillRect(rect, new Color(.045f, .035f, .04f, .84f));
                    using (new GuiEnabledScope(false))
                        GUI.Label(Relative(rect, .05f, 0f, .68f, 1f), label, _contentText);
                    GUI.Label(Relative(rect, .70f, 0f, .26f, 1f), "未解锁", _contentMeta);
                }
                FillRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), new Color(.92f, .74f, .69f, .5f));
            }
            if (SurfaceButton(Relative(stage, .375f, .88f, .25f, .08f), "返回", stage.height * .0267f))
            {
                _chapterJumpVisible = false;
                SuppressInput();
            }
        }

        private void DrawTipsChapterScreen()
        {
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }
            if (!IsTipsMenuUnlocked) UnlockTipsMenu();
            var chapter = ChapterProgressCount(_host.CurrentChapterNumber);
            UnlockTipsThroughChapter(chapter);
            TryPersistChapterJumpUnlockProgress(chapter);
            // Chapter completion is a checkpoint even with optional auto-save off.
            if (_tipsChapterAutoSaveTracker.TryRecordAutoSave(chapter, SaveChapterCompletionProgress))
                ShowSaveToast(_lastChapterCompletionSaveResult, "已自动保存本章节进度");

            var stage = ContentPage("章节结束", chapter > 0 ? ChapterLabel(chapter) :
                HigurashiActiveChapter.Profile.ChineseChapterTitle);
            var hasNew = _host.GetNewChapterTips(_runtime.Memory).Count > 0;
            if (ContentButton(stage, .25f, "新的 TIPS", hasNew, hasNew))
                EnterChapterTips(false);
            else if (ContentButton(stage, .37f, "所有的 TIPS"))
                EnterChapterTips(true);
            else if (ContentButton(stage, .49f, "保存与载入"))
            {
                _saveLoadVisible = true;
                SuppressInput();
            }
            else if (ContentButton(stage, .61f, "继续"))
                ContinuePastTips();

            var hint = Relative(stage, .05f, .78f, .90f, .10f);
            const string text = "选择「继续」进入下一章。之后仍可从「追加内容」查看 TIPS。";
            FitContent(_contentHeading, text, hint, stage.height * .026f);
            GUI.Label(hint, text, _contentHeading);
        }

        private void DrawTipsListScreen()
        {
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }
            var stage = GetContentRect();
            FillRect(stage, Color.black);
            var background = _host.TipsBackgroundTexture;
            if (background != null)
                GUI.DrawTexture(stage, background, ScaleMode.ScaleToFit, true);
            else
                GUI.DrawTexture(stage, _skin.DecisionPanel);
            GUI.DrawTexture(stage, _skin.ContentShade);
            DrawMenuHeader(stage, _host.NewTipsOnly ? "新的 TIPS" : "TIPS 图鉴");
            var entries = _host.GetVisibleTips(_runtime.Memory);
            var pages = Mathf.Max(1, Mathf.CeilToInt(entries.Count / 8f));
            var page = Mathf.Clamp(_host.TipsPage, 0, pages - 1);
            if (TipsPager(stage, page, pages)) return;

            var grid = Relative(stage, .04f, .14f, .92f, .47f);
            HigurashiTipDefinition selected = null;
            for (var i = 0; i < 8 && page * 8 + i < entries.Count; i++)
            {
                var item = entries[page * 8 + i];
                if (item.Id == _host.SelectedTipId) selected = item;
                var card = Relative(grid, (i % 4) * .253f, (i / 4) * .515f, .241f, .485f);
                if (DrawTipEntry(card, item)) return;
            }

            var info = Relative(stage, .04f, .64f, .92f, .19f);
            FillRect(info, new Color(.075f, .039f, .035f, .90f));
            FillRect(new Rect(info.x, info.y, info.width, 1f), new Color(.71f, .35f, .33f));
            if (selected == null)
            {
                var hint = entries.Count == 0 ? "暂无可阅读的 TIPS" :
                    "轻触卡片查看预览，再次轻触或选择「阅读」进入剧情。";
                FitContent(_contentHeading, hint, info, stage.height * .026f);
                GUI.Label(info, hint, _contentHeading);
            }
            else
            {
                var title = "TIPS " + selected.DisplayNumber.ToString("00") + "　" + selected.DisplayTitle;
                var heading = Relative(info, .02f, .06f, .72f, .29f);
                FitContent(_contentText, title, heading, .027f * stage.height);
                GUI.Label(heading, title, _contentText);
                var excerpt = Relative(info, .02f, .38f, .72f, .55f);
                var description = TipExcerpt(selected);
                FitContent(_contentText, description, excerpt, .024f * stage.height);
                GUI.Label(excerpt, description, _contentText);
                if (SurfaceButton(Relative(info, .78f, .28f, .19f, .44f),
                        "阅读", stage.height * .0267f, true))
                {
                    StartSelectedTip();
                    return;
                }
            }
            if (SurfaceButton(Relative(stage, .375f, .88f, .25f, .08f), "返回", stage.height * .0267f))
                ExitTipsLibrary();
        }

        private bool TipsPager(Rect stage, int page, int pages)
        {
            var number = Relative(stage, .70f, .035f, .13f, .07f);
            _contentHeading.fontSize = Mathf.RoundToInt(stage.height * .025f);
            GUI.Label(number, (page + 1) + " / " + pages, _contentHeading);
            for (var direction = -1; direction <= 1; direction += 2)
            {
                var target = page + direction;
                using (new GuiEnabledScope(GUI.enabled && target >= 0 && target < pages))
                {
                    var button = Relative(stage, direction < 0 ? .57f : .83f, .035f, .13f, .07f);
                    if (!SurfaceButton(button, direction < 0 ? "上一页" : "下一页", stage.height * .024f))
                        continue;
                    _host.ChangeTipsPage(direction, _runtime.Memory);
                    SuppressInput();
                    return true;
                }
            }
            return false;
        }

        private bool DrawTipEntry(Rect rect, HigurashiTipDefinition entry)
        {
            var selected = _host.SelectedTipId == entry.Id;
            FillRect(rect, selected ? new Color(1f, .36f, .31f) : new Color(.35f, .22f, .22f));
            var face = Inset(rect, Mathf.Max(1f, rect.height * (selected ? .016f : .006f)));
            FillRect(face, new Color(.06f, .035f, .035f));
            var preview = _host.GetTipPreview(entry, _runtime.Memory, selected);
            if (preview != null) GUI.DrawTexture(face, preview, ScaleMode.ScaleToFit, true);
            var badge = Relative(face, .015f, .02f, .18f, .205f);
            FillRect(badge, new Color(.06f, .025f, .025f, .86f));
            _tipCardStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(rect.height * .105f));
            GUI.Label(badge, entry.DisplayNumber.ToString("00"), _tipCardStyle);
            var caption = Relative(face, 0f, .65f, 1f, .35f);
            FillRect(caption, selected ? new Color(.49f, .02f, .02f, .92f) : new Color(.035f, .02f, .02f, .85f));
            var text = Inset(caption, rect.height * .018f);
            FitContent(_tipCardStyle, entry.DisplayTitle, text, rect.height * .10f);
            GUI.Label(text, entry.DisplayTitle, _tipCardStyle);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            if (selected) StartSelectedTip();
            else
            {
                _host.SelectTip(entry.Id, _runtime.Memory);
                SuppressInput();
            }
            return true;
        }

        private string TipExcerpt(HigurashiTipDefinition entry)
        {
            if (!string.IsNullOrWhiteSpace(entry.Description)) return entry.Description;
            if (entry.OpeningLine == null)
                entry.OpeningLine = TipPreviewText.Read(_scripts, entry.Script);
            return entry.OpeningLine.Length > 0 ? entry.OpeningLine : "选择「阅读」进入剧情。";
        }
    }
}
