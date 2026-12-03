using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    public static class ReportWorkbenchUI
    {
        static readonly Color Paper = UiPalette.Paper;
        static readonly Color Muted = UiPalette.Muted;
        static readonly Color Ink = UiPalette.Alpha(UiPalette.Ink, .985f);
        static readonly Color Card = UiPalette.Raised;
        static TMP_FontAsset font;

        // Invoke during scene/prefab construction. All references are serialized;
        // runtime listeners are bound by ReportWorkbench.Open, not editor closures.
        public static ReportWorkbench Build(Transform parent, Font chineseFont)
        {
            if (!chineseFont) throw new ArgumentNullException("chineseFont");
            font = UiAssetFactory.FontAsset(chineseFont);
            GameObject obj = new GameObject("报告工作台", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            obj.transform.SetParent(parent, false);
            Canvas canvas = obj.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
            CanvasScaler scale = obj.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1920, 1080); scale.matchWidthOrHeight = .5f;
            ReportWorkbench workbench = obj.AddComponent<ReportWorkbench>(); workbench.canvas = canvas; workbench.font = font;
            RectTransform background = Rect("背景", obj.transform); Stretch(background); background.gameObject.AddComponent<Image>().color = Ink;

            TMP_Text heading = Label("标题", obj.transform, "签字之前 · 报告工作台", 38, Paper);
            Anchor(heading.rectTransform, new Vector2(.035f, .916f), new Vector2(.68f, .973f));
            workbench.revisionText = Label("报告版本", obj.transform, "正在整理", 21, Muted);
            Anchor(workbench.revisionText.rectTransform, new Vector2(.035f, .87f), new Vector2(.965f, .91f));

            RectTransform shelf = Panel("已取得的材料", obj.transform, new Vector2(.035f, .17f), new Vector2(.285f, .855f));
            workbench.shelfCount = Label("材料数量", shelf, "已取得的材料", 25, Paper);
            Anchor(workbench.shelfCount.rectTransform, new Vector2(.045f, .925f), new Vector2(.955f, .98f));
            RectTransform shelfViewport;
            Scroll(shelf, new Vector2(.035f, .025f), new Vector2(.965f, .91f), out workbench.shelfContent, out shelfViewport);
            DropTarget(shelf, workbench, true, ReportSlot.Claim);
            DropTarget(shelfViewport, workbench, true, ReportSlot.Claim);

            RectTransform board = Rect("论证的四个部分", obj.transform);
            Anchor(board, new Vector2(.305f, .17f), new Vector2(.685f, .855f));
            workbench.slotContents = new RectTransform[4]; workbench.slotCounts = new TMP_Text[4];
            string[] descriptions = { "界定这份报告谈论的范围", "哪些记录支持所写的结论", "适用条件、误差与未知项", "谁提出、执行、核查和决定" };
            for (int i = 0; i < 4; i++)
            {
                ReportSlot slot = (ReportSlot)i;
                int column = i % 2; int row = i / 2;
                RectTransform container = Panel(ReportWorkbench.SlotTitle(slot), board,
                    new Vector2(column == 0 ? 0 : .52f, row == 0 ? .52f : 0),
                    new Vector2(column == 0 ? .48f : 1, row == 0 ? 1 : .48f));
                workbench.slotCounts[i] = Label("槽位名称", container, ReportWorkbench.SlotTitle(slot), 24, Paper);
                Anchor(workbench.slotCounts[i].rectTransform, new Vector2(.055f, .84f), new Vector2(.945f, .97f));
                TMP_Text description = Label("槽位说明", container, descriptions[i], 18, Muted);
                Anchor(description.rectTransform, new Vector2(.055f, .735f), new Vector2(.945f, .835f));
                RectTransform viewport;
                Scroll(container, new Vector2(.045f, .035f), new Vector2(.955f, .71f), out workbench.slotContents[i], out viewport);
                DropTarget(container, workbench, false, slot);
                DropTarget(viewport, workbench, false, slot);
            }

            RectTransform details = Panel("主张与责任", obj.transform, new Vector2(.705f, .17f), new Vector2(.965f, .855f));
            RectTransform detailContent, detailViewport;
            Scroll(details, new Vector2(.04f, .025f), new Vector2(.96f, .975f), out detailContent, out detailViewport);
            Label("主张标签", detailContent, "公开主张", 22, Muted);
            workbench.claimButton = Button(detailContent, "选择主张", 88);
            workbench.claimText = workbench.claimButton.GetComponentInChildren<TMP_Text>();
            Label("责任标签", detailContent, "责任说明", 22, Muted);
            workbench.responsibilityButton = Button(detailContent, "选择责任说明", 88);
            workbench.responsibilityText = workbench.responsibilityButton.GetComponentInChildren<TMP_Text>();
            Label("材料详情标签", detailContent, "所选材料", 22, Muted);
            workbench.selectionText = Label("材料全文与来源", detailContent, "点选卡片查看全文。", 21, Paper);
            Label("检查标签", detailContent, "一致性检查", 22, Muted);
            workbench.statusText = Label("具体缺口", detailContent, "尚未检查。", 21, Paper);
            Label("投影标签", detailContent, "送入会议的实际内容", 22, Muted);
            workbench.projectionText = Label("正式投影内容", detailContent, "尚未正式提交。", 20, Paper);

            workbench.footerHint = Label("操作说明", obj.transform, "点选卡片再点槽位，或直接拖拽。", 20, Muted);
            Anchor(workbench.footerHint.rectTransform, new Vector2(.035f, .118f), new Vector2(.965f, .154f));
            RectTransform footer = Rect("报告操作", obj.transform); Anchor(footer, new Vector2(.035f, .035f), new Vector2(.965f, .106f));
            HorizontalLayoutGroup footerLayout = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            footerLayout.spacing = 12; footerLayout.childControlWidth = footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = footerLayout.childForceExpandHeight = true;
            workbench.validateButton = Button(footer, "检查具体缺口", 70);
            workbench.submitButton = Button(footer, "正式提交报告", 70);
            workbench.finishButtons = new[] {
                Button(footer, "委托式署名", 70), Button(footer, "有限范围签名", 70), Button(footer, "保留意见", 70)
            };
            workbench.closeButton = Button(footer, "关闭工作台", 70);

            RectTransform templates = Rect("样式模板", obj.transform);
            workbench.cardTemplate = CardTemplate(templates);
            workbench.optionTemplate = Button(templates, "选项", 64); workbench.optionTemplate.gameObject.SetActive(false);
            templates.gameObject.SetActive(false);

            RectTransform modal = Rect("确认与选择", obj.transform); Stretch(modal);
            modal.gameObject.AddComponent<Image>().color = new Color(.015f, .025f, .03f, .95f);
            workbench.modal = modal.gameObject;
            RectTransform modalPanel = Panel("选择面板", modal, new Vector2(.19f, .11f), new Vector2(.81f, .89f));
            workbench.modalTitle = Label("选择标题", modalPanel, "选择", 34, Paper);
            Anchor(workbench.modalTitle.rectTransform, new Vector2(.05f, .9f), new Vector2(.95f, .975f));
            RectTransform modalContent, modalViewport;
            workbench.modalScroll = Scroll(modalPanel, new Vector2(.05f, .035f), new Vector2(.95f, .865f), out modalContent, out modalViewport);
            workbench.modalBody = Label("选择说明", modalContent, "", 24, Paper);
            workbench.modalChoices = Rect("选择项", modalContent);
            Vertical(workbench.modalChoices, 12, 0);
            modal.gameObject.SetActive(false);

            if (!UnityEngine.Object.FindFirstObjectByType<EventSystem>())
            {
                GameObject system = new GameObject("Report EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                system.transform.SetParent(parent, false);
            }
            obj.SetActive(false);
            return workbench;
        }

        static EvidenceDragCard CardTemplate(Transform parent)
        {
            RectTransform root = Rect("证据卡样式", parent);
            Image image = root.gameObject.AddComponent<Image>(); image.color = Card;
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.AddComponent<Button>().targetGraphic = image;
            Vertical(root, 8, 14);
            root.gameObject.AddComponent<LayoutElement>().minHeight = 116;
            EvidenceDragCard card = root.gameObject.AddComponent<EvidenceDragCard>(); card.group = group; card.background = image;
            card.title = Label("证据标题", root, "材料名称", 22, Paper);
            card.summary = Label("证据摘要", root, "材料摘要", 19, Paper);
            card.location = Label("放置位置", root, "尚未放入报告", 17, Muted);
            card.removeButton = Button(root, "取回材料区", 38);
            card.removeButton.GetComponentInChildren<TMP_Text>().fontSize = 22;
            root.gameObject.SetActive(false);
            return card;
        }

        static void DropTarget(RectTransform target, ReportWorkbench owner, bool shelf, ReportSlot slot)
        {
            EvidenceDragCard drop = target.gameObject.AddComponent<EvidenceDragCard>();
            drop.owner = owner; drop.onShelf = shelf; drop.isSlot = !shelf; drop.slot = slot;
            Button button = target.gameObject.AddComponent<Button>(); button.targetGraphic = target.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
        }

        static ScrollRect Scroll(Transform parent, Vector2 min, Vector2 max, out RectTransform content, out RectTransform viewport)
        {
            RectTransform root = Rect("可滚动区域", parent); Anchor(root, min, max);
            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 36;
            viewport = Rect("Viewport", root); Stretch(viewport); viewport.offsetMax = new Vector2(-16, 0);
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .005f);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Rect("Content", viewport); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = Vector2.zero; content.anchoredPosition = Vector2.zero;
            Vertical(content, 16, 2); content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content;
            RectTransform track = Rect("滚动条", root); track.anchorMin = new Vector2(1, 0); track.anchorMax = Vector2.one; track.pivot = new Vector2(1, .5f);
            track.sizeDelta = new Vector2(7, 0); track.anchoredPosition = Vector2.zero;
            track.gameObject.AddComponent<Image>().color = UiPalette.Alpha(UiPalette.Muted, .12f);
            RectTransform handle = Rect("滑块", track); Stretch(handle); Image handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = UiPalette.Alpha(UiPalette.Accent, .65f);
            Scrollbar bar = track.gameObject.AddComponent<Scrollbar>(); bar.direction = Scrollbar.Direction.BottomToTop; bar.handleRect = handle; bar.targetGraphic = handleImage;
            scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        static Button Button(Transform parent, string caption, int minimumHeight)
        {
            RectTransform rt = Rect(caption, parent); Image image = rt.gameObject.AddComponent<Image>(); image.color = Card;
            HorizontalLayoutGroup layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 12); layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            LayoutElement element = rt.gameObject.AddComponent<LayoutElement>(); element.minHeight = minimumHeight; element.flexibleWidth = 1;
            TMP_Text label = Label("文字", rt, caption, 22, Paper); label.alignment = TextAlignmentOptions.MidlineLeft;
            Button button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var feedback = rt.gameObject.AddComponent<UiButtonFeedback>(); feedback.label = label;
            var focus = Rect("焦点标记", rt); focus.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Image focusImage = focus.gameObject.AddComponent<Image>(); focusImage.color = UiPalette.Warm; focusImage.raycastTarget = false;
            Anchor(focus, new Vector2(0, .1f), new Vector2(0, .9f)); focus.sizeDelta = new Vector2(4, 0);
            feedback.focusMark = focusImage;
            feedback.Configure(caption == "正式提交报告" ? ChoiceStyle.Primary : caption == "关闭工作台" ? ChoiceStyle.Quiet : ChoiceStyle.Secondary);
            ColorBlock colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(.8f, 1, 1); colors.selectedColor = new Color(.8f, 1, 1);
            colors.pressedColor = new Color(.5f, .75f, .77f); colors.disabledColor = new Color(.4f, .45f, .46f); button.colors = colors;
            return button;
        }

        static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max)
        {
            RectTransform panel = Rect(name, parent); Anchor(panel, min, max); panel.gameObject.AddComponent<Image>().color = UiPalette.Panel; return panel;
        }
        static void Vertical(RectTransform target, int spacing, int padding)
        {
            VerticalLayoutGroup layout = target.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = spacing; layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        }
        static TMP_Text Label(string name, Transform parent, string value, int size, Color color)
        {
            TMP_Text text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = Mathf.Max(22, size); text.gameObject.AddComponent<UiTypeSize>().regularSize = Mathf.Max(22, size); text.color = color; text.text = value;
            text.richText = false; text.raycastTarget = false; text.alignment = TextAlignmentOptions.TopLeft; text.lineSpacing = 6;
            text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow; return text;
        }
        static RectTransform Rect(string name, Transform parent)
        { GameObject obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false); return obj.GetComponent<RectTransform>(); }
        static void Stretch(RectTransform rect) { Anchor(rect, Vector2.zero, Vector2.one); }
        static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
