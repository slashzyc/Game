using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SecondPerson.UnityRuntime
{
    public enum FieldTaskKind { Manuscript, TakeSensor, Calibration, Power, InstallSensor, Sample, Archive, Source, Boundary, Review, Signature }

    // A task consumes real pointer/keyboard motion. Domain mutations are only made by its one-shot completion callback.
    public sealed partial class FirstPersonTask : MonoBehaviour
    {
        public bool Active { get; private set; }
        public FieldTaskKind Kind { get; private set; }
        public float Progress { get; private set; }
        public string Instruction { get; private set; }
        Canvas surface;
        RectTransform panel, piece, socket, track, handle, capture, cancel, alternate;
        RectTransform[] switches;
        TMP_Text readout, feedback;
        TMP_FontAsset font;
        Action completed, cancelled, alternateAction;
        bool dragging, latched, wasHeld, signatureStarted;
        float dial=.5f, hold, initialDelay, pieceStartX, pieceStartY, signatureX;
        int stage, scanCount, scanTarget;
        bool extended;
        bool large;
        Vector2 previousSignature;

        public void Begin(FieldTaskKind kind, TMP_FontAsset typeface, bool largeText, int scans, bool extendedRange,
            string title, string context, Action success, Action cancelTask, Action alternateCompletion=null)
        {
            Close(); Kind=kind; font=typeface; large=largeText; scanCount=Mathf.Max(1,scans); extended=extendedRange;
            completed=success;cancelled=cancelTask;alternateAction=alternateCompletion;
            Active=true;stage=0;scanTarget=0;hold=0;dial=.5f;latched=false;dragging=false;signatureStarted=false;
            wasHeld=true;initialDelay=Time.unscaledTime+.45f;Progress=0;
            var canvasObject=new GameObject("FieldTaskCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            surface=canvasObject.GetComponent<Canvas>();surface.renderMode=RenderMode.ScreenSpaceOverlay;surface.sortingOrder=180;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            panel=Box("TaskSurface",canvasObject.transform,new Vector2(0,40),new Vector2(900,470),UiPalette.Alpha(UiPalette.Ink,.93f));
            Box("TopRule",panel,new Vector2(0,233),new Vector2(900,3),UiPalette.Accent);
            Label("TaskTitle",panel,title,new Vector2(-25,187),new Vector2(790,54),large?34:30,UiPalette.Paper);
            Label("Context",panel,context,new Vector2(0,128),new Vector2(820,70),large?25:22,UiPalette.Muted);
            readout=Label("Readout",panel,"",new Vector2(0,66),new Vector2(820,44),large?28:25,UiPalette.Accent);
            feedback=Label("Feedback",panel,"",new Vector2(0,-171),new Vector2(820,42),large?25:22,UiPalette.Paper);
            cancel=Box("CancelButton",panel,new Vector2(355,-212),new Vector2(170,38),UiPalette.Raised);
            Label("CancelLabel",cancel,"Esc  /  离开",Vector2.zero,new Vector2(170,38),21,UiPalette.Muted);
            BuildControls();
        }
        void BuildControls()
        {
            switch(Kind)
            {
                case FieldTaskKind.Manuscript:
                    readout.text="第三行  ·  先核对符号";
                    Label("EquationLeft",panel,"ΔF =",new Vector2(-80,-15),new Vector2(180,60),38,UiPalette.Paper);
                    Label("EquationRight",panel,"T · ΔS",new Vector2(240,-15),new Vector2(230,60),38,UiPalette.Paper);
                    MakeDrag("−",new Vector2(-285,-15),new Vector2(65,-15),new Vector2(70,70));
                    Instruction="拖动负号，把它放进第三行的空位。"; break;
                case FieldTaskKind.TakeSensor:
                    readout.text="S-17  /  储存架";
                    capture=Pad("LatchPad","打开卡扣",new Vector2(-230,-15),new Vector2(210,76));
                    piece=Pad("SensorGrip","S-17  ·  握持",new Vector2(165,-15),new Vector2(285,76));
                    Instruction="先点开卡扣，再握住 S-17 取出。"; break;
                case FieldTaskKind.Calibration:
                    MakeDial();MakeCapture("保持 E / 固定修正");
                    if(alternateAction!=null) alternate=Pad("DisclosePad","保持鼠标：记录偏差",new Vector2(-238,-113),new Vector2(330,48));
                    Instruction="拖动旋钮或按 A / D；归零后保持 E。";break;
                case FieldTaskKind.Power:
                    readout.text="断开 → 稳压 → 接入负载";switches=new RectTransform[3];
                    string[] names={"01  隔离开关","02  稳压器","03  主回路"};
                    for(int i=0;i<3;i++)switches[i]=Pad("PowerSwitch"+(i+1),names[i],new Vector2((i-1)*270,-20),new Vector2(240,105));
                    Instruction="按顺序接通三个开关，第三个开关需要保持。";break;
                case FieldTaskKind.InstallSensor:
                    MakeDrag("S-17",new Vector2(-285,-15),new Vector2(235,-15),new Vector2(170,76));
                    MakeCapture("保持 E / 压紧锁扣");readout.text="接口导轨  →  锁扣";
                    Instruction="沿导轨拖入 S-17，再保持 E 压紧锁扣。"; break;
                case FieldTaskKind.Sample:
                    MakeDial();MakeCapture("保持 E / 采集读数");Instruction="调到发光目标点，保持 E 采样；逐点完成本组扫描。";break;
                case FieldTaskKind.Archive:
                    MakeDrag("原始介质",new Vector2(-275,-12),new Vector2(245,-12),new Vector2(205,85));
                    MakeCapture("保持 E / 只读封存");readout.text="原始记录柜  →  只读保存槽";
                    Instruction="把介质拖入只读槽，再保持 E 封存。";break;
                case FieldTaskKind.Source:
                    MakeDrag("仪器 B-04",new Vector2(-275,-12),new Vector2(245,-12),new Vector2(205,85));
                    Label("SourceMatch",socket,"B-04",Vector2.zero,new Vector2(180,65),30,UiPalette.Accent);
                    readout.text="复现记录  /  独立仪器编号 B-04";Instruction="把来源卡拖到相同仪器编号下，核对独立来源。";break;
                case FieldTaskKind.Boundary:
                    Box("MeasuredInterval",panel,new Vector2(110,-23),new Vector2(280,80),UiPalette.Alpha(UiPalette.Accent,.15f));
                    // Fixed positions share the instrument scale's 28 UI units per kelvin.
                    // The existing measured interval remains [-30, 250] = [292, 302] K.
                    int[] temperatures={286,292,302,308};
                    foreach(int temperature in temperatures)
                        Label("IntervalTick"+temperature,panel,temperature.ToString(),new Vector2(-198+(temperature-286)*28,-96),new Vector2(64,48),large?30:26,UiPalette.Muted);
                    MakeDrag("292 — 302 K",new Vector2(-270,-23),new Vector2(110,-23),new Vector2(280,80));
                    readout.text="实测区间：292 — 302 K    ·    区间外仍未验证";
                    Instruction="把范围框拖到有实测点的区间。";break;
                case FieldTaskKind.Review:
                    MakeDrag("当前提交版",new Vector2(-265,-15),new Vector2(245,-15),new Vector2(240,80));
                    Label("ScopeMatch",socket,"范围已核对",Vector2.zero,new Vector2(225,70),25,UiPalette.Accent);
                    MakeCapture("保持 E / 确认质询记录");Instruction="把当前报告移入复核槽，核对范围后保持 E。";break;
                case FieldTaskKind.Signature:
                    track=Box("SignatureLine",panel,new Vector2(0,-15),new Vector2(710,100),UiPalette.Raised);
                    Box("PaperBaseline",track,new Vector2(0,-26),new Vector2(650,2),UiPalette.Muted);
                    Label("StartPoint",track,"起笔",new Vector2(-290,9),new Vector2(100,60),25,UiPalette.Accent);
                    Label("FinishPoint",track,"落笔",new Vector2(290,9),new Vector2(100,60),25,UiPalette.Muted);
                    readout.text="最终确认  /  按住鼠标，从左侧起笔，连续划到右侧";
                    Instruction="在署名栏起笔并连续划到右端。松开或 Esc 可取消当前动作。";break;
            }
            feedback.text="";
            DecorateInstrument();
        }
        void MakeDrag(string label,Vector2 start,Vector2 end,Vector2 size)
        {
            socket=Box("DropSocket",panel,end,size+new Vector2(16,16),UiPalette.Selected);
            piece=Pad("DragPiece",label,start,size);pieceStartX=start.x;pieceStartY=start.y;
        }
        void MakeDial()
        {
            track=Box("DialTrack",panel,new Vector2(0,-15),new Vector2(720,12),UiPalette.Line);
            handle=Box("DialHandle",panel,new Vector2(0,-15),new Vector2(28,65),UiPalette.Accent);
            if(Kind==FieldTaskKind.Sample) Box("SampleTarget",panel,new Vector2((TargetDial()-.5f)*720,-15),new Vector2(32,84),UiPalette.Alpha(UiPalette.Warm,.45f));
            Label("DialKeys",panel,"A  ←                         →  D",new Vector2(0,-66),new Vector2(720,34),24,UiPalette.Muted);
        }
        void MakeCapture(string text) { capture=Pad("CapturePad",text,new Vector2(170,-113),new Vector2(410,48)); }
        RectTransform Pad(string name,string text,Vector2 pos,Vector2 size)
        {var rect=Box(name,panel,pos,size,UiPalette.Raised);Label(name+"Label",rect,text,Vector2.zero,size-new Vector2(12,2),large?27:24,UiPalette.Paper);return rect;}
        RectTransform Box(string name,Transform parent,Vector2 pos,Vector2 size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.anchoredPosition=pos;rt.sizeDelta=size;
            var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;return rt;
        }
        TMP_Text Label(string name,Transform parent,string text,Vector2 pos,Vector2 size,float fontSize,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);
            var label=go.GetComponent<TextMeshProUGUI>();label.font=font;label.text=text;label.fontSize=fontSize;label.color=color;
            label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;label.textWrappingMode=TextWrappingModes.Normal;
            var rt=label.rectTransform;rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.anchoredPosition=pos;rt.sizeDelta=size;return label;
        }
        bool Over(RectTransform rect) {return rect && Mouse.current!=null && RectTransformUtility.RectangleContainsScreenPoint(rect,Mouse.current.position.ReadValue(),null);}
        Vector2 Pointer() {Vector2 p;RectTransformUtility.ScreenPointToLocalPointInRectangle(panel,Mouse.current.position.ReadValue(),null,out p);return p;}
        bool Pressed {get {return Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;}}
        bool MouseHeld {get {return Mouse.current!=null&&Mouse.current.leftButton.isPressed;}}
        bool KeyHeld {get {return Keyboard.current!=null&&Keyboard.current.eKey.isPressed;}}
        void Update()
        {
            if(!Active||!Application.isFocused||Time.timeScale==0)return;
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame){var exit=cancelled;Close();exit?.Invoke();return;}
            if(Time.unscaledTime<initialDelay)return;
            if(wasHeld){if(!MouseHeld&&!KeyHeld)wasHeld=false;return;}
            if(Pressed&&Over(cancel)){var exit=cancelled;Close();exit?.Invoke();return;}
            switch(Kind)
            {
                case FieldTaskKind.Manuscript:case FieldTaskKind.Source:case FieldTaskKind.Boundary:
                    if(DragIntoSocket())Complete();break;
                case FieldTaskKind.Archive:case FieldTaskKind.InstallSensor:case FieldTaskKind.Review:
                    if(!latched&&DragIntoSocket()){latched=true;hold=0;feedback.text="已对齐。保持 E 或下方操作区完成确认。";}
                    if(latched&&HoldOn(capture,.7f))Complete();else Progress=latched?.5f+Mathf.Clamp01(hold/.7f)*.5f:0;break;
                case FieldTaskKind.TakeSensor:
                    if(stage==0&&Pressed&&Over(capture)){stage=1;capture.GetComponent<Image>().color=UiPalette.Selected;feedback.text="卡扣已打开。保持鼠标握住 S-17，或保持 E。";}
                    if(stage==1&&HoldOn(piece,.8f))Complete();else Progress=stage==1?.4f+Mathf.Clamp01(hold/.8f)*.6f:0;break;
                case FieldTaskKind.Calibration:
                    UpdateDial();float correction=Mathf.Round(dial*10-5);float value=2+correction;
                    readout.text="参考 0.00   ·   修正 "+(correction/100f).ToString("+0.000;-0.000;0.000")+"   ·   读数 "+(value/100f).ToString("+0.000;-0.000;0.000");
                    bool zero=Mathf.Abs(value)<.01f;
                    if(alternate&&MouseHeld&&Over(alternate)){hold+=Time.unscaledDeltaTime;Progress=hold/1.2f;if(hold>=1.2f)Complete(true);}
                    else if(zero&&HoldOn(capture,.65f))Complete();else if(!zero){hold=0;Progress=0;feedback.text="正偏差 +0.02，需要 −0.02 修正。拖动旋钮或按 A / D。";}
                    else feedback.text="参考读数已归零。保持 E 固定修正量。";break;
                case FieldTaskKind.Power:
                    for(int i=0;i<3;i++) if(Pressed&&Over(switches[i]))
                    {if(i==stage&&i<2){switches[i].GetComponent<Image>().color=UiPalette.Selected;stage++;feedback.text=stage==1?"隔离就绪。接通稳压器。":"电压稳定。保持第三个开关接入负载。";}else if(i!=stage)feedback.text="按 01 → 02 → 03 的接入顺序操作。";}
                    if(stage==2&&HoldOn(switches[2],.8f))Complete();else Progress=(stage+Mathf.Clamp01(hold/.8f))/3f;break;
                case FieldTaskKind.Sample:
                    UpdateDial();float lower=extended?286:292,upper=extended?308:302;float temp=Mathf.Lerp(lower,upper,dial),target=Mathf.Lerp(lower,upper,TargetDial());
                    readout.text="温度 "+temp.ToString("F1")+" K   ·   目标 "+target.ToString("F1")+" K   ·   "+scanTarget+" / "+scanCount+" 读数";
                    if(Mathf.Abs(dial-TargetDial())<.028f)
                    {
                        feedback.text="读数稳定。保持 E，直到采样环完成。";
                        if(HoldOn(capture,.85f)){scanTarget++;hold=0;if(scanTarget>=scanCount){Complete();break;}
                            panel.Find("SampleTarget").GetComponent<RectTransform>().anchoredPosition=new Vector2((TargetDial()-.5f)*720,-15);}
                    }else {hold=0;feedback.text="拖动旋钮或按 A / D，调到发光的目标温度。";}
                    Progress=(scanTarget+Mathf.Clamp01(hold/.85f))/scanCount;break;
                case FieldTaskKind.Signature: UpdateSignature();break;
            }
        }
        bool DragIntoSocket()
        {
            if(Pressed&&Over(piece))dragging=true;
            if(!dragging)return false;
            if(MouseHeld)piece.anchoredPosition=Pointer();
            else
            {
                dragging=false;bool good=Over(socket);piece.anchoredPosition=good?socket.anchoredPosition:new Vector2(pieceStartX,pieceStartY);
                if(!good)feedback.text="还未对齐。把物件放进发光的目标区域。";
                return good;
            }
            return false;
        }
        void UpdateDial()
        {
            if(Pressed&&(Over(track)||Over(handle)))dragging=true;
            if(!MouseHeld)dragging=false;
            if(dragging)dial=Mathf.Clamp01((Pointer().x+360)/720);
            if(Keyboard.current!=null){float direction=(Keyboard.current.dKey.isPressed?1:0)-(Keyboard.current.aKey.isPressed?1:0);dial=Mathf.Clamp01(dial+direction*Time.unscaledDeltaTime*.24f);}
            handle.anchoredPosition=new Vector2((dial-.5f)*720,-15);
        }
        float TargetDial(){return scanCount==1?.5f:scanTarget==0?.15f:scanTarget==1?.5f:.85f;}
        bool HoldOn(RectTransform target,float duration)
        {
            if((MouseHeld&&Over(target))||KeyHeld)hold+=Time.unscaledDeltaTime;else hold=0;
            Progress=Mathf.Clamp01(hold/duration);return hold>=duration;
        }
        void UpdateSignature()
        {
            if(Mouse.current==null)return;
            Vector2 p=Pointer();
            if(Pressed&&Over(track)&&p.x<-240){signatureStarted=true;signatureX=p.x;previousSignature=p;}
            if(!signatureStarted)return;
            if(!MouseHeld){signatureStarted=false;Progress=0;feedback.text="已收笔。可重新从左侧起笔，或 Esc 离开。";return;}
            if(!Over(track)){signatureStarted=false;Progress=0;feedback.text="笔尖离开署名栏。请从左侧重新起笔。";return;}
            if(p.x>signatureX)
            {
                Vector2 delta=p-previousSignature;
                if(delta.magnitude>2){var stroke=Box("InkStroke",panel,(p+previousSignature)*.5f,new Vector2(delta.magnitude,3),UiPalette.Accent);
                    stroke.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);previousSignature=p;}
                signatureX=p.x;Progress=Mathf.InverseLerp(-290,290,signatureX);
            }
            if(signatureX>290)Complete();
        }
        void Complete(bool alternateResult=false)
        {
            if(!Active)return;Action done=alternateResult?alternateAction:completed;Active=false;Progress=1;Close();done?.Invoke();
        }
        public void Close()
        {
            Active=false;if(surface){surface.gameObject.SetActive(false);Destroy(surface.gameObject);}surface=null;
            panel=piece=socket=track=handle=capture=cancel=alternate=null;switches=null;completed=cancelled=alternateAction=null;
        }
        void OnDestroy(){Close();}
    }
}
