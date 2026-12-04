using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SecondPerson.UnityRuntime
{
    // Native-resolution guidance for the authored world. Mission state is supplied
    // by the chapter controller; this view never advances a task or changes a save.
    public sealed class SciFiHud : MonoBehaviour
    {
        ChapterView view;
        RectTransform root, missionPanel, room, crosshair, resources, destinationMarker, destinationArrow, actionPanel, progressFill;
        TMP_Text missionIndex, missionTitle, destinationText, destinationDistance, actionTitle, actionInstruction, keyHint, updateText;
        UnityEngine.UI.Image missionRule;
        Canvas canvas;
        Transform player;
        Camera worldCamera;
        Vector3 destination;
        string destinationName="", currentTitle="";
        int currentIndex=-1;
        bool hasDestination, taskActive, largeText, initialized;
        InputPhase phase=InputPhase.Title;
        float updatedUntil;
        TMP_FontAsset font;
        readonly System.Collections.Generic.List<UiTypeSize> typeSizes=new System.Collections.Generic.List<UiTypeSize>();

        public RectTransform MissionPanel { get { return missionPanel; } }
        public RectTransform ActionPanel { get { return actionPanel; } }

        public void Bind(ChapterView owner)
        {
            if(initialized) return;
            view=owner;
            canvas=owner.GetComponentInParent<Canvas>();
            if(!canvas) canvas=owner.GetComponent<Canvas>();
            if(!canvas || !owner.heading || !owner.heading.font) return;
            font=owner.heading.font;
            initialized=true;
            if(owner.hudRoot) owner.hudRoot.SetActive(false);
            root=Rect("任务导航界面",canvas.transform);
            Stretch(root);
            var group=root.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts=false; group.interactable=false;
            view.hudRoot=root.gameObject;

            missionPanel=Rect("当前行动",root);
            Pin(missionPanel,new Vector2(0,1),new Vector2(0,1),new Vector2(48,-42),new Vector2(570,218));
            var missionBackground=Block("任务底衬",missionPanel,UiPalette.Alpha(UiPalette.Ink,.78f)); Stretch(missionBackground.rectTransform);
            missionRule=Block("任务边线",missionPanel,UiPalette.Warm);
            Fill(missionRule.rectTransform,new Vector2(0,0),new Vector2(0,1),Vector2.zero,new Vector2(3,0));
            missionIndex=Label("任务编号",missionPanel,"行动 01 / 13",20,UiPalette.Warm);
            Top(missionIndex.rectTransform,24,15,24,36);
            missionTitle=Label("任务名称",missionPanel,"核查手稿",34,UiPalette.Paper);
            Top(missionTitle.rectTransform,24,55,24,58);
            view.hud=Label("行动说明",missionPanel,"靠近办公桌，检查手稿中的异常标记。",24,UiPalette.Muted);
            Top(view.hud.rectTransform,24,118,24,90);
            view.hud.richText=true;

            room=Rect("当前位置",root);
            Pin(room,new Vector2(0,1),new Vector2(0,1),new Vector2(48,-276),new Vector2(620,40));
            view.location=Label("场所",room,"林致远办公室",20,UiPalette.Muted); Stretch(view.location.rectTransform);
            view.location.characterSpacing=1.5f;

            resources=Rect("可用资源",root);
            Pin(resources,new Vector2(1,1),new Vector2(1,1),new Vector2(-48,-42),new Vector2(340,122));
            var resourceBackground=Block("资源底衬",resources,UiPalette.Alpha(UiPalette.Ink,.68f)); Stretch(resourceBackground.rectTransform);
            var rule=Block("资源边线",resources,UiPalette.Alpha(UiPalette.Accent,.65f));
            Fill(rule.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(0,-2),Vector2.zero);
            TMP_Text[] values=new TMP_Text[3]; string[] captions={"时段","样本","记录"};
            for(int i=0;i<3;i++)
            {
                var cell=Rect(captions[i],resources);
                Fill(cell,new Vector2(i/3f,0),new Vector2((i+1)/3f,1),new Vector2(18,10),new Vector2(-12,-10));
                values[i]=Label("数值",cell,"0",32,UiPalette.Paper); Top(values[i].rectTransform,0,2,0,56);
                var label=Label("名称",cell,captions[i],20,UiPalette.Muted); Top(label.rectTransform,0,60,0,38);
            }
            view.statTimes=values[0]; view.statSamples=values[1]; view.statRecords=values[2];

            keyHint=Label("探索操作",root,"WASD 移动   SHIFT 奔跑     TAB 记录     R 重置视角",20,UiPalette.Muted);
            Pin(keyHint.rectTransform,Vector2.zero,Vector2.zero,new Vector2(48,25),new Vector2(870,40));
            crosshair=Rect("观察准星",root);
            Pin(crosshair,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(18,18));
            var crossAlpha=UiPalette.Alpha(UiPalette.Paper,.6f);
            Line("左",crosshair,new Vector2(-6,0),new Vector2(5,1.5f),crossAlpha);
            Line("右",crosshair,new Vector2(6,0),new Vector2(5,1.5f),crossAlpha);
            Line("上",crosshair,new Vector2(0,6),new Vector2(1.5f,5),crossAlpha);
            Line("下",crosshair,new Vector2(0,-6),new Vector2(1.5f,5),crossAlpha);

            destinationMarker=Rect("任务目的地",root);
            Pin(destinationMarker,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(280,92));
            var markerBackground=Block("目的地底衬",destinationMarker,UiPalette.Alpha(UiPalette.Ink,.86f)); Stretch(markerBackground.rectTransform);
            destinationArrow=Rect("方向",destinationMarker);
            Pin(destinationArrow,new Vector2(0,.5f),new Vector2(.5f,.5f),new Vector2(23,0),new Vector2(28,28));
            var wingA=Line("方向上",destinationArrow,new Vector2(-3,4),new Vector2(13,2),UiPalette.Warm); wingA.localRotation=Quaternion.Euler(0,0,-45);
            var wingB=Line("方向下",destinationArrow,new Vector2(-3,-4),new Vector2(13,2),UiPalette.Warm); wingB.localRotation=Quaternion.Euler(0,0,45);
            destinationText=Label("目的地名称",destinationMarker,"",22,UiPalette.Paper); Top(destinationText.rectTransform,47,8,12,40);
            destinationDistance=Label("目的地距离",destinationMarker,"",20,UiPalette.Warm); Top(destinationDistance.rectTransform,47,50,12,36);

            updateText=Label("任务更新",root,"",22,UiPalette.Warm);
            Pin(updateText.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-44),new Vector2(560,40));
            updateText.alignment=TextAlignmentOptions.Center;

            actionPanel=Rect("第一人称操作提示",root);
            Pin(actionPanel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,84),new Vector2(850,138));
            var actionBg=Block("操作底衬",actionPanel,UiPalette.Alpha(UiPalette.Ink,.88f)); Stretch(actionBg.rectTransform);
            actionTitle=Label("正在操作",actionPanel,"",25,UiPalette.Accent); Top(actionTitle.rectTransform,24,12,24,44);
            actionInstruction=Label("操作方法",actionPanel,"",26,UiPalette.Paper); Top(actionInstruction.rectTransform,24,60,24,50);
            var track=Block("操作进度轨道",actionPanel,UiPalette.Line);
            Fill(track.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(24,12),new Vector2(-24,15));
            progressFill=Block("操作进度",track.transform,UiPalette.Warm).rectTransform;
            Fill(progressFill,Vector2.zero,new Vector2(0,1),Vector2.zero,Vector2.zero);
            actionPanel.gameObject.SetActive(false);
            destinationMarker.gameObject.SetActive(false);
            root.SetSiblingIndex(Mathf.Min(canvas.transform.childCount-1,3));
            SetPhase(phase);
        }

        public void SetMission(int index,int total,string title,string instruction,string place,Vector3 target,Transform actor,Camera camera,bool hasTarget)
        {
            if(!initialized) return;
            if(currentIndex>=0 && currentIndex!=index)
            {
                updateText.text="任务更新  /  "+title;
                updatedUntil=Time.unscaledTime+3.2f;
            }
            currentIndex=index; currentTitle=title??"";
            missionIndex.text="行动 "+Mathf.Max(1,index).ToString("00")+" / "+Mathf.Max(1,total).ToString("00");
            missionTitle.text=currentTitle;
            view.hud.text=(instruction??"").Replace("S-17","<nobr>S-17</nobr>");
            string nextPlace=place??"";
            if(destinationName!=nextPlace) { destinationName=nextPlace; LayoutDestinationLabel(); }
            destination=target; player=actor; worldCamera=camera; hasDestination=hasTarget;
        }
        public void SetTaskAction(string title,string instruction,float progress,bool active)
        {
            if(!initialized) return;
            taskActive=active;
            actionTitle.text=title??""; actionInstruction.text=instruction??"";
            progressFill.anchorMax=new Vector2(Mathf.Clamp01(progress),1);
            SetPhase(phase);
        }
        public void SetLargeText(bool value)
        {
            largeText=value;
            foreach(var size in typeSizes) if(size) size.Apply(value);
            if(missionPanel) missionPanel.sizeDelta=new Vector2(largeText?620:570,largeText?240:218);
            if(actionPanel) actionPanel.sizeDelta=new Vector2(largeText?930:850,largeText?146:138);
            if(room) room.anchoredPosition=new Vector2(48,largeText?-298:-276);
            LayoutDestinationLabel();
        }
        public void SetPhase(InputPhase value)
        {
            phase=value;
            if(!initialized) return;
            bool exploring=phase==InputPhase.Explore;
            bool operating=phase==InputPhase.Action && taskActive;
            root.gameObject.SetActive(exploring || phase==InputPhase.Action);
            missionPanel.gameObject.SetActive(exploring);
            resources.gameObject.SetActive(exploring);
            view.location.transform.parent.gameObject.SetActive(exploring);
            keyHint.gameObject.SetActive(exploring);
            actionPanel.gameObject.SetActive(operating);
            crosshair.gameObject.SetActive(exploring);
            if(!exploring) destinationMarker.gameObject.SetActive(false);
            if(!exploring) updateText.text="";
        }
        void OnEnable() { Canvas.willRenderCanvases+=PositionDestination; }
        void OnDisable() { Canvas.willRenderCanvases-=PositionDestination; }
        void PositionDestination()
        {
            if(!initialized || !root || !root.gameObject.activeInHierarchy) return;
            if(Time.unscaledTime>=updatedUntil) updateText.text="";
            else
            {
                Color color=UiPalette.Warm; color.a=Mathf.Clamp01((updatedUntil-Time.unscaledTime)*2); updateText.color=color;
            }
            bool show=phase==InputPhase.Explore && hasDestination && player && worldCamera;
            destinationMarker.gameObject.SetActive(show);
            if(!show) return;
            float distance=Vector3.Distance(player.position,destination);
            // Room waypoints keep their arrow until crossed. Only the corresponding
            // real interaction prompt may replace an object's navigation marker.
            if(distance<.35f || (distance<2.15f && view.IsInteractionFocusNear(destination,.85f)))
            { destinationMarker.gameObject.SetActive(false); return; }
            Vector3 viewport=worldCamera.WorldToViewportPoint(destination);
            Vector2 direction=new Vector2(viewport.x-.5f,viewport.y-.5f);
            bool behind=viewport.z<=worldCamera.nearClipPlane;
            if(behind) direction=-direction;
            if(direction.sqrMagnitude<.001f) direction=Vector2.down;
            bool edge=behind || viewport.x<.1f || viewport.x>.9f || viewport.y<.30f || viewport.y>(largeText?.62f:.65f);
            Vector2 normalized;
            if(edge)
            {
                direction.Normalize();
                float scale=Mathf.Min(.39f/Mathf.Max(.001f,Mathf.Abs(direction.x)),.18f/Mathf.Max(.001f,Mathf.Abs(direction.y)));
                normalized=new Vector2(.5f,.48f)+direction*scale;
            }
            else normalized=new Vector2(viewport.x,viewport.y);
            normalized.x=Mathf.Clamp(normalized.x,.1f,.9f); normalized.y=Mathf.Clamp(normalized.y,.30f,largeText?.62f:.65f);
            UnityEngine.Rect pixel=worldCamera.pixelRect;
            Vector2 screen=new Vector2(pixel.x+normalized.x*pixel.width,pixel.y+normalized.y*pixel.height);
            Vector2 local; var canvasRect=(RectTransform)canvas.transform;
            Camera uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,screen,uiCamera,out local))
                destinationMarker.anchoredPosition=local;
            // A brief research feedback message takes precedence over secondary navigation.
            if(view.toastRoot && view.toastRoot.activeInHierarchy && Overlaps(destinationMarker,(RectTransform)view.toastRoot.transform,canvasRect))
            { destinationMarker.gameObject.SetActive(false); return; }
            destinationArrow.localRotation=Quaternion.Euler(0,0,edge?Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg:90);

            destinationDistance.text=(edge?"沿此方向  ":"目的地  ")+distance.ToString("0.0")+" m";
        }

        void LayoutDestinationLabel()
        {
            if(!destinationMarker || !destinationText)return;
            string label=destinationName.Replace(" · ","\n");
            if(!label.Contains("\n") && label.Length>8)
            {
                int next=label.IndexOf("前往",System.StringComparison.Ordinal);
                if(next>0)label=label.Insert(next,"\n");
            }
            bool twoLines=label.Contains("\n") || label.Length>9;
            float nameHeight=twoLines?(largeText?78:68):40;
            Top(destinationText.rectTransform,47,8,12,nameHeight);
            Top(destinationDistance.rectTransform,47,12+nameHeight,12,36);
            destinationMarker.sizeDelta=new Vector2(280,nameHeight+56);
            destinationText.text=label;
        }

        static bool Overlaps(RectTransform a,RectTransform b,RectTransform canvasRect)
        {
            var corners=new Vector3[4]; a.GetWorldCorners(corners);
            Vector2 first=canvasRect.InverseTransformPoint(corners[0]),last=canvasRect.InverseTransformPoint(corners[2]);
            var left=UnityEngine.Rect.MinMaxRect(first.x,first.y,last.x,last.y);
            b.GetWorldCorners(corners); first=canvasRect.InverseTransformPoint(corners[0]); last=canvasRect.InverseTransformPoint(corners[2]);
            return left.Overlaps(UnityEngine.Rect.MinMaxRect(first.x,first.y,last.x,last.y));
        }

        TMP_Text Label(string name,Transform parent,string text,float size,Color color)
        {
            var rect=Rect(name,parent); var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font=font; label.fontSize=size; label.text=text; label.color=color; label.raycastTarget=false;
            label.textWrappingMode=TextWrappingModes.Normal; label.overflowMode=TextOverflowModes.Ellipsis;
            label.alignment=TextAlignmentOptions.TopLeft; label.richText=false;
            var type=rect.gameObject.AddComponent<UiTypeSize>(); type.regularSize=size; typeSizes.Add(type);
            return label;
        }
        static UnityEngine.UI.Image Block(string name,Transform parent,Color color)
        { var r=Rect(name,parent); var image=r.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color=color; image.raycastTarget=false; return image; }
        static RectTransform Rect(string name,Transform parent)
        { var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent,false); return r; }
        static RectTransform Line(string name,Transform parent,Vector2 position,Vector2 size,Color color)
        { var r=Block(name,parent,color).rectTransform; Pin(r,new Vector2(.5f,.5f),new Vector2(.5f,.5f),position,size); return r; }
        static void Stretch(RectTransform r) { Fill(r,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero); }
        static void Pin(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size)
        { r.anchorMin=r.anchorMax=anchor; r.pivot=pivot; r.anchoredPosition=position; r.sizeDelta=size; }
        static void Fill(RectTransform r,Vector2 min,Vector2 max,Vector2 low,Vector2 high)
        { r.anchorMin=min; r.anchorMax=max; r.offsetMin=low; r.offsetMax=high; }
        static void Top(RectTransform r,float left,float top,float right,float height)
        { Fill(r,new Vector2(0,1),Vector2.one,new Vector2(left,-top-height),new Vector2(-right,-top)); }
    }
}
