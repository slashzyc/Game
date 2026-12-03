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
        bool largeText, pendingLayout, pendingFocus;
        InputPhase phase = InputPhase.Title;
        readonly List<UnityEngine.UI.Button> buttons = new List<UnityEngine.UI.Button>();

        public void SetPresentation(InputPhase value)
        {
            phase=value;
            bool title=phase==InputPhase.Title;
            if(titleShade) titleShade.SetActive(title);
            if(screenShade) screenShade.SetActive(!title && phase!=InputPhase.Explore && phase!=InputPhase.Action);
            if(hudRoot) hudRoot.SetActive(phase==InputPhase.Explore || phase==InputPhase.Action);
            pendingLayout=true;
        }
        public void SetLargeText(bool value)
        {
            largeText=value;
            foreach(var type in GetComponentsInChildren<UiTypeSize>(true)) type.Apply(value);
            pendingLayout=true;
        }
        public void SetResearchState(int time,int samples,int records,string objective)
        {
            statTimes.text=time.ToString(); statSamples.text=samples.ToString(); statRecords.text=records.ToString();
            hud.richText=true;
            hud.text=(objective ?? "").Replace("S-17","<nobr>S-17</nobr>");
        }
        public void SetLocation(string value) { if(location) location.text=value; }
        public void SetPrompt(string action) { prompt.text=action ?? ""; }
        public void Present(string label,string title,string content)
        {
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
            panel.SetActive(false); inspectionImage.gameObject.SetActive(false); inspectionRoot.SetActive(false);
            titleShade.SetActive(false); screenShade.SetActive(false); ClearChoices(); prompt.text="";
        }
        public void Notify(string message)
        {
            var r=(RectTransform)toastRoot.transform;
            bool modal=panel.activeSelf;
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,modal?1:0);
            r.anchoredPosition=new Vector2(0,modal?-20:126);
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
            panelBackground.color=title?Color.clear:UiPalette.Panel;
            branding.gameObject.SetActive(title); contextFooter.gameObject.SetActive(title);
            separator.gameObject.SetActive(!title);
            heading.fontSize=title?104:largeText?44:40;
            heading.characterSpacing=title?8:0;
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
                contextFooter.text="↑↓ 选择    Enter 确认";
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
                float actionsHeight=Mathf.Clamp(count*(buttonHeight+10)-10,0,settings?(largeText?420:380):(largeText?350:320));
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

