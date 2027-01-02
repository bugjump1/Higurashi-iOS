using Higurashi.IOS.Runtime.Buriko;
using Higurashi.IOS.Runtime.Diagnostics;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    public sealed partial class HigurashiGameRuntime
    {
        private Texture2D _fragmentOverviewBackdrop;
        private GUIStyle _fragmentButton;
        private GUIStyle _fragmentAction;
        private GUIStyle _fragmentCaption;
        private GUIStyle _fragmentBody;
        private GUIStyle _fragmentHeading;
        private static readonly Color FragmentInk = new Color(.07f, .03f, .12f, .84f);
        private static readonly Color FragmentLilac = new Color(.87f, .76f, 1f);
        private static readonly Color FragmentMint = new Color(.65f, 1f, .85f);

        private void EnsureFragmentStyles()
        {
            if (_fragmentButton != null) return;
            _fragmentButton = new GUIStyle(_pcButtonStyle)
            {
                padding = new RectOffset(3, 3, 0, 0)
            };
            _fragmentButton.normal.background = _skin.FragmentButton;
            _fragmentButton.hover.background = _fragmentButton.focused.background = _skin.FragmentGlow;
            _fragmentButton.active.background = _skin.FragmentGlow;
            _fragmentButton.active.textColor = Color.white;
            _fragmentAction = new GUIStyle(_fragmentButton);
            _fragmentAction.normal.background = _skin.FragmentGlow;
            _fragmentCaption = MakeStyle(1, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _fragmentBody = MakeStyle(1, TextAnchor.UpperLeft, FontStyle.Normal, Color.white);
            _fragmentBody.wordWrap = true;
            _fragmentBody.clipping = TextClipping.Clip;
            _fragmentHeading = MakeStyle(1, TextAnchor.MiddleLeft, FontStyle.Bold, FragmentLilac);
        }

        private bool FragmentButton(Rect rect, string label, bool highlight = false)
        {
            var style = highlight ? _fragmentAction : _fragmentButton;
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(rect.height * .36f));
            return GUI.Button(rect, label, style);
        }

        private void FragmentCaption(Rect rect, string label, float size, Color color)
        {
            _fragmentCaption.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
            _fragmentCaption.normal.textColor = color;
            GUI.Label(rect, label, _fragmentCaption);
        }

        // Mirror only the outside strips of the purple sky. The complete original
        // remains centered at its native aspect, with no stretched stars or seams.
        private static void DrawFragmentBackdropEdges(Rect frame, Rect image, Texture texture)
        {
            var side = image.x - frame.x;
            if (side <= .5f || image.width <= 0f) return;
            var u = side / image.width;
            GUI.DrawTextureWithTexCoords(new Rect(frame.x, image.y, side, image.height),
                texture, new Rect(u, 0f, -u, 1f), true);
            GUI.DrawTextureWithTexCoords(new Rect(image.xMax, image.y, side, image.height),
                texture, new Rect(1f, 0f, -u, 1f), true);
        }

        private void DrawFragmentChapterScreen()
        {
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }
            EnsureFragmentStyles();
            var canvas = GetContentRect();
            var h = canvas.height;
            // The overview can follow a black transition. Only the list has a guaranteed
            // progressive background from flow.mg. Fit the original 640x480 art here.
            if (_fragmentOverviewBackdrop == null)
                _fragmentOverviewBackdrop = _host.GetInterfaceTexture("kakera_back_01");
            FillRect(canvas, new Color(.035f, .01f, .08f));
            if (_fragmentOverviewBackdrop != null)
            {
                GetBackgroundGeometry(canvas, _fragmentOverviewBackdrop, out var image, out _);
                DrawFragmentBackdropEdges(canvas, image, _fragmentOverviewBackdrop);
                GUI.DrawTexture(image, _fragmentOverviewBackdrop);
            }
            FillRect(canvas, new Color(.035f, .01f, .08f, .46f));
            var band = Relative(canvas, 0f, .03f, .33f, .06f);
            GUI.DrawTexture(band, _skin.FragmentHeader);
            _fragmentHeading.fontSize = Mathf.RoundToInt(.032f * h);
            band.x += .02f * h;
            GUI.Label(band, "碎片编织", _fragmentHeading);
            FragmentCaption(new Rect(canvas.xMax - .32f * h, band.y, .3f * h, band.height),
                "EP08　／　祭囃篇", .023f * h, FragmentLilac);
            FragmentCaption(new Rect(canvas.x, canvas.y + .18f * h, canvas.width, .14f * h),
                "碎 片 之 海", .066f * h, Color.white);
            FragmentCaption(new Rect(canvas.x, canvas.y + .35f * h, canvas.width, .15f * h),
                "选择一枚碎片，查看与它相连的记忆。\n读完前置碎片后，新的故事将会开启。",
                .031f * h, FragmentLilac);

            using (new GuiEnabledScope(GUI.enabled && !_returnTitleSaveFailed))
            {
                var button = new Rect(canvas.x + .34f * canvas.width, canvas.y + .56f * h,
                    .32f * canvas.width, .09f * h);
                if (FragmentButton(button, "进入碎片列表", true)) EnterFragmentList();
                button.y += .12f * h;
                if (FragmentButton(button, "保存与载入"))
                {
                    _saveLoadVisible = true;
                    SuppressInput();
                }
                if (FragmentButton(new Rect(canvas.x + .38f * canvas.width, canvas.y + .85f * h,
                        .24f * canvas.width, .07f * h), "返回主菜单"))
                    ReturnFromFragments();
            }
            if (_returnTitleSaveFailed) DrawFragmentSaveFailure(canvas);
        }

        private void DrawFragmentListScreen()
        {
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }
            EnsureFragmentStyles();
            // flow.mg owns the progressive kakera_back scene and its audio.
            var canvas = GetContentRect();
            var unit = canvas.height / 768f;
            // Preserve the 1024x768 layout on original backgrounds. On wide screens
            // distribute four columns across the frame without distorting the cards.
            var wide = canvas.width > 1.5f * canvas.height;
            var cardWidth = (wide ? 260f : 240f) * unit;
            var cardHeight = cardWidth * .625f;
            var margin = (wide ? 72f : 8f) * unit;
            var stride = (canvas.width - margin * 2f - cardWidth) / 3f;
            var tutorial = PlayerPrefs.GetInt(FragmentTutorialSeenKey, 0) == 0;
            var blocked = tutorial || _fragment51ContinuationNoticeVisible || _returnTitleSaveFailed;
            var entries = _host.GetVisibleFragments(_runtime.Memory);
            var pages = Mathf.Max(1, Mathf.CeilToInt(entries.Count / 8f));
            var page = Mathf.Clamp(_host.FragmentPage, 0, pages - 1);
            var first = page * 8;
            var selected = _host.GetSelectedFragment();
            // A restored selection must still be visible on this page before it can be read.
            var onPage = false;
            using (new GuiEnabledScope(GUI.enabled && !blocked))
            {
                for (var i = 0; i < 8 && first + i < entries.Count; i++)
                {
                    var entry = entries[first + i];
                    if (entry == selected) onPage = true;
                    var card = new Rect(canvas.x + margin + i % 4 * stride,
                        canvas.y + (224f + i / 4 * 176f) * unit - cardHeight * .5f,
                        cardWidth, cardHeight);
                    if (DrawFragmentEntry(card, entry)) return;
                }
                if (!onPage) selected = null;
                var title = selected == null ? "碎片之海" : FragmentTitle(selected);
                _fragmentCaption.fontSize = Mathf.RoundToInt(31f * unit);
                _fragmentCaption.normal.textColor = Color.white;
                DrawShadowLabel(new Rect(canvas.x + 122f * unit, canvas.y + 31f * unit,
                    canvas.width - 244f * unit, 96f * unit), title, _fragmentCaption);
                if (DrawFragmentArrow(canvas, -1, page > 0) ||
                    DrawFragmentArrow(canvas, 1, page + 1 < pages)) return;

                var info = new Rect(canvas.x + 17f * unit, canvas.y + 492f * unit,
                    canvas.width - 34f * unit, 146f * unit);
                DrawFragmentDetails(info, selected);
                DrawFragmentFooter(canvas, selected, page, pages);
            }
            if (tutorial) DrawFragmentTutorialIfNeeded(canvas);
            else if (_fragment51ContinuationNoticeVisible) DrawFragment51ContinuationNotice(canvas);
            else if (_returnTitleSaveFailed) DrawFragmentSaveFailure(canvas);
        }

        private bool DrawFragmentArrow(Rect canvas, int direction, bool enabled)
        {
            var unit = canvas.height / 768f;
            var area = new Rect(canvas.center.x + direction * (canvas.width * .5f - 64f * unit) - 39f * unit,
                canvas.y + 37f * unit, 78f * unit, 84f * unit);
            var previous = GUI.color;
            GUI.color = enabled ? Color.white : new Color(.7f, .62f, .78f, .35f);
            GUI.DrawTexture(area, direction < 0 ? _skin.FragmentPrevious : _skin.FragmentNext);
            GUI.color = previous;
            if (!enabled || !GUI.Button(area, GUIContent.none, GUIStyle.none)) return false;
            _host.ChangeFragmentPage(direction, _runtime.Memory);
            HigurashiDiagnosticLog.Info("Fragment", "Changed page=" + _host.FragmentPage +
                " direction=" + direction + " " + RuntimeLocation());
            SuppressInput();
            return true;
        }

        private void DrawFragmentFooter(Rect canvas, HigurashiFragmentDefinition selected, int page, int pages)
        {
            var w = canvas.width;
            var y = canvas.y + .89f * canvas.height;
            var h = .08f * canvas.height;
            if (FragmentButton(new Rect(canvas.x + .02f * w, y, .18f * w, h), "返回总览"))
            {
                ExitFragmentList();
                return;
            }
            if (FragmentButton(new Rect(canvas.x + .21f * w, y, .20f * w, h), "保存与载入"))
            {
                AutoSaveFragmentProgress("fragment-list-save-load");
                _saveLoadVisible = true;
                SuppressInput();
                return;
            }
            var available = selected != null && _host.AreFragmentPrerequisitesMet(selected, _runtime.Memory);
            using (new GuiEnabledScope(GUI.enabled && available))
            {
                var label = selected == null ? "请选择碎片" : available ? "阅读此碎片" : "未满足条件";
                if (FragmentButton(new Rect(canvas.x + .42f * w, y, .24f * w, h), label, available))
                {
                    StartSelectedFragment();
                    return;
                }
            }
            if (FragmentButton(new Rect(canvas.x + .67f * w, y, .20f * w, h), "返回主菜单"))
                ReturnFromFragments();
            FragmentCaption(new Rect(canvas.x + .875f * w, y, .12f * w, h),
                (page + 1) + " / " + pages, .34f * h, Color.white);
        }

        private static string FragmentTitle(HigurashiFragmentDefinition entry)
        {
            var title = entry.Id == 50 && entry.Title == "祭杂篇的碎片" ? "祭囃篇的碎片" : entry.Title;
            return entry.Id.ToString("00") + "　" + title;
        }

        private bool DrawFragmentEntry(Rect card, HigurashiFragmentDefinition entry)
        {
            var state = _host.GetFragmentViewState(entry, _runtime.Memory);
            var available = _host.AreFragmentPrerequisitesMet(entry, _runtime.Memory);
            var selected = _host.SelectedFragmentId == entry.Id;
            var unit = card.height / 150f;
            if (selected)
            {
                FillRect(Inset(card, -6f * unit), new Color(.88f, .57f, 1f, .56f));
                FillRect(Inset(card, -3f * unit), Color.white);
            }
            var art = _host.GetFragmentPreview(entry.Id, selected);
            if (art != null)
            {
                GUI.DrawTexture(card, art);
                var overlay = _host.GetFragmentOverlay(state);
                if (overlay != null) GUI.DrawTexture(card, overlay);
            }
            else
            {
                // Existing installations can lack MobileUI. Keep all interactions available.
                GUI.DrawTexture(card, selected ? _skin.FragmentGlow : _skin.FragmentButton);
                FragmentCaption(card, FragmentTitle(entry), 20f * unit, Color.white);
            }
            var number = new Rect(card.x + 3f * unit, card.y + 3f * unit, 39f * unit, 26f * unit);
            var badge = new Rect(card.xMax - 83f * unit, card.yMax - 29f * unit, 80f * unit, 26f * unit);
            FillRect(number, FragmentInk);
            FillRect(badge, FragmentInk);
            FragmentCaption(number, entry.Id.ToString("00"), 17f * unit, Color.white);
            var color = state == HigurashiFragmentViewState.Viewed ? FragmentMint :
                state == HigurashiFragmentViewState.BrokenButFixable ? new Color(1f, .82f, .47f) :
                available ? Color.white : FragmentLilac;
            FragmentCaption(badge, FragmentStateLabel(state, available), 17f * unit, color);

            if (!GUI.Button(card, GUIContent.none, GUIStyle.none)) return false;
            // Selecting a locked card must never enter kakera_miss.
            if (selected && available) StartSelectedFragment();
            else
            {
                _host.SelectFragment(entry.Id, _runtime.Memory);
                SuppressInput();
            }
            return true;
        }

        private void DrawFragmentDetails(Rect area, HigurashiFragmentDefinition entry)
        {
            var unit = area.height / 146f;
            FillRect(area, FragmentInk);
            FillRect(new Rect(area.x, area.y, area.width, unit), FragmentLilac);
            FillRect(new Rect(area.x, area.yMax - unit, area.width, unit), FragmentLilac);
            if (entry == null)
            {
                FragmentCaption(area, "轻触碎片查看说明与前置条件", 22f * unit, FragmentLilac);
                return;
            }
            var columnSplit = area.width * (456f / 990f);
            var title = new Rect(area.x + 16f * unit, area.y + 7f * unit,
                columnSplit - 36f * unit, 29f * unit);
            _fragmentHeading.fontSize = Mathf.RoundToInt(19f * unit);
            GUI.Label(title, "碎片说明", _fragmentHeading);
            var description = new Rect(title.x, title.yMax + 3f * unit, title.width, 99f * unit);
            _fragmentBody.fontSize = Mathf.RoundToInt(19f * unit);
            var body = string.IsNullOrEmpty(entry.Description) ? "暂无说明" : entry.Description;
            var content = new GUIContent(body);
            while (_fragmentBody.fontSize > 1 &&
                   _fragmentBody.CalcHeight(content, description.width) > description.height)
                _fragmentBody.fontSize--;
            GUI.Label(description, body, _fragmentBody);

            var ids = entry.Prereqs;
            title.x = area.x + columnSplit;
            var met = 0;
            var columns = ids.Length > 4 ? 2 : 1;
            var rows = (ids.Length + columns - 1) / columns;
            var width = (area.width - columnSplit - 12f * unit) / columns;
            var lineHeight = 99f * unit / Mathf.Max(4, rows);
            _fragmentBody.fontSize = Mathf.Max(1, Mathf.RoundToInt(lineHeight * .69f));
            for (var i = 0; i < ids.Length; i++)
            {
                var item = _host.GetFragmentById(ids[i]);
                var read = _runtime.Memory.GetLocalFlag(HigurashiFragmentCatalog.FragmentReadFlag(ids[i])) != 0;
                if (read) met++;
                var line = new Rect(title.x + i / rows * width, description.y + i % rows * lineHeight,
                    width, lineHeight);
                _fragmentBody.normal.textColor = read ? FragmentMint : Color.white;
                GUI.Label(line, (read ? "已读　" : "未读　") +
                    (item == null ? ids[i].ToString("00") : FragmentTitle(item)), _fragmentBody);
            }
            _fragmentBody.normal.textColor = Color.white;
            GUI.Label(title, "前置碎片　" + met + " / " + ids.Length, _fragmentHeading);
            if (ids.Length == 0)
                GUI.Label(new Rect(title.x, description.y, width, lineHeight), "无需前置条件", _fragmentBody);
        }

        private Rect DrawFragmentNotice(Rect canvas, string title, string message)
        {
            DrawModalShade(GetContentRect());
            var unit = canvas.height / 768f;
            var panel = new Rect(canvas.center.x - 380f * unit, canvas.center.y - 176f * unit,
                760f * unit, 352f * unit);
            FillRect(panel, FragmentLilac);
            FillRect(Inset(panel, 2f * unit), new Color(.065f, .035f, .105f));
            var header = new Rect(panel.x + 2f * unit, panel.y + 2f * unit,
                panel.width - 4f * unit, 64f * unit);
            GUI.DrawTexture(header, _skin.FragmentHeader);
            FragmentCaption(header, title, 26f * unit, Color.white);
            FragmentCaption(new Rect(panel.x, header.yMax, panel.width, 184f * unit),
                message, 21f * unit, Color.white);
            return new Rect(panel.center.x - 124f * unit, panel.yMax - 82f * unit,
                248f * unit, 58f * unit);
        }

        private void DrawFragmentTutorialIfNeeded(Rect canvas)
        {
            var button = DrawFragmentNotice(canvas, "碎片操作说明",
                "轻触卡片查看说明与解锁条件，使用左右箭头翻页。\n\n" +
                "再次轻触已选中的可读卡片，或按「阅读此碎片」进入剧情。\n" +
                "未解锁的碎片可以查看条件，不能开始阅读。");
            if (!FragmentButton(button, "我知道了", true)) return;
            PlayerPrefs.SetInt(FragmentTutorialSeenKey, 1);
            PlayerPrefs.Save();
            SuppressInput();
        }

        private void DrawFragment51ContinuationNotice(Rect canvas)
        {
            var button = DrawFragmentNotice(canvas, "碎片编织",
                "请再次阅读「碎片 50　祭囃篇的碎片」，以继续正篇流程。");
            if (!FragmentButton(button, "我知道了", true)) return;
            _fragment51ContinuationNoticeVisible = false;
            SuppressInput();
        }

        private void ReturnFromFragments()
        {
            var reason = _host.FragmentChapterVisible ? "fragment-overview-return-title" :
                "fragment-list-return-title";
            _returnTitleSaveFailed = !AutoSaveFragmentProgress(reason);
            if (!_returnTitleSaveFailed) ReturnToTitle(autoSave: false);
            SuppressInput();
        }

        private void DrawFragmentSaveFailure(Rect canvas)
        {
            var button = DrawFragmentNotice(canvas, "保存失败",
                "碎片进度未能保存。放弃进度将返回主菜单，丢失未保存的内容。");
            button.x += button.width * .08f;
            button.width *= .84f;
            var step = button.width * 1.07f;
            button.x -= step;
            if (FragmentButton(button, "重试保存", true))
            {
                ReturnFromFragments();
                return;
            }
            button.x += step;
            if (FragmentButton(button, "留在此处"))
            {
                _returnTitleSaveFailed = false;
                SuppressInput();
            }
            button.x += step;
            if (FragmentButton(button, "放弃进度"))
            {
                _returnTitleSaveFailed = false;
                ReturnToTitle(autoSave: false, discardUnsavedProgress: true);
                SuppressInput();
            }
        }

        private static string FragmentStateLabel(HigurashiFragmentViewState state, bool available)
        {
            switch (state)
            {
                case HigurashiFragmentViewState.Viewed:
                    return "已读";
                case HigurashiFragmentViewState.BrokenButFixable:
                    return "待重读";
                case HigurashiFragmentViewState.Broken:
                    return "未解锁";
                default:
                    return available ? "可读" : "未解锁";
            }
        }
    }
}
