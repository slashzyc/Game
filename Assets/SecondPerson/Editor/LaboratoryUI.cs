using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using SecondPerson.UnityRuntime;
namespace SecondPerson.EditorTools
{
    internal static class LaboratoryUI
    {
        static TMP_FontAsset font;
        static Sprite round;
        internal static ChapterView Build(Transform parent,Font chineseFont)
        {
            font=UiAssetFactory.FontAsset(chineseFont); round=UiAssetFactory.Round();
            var root=new GameObject("界面",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)); root.transform.SetParent(parent,false);
            var canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            var view=root.AddComponent<ChapterView>();
            var shade=Image("主菜单渐隐背景",root.transform,Color.white,false); Stretch(shade.rectTransform); shade.sprite=UiAssetFactory.TitleGradient(); shade.type=UnityEngine.UI.Image.Type.Simple; shade.raycastTarget=true; view.titleShade=shade.gameObject;
            var dim=Image("阅读背景",root.transform,UiPalette.Alpha(UiPalette.Ink,.50f),false); Stretch(dim.rectTransform); dim.raycastTarget=true; view.screenShade=dim.gameObject;
            view.screenShade.SetActive(false);
            BuildHud(view,root.transform);

            var panel=Image("阅读与选择",root.transform,UiPalette.Panel,true);
            view.panel=panel.gameObject; view.panelRect=panel.rectTransform; view.panelBackground=panel;
            panel.raycastTarget=true; view.panelGroup=panel.gameObject.AddComponent<CanvasGroup>();
            view.eyebrow=Label("章节与语境",panel.transform,"第一章 · 签字",22,UiPalette.Accent);
            view.heading=Label("标题",panel.transform,"第二人称",40,UiPalette.Paper);
            view.branding=Label("英文书名",panel.transform,"SECOND PERSON",20,UiPalette.Muted); view.branding.characterSpacing=5;
            view.contextFooter=Label("菜单操作提示",panel.transform,"↑↓ 选择    Enter 确认",20,UiPalette.Muted);
            view.separator=Image("分隔线",panel.transform,UiPalette.Alpha(UiPalette.Muted,.18f),false);
            view.scroll=Scroll("正文",panel.transform,out var bodyContent); view.bodyArea=(RectTransform)view.scroll.transform;
            view.body=Label("阅读内容",bodyContent,"答案已经得到验证。\n签字的人，仍有需要说清楚的事。",28,UiPalette.Paper);
            view.body.lineSpacing=8; view.body.paragraphSpacing=8;
            view.body.textWrappingMode=TextWrappingModes.Normal; view.body.overflowMode=TextOverflowModes.Overflow;
            view.actionsScroll=Scroll("当前操作",panel.transform,out var choices); view.choiceArea=(RectTransform)view.actionsScroll.transform; view.choices=choices;
            view.choices.GetComponent<VerticalLayoutGroup>().spacing=10;
            view.footerChoices=Rect("固定返回",panel.transform);
            var footerLayout=view.footerChoices.gameObject.AddComponent<VerticalLayoutGroup>(); footerLayout.childControlHeight=true; footerLayout.childControlWidth=true; footerLayout.childForceExpandHeight=false;
            view.buttonTemplate=Button("选项样式",view.choices,"继续",ChoiceStyle.Secondary); view.buttonTemplate.gameObject.SetActive(false);

            var previewPanel=Image("物件检视",root.transform,UiPalette.Panel,true);
            Anchor(previewPanel.rectTransform,new Vector2(.045f,.15f),new Vector2(.475f,.86f)); view.inspectionRoot=previewPanel.gameObject;
            var caption=Label("检视标记",previewPanel.transform,"物件检视",20,UiPalette.Accent); Top(caption.rectTransform,28,24,28,40);
            view.inspectHeading=Label("物件名称",previewPanel.transform,"",32,UiPalette.Paper); Top(view.inspectHeading.rectTransform,28,62,28,50);
            var previewArea=Rect("模型区域",previewPanel.transform); Fill(previewArea,new Vector2(0,0),Vector2.one,new Vector2(24,156),new Vector2(-24,-120));
            var preview=Rect("真实模型",previewArea); Stretch(preview); var ratio=preview.gameObject.AddComponent<AspectRatioFitter>(); ratio.aspectMode=AspectRatioFitter.AspectMode.FitInParent; ratio.aspectRatio=1;
            view.inspectionImage=preview.gameObject.AddComponent<RawImage>(); view.inspectionImage.color=Color.white; preview.gameObject.SetActive(false);
            var hint=Label("检视操作提示",previewPanel.transform,"拖动旋转  ·  滚轮缩放",22,UiPalette.Muted); hint.alignment=TextAlignmentOptions.Center;
            Bottom(hint.rectTransform,24,108,24,40);
            var reset=Button("重置检视",previewPanel.transform,"重置视角",ChoiceStyle.Quiet); Bottom((RectTransform)reset.transform,100,28,100,64); UnityEditor.Events.UnityEventTools.AddPersistentListener(reset.onClick,view.ResetPreview);
            previewPanel.gameObject.SetActive(false);
            view.toastRoot.transform.SetAsLastSibling();
            view.SetPresentation(InputPhase.Title);
            var events=new GameObject("UI EventSystem"); events.transform.SetParent(parent,false); events.AddComponent<EventSystem>(); events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return view;
        }
        static void BuildHud(ChapterView view,Transform parent)
        {
            var hud=Image("研究状态",parent,UiPalette.Ink,true); view.hudRoot=hud.gameObject;
            hud.rectTransform.anchorMin=hud.rectTransform.anchorMax=new Vector2(0,1); hud.rectTransform.pivot=new Vector2(0,1); hud.rectTransform.anchoredPosition=new Vector2(64,-48); hud.rectTransform.sizeDelta=new Vector2(440,260);
            var location=Label("场所",hud.transform,"材料研究室",22,UiPalette.Accent); view.location=location; Top(location.rectTransform,24,18,24,40);
            string[] labels={"研究时段","样本","记录"}; TMP_Text[] values=new TMP_Text[3];
            for(int i=0;i<3;i++)
            {
                var cell=Rect(labels[i],hud.transform); cell.anchorMin=new Vector2(i/3f,1); cell.anchorMax=new Vector2((i+1)/3f,1); cell.offsetMin=new Vector2(24,-156); cell.offsetMax=new Vector2(-12,-66);
                values[i]=Label("数值",cell,"0",32,UiPalette.Paper); Top(values[i].rectTransform,0,0,0,54);
                var label=Label("名称",cell,labels[i],20,UiPalette.Muted); Top(label.rectTransform,0,54,0,36);
            }
            view.statTimes=values[0]; view.statSamples=values[1]; view.statRecords=values[2];
            view.hud=Label("当前目标",hud.transform,"查看校准记录",22,UiPalette.Paper); view.hud.richText=true; Bottom(view.hud.rectTransform,24,18,24,72);
            var prompt=Image("交互提示",parent,UiPalette.Ink,true); view.promptRoot=prompt.gameObject;
            prompt.rectTransform.anchorMin=prompt.rectTransform.anchorMax=new Vector2(.5f,0); prompt.rectTransform.pivot=new Vector2(.5f,0); prompt.rectTransform.anchoredPosition=new Vector2(0,34); prompt.rectTransform.sizeDelta=new Vector2(540,72);
            var key=Image("交互键",prompt.transform,UiPalette.Accent,true); key.rectTransform.anchorMin=key.rectTransform.anchorMax=new Vector2(0,.5f); key.rectTransform.pivot=new Vector2(0,.5f); key.rectTransform.anchoredPosition=new Vector2(14,0); key.rectTransform.sizeDelta=new Vector2(44,44);
            var keyText=Label("E",key.transform,"E",24,UiPalette.Ink); Stretch(keyText.rectTransform); keyText.alignment=TextAlignmentOptions.Center;
            view.prompt=Label("交互动作",prompt.transform,"",26,UiPalette.Paper); Fill(view.prompt.rectTransform,Vector2.zero,Vector2.one,new Vector2(78,12),new Vector2(-24,-12)); view.prompt.alignment=TextAlignmentOptions.MidlineLeft; prompt.gameObject.SetActive(false);
            var toast=Image("记录反馈",parent,UiPalette.Panel,true); view.toastRoot=toast.gameObject;
            toast.rectTransform.anchorMin=toast.rectTransform.anchorMax=new Vector2(.5f,0); toast.rectTransform.pivot=new Vector2(.5f,0); toast.rectTransform.anchoredPosition=new Vector2(0,126); toast.rectTransform.sizeDelta=new Vector2(760,72);
            var mark=Image("反馈标记",toast.transform,UiPalette.Accent,false); Fill(mark.rectTransform,new Vector2(0,0),new Vector2(0,1),new Vector2(0,12),new Vector2(3,-12));
            view.toast=Label("反馈文字",toast.transform,"",24,UiPalette.Paper); Fill(view.toast.rectTransform,Vector2.zero,Vector2.one,new Vector2(24,16),new Vector2(-24,-16)); view.toast.alignment=TextAlignmentOptions.Center;
            view.toastGroup=toast.gameObject.AddComponent<CanvasGroup>(); toast.gameObject.SetActive(false);
        }
        static ScrollRect Scroll(string name,Transform parent,out RectTransform content)
        {
            var area=Rect(name,parent); var scroll=area.gameObject.AddComponent<ScrollRect>(); scroll.horizontal=false; scroll.vertical=true; scroll.movementType=ScrollRect.MovementType.Clamped; scroll.scrollSensitivity=38;
            var viewport=Image("可见区域",area,Color.clear,false); Stretch(viewport.rectTransform); viewport.rectTransform.offsetMax=new Vector2(-14,0); viewport.raycastTarget=true; viewport.gameObject.AddComponent<RectMask2D>();
            content=Rect("内容",viewport.transform); content.anchorMin=new Vector2(0,1); content.anchorMax=Vector2.one; content.pivot=new Vector2(.5f,1); content.sizeDelta=Vector2.zero;
            var layout=content.gameObject.AddComponent<VerticalLayoutGroup>(); layout.childControlHeight=true; layout.childControlWidth=true; layout.childForceExpandHeight=false; layout.childForceExpandWidth=true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport=viewport.rectTransform; scroll.content=content;
            var track=Image("滚动轨道",area,UiPalette.Alpha(UiPalette.Muted,.10f),true); track.rectTransform.anchorMin=new Vector2(1,0); track.rectTransform.anchorMax=Vector2.one; track.rectTransform.pivot=new Vector2(1,.5f); track.rectTransform.sizeDelta=new Vector2(5,0);
            var handle=Image("滚动位置",track.transform,UiPalette.Alpha(UiPalette.Accent,.65f),true); Stretch(handle.rectTransform);
            track.raycastTarget=true; handle.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>(); bar.direction=Scrollbar.Direction.BottomToTop; bar.handleRect=handle.rectTransform; bar.targetGraphic=handle; scroll.verticalScrollbar=bar; scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }
        static UnityEngine.UI.Button Button(string name,Transform parent,string text,ChoiceStyle style)
        {
            var image=Image(name,parent,UiPalette.Raised,true); image.raycastTarget=true;
            var element=image.gameObject.AddComponent<LayoutElement>(); element.minHeight=64;
            var layout=image.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.padding=new RectOffset(26,24,12,12); layout.childControlWidth=true; layout.childControlHeight=true; layout.childForceExpandHeight=false;
            var label=Label("选项文字",image.transform,text,26,UiPalette.Paper); label.alignment=TextAlignmentOptions.MidlineLeft;
            var focus=Image("焦点标记",image.transform,UiPalette.Warm,false); focus.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            Fill(focus.rectTransform,new Vector2(0,0),new Vector2(0,1),new Vector2(0,10),new Vector2(4,-10));
            var button=image.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic=image;
            var feedback=image.gameObject.AddComponent<UiButtonFeedback>(); feedback.focusMark=focus; feedback.label=label; feedback.Configure(style);
            return button;
        }
        static TMP_Text Label(string name,Transform parent,string content,int size,Color color)
        {
            var r=Rect(name,parent); var label=r.gameObject.AddComponent<TextMeshProUGUI>(); label.font=font; label.fontSize=size; label.color=color; label.text=content; label.richText=false; label.raycastTarget=false;
            label.textWrappingMode=TextWrappingModes.Normal; label.overflowMode=TextOverflowModes.Overflow; label.alignment=TextAlignmentOptions.TopLeft;
            r.gameObject.AddComponent<UiTypeSize>().regularSize=size; return label;
        }
        static UnityEngine.UI.Image Image(string name,Transform parent,Color color,bool rounded)
        {
            var r=Rect(name,parent); var image=r.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color=color; image.raycastTarget=false;
            if(rounded) { image.sprite=round; image.type=UnityEngine.UI.Image.Type.Sliced; } return image;
        }
        static RectTransform Rect(string name,Transform parent) { var o=new GameObject(name,typeof(RectTransform)); o.transform.SetParent(parent,false); return (RectTransform)o.transform; }
        static void Stretch(RectTransform r) { Anchor(r,Vector2.zero,Vector2.one); }
        static void Anchor(RectTransform r,Vector2 min,Vector2 max) { r.anchorMin=min; r.anchorMax=max; r.offsetMin=r.offsetMax=Vector2.zero; }
        static void Fill(RectTransform r,Vector2 min,Vector2 max,Vector2 low,Vector2 high) { r.anchorMin=min; r.anchorMax=max; r.offsetMin=low; r.offsetMax=high; }
        static void Top(RectTransform r,float left,float top,float right,float height) { Fill(r,new Vector2(0,1),Vector2.one,new Vector2(left,-top-height),new Vector2(-right,-top)); }
        static void Bottom(RectTransform r,float left,float bottom,float right,float height) { Fill(r,Vector2.zero,new Vector2(1,0),new Vector2(left,bottom),new Vector2(-right,bottom+height)); }
    }
}

