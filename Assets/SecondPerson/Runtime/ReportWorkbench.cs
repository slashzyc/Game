using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SecondPerson.UnityRuntime
{
    public sealed class ReportWorkbench : MonoBehaviour
    {
        public Canvas canvas;
        public TMP_FontAsset font;
        public RectTransform shelfContent;
        public RectTransform[] slotContents;
        public TMP_Text[] slotCounts;
        public EvidenceDragCard cardTemplate;
        public Button optionTemplate;
        public TMP_Text selectionText;
        public TMP_Text statusText;
        public TMP_Text projectionText;
        public TMP_Text claimText;
        public TMP_Text responsibilityText;
        public TMP_Text revisionText;
        public TMP_Text shelfCount;
        public TMP_Text footerHint;
        public Button claimButton;
        public Button responsibilityButton;
        public Button validateButton;
        public Button submitButton;
        public Button closeButton;
        public Button[] finishButtons;
        public GameObject modal;
        public TMP_Text modalTitle;
        public TMP_Text modalBody;
        public RectTransform modalChoices;
        public ScrollRect modalScroll;

        public event Action<ChapterOutcome> Finished;
        public event Action<ChapterOutcome> FinishRequested;
        public event Action Changed;
        public Action Clicked;
        public bool AllowSubmission { get; private set; } = true;
        public bool AllowFinish { get; private set; } = true;
        bool largeText;

        public void ConfigureContext(bool submission, bool finish)
        {
            AllowSubmission = submission; AllowFinish = finish;
            if (IsOpen) UpdateControls();
        }
        public void SetLargeText(bool value)
        {
            largeText = value;
            foreach (UiTypeSize size in GetComponentsInChildren<UiTypeSize>(true)) size.Apply(value);
            // Keep the responsibility caption above placed cards at the real large-font line height.
            if(slotContents!=null && slotContents.Length>3 && slotContents[3])
            {
                // Settings and first open apply while the workbench hierarchy is inactive.
                var scrollArea=slotContents[3].GetComponentInParent<ScrollRect>(true);
                if(scrollArea)
                {
                    var description=scrollArea.transform.parent.Find("槽位说明");
                    if(description)
                    {
                        description.GetComponent<TMP_Text>().text="提出、执行、核查与决定";
                        var caption=(RectTransform)description;
                        caption.anchorMin=new Vector2(.055f,value?.715f:.735f);
                        caption.anchorMax=new Vector2(.945f,.835f);
                        var viewport=(RectTransform)scrollArea.transform;
                        viewport.anchorMax=new Vector2(viewport.anchorMax.x,value?.69f:.71f);
                    }
                }
            }
        }
        public ReportWorkspaceState CaptureWorkspace(ChapterModel chapter)
        {
            if (model != chapter) return ReportWorkspaceState.FromDraft(chapter.State);
            var state = new ReportWorkspaceState { ModelRevision = chapter.State.ReportRevision, ClaimChosen = claimChosen,
                ResponsibilityChosen = responsibilityChosen, Claim = claim, Responsibility = responsibility };
            foreach (EvidencePlacement p in placements) state.Placements.Add(new EvidencePlacement(p.EvidenceId, p.Slot));
            return state;
        }
        public void RestoreWorkspace(ChapterModel chapter, ReportWorkspaceState state)
        {
            if (state == null) state = ReportWorkspaceState.FromDraft(chapter.State);
            state.Validate(chapter.State);
            model = chapter; loadedRevision = chapter.State.ReportRevision;
            claim = state.Claim; responsibility = state.Responsibility;
            claimChosen = state.ClaimChosen; responsibilityChosen = state.ResponsibilityChosen;
            placements.Clear();
            foreach (EvidencePlacement p in state.Placements) placements.Add(new EvidencePlacement(p.EvidenceId, p.Slot));
            selectedId = null;
        }
        void ClickSound() { if (Clicked != null) Clicked(); }
        public void ShowMessage(string title, string message)
        {
            if (!IsOpen) return;
            statusText.text = message;
            BeginModal(title, message);
            ModalOption("返回整理", HideModal);
        }
        public bool IsOpen { get { return gameObject.activeInHierarchy && model != null; } }
        public bool CanEdit { get { return IsOpen && model.State.Outcome == ChapterOutcome.None && !modal.activeSelf; } }
        public bool HasCardDrag { get { return dragSource != null; } }

        ChapterModel model;
        Action closed;
        Action<string> submitted;
        readonly List<EvidencePlacement> placements = new List<EvidencePlacement>();
        ClaimScope claim;
        string responsibility;
        bool claimChosen;
        bool responsibilityChosen;
        string selectedId;
        EvidenceDragCard dragSource;
        RectTransform dragGhost;
        CursorLockMode previousLock;
        bool previousCursorVisible;
        int loadedRevision = -1;
        bool finishPending;
        bool buttonsBound;
        bool themeApplied;

        static readonly Color NormalCard = UiPalette.Raised;
        static readonly Color SelectedCard = UiPalette.Selected;
        static readonly string[] ResponsibilityIds = { "verified_delegation", "limited_verification", "reserve", "complete_theory" };
        static readonly string[] ResponsibilityTitles = { "核查实证，披露委托", "限定验证责任与补测条件", "延后个人署名，保存材料", "声称已独立证明完整理论" };

        public void Open(ChapterModel chapter, Action onClosed, Action<string> onSubmitted)
        {
            if (chapter == null) throw new ArgumentNullException("chapter");
            if (IsOpen) Close();
            // Keep a not-yet-complete local arrangement across closing this same
            // model; a loaded/new game always rebuilds from its saved draft.
            bool refreshDraft = model != chapter || loadedRevision != chapter.State.ReportRevision;
            model = chapter;
            if(!themeApplied) { UiPalette.ApplyTheme(transform); themeApplied=true; }
            BindStaticButtons();
            closed = onClosed;
            submitted = onSubmitted;
            previousLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            modal.SetActive(false);
            finishPending = false;
            if (refreshDraft)
            {
                placements.Clear();
                foreach (EvidencePlacement p in model.State.Draft.Placements) placements.Add(new EvidencePlacement(p.EvidenceId, p.Slot));
                claim = model.State.Draft.Claim;
                responsibility = model.State.Draft.Responsibility;
                claimChosen = responsibilityChosen = model.State.ReportRevision > 0;
                loadedRevision = model.State.ReportRevision;
            }
            selectedId = null;
            selectionText.text = "点选一张已取得的证据，查看它的内容与来源。再点击目标槽位即可放置；也可以直接拖拽。";
            statusText.text = "整理证据不会消耗研究时段。主张、验证、理解与责任需要分别说明。";
            projectionText.text = IsCurrentSubmission() ? "当前正式投影\n\n" + model.BuildProjection() : "尚无当前版本的正式投影。检查并提交报告后，这里呈现你实际整理的内容。";
            RebuildCards();
            UpdateControls();
            if (model.State.Outcome != ChapterOutcome.None) ShowOutcome();
        }

        public void Close()
        {
            if (!IsOpen) return;
            EndAnyDrag();
            Action callback = closed;
            closed = null;
            submitted = null;
            modal.SetActive(false);
            gameObject.SetActive(false);
            Cursor.lockState = previousLock;
            Cursor.visible = previousCursorVisible;
            if (callback != null) callback();
        }

        void Update()
        {
            if (!IsOpen || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (modal.activeSelf) HideModal(); else Close();
        }

        void OnDisable() { EndAnyDrag(); }

        void BindStaticButtons()
        {
            if (buttonsBound) return;
            buttonsBound = true;
            claimButton.onClick.AddListener(ChooseClaim);
            responsibilityButton.onClick.AddListener(ChooseResponsibility);
            validateButton.onClick.AddListener(ValidateDraft);
            submitButton.onClick.AddListener(SubmitDraft);
            closeButton.onClick.AddListener(Close);
            ChapterOutcome[] outcomes = { ChapterOutcome.DelegatedSignature, ChapterOutcome.LimitedSignature, ChapterOutcome.Reserved };
            for (int i = 0; i < finishButtons.Length && i < outcomes.Length; i++)
            {
                ChapterOutcome outcome = outcomes[i];
                finishButtons[i].onClick.AddListener(delegate { RequestFinish(outcome); });
            }
            foreach (EvidenceDragCard target in GetComponentsInChildren<EvidenceDragCard>(true))
            {
                if (target == cardTemplate || !string.IsNullOrEmpty(target.evidenceId)) continue;
                Button button = target.GetComponent<Button>();
                if (button) button.onClick.AddListener(target.ClickTarget);
            }
        }

        public void SelectCard(string id)
        {
            if (!IsOpen || modal.activeSelf || !model.HasEvidence(id)) return;
            selectedId = id;
            EvidenceCard card = ChapterCatalog.FindEvidence(id);
            StringBuilder text = new StringBuilder(card.Kind + " / " + card.Title + "\n\n" + model.EvidenceText(id));
            text.Append("\n\n取得来源\n");
            foreach (EvidenceSource source in model.State.EvidenceSources)
                if (source.EvidenceId == id) text.Append("· ").Append(SourceTitle(source.SourceId)).Append("\n");
            selectionText.text = text.ToString();
            footerHint.text = "已选“" + card.Title + "”。点击槽位放置，或拖到槽位。点击证据区空白处可取回。";
            if (model.State.Outcome != ChapterOutcome.None) footerHint.text = "决定已归档，当前显示的是当时实际提交的记录。";
            PaintSelection();
            ClickSound();
        }

        public void PlaceSelected(ReportSlot slot)
        {
            if (!CanEdit) return;
            if (string.IsNullOrEmpty(selectedId)) { statusText.text = "先点选一张证据，再点击目标槽位。"; return; }
            PlaceCard(selectedId, slot);
        }

        public void ReturnSelected()
        {
            if (!CanEdit || string.IsNullOrEmpty(selectedId)) return;
            RemoveCard(selectedId);
        }

        void PlaceCard(string id, ReportSlot slot)
        {
            if (!model.HasEvidence(id) || !Enum.IsDefined(typeof(ReportSlot), slot)) return;
            EvidencePlacement existing = placements.Find(delegate(EvidencePlacement p) { return p.EvidenceId == id; });
            if (existing != null && existing.Slot == slot) { statusText.text = "这张证据已经在“" + SlotTitle(slot) + "”中，没有重复放置。"; return; }
            if (existing != null) placements.Remove(existing);
            placements.Add(new EvidencePlacement(id, slot));
            DraftChanged();
        }

        public void RemoveCard(string id)
        {
            if (!CanEdit) return;
            int count = placements.RemoveAll(delegate(EvidencePlacement p) { return p.EvidenceId == id; });
            if (count == 0) { statusText.text = "这张证据尚未放入报告，仍保留在材料区。"; return; }
            DraftChanged();
        }

        public bool BeginCardDrag(EvidenceDragCard source, PointerEventData data)
        {
            if (!CanEdit || !model.HasEvidence(source.evidenceId)) return false;
            EndAnyDrag();
            selectedId = source.evidenceId;
            SelectCard(selectedId);
            dragSource = source;
            GameObject ghost = new GameObject("拖动中的证据", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            dragGhost = ghost.GetComponent<RectTransform>();
            dragGhost.SetParent(canvas.transform, false);
            dragGhost.anchorMin = dragGhost.anchorMax = new Vector2(.5f, .5f);
            dragGhost.sizeDelta = new Vector2(360, 88);
            ghost.GetComponent<Image>().color = UiPalette.Alpha(UiPalette.Selected,.94f);
            CanvasGroup group = ghost.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            GameObject labelObject = new GameObject("证据名称", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(dragGhost, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one; labelRect.offsetMin = new Vector2(16, 8); labelRect.offsetMax = new Vector2(-16, -8);
            TMP_Text label = labelObject.GetComponent<TMP_Text>(); label.font = font; label.fontSize = 22; label.color = UiPalette.Paper; label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.MidlineLeft; label.richText = false;
            label.text = ChapterCatalog.FindEvidence(source.evidenceId).Title;
            MoveCardDrag(source, data);
            return true;
        }

        public void MoveCardDrag(EvidenceDragCard source, PointerEventData data)
        {
            if (dragSource != source || !dragGhost) return;
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, data.position, data.pressEventCamera, out local))
                dragGhost.anchoredPosition = local + new Vector2(35, -35);
        }

        public void EndCardDrag(EvidenceDragCard source)
        {
            if (dragSource == source) EndAnyDrag();
        }

        void EndAnyDrag()
        {
            EvidenceDragCard prior = dragSource;
            dragSource = null;
            if (prior) prior.RestoreAppearance();
            if (dragGhost) { dragGhost.gameObject.SetActive(false); Destroy(dragGhost.gameObject); }
            dragGhost = null;
        }

        public void DropInSlot(ReportSlot slot)
        {
            if (!CanEdit || !dragSource) return;
            string id = dragSource.evidenceId;
            EndAnyDrag();
            PlaceCard(id, slot);
        }

        public void DropOnShelf()
        {
            if (!CanEdit || !dragSource) return;
            string id = dragSource.evidenceId;
            EndAnyDrag();
            RemoveCard(id);
        }

        public void ChooseClaim()
        {
            if (!CanEdit) return;
            BeginModal("选择报告主张", "选择你准备公开陈述的内容。支持卡和限制卡需要与这个范围一致。");
            foreach (ClaimScope choice in new[] { ClaimScope.VerifiedResult, ClaimScope.LimitedRange, ClaimScope.Reservation, ClaimScope.UniversalTheory })
            {
                ClaimScope selected = choice;
                ModalOption(ChapterCatalog.ClaimTitle(selected), delegate
                {
                    HideModal();
                    if (claimChosen && claim == selected) return;
                    claim = selected; claimChosen = true; DraftChanged();
                });
            }
            ModalOption("返回，暂不修改", HideModal);
        }

        public void ChooseResponsibility()
        {
            if (!CanEdit) return;
            BeginModal("选择责任说明", "说明你实际核查了什么、哪些工作接受了委托，以及仍不能承担的部分。");
            for (int i = 0; i < ResponsibilityIds.Length; i++)
            {
                string id = ResponsibilityIds[i];
                ModalOption(ResponsibilityTitles[i] + "\n" + ChapterCatalog.ResponsibilityText(id), delegate
                {
                    HideModal();
                    if (responsibilityChosen && responsibility == id) return;
                    responsibility = id; responsibilityChosen = true; DraftChanged();
                });
            }
            ModalOption("返回，暂不修改", HideModal);
        }

        void DraftChanged()
        {
            EndAnyDrag();
            finishPending = false;
            if (PersistDraft()) statusText.text = "草案已更新，尚未提交。可以继续调整，也可以检查哪些主张已有支持、哪些仍有缺口。";
            projectionText.text = "草案已修改。提交新版本后，投影才会呈现这次整理的内容。";
            RebuildCards();
            UpdateControls();
            if (Changed != null) Changed();
        }

        bool PersistDraft()
        {
            if (!claimChosen || !responsibilityChosen)
            {
                statusText.text = "请明确选择主张与责任说明。两项选定后，当前证据安排会写入草案。";
                return false;
            }
            if (DraftMatchesModel()) return true;
            ActionResult result = model.SetReport(claim, responsibility, placements);
            if (!result.Success) { statusText.text = result.Message; return false; }
            loadedRevision = model.State.ReportRevision;
            return true;
        }

        bool DraftMatchesModel()
        {
            ReportDraft saved = model.State.Draft;
            if (model.State.ReportRevision == 0 || saved.Claim != claim || saved.Responsibility != responsibility || saved.Placements.Count != placements.Count) return false;
            foreach (EvidencePlacement p in placements)
                if (!saved.Placements.Exists(delegate(EvidencePlacement other) { return other.EvidenceId == p.EvidenceId && other.Slot == p.Slot; })) return false;
            return true;
        }

        public void ValidateDraft()
        {
            if (!CanEdit) return;
            ClickSound();
            if (!PersistDraft())
            {
                BeginModal("先明确报告范围", statusText.text);
                ModalOption("返回整理", HideModal); return;
            }
            ReportValidation result = model.ValidateReport();
            statusText.text = result.Valid
                ? "主张、支持、限制与责任说明相互一致。\n尚未替你作出署名决定；正式提交后仍需明确确认。"
                : "需要补充或修改的具体内容\n\n• " + string.Join("\n\n• ", result.Issues.ToArray());
            UpdateControls();
            BeginModal(result.Valid ? "报告范围与证据一致" : "当前报告的具体缺口", statusText.text);
            ModalOption("返回整理", HideModal);
        }

        public void SubmitDraft()
        {
            if (!CanEdit || !AllowSubmission) return;
            ClickSound();
            if (!PersistDraft()) { BeginModal("先明确报告范围", statusText.text); ModalOption("返回整理", HideModal); return; }
            bool alreadySubmitted = IsCurrentSubmission();
            ReportValidation result = model.SubmitReport();
            if (!result.Valid)
            {
                statusText.text = "报告尚未提交\n\n• " + string.Join("\n\n• ", result.Issues.ToArray());
                UpdateControls();
                BeginModal("报告尚未提交", statusText.text);
                ModalOption("返回修改", HideModal);
                return;
            }
            projectionText.text = "正式投影 / 第 " + model.State.ReportRevision + " 版\n\n" + result.Projection;
            statusText.text = alreadySubmitted ? "当前版本已经提交，没有重复结算。最后的决定仍需你确认。" : "报告已送入投影。以下决定将按照这份报告的范围与责任说明执行。";
            UpdateControls();
            if (!alreadySubmitted && submitted != null) submitted(result.Projection);
        }

        public void RequestFinish(ChapterOutcome outcome)
        {
            if (!CanEdit || !AllowFinish || !IsCurrentSubmission()) { statusText.text = "先正式提交当前有效报告，再决定是否署名或保留意见。"; return; }
            ReportValidation validation = model.ValidateReport();
            if (!validation.Valid || validation.EligibleOutcome != outcome)
            {
                statusText.text = "这一决定与当前报告不一致。请修改主张、支持范围与责任说明，再重新提交。";
                return;
            }
            finishPending = true;
            BeginModal("确认：" + ChapterCatalog.OutcomeTitle(outcome), ChapterCatalog.OutcomeText(outcome) + "\n\n你将据以下实际报告作出决定：\n\n" + validation.Projection);
            ModalOption("确认" + ChapterCatalog.OutcomeTitle(outcome), delegate { CommitFinish(outcome); });
            ModalOption("返回报告，暂不决定", HideModal);
        }

        void CommitFinish(ChapterOutcome outcome)
        {
            if (!finishPending || model == null) return;
            finishPending = false;
            if (FinishRequested != null)
            {
                HideModal();
                FinishRequested(outcome);
                return;
            }
            ActionResult result = model.Finish(outcome);
            if (!result.Success) { HideModal(); statusText.text = result.Message; UpdateControls(); return; }
            ShowOutcome();
            UpdateControls();
            if (result.Changed && Finished != null) Finished(outcome);
        }

        void ShowOutcome()
        {
            StringBuilder recap = new StringBuilder(ChapterCatalog.OutcomeText(model.State.Outcome));
            recap.Append("\n\n这次记录留下了\n\n");
            foreach (string entry in model.BranchReview()) recap.Append("· ").Append(entry).Append("\n\n");
            BeginModal(ChapterCatalog.OutcomeTitle(model.State.Outcome), recap.ToString());
            ModalOption("查看已提交报告", HideModal);
            ModalOption("结束本次整理", Close);
        }

        void UpdateControls()
        {
            bool finished = model.State.Outcome != ChapterOutcome.None;
            claimText.text = claimChosen ? ChapterCatalog.ClaimTitle(claim) : "请选择你准备公开陈述的主张";
            responsibilityText.text = responsibilityChosen ? ChapterCatalog.ResponsibilityText(responsibility) : "请选择你愿意承担的责任";
            revisionText.text = finished ? "决定已记录 · " + ChapterCatalog.OutcomeTitle(model.State.Outcome)
                : !claimChosen || !responsibilityChosen ? "正在整理 · 主张与责任尚未选定"
                : "草案第 " + model.State.ReportRevision + " 版 · " + (IsCurrentSubmission() ? "已提交" : "未提交");
            claimButton.interactable = responsibilityButton.interactable = validateButton.interactable = !finished;
            submitButton.interactable = !finished && AllowSubmission && claimChosen && responsibilityChosen;
            ReportValidation validation = model.ValidateReport();
            ChapterOutcome[] outcomes = { ChapterOutcome.DelegatedSignature, ChapterOutcome.LimitedSignature, ChapterOutcome.Reserved };
            for (int i = 0; i < finishButtons.Length && i < outcomes.Length; i++)
                finishButtons[i].interactable = !finished && AllowFinish && IsCurrentSubmission() && validation.Valid && validation.EligibleOutcome == outcomes[i];
            if (finished) footerHint.text = "本周目的决定已经保存。这里只呈现实际经过的记录。";
            else if (!AllowSubmission) footerHint.text = "可整理与检查。正式提交请到会议室终端；最终决定在签字台确认。";
            else if (!AllowFinish) footerHint.text = "报告提交后会更新投影。回应质询后，到签字台确认最后决定。";
            else if (string.IsNullOrEmpty(selectedId)) footerHint.text = "点选卡片再点槽位，或拖拽放置。整理与检查不扣研究时段；最后决定须再次确认。";
        }

        bool IsCurrentSubmission()
        {
            return model != null && model.State.ReportRevision > 0 && model.State.SubmittedReportRevision == model.State.ReportRevision;
        }

        void RebuildCards()
        {
            ClearChildren(shelfContent);
            foreach (RectTransform content in slotContents) ClearChildren(content);
            shelfCount.text = "已取得 " + model.State.Evidence.Count + " / " + ChapterCatalog.Evidence.Length + " 份材料";
            foreach (EvidenceCard definition in ChapterCatalog.Evidence)
            {
                if (!model.HasEvidence(definition.Id)) continue;
                EvidencePlacement placement = placements.Find(delegate(EvidencePlacement p) { return p.EvidenceId == definition.Id; });
                CreateCard(definition, shelfContent, true, placement == null ? ReportSlot.Claim : placement.Slot, placement != null);
                if (placement != null) CreateCard(definition, slotContents[(int)placement.Slot], false, placement.Slot, true);
            }
            for (int i = 0; i < slotCounts.Length; i++)
            {
                ReportSlot slot = (ReportSlot)i;
                int count = placements.FindAll(delegate(EvidencePlacement p) { return p.Slot == slot; }).Count;
                slotCounts[i].text = SlotTitle(slot) + "  /  " + count + " 份";
            }
            PaintSelection();
            Canvas.ForceUpdateCanvases();
        }

        void CreateCard(EvidenceCard definition, RectTransform parent, bool shelf, ReportSlot slot, bool placed)
        {
            EvidenceDragCard item = Instantiate(cardTemplate, parent);
            item.owner = this; item.evidenceId = definition.Id; item.onShelf = shelf; item.slot = slot; item.isSlot = false;
            item.title.text = definition.Kind + " / " + definition.Title;
            item.summary.text = shelf ? Brief(definition.Summary, 72) : "";
            item.summary.gameObject.SetActive(shelf);
            item.location.text = shelf ? (placed ? "已放入“" + SlotTitle(slot) + "” · 再放置会移动这张卡" : "尚未放入报告") : "点选查看全文 · 可拖到另一栏";
            item.removeButton.gameObject.SetActive(!shelf && model.State.Outcome == ChapterOutcome.None);
            string id = definition.Id;
            item.GetComponent<Button>().onClick.AddListener(delegate { SelectCard(id); });
            item.removeButton.onClick.AddListener(delegate { RemoveCard(id); });
            item.gameObject.SetActive(true);
            foreach (UiTypeSize size in item.GetComponentsInChildren<UiTypeSize>(true)) size.Apply(largeText);
        }

        void PaintSelection()
        {
            foreach (EvidenceDragCard card in GetComponentsInChildren<EvidenceDragCard>())
                if (!string.IsNullOrEmpty(card.evidenceId) && card.background) card.background.color = card.evidenceId == selectedId ? SelectedCard : NormalCard;
        }

        void BeginModal(string title, string content)
        {
            EndAnyDrag();
            ClearChildren(modalChoices);
            modalTitle.text = title; modalBody.text = content;
            modal.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            modal.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            modalScroll.verticalNormalizedPosition = 1;
        }

        void ModalOption(string text, Action action)
        {
            Button option = Instantiate(optionTemplate, modalChoices);
            option.GetComponentInChildren<TMP_Text>(true).text = text;
            option.onClick.AddListener(delegate { ClickSound(); action(); });
            option.gameObject.SetActive(true);
            foreach (UiTypeSize size in option.GetComponentsInChildren<UiTypeSize>(true)) size.Apply(largeText);
            if (EventSystem.current && !EventSystem.current.currentSelectedGameObject) EventSystem.current.SetSelectedGameObject(option.gameObject);
        }

        public void HideModal()
        {
            finishPending = false;
            modal.SetActive(false);
            ClearChildren(modalChoices);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        static void ClearChildren(Transform parent)
        {
            foreach (Transform child in parent) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        }

        public static string SlotTitle(ReportSlot slot)
        {
            switch (slot)
            {
                case ReportSlot.Claim: return "主张";
                case ReportSlot.Support: return "支持";
                case ReportSlot.Limitations: return "限制";
                default: return "责任说明";
            }
        }

        static string Brief(string value, int length) { return value.Length <= length ? value : value.Substring(0, length) + "…"; }
        static string SourceTitle(string id)
        {
            switch (id)
            {
                case "opening": return "开场讨论";
                case "observation_window": return "观察窗旁的实验摘要";
                case "raw_logs": return "原始日志";
                case "sample_cabinet": return "样本柜与批次表";
                case "boundary_plot": return "适用条件图";
                case "calibration_station": return "校准台记录";
                case "main_terminal": return "主控终端";
                case "recycling_bin": return "作废维护标签";
                case "alarm_panel": return "仪器警报记录";
                case "independent_replication": return "独立复现报告";
                case "handwritten_derivation": return "林致远的手写推导";
                case "annotated_paper": return "反复修改的解释与批注";
                case "old_report": return "旧报告的责任记录";
                case "communication_terminal": return "通讯记录";
                case "assistant_credit": return "助手贡献确认";
                case "sensor_calibrated": return "本轮校准操作";
                case "minus_sign_corrected": return "手稿局部纠错";
                default: return id.StartsWith("experiment:", StringComparison.Ordinal) ? "本轮追加实验记录" : "已归档记录";
            }
        }
    }
}
