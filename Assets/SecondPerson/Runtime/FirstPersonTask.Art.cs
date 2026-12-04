using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SecondPerson.UnityRuntime
{
    // Visual layer for the existing physical controls. Hit rectangles, input,
    // completion thresholds and domain commits remain in FirstPersonTask.cs.
    public sealed partial class FirstPersonTask
    {
        Image[] instrumentLights;
        RectTransform[] instrumentLevers;
        Image latchLight;
        RectTransform knobNeedle;
        static readonly Color Metal=UiPalette.Hex("455966");
        static readonly Color MetalEdge=UiPalette.Hex("80929B");
        static readonly Color Recess=UiPalette.Hex("050B10");
        static readonly Color Sheet=UiPalette.Hex("D7E1E4");

        void DecorateInstrument()
        {
            instrumentLights=null;instrumentLevers=null;latchLight=null;knobNeedle=null;
            if(!panel)return;
            panel.GetComponent<Image>().color=UiPalette.Alpha(UiPalette.Ink,.89f);
            var body=ArtLayer(panel,"InstrumentHousing");
            Plate(body,"Header",new Vector2(0,155),new Vector2(886,148),UiPalette.Alpha(UiPalette.Raised,.45f));
            Plate(body,"LeftBezel",new Vector2(-447,0),new Vector2(4,463),Metal);
            Plate(body,"RightBezel",new Vector2(447,0),new Vector2(4,463),Metal);
            Plate(body,"LowerBezel",new Vector2(0,-232),new Vector2(896,4),Metal);
            Plate(body,"ReadoutWell",new Vector2(0,66),new Vector2(830,50),UiPalette.Alpha(Recess,.96f));
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
            {
                var screw=Circle(body,"BezelFastener",new Vector2(x*431,y*216),12,MetalEdge,false);
                var slot=Plate(screw,"Slot",Vector2.zero,new Vector2(8,1.4f),Recess);slot.localRotation=Quaternion.Euler(0,0,35);
            }
            for(int i=0;i<5;i++)Plate(body,"CoolingSlot",new Vector2(-431,-36+i*9),new Vector2(9,3),Metal);
            if(capture)DecorateConfirm(capture);
            if(alternate)DecorateConfirm(alternate);
            switch(Kind)
            {
                case FieldTaskKind.Manuscript:DecorateManuscript();break;
                case FieldTaskKind.TakeSensor:DecorateSensor(piece);DecorateLatch(capture);break;
                case FieldTaskKind.InstallSensor:DecorateSocket(socket);DecorateSensor(piece);DecorateGuideRail();break;
                case FieldTaskKind.Calibration:case FieldTaskKind.Sample:DecorateScale();break;
                case FieldTaskKind.Power:DecoratePower();break;
                case FieldTaskKind.Archive:case FieldTaskKind.Source:DecorateCartridge(piece);DecorateSocket(socket);break;
                case FieldTaskKind.Boundary:DecorateBoundary();break;
                case FieldTaskKind.Review:DecorateReport(piece);DecorateSocket(socket);break;
                case FieldTaskKind.Signature:DecorateSignature();break;
            }
        }
        void DecorateManuscript()
        {
            var layer=ArtLayer(panel,"ManuscriptSheet");
            Plate(layer,"Paper",new Vector2(0,-27),new Vector2(817,132),Sheet);
            Plate(layer,"Margin",new Vector2(-367,-27),new Vector2(2,115),UiPalette.Alpha(Metal,.3f));
            for(int i=0;i<3;i++)Plate(layer,"PaperRule",new Vector2(12,31-i*48),new Vector2(735,1),UiPalette.Alpha(Metal,.16f));
            foreach(string name in new[]{"Equation","EquationLeft","EquationRight"})
            {var equation=panel.Find(name);if(equation)equation.GetComponent<TMP_Text>().color=Recess;}
            if(socket) { socket.GetComponent<Image>().color=UiPalette.Hex("AEC8CE");DecorateSocket(socket); }
            if(piece)
            {
                piece.GetComponent<Image>().color=UiPalette.Hex("A3BCC4");
                var label=piece.GetComponentInChildren<TMP_Text>();if(label)label.color=Recess;
            }
        }
        void DecorateSensor(RectTransform sensor)
        {
            if(!sensor)return;float w=sensor.sizeDelta.x,h=sensor.sizeDelta.y;
            sensor.GetComponent<Image>().color=UiPalette.Alpha(Recess,.7f);
            var layer=ArtLayer(sensor,"S17Housing");
            Plate(layer,"ProbeBody",Vector2.zero,new Vector2(w-44,h-17),Metal);
            Plate(layer,"UpperEdge",new Vector2(0,h*.5f-10),new Vector2(w-44,2),MetalEdge);
            Plate(layer,"LowerEdge",new Vector2(0,-h*.5f+10),new Vector2(w-44,3),Recess);
            Plate(layer,"Connector",new Vector2(-w*.5f+15,0),new Vector2(24,h-25),UiPalette.Hex("1E303A"));
            Plate(layer,"HandleCap",new Vector2(w*.5f-15,0),new Vector2(24,h-21),UiPalette.Hex("263B46"));
            for(int i=-2;i<=2;i++)Plate(layer,"ContactPin",new Vector2(-w*.5f+5,i*7),new Vector2(13,3),UiPalette.Warm);
            for(int i=0;i<3;i++)Plate(layer,"Grip",new Vector2(w*.5f-20+i*5,0),new Vector2(2,h-31),MetalEdge);
            Plate(layer,"StatusStrip",new Vector2(0,h*.5f-15),new Vector2(w-66,2),UiPalette.Accent);
            var label=sensor.GetComponentInChildren<TMP_Text>();if(label)
            {label.rectTransform.sizeDelta=new Vector2(w-57,h-16);label.fontSize=large?26:23;}
        }
        void DecorateLatch(RectTransform latch)
        {
            if(!latch)return;var layer=ArtLayer(latch,"LatchHardware");
            Plate(layer,"Mount",new Vector2(-76,0),new Vector2(28,57),Recess);
            Plate(layer,"LatchBar",new Vector2(-76,0),new Vector2(13,43),MetalEdge);
            Plate(layer,"LatchGrip",new Vector2(-76,14),new Vector2(24,10),Metal);
            latchLight=Indicator(layer,"LatchLight",new Vector2(87,0),10,UiPalette.Warm);
            var label=latch.GetComponentInChildren<TMP_Text>();if(label)
            {label.rectTransform.anchoredPosition=new Vector2(9,0);label.rectTransform.sizeDelta=new Vector2(136,60);}
        }
        void DecorateSocket(RectTransform socketRect)
        {
            if(!socketRect)return;float w=socketRect.sizeDelta.x,h=socketRect.sizeDelta.y;
            socketRect.GetComponent<Image>().color=Recess;
            var layer=ArtLayer(socketRect,"RecessedDock");
            Plate(layer,"DockInset",Vector2.zero,new Vector2(w-12,h-12),UiPalette.Hex("142A35"));
            for(int side=-1;side<=1;side+=2)
            {
                Plate(layer,"DockWall",new Vector2(side*(w*.5f-5),0),new Vector2(5,h-8),Metal);
                Plate(layer,"DockGuide",new Vector2(side*(w*.5f-13),0),new Vector2(2,h-28),UiPalette.Accent);
                for(int y=-1;y<=1;y+=2)Plate(layer,"Corner",new Vector2(side*(w*.5f-15),y*(h*.5f-4)),new Vector2(24,3),UiPalette.Accent);
            }
            Plate(layer,"DockFloor",new Vector2(0,-h*.5f+8),new Vector2(w-25,3),MetalEdge);
        }
        void DecorateGuideRail()
        {
            var layer=ArtLayer(panel,"SensorGuideRails");
            for(int y=-1;y<=1;y+=2)Plate(layer,"Rail",new Vector2(-25,-15+y*45),new Vector2(570,3),Metal);
        }
        void DecorateScale()
        {
            var layer=ArtLayer(panel,"InstrumentScale");
            for(int i=0;i<=20;i++)
            {
                float x=-360+i*36;
                Plate(layer,"ScaleTick",new Vector2(x,6),new Vector2(i%5==0?2:1,i%5==0?14:7),i%5==0?MetalEdge:Metal);
            }
            string lo=Kind==FieldTaskKind.Calibration?"−0.05":(extended?"286 K":"292 K");
            string hi=Kind==FieldTaskKind.Calibration?"+0.05":(extended?"308 K":"302 K");
            var a=Label("ScaleMinimum",layer,lo,new Vector2(-338,-69),new Vector2(110,34),large?22:19,UiPalette.Muted);
            var b=Label("ScaleMaximum",layer,hi,new Vector2(338,-69),new Vector2(110,34),large?22:19,UiPalette.Muted);
            if(track)track.GetComponent<Image>().color=Recess;
            if(handle)
            {
                handle.GetComponent<Image>().color=Metal;
                var knob=ArtLayer(handle,"AdjustmentKnob");
                Circle(knob,"KnurledEdge",Vector2.zero,26,MetalEdge,false);
                Circle(knob,"KnobFace",Vector2.zero,20,Recess,false);
                knobNeedle=Plate(knob,"KnobIndex",new Vector2(0,4),new Vector2(2,8),UiPalette.Accent);
                for(int i=-1;i<=1;i+=2)Plate(knob,"HandleRidge",new Vector2(0,i*25),new Vector2(20,2),MetalEdge);
            }
        }
        void DecoratePower()
        {
            if(switches==null)return;instrumentLights=new Image[switches.Length];instrumentLevers=new RectTransform[switches.Length];
            for(int i=0;i<switches.Length;i++)
            {
                var control=switches[i];var layer=ArtLayer(control,"SwitchHardware");
                Plate(layer,"SwitchPlate",new Vector2(0,-18),new Vector2(60,53),Metal);
                Plate(layer,"SwitchWell",new Vector2(0,-18),new Vector2(29,43),Recess);
                instrumentLevers[i]=Plate(layer,"Toggle",new Vector2(0,-29),new Vector2(21,21),MetalEdge);
                Plate(instrumentLevers[i],"Grip",new Vector2(0,6),new Vector2(18,2),UiPalette.Paper);
                instrumentLights[i]=Indicator(layer,"CircuitLight",new Vector2(80,-18),13,UiPalette.Hex("344754"));
                var text=control.GetComponentInChildren<TMP_Text>();if(text)
                {text.rectTransform.anchoredPosition=new Vector2(0,30);text.rectTransform.sizeDelta=new Vector2(225,42);}
            }
        }
        void DecorateCartridge(RectTransform media)
        {
            if(!media)return;float w=media.sizeDelta.x,h=media.sizeDelta.y;
            media.GetComponent<Image>().color=Metal;
            var layer=ArtLayer(media,"DataCartridge");
            Plate(layer,"LabelInset",new Vector2(-10,0),new Vector2(w-48,h-22),UiPalette.Hex("223843"));
            Plate(layer,"Shutter",new Vector2(-w*.5f+9,0),new Vector2(9,h-12),MetalEdge);
            for(int i=-2;i<=2;i++)Plate(layer,"MediaContact",new Vector2(w*.5f-12,i*10),new Vector2(14,5),UiPalette.Warm);
            Plate(layer,"ReadOnlyStripe",new Vector2(-10,h*.5f-12),new Vector2(w-50,3),UiPalette.Accent);
            var text=media.GetComponentInChildren<TMP_Text>();if(text)
            {text.rectTransform.anchoredPosition=new Vector2(-10,0);text.rectTransform.sizeDelta=new Vector2(w-48,h-24);}
        }
        void DecorateBoundary()
        {
            var layer=ArtLayer(panel,"MeasurementRange");
            Plate(layer,"Axis",new Vector2(110,-23),new Vector2(616,2),MetalEdge);
            for(int temperature=286;temperature<=308;temperature++)
            {
                float x=-198+(temperature-286)*28;
                bool labelled=temperature==286 || temperature==292 || temperature==302 || temperature==308;
                Plate(layer,"RangeTick",new Vector2(x,-23),new Vector2(labelled?2:1,labelled?68:16),UiPalette.Alpha(MetalEdge,.5f));
            }
            for(int x=-1;x<=1;x+=2)Plate(layer,"MeasuredEnd",new Vector2(110+x*140,-23),new Vector2(3,88),UiPalette.Accent);
            if(piece)piece.GetComponent<Image>().color=UiPalette.Alpha(UiPalette.Selected,.80f);
            if(socket)socket.GetComponent<Image>().color=UiPalette.Alpha(UiPalette.Accent,.16f);
        }
        void DecorateReport(RectTransform document)
        {
            if(!document)return;document.GetComponent<Image>().color=Metal;
            var layer=ArtLayer(document,"ReportSlip");float w=document.sizeDelta.x,h=document.sizeDelta.y;
            Plate(layer,"ReportFace",Vector2.zero,new Vector2(w-12,h-12),UiPalette.Hex("28414E"));
            for(int i=0;i<3;i++)Plate(layer,"PrintedLine",new Vector2(-18,-16-i*7),new Vector2(w-68-i*19,2),UiPalette.Alpha(MetalEdge,.4f));
            var text=document.GetComponentInChildren<TMP_Text>();if(text)text.rectTransform.anchoredPosition=new Vector2(0,10);
        }
        void DecorateSignature()
        {
            var layer=ArtLayer(panel,"SignaturePaper");
            Plate(layer,"PaperShadow",new Vector2(4,-33),new Vector2(829,132),UiPalette.Alpha(Recess,.8f));
            Plate(layer,"PaperSheet",new Vector2(0,-27),new Vector2(829,132),Sheet);
            Plate(layer,"HeaderRule",new Vector2(0,36),new Vector2(790,1),UiPalette.Alpha(Metal,.45f));
            if(track)
            {
                track.GetComponent<Image>().color=UiPalette.Hex("C9D7DB");
                foreach(var t in track.GetComponentsInChildren<TMP_Text>())t.color=UiPalette.Hex("34515F");
                var baseline=track.Find("PaperBaseline");if(baseline)baseline.GetComponent<Image>().color=UiPalette.Hex("6D8793");
            }
        }
        void DecorateConfirm(RectTransform control)
        {
            var layer=ArtLayer(control,"ControlRim");
            Plate(layer,"ControlLeadingEdge",new Vector2(-control.sizeDelta.x*.5f+2,0),new Vector2(3,control.sizeDelta.y-12),UiPalette.Accent);
            Plate(layer,"ControlBottomEdge",new Vector2(0,-control.sizeDelta.y*.5f+1),new Vector2(control.sizeDelta.x,1),Metal);
        }
        void LateUpdate()
        {
            if(!Active || !panel)return;
            if(latchLight)latchLight.color=stage>0?UiPalette.Accent:UiPalette.Warm;
            if(instrumentLights!=null)
                for(int i=0;i<instrumentLights.Length;i++)
                {
                    if(instrumentLights[i])instrumentLights[i].color=i<stage?UiPalette.Accent:i==stage?UiPalette.Warm:UiPalette.Hex("344754");
                    if(instrumentLevers[i])instrumentLevers[i].anchoredPosition=new Vector2(0,i<stage?-9:-29);
                }
            if(knobNeedle)knobNeedle.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(140,-140,dial));
            if(Kind==FieldTaskKind.Signature)
                foreach(Transform child in panel)if(child.name=="InkStroke")child.GetComponent<Image>().color=UiPalette.Hex("214A60");
        }
        RectTransform ArtLayer(RectTransform host,string name)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(host,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            r.SetAsFirstSibling();return r;
        }
        RectTransform Plate(Transform host,string name,Vector2 position,Vector2 size,Color color)
        {return Box(name,host,position,size,color);}
        RectTransform Circle(Transform host,string name,Vector2 position,float diameter,Color color,bool ring)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(TaskInstrumentDisc));go.transform.SetParent(host,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=Vector2.one*diameter;
            var graphic=go.GetComponent<TaskInstrumentDisc>();graphic.color=color;graphic.raycastTarget=false;graphic.ring=ring;return r;
        }
        Image Indicator(Transform host,string name,Vector2 position,float diameter,Color color)
        {
            var rim=Circle(host,name+"Rim",position,diameter+5,Metal,false);
            // The square light sits inside the round bezel and can update without rebuilding geometry.
            var led=Plate(rim,name,Vector2.zero,Vector2.one*(diameter*.65f),color);return led.GetComponent<Image>();
        }
    }
    public sealed class TaskInstrumentDisc : MaskableGraphic
    {
        public bool ring;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();const int segments=32;Rect rect=GetPixelAdjustedRect();Vector2 center=rect.center;float radius=Mathf.Min(rect.width,rect.height)*.5f;
            for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                Vector2 va=new Vector2(Mathf.Cos(a),Mathf.Sin(a)),vb=new Vector2(Mathf.Cos(b),Mathf.Sin(b));int start=vh.currentVertCount;
                vh.AddVert(center+va*radius,color,Vector2.zero);vh.AddVert(center+vb*radius,color,Vector2.zero);
                vh.AddVert(center+vb*(ring?radius*.72f:0),color,Vector2.zero);vh.AddVert(center+va*(ring?radius*.72f:0),color,Vector2.zero);
                vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
            }
        }
    }
}
