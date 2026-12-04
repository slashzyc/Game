using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace SecondPerson.UnityRuntime
{
    public sealed class ChapterView : MonoBehaviour
    {
        public GameObject panel, titleShade, screenShade, hudRoot, promptRoot, toastRoot, inspectionRoot;
        public TMP_Text eyebrow, heading, body, hud, prompt, toast, branding, contextFooter;
        public TMP_Text statTimes, statSamples, statRecords, inspectHeading, location;
        public RectTransform panelRect, bodyArea, choiceArea, choices, footerChoices;
        public UnityEngine.UI.Image panelBackground, separator;
        public UnityEngine.UI.Button buttonTemplate;
        public ScrollRect scroll, actionsScroll;
        public RawImage inspectionImage;
        public CanvasGroup letterbox, panelGroup, toastGroup;
        public Action ResetInspection;
        public Action Clicked;
        float toastUntil;
        float? authoredScreenShadeAlpha;
        bool largeText, pendingLayout, pendingFocus;
        InputPhase phase = InputPhase.Title;
        readonly List<UnityEngine.UI.Button> buttons = new List<UnityEngine.UI.Button>();
        Interactable interactionTarget;
        Camera interactionCamera;
        Canvas markerCanvas;
        RectTransform targetMarker;
        SciFiHud sciFiHud;
        bool themeApplied;
        bool hasMission;

        void Awake() { EnsureTheme(); }
        void EnsureTheme()
        {
            if(themeApplied || !Application.isPlaying || !heading || !heading.font || !panelRect) return;
            themeApplied=true;
            UiPalette.ApplyTheme(transform);
            if(panelBackground) { panelBackground.sprite=null; panelBackground.type=UnityEngine.UI.Image.Type.Simple; }
            if(body) { body.color=UiPalette.Paper; body.lineSpacing=6; body.paragraphSpacing=10; }
            if(heading) { heading.fontStyle=FontStyles.Normal; heading.color=UiPalette.Paper; }
            if(eyebrow) { eyebrow.color=UiPalette.Accent; eyebrow.characterSpacing=2; }
            if(branding) { branding.color=UiPalette.Muted; branding.characterSpacing=4; }
            AddRule(panelRect,"PanelTopRule",new Vector2(0,1),Vector2.one,new Vector2(0,-2),Vector2.zero,UiPalette.Alpha(UiPalette.Accent,.8f));
            AddRule(panelRect,"PanelLowerRule",Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,1),UiPalette.Line);
            if(inspectionRoot)
                AddRule((RectTransform)inspectionRoot.transform,"PreviewTopRule",new Vector2(0,1),Vector2.one,new Vector2(0,-2),Vector2.zero,UiPalette.Accent);
            if(promptRoot)
            {
                var r=(RectTransform)promptRoot.transform;
                r.sizeDelta=new Vector2(600,70); r.anchoredPosition=new Vector2(0,78);
                var bg=promptRoot.GetComponent<UnityEngine.UI.Image>(); if(bg) bg.color=UiPalette.Alpha(UiPalette.Ink,.88f);
                AddRule(r,"InteractionRule",new Vector2(0,1),Vector2.one,new Vector2(0,-2),Vector2.zero,UiPalette.Accent);
            }
            sciFiHud=GetComponent<SciFiHud>(); if(!sciFiHud) sciFiHud=gameObject.AddComponent<SciFiHud>();
            sciFiHud.Bind(this); sciFiHud.SetLargeText(largeText); sciFiHud.SetPhase(phase);
        }
        static void AddRule(RectTransform parent,string name,Vector2 min,Vector2 max,Vector2 low,Vector2 high,Color color)
        {
            if(parent.Find(name)) return;
            var r=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
            r.SetParent(parent,false); r.anchorMin=min; r.anchorMax=max; r.offsetMin=low; r.offsetMax=high;
            var image=r.GetComponent<UnityEngine.UI.Image>(); image.color=color; image.raycastTarget=false;
        }
        public void SetMission(int index,int total,string title,string instruction,string destination,Vector3 target,Transform player,Camera worldCamera,bool hasTarget=true)
        {
            EnsureTheme(); hasMission=true;
            if(sciFiHud) sciFiHud.SetMission(index,total,title,instruction,destination,target,player,worldCamera,hasTarget);
        }
        public void SetTaskAction(string title,string instruction,float progress,bool active)
        {
            EnsureTheme();
            if(sciFiHud) sciFiHud.SetTaskAction(title,instruction,progress,active);
        }

        void OnEnable() { Canvas.willRenderCanvases+=PositionTargetMarker; }
        void OnDisable() { Canvas.willRenderCanvases-=PositionTargetMarker; ClearInteractionTarget(); }
        void OnDestroy() { if(targetMarker) Destroy(targetMarker.gameObject); }

        public void SetPresentation(InputPhase value)
        {
            EnsureTheme();
            phase=value;
            if(sciFiHud) sciFiHud.SetPhase(value);
            if(phase!=InputPhase.Explore) ClearInteractionTarget();
            bool title=phase==InputPhase.Title;
            if(titleShade) titleShade.SetActive(title);
            if(screenShade)
            {
                screenShade.SetActive(!title && phase!=InputPhase.Explore && phase!=InputPhase.Action);
                var shade = screenShade.GetComponent<UnityEngine.UI.Image>();
                if(shade)
                {
                    Color color = shade.color;
                    if(!authoredScreenShadeAlpha.HasValue) authoredScreenShadeAlpha = color.a;
                    color.a = phase == InputPhase.Dialogue ? .22f : authoredScreenShadeAlpha.Value;
                    shade.color = color;
                }
            }
            if(hudRoot) hudRoot.SetActive(phase==InputPhase.Explore || phase==InputPhase.Action);
            pendingLayout=true;
        }
        public void SetLargeText(bool value)
        {
            EnsureTheme(); largeText=value;
            if(sciFiHud) sciFiHud.SetLargeText(value);
            foreach(var type in GetComponentsInChildren<UiTypeSize>(true)) type.Apply(value);
            pendingLayout=true;
        }
        public void SetResearchState(int time,int samples,int records,string objective)
        {
            EnsureTheme();
            statTimes.text=time.ToString(); statSamples.text=samples.ToString(); statRecords.text=records.ToString();
            if(!hasMission)
            {
                hud.richText=true;
                hud.text=(objective ?? "").Replace("S-17","<nobr>S-17</nobr>");
            }
        }
        public void SetLocation(string value) { if(location) location.text=value; }
        public void SetPrompt(string action) { prompt.text=action ?? ""; }
        public void SetInteractionTarget(Interactable target,Camera worldCamera)
        {
            interactionTarget=phase==InputPhase.Explore?target:null;
            interactionCamera=worldCamera;
            SetPrompt(InteractionPrompt(interactionTarget));
            if(!interactionTarget && targetMarker) targetMarker.gameObject.SetActive(false);
        }
        public bool IsInteractionFocusNear(Vector3 point,float tolerance)
        {
            return phase==InputPhase.Explore && interactionTarget && interactionTarget.isActiveAndEnabled
                && promptRoot && promptRoot.activeInHierarchy && Vector3.Distance(interactionTarget.Focus,point)<=tolerance;
        }
        public static string InteractionPrompt(Interactable target)
        {
            if(!target) return "";
            switch(target.stableId)
            {
                case "handwritten_derivation": return "复核第三行";
                case "sensor_rack": return "取出 S-17";
                case "calibration_station": return "校准传感器";
                case "backup_power": return "接通主回路";
                case "experiment_bench": return "操作实验台";
                case "raw_logs": return "取出原始介质";
                case "independent_replication": return "核对来源编号";
                case "boundary_plot": return "标出实测区间";
                case "review_terminal": return "核对提交版本";
                case "signing_table": return "作出最后决定";
            }
            if(target.kind==InteractionKind.Assistant) return "交谈 · "+target.title;
            return "查看 "+target.title;
        }
        void ClearInteractionTarget()
        {
            interactionTarget=null; interactionCamera=null;
            if(targetMarker) targetMarker.gameObject.SetActive(false);
        }
        void EnsureTargetMarker()
        {
            if(targetMarker) return;
            var canvas=GetComponentInParent<Canvas>();
            if(!canvas && hudRoot) canvas=hudRoot.GetComponentInParent<Canvas>();
            if(!canvas) return;
            markerCanvas=canvas.rootCanvas;
            var root=(RectTransform)markerCanvas.transform;
            targetMarker=new GameObject("当前交互目标",typeof(RectTransform),typeof(CanvasGroup)).GetComponent<RectTransform>();
            targetMarker.SetParent(root,false);
            targetMarker.anchorMin=targetMarker.anchorMax=root.pivot;
            targetMarker.sizeDelta=new Vector2(24,24);
            var group=targetMarker.GetComponent<CanvasGroup>();
            group.interactable=false; group.blocksRaycasts=false;
            MarkerDiamond("底衬",20,UiPalette.Alpha(UiPalette.Ink,.92f));
            MarkerDiamond("选中",14,UiPalette.Accent);
            MarkerDiamond("中心",8,UiPalette.Alpha(UiPalette.Ink,.94f));
            targetMarker.gameObject.SetActive(false);
        }
        void MarkerDiamond(string label,float size,Color color)
        {
            var graphic=new GameObject(label,typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
            var rect=graphic.rectTransform;
            rect.SetParent(targetMarker,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.sizeDelta=new Vector2(size,size);
            rect.localRotation=Quaternion.Euler(0,0,45);
            graphic.color=color; graphic.raycastTarget=false;
        }
        void PositionTargetMarker()
        {
            if(phase!=InputPhase.Explore || !interactionTarget || !interactionTarget.isActiveAndEnabled || !interactionCamera)
            { if(targetMarker) targetMarker.gameObject.SetActive(false); return; }
            // Project just before the canvas draws, after the orbit camera's LateUpdate.
            // Viewport coordinates keep this marker at native UI resolution in every world-quality preset.
            Vector3 point=interactionCamera.WorldToViewportPoint(interactionTarget.Focus);
            if(point.z<=interactionCamera.nearClipPlane || point.x<0 || point.x>1 || point.y<0 || point.y>1)
            { if(targetMarker) targetMarker.gameObject.SetActive(false); return; }
            EnsureTargetMarker();
            if(!targetMarker || !markerCanvas) return;
            Rect cameraRect=interactionCamera.pixelRect;
            Vector2 screenPoint=new Vector2(cameraRect.x+point.x*cameraRect.width,cameraRect.y+point.y*cameraRect.height);
            var canvasRect=(RectTransform)markerCanvas.transform;
            Camera uiCamera=markerCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:markerCanvas.worldCamera;
            Vector2 localPoint;
            bool visible=RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,screenPoint,uiCamera,out localPoint)
                && canvasRect.rect.Contains(localPoint);
            if(visible) targetMarker.anchoredPosition=localPoint;
            targetMarker.gameObject.SetActive(visible);
        }
        public void Present(string label,string title,string content)
        {
            EnsureTheme();
            ClearInteractionTarget();
            toastUntil=0; toastRoot.SetActive(false); toast.text="";
            panel.SetActive(true); eyebrow.text=label; heading.text=title; body.text=content; prompt.text="";
            if(inspectHeading) inspectHeading.text=title;
            ClearChoices();
            panelGroup.alpha=.15f;
            pendingLayout=true; pendingFocus=true;
            scroll.verticalNormalizedPosition=1;
            actionsScroll.verticalNormalizedPosition=1;
        }
        public void ReplaceBody(string content) { body.text=content; pendingLayout=true; }
        public void Option(string text,Action action,bool enabled=true,ChoiceStyle style=ChoiceStyle.Auto)
        {
            if(style==ChoiceStyle.Auto) style=buttons.Exists(b=>b && b.interactable)?ChoiceStyle.Secondary:ChoiceStyle.Primary;
            bool back=style==ChoiceStyle.Back;
            var b=Instantiate(buttonTemplate,back?footerChoices:choices);
            b.name="选择 · "+text;
            b.gameObject.SetActive(true); b.interactable=enabled;
            var feedback=b.GetComponent<UiButtonFeedback>();
            feedback.label.text=text; feedback.Configure(style);
            foreach(var type in b.GetComponentsInChildren<UiTypeSize>()) type.Apply(largeText);
            b.onClick.AddListener(delegate { if(Clicked!=null) Clicked(); action(); });
            buttons.Add(b); pendingLayout=true;
        }
        public void ClearChoices()
        {
            foreach(var b in buttons) if(b) { b.gameObject.SetActive(false); Destroy(b.gameObject); }
            buttons.Clear();
            foreach(var container in new[]{choices,footerChoices})
                foreach(Transform child in container)
                    if(child.gameObject!=buttonTemplate.gameObject && child.gameObject.activeSelf)
                    { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            if(EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }
        public void Hide()
        {
            ClearInteractionTarget();
            panel.SetActive(false); inspectionImage.gameObject.SetActive(false); inspectionRoot.SetActive(false);
            titleShade.SetActive(false); screenShade.SetActive(false); ClearChoices(); prompt.text="";
        }
        public void Notify(string message)
        {
            var r=(RectTransform)toastRoot.transform;
            bool modal=panel.activeSelf;
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,modal?1:0);
            r.anchoredPosition=new Vector2(0,modal?-20:168);
            toast.text=message; toastUntil=Time.unscaledTime+5;
            toastRoot.SetActive(!string.IsNullOrEmpty(message)); toastGroup.alpha=1;
        }
        public void ResetPreview() { if(ResetInspection!=null) ResetInspection(); }
        void OnRectTransformDimensionsChange() { pendingLayout=true; }
        void LateUpdate()
        {
            if(!panelRect) return;
            panelGroup.alpha=Mathf.MoveTowards(panelGroup.alpha,1,Time.unscaledDeltaTime*6);
            promptRoot.SetActive(!string.IsNullOrEmpty(prompt.text) && (phase==InputPhase.Explore || phase==InputPhase.Action));
            bool showingPreview=inspectionImage && inspectionImage.gameObject.activeSelf && panel.activeSelf;
            if(inspectionRoot.activeSelf!=showingPreview) inspectionRoot.SetActive(showingPreview);
            if(Time.unscaledTime>=toastUntil) { toastRoot.SetActive(false); toast.text=""; }
            else
            {
                toastGroup.alpha=Mathf.Min(1,(toastUntil-Time.unscaledTime)*2);
                ((RectTransform)toastRoot.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Clamp(toast.preferredHeight+32,64,152));
            }
            if(pendingLayout && panel.activeSelf)
            {
                Layout();
                Canvas.ForceUpdateCanvases();
                pendingLayout=false;
            }
            if(pendingFocus && buttons.Count>0)
            {
                pendingFocus=false;
                UnityEngine.UI.Button first=buttons.Find(b=>b && b.interactable && b.GetComponent<UiButtonFeedback>().style==ChoiceStyle.Primary);
                if(!first) first=buttons.Find(b=>b && b.interactable);
                if(first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
                SetNavigation();
            }
        }
        void SetNavigation()
        {
            var valid=buttons.FindAll(b=>b && b.interactable);
            for(int i=0;i<valid.Count;i++)
            {
                var nav=new Navigation { mode=Navigation.Mode.Explicit, selectOnUp=valid[(i+valid.Count-1)%valid.Count], selectOnDown=valid[(i+1)%valid.Count] };
                valid[i].navigation=nav;
            }
        }
        void Layout()
        {
            bool title=phase==InputPhase.Title;
            bool dialogue=phase==InputPhase.Dialogue || phase==InputPhase.Opening;
            bool settings=phase==InputPhase.Settings;
            bool centered=phase==InputPhase.Pause || settings;
            bool journal=phase==InputPhase.Journal;
            Anchor(panelRect,title?new Vector2(.065f,.105f):dialogue?new Vector2(.055f,.055f):settings?new Vector2(.28f,.08f):centered?new Vector2(.30f,.12f):journal?new Vector2(.18f,.08f):new Vector2(.52f,.075f),
                             title?new Vector2(.43f,.88f):dialogue?new Vector2(.945f,.52f):settings?new Vector2(.72f,.92f):centered?new Vector2(.70f,.88f):journal?new Vector2(.82f,.92f):new Vector2(.96f,.925f));
            panelBackground.color=title?UiPalette.Alpha(UiPalette.Ink,.35f):UiPalette.Alpha(UiPalette.Panel,.97f);
            branding.gameObject.SetActive(title); contextFooter.gameObject.SetActive(title);
            separator.gameObject.SetActive(!title);
            heading.fontSize=title?96:largeText?44:40;
            heading.characterSpacing=title?7:.5f;
            eyebrow.color=UiPalette.Accent;
            var choicesLayout=choices.GetComponent<VerticalLayoutGroup>(); choicesLayout.spacing=10;
            int count=0; foreach(Transform child in choices) if(child.gameObject.activeSelf) count++;
            int footerCount=0; foreach(Transform child in footerChoices) if(child.gameObject.activeSelf) footerCount++;
            footerChoices.gameObject.SetActive(footerCount>0);
            float buttonHeight=largeText?72:64;
            foreach(var b in buttons) if(b) b.GetComponent<LayoutElement>().minHeight=buttonHeight;
            float foot=footerCount>0?buttonHeight+28:12;
            if(title)
            {
                Place(eyebrow.rectTransform,0,18,1,42); Place(heading.rectTransform,0,70,1,160);
                Place(branding.rectTransform,0,234,1,40); Place(bodyArea,0,288,1,110);
                Place(choiceArea,0,436,.82f,Mathf.Min(360,count*(buttonHeight+10)+12));
                Place(footerChoices,0,760,.82f,buttonHeight);
                contextFooter.text="↑↓ 选择    ENTER 确认    鼠标点击";
                Fill(contextFooter,Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,40));
            }
            else if(dialogue)
            {
                Place(eyebrow.rectTransform,32,24,.61f,40); Place(heading.rectTransform,32,62,.60f,58);
                Fill(bodyArea,new Vector2(0,0),new Vector2(count==0?1:.62f,1),new Vector2(32,count==0?foot+20:28),new Vector2(count==0?-32:-24,-138));
                Fill(choiceArea,new Vector2(.64f,0),Vector2.one,new Vector2(0,foot+20),new Vector2(-32,-74));
                Fill(footerChoices,new Vector2(.64f,0),new Vector2(1,0),new Vector2(0,24),new Vector2(-46,24+buttonHeight));
                separator.gameObject.SetActive(count>0);
                Fill(separator,new Vector2(.625f,.1f),new Vector2(.625f,.90f),Vector2.zero,new Vector2(1,0));
            }
            else
            {
                Place(eyebrow.rectTransform,32,24,1,40,64); Place(heading.rectTransform,32,68,1,62,64);
                float contentHeight=count>0?choicesLayout.padding.vertical+choicesLayout.spacing*(count-1):0;
                foreach(Transform child in choices)
                {
                    if(!child.gameObject.activeSelf)continue;
                    var element=child.GetComponent<LayoutElement>();
                    contentHeight+=element?Mathf.Max(buttonHeight,Mathf.Max(element.minHeight,element.preferredHeight)):buttonHeight;
                }
                float actionsHeight=Mathf.Clamp(contentHeight,0,settings?(largeText?420:380):(largeText?350:320));
                Fill(bodyArea,Vector2.zero,Vector2.one,new Vector2(32,foot+actionsHeight+40),new Vector2(-32,-150));
                Fill(choiceArea,Vector2.zero,new Vector2(1,0),new Vector2(32,foot+12),new Vector2(-32,foot+12+actionsHeight));
                Fill(footerChoices,Vector2.zero,new Vector2(1,0),new Vector2(32,24),new Vector2(-46,24+buttonHeight));
                Fill(separator,new Vector2(0,1),Vector2.one,new Vector2(32,-136),new Vector2(-32,-135));
            }
            scroll.verticalNormalizedPosition=Mathf.Clamp01(scroll.verticalNormalizedPosition);
            LayoutRebuilder.MarkLayoutForRebuild(scroll.content);
            LayoutRebuilder.MarkLayoutForRebuild(choices);
        }
        static void Anchor(RectTransform r,Vector2 min,Vector2 max) { r.anchorMin=min; r.anchorMax=max; r.offsetMin=r.offsetMax=Vector2.zero; }
        static void Fill(Component c,Vector2 min,Vector2 max,Vector2 low,Vector2 high)
        { var r=(RectTransform)c.transform; r.anchorMin=min; r.anchorMax=max; r.offsetMin=low; r.offsetMax=high; }
        static void Place(RectTransform r,float left,float top,float fraction,float height,float rightPadding=0)
        {
            r.anchorMin=new Vector2(0,1); r.anchorMax=new Vector2(fraction,1); r.pivot=new Vector2(0,1);
            r.offsetMin=new Vector2(left,-top-height); r.offsetMax=new Vector2(-rightPadding,-top);
        }
    }
}

