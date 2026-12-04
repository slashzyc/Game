using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using SecondPerson.UnityRuntime;
namespace SecondPerson.EditorTools
{
public static class ChapterWorldBuilder
{
 public const string Base="Assets/SecondPerson/",ScenePath=Base+"Scenes/ChapterOne.unity",PrefabPath=Base+"Prefabs/ChapterOne.prefab";
 static Transform root,assistant;static Font font;static Material wall,floor,dark,metal,warm,cyan,glass,paperMat,textMaterial;
 static LabVisualState visual;static ChapterFlow chapter;static GameObject observationWindow;
 static readonly List<Interactable> interactions=new List<Interactable>();
 static readonly Color Ink=new Color(.13f,.16f,.15f),Readout=new Color(.72f,.86f,.83f);
 [MenuItem("第二人称/完整第一章/打开或创建六区场景")]
 public static void Build(){if(File.Exists(ScenePath)){EditorSceneManager.OpenScene(ScenePath);return;}Create();}
 [MenuItem("第二人称/完整第一章/备份并重建六区场景")]
 public static void Rebuild(){string b="Tools/Art/SceneBackups/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(b);foreach(string p in new[]{ScenePath,PrefabPath})if(File.Exists(p))File.Copy(p,Path.Combine(b,Path.GetFileName(p)),true);Create();}
 static void Create()
 {
  foreach(string d in new[]{"Generated/Materials","Generated/Animation","Generated/Meshes","Prefabs","Scenes"})Directory.CreateDirectory(Base+d);Directory.CreateDirectory("Evidence/Chapter");
  string[] required={"LabApparatus","CalibrationStation","SensorS17","Workbench","TaskLamp","PowerCabinet","SampleCabinet","ReturnContainer","LinZhiyuan","Assistant","Director","Reviewer","OfficeDesk","OfficeChair","ConferenceTable","ArchiveShelf","ControlConsole","WaterDispenser","CorkBoard","ProjectionScreen","UtilityCart","DoorLeaf","WallControlPanel","BookStack","SampleTray","WaitingBench","PendantLight"};
  foreach(string n in required)if(!AssetDatabase.LoadAssetAtPath<GameObject>(Base+"Art/Models/"+n+".fbx"))throw new InvalidOperationException("真实资产尚未导入："+n);
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("第一章 · 签字 / 连续研究中心").transform;
  font=AssetDatabase.LoadAssetAtPath<Font>(Base+"Common/Fonts/SecondPersonSansSC-Regular.ttf");if(!font)throw new InvalidOperationException("缺少中文字体");interactions.Clear();
  wall=Surface("CH_Wall",.15f);floor=Surface("CH_Terrazzo",.38f);warm=Surface("CH_Oak",.48f);dark=Mat("Chapter graphite",new Color(.035f,.055f,.06f),.05f,.25f);metal=Mat("Chapter aluminium",new Color(.30f,.35f,.36f),.78f,.42f);cyan=Mat("Chapter live indicator",new Color(.18f,.57f,.56f),0,.45f,new Color(.1f,.8f,.75f));glass=Mat("Chapter glazing",new Color(.25f,.42f,.44f,.18f),0,.75f);Transparent(glass);paperMat=Mat("Chapter paper",new Color(.77f,.73f,.62f),0,.08f);
  var shader=AssetDatabase.LoadAssetAtPath<Shader>(Base+"Common/Shaders/WorldTextDepth.shader");if(!shader)throw new InvalidOperationException("缺少世界文字Shader");textMaterial=AssetDatabase.LoadAssetAtPath<Material>(Base+"Generated/Materials/ChapterWorldText.mat");if(!textMaterial){textMaterial=new Material(shader);AssetDatabase.CreateAsset(textMaterial,Base+"Generated/Materials/ChapterWorldText.mat");}
  visual=root.gameObject.AddComponent<LabVisualState>();chapter=root.gameObject.AddComponent<ChapterFlow>();Architecture();Corridor();Laboratory();Control();Archive();Office();Meeting();BindRuntime();
  foreach(string id in ChapterCatalog.HotspotIds)if(interactions.Count(i=>i.stableId==id)!=1)throw new InvalidOperationException("热点必须恰好一次："+id);
  LaboratoryWorldUiPolish.Apply(root.gameObject);textMaterial.mainTexture=font.material.mainTexture;EditorUtility.SetDirty(textMaterial);
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.43f,.48f,.49f);RenderSettings.ambientEquatorColor=new Color(.29f,.34f,.35f);RenderSettings.ambientGroundColor=new Color(.16f,.17f,.17f);RenderSettings.fog=false;
  var v=new GameObject("研究中心色调");v.transform.SetParent(root);var volume=v.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Base+"Generated/LaboratoryVolume.asset");
  ChapterReviewVisualPolish.Apply(root.gameObject,true);
  ChapterScifiArtPass.Apply(root.gameObject);
  PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject,PrefabPath,InteractionMode.AutomatedAction);if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("场景保存失败");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};AssetDatabase.SaveAssets();
  File.WriteAllLines("Evidence/Chapter/world-bindings.tsv",new[]{"id\tworld_position\tstand_position\tcontact_position"}.Concat(interactions.Select(i=>i.stableId+"\t"+i.transform.position+"\t"+i.standPoint.position+"\t"+i.contactPoint.position)));Debug.Log("六区Scene/Prefab已保存；"+interactions.Count+"实体交互，4真实Humanoid，等待实机审计。");
 }
 static Material Surface(string name,float smooth){var m=Mat("Chapter "+name,Color.white,0,smooth);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Art/Textures/"+name+"_BaseColor.png"));var n=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Art/Textures/"+name+"_Normal.png");if(n){m.SetTexture("_BumpMap",n);m.SetFloat("_BumpScale",.35f);m.EnableKeyword("_NORMALMAP");}EditorUtility.SetDirty(m);return m;}
 static void Architecture()
 {
  var rs=new List<ChapterRoomRegion>();Room(rs,"laboratory","实验室",new Vector2(-5.6f,7.2f),new Vector2(8.2f,7.2f),floor,new Vector3(-3,0,7.2f));Room(rs,"control","控制室",new Vector2(-5.6f,0),new Vector2(8.2f,7.2f),floor,new Vector3(-3,0,0));Room(rs,"archive","档案室",new Vector2(-5.6f,-7.2f),new Vector2(8.2f,7.2f),Surface("CH_Carpet",.03f),new Vector3(-3,0,-7.2f));Room(rs,"meeting","会议室",new Vector2(5.6f,7.2f),new Vector2(8.2f,7.2f),Surface("CH_Carpet",.03f),new Vector3(3,0,7.2f));Room(rs,"office","林致远办公室",new Vector2(5.6f,0),new Vector2(8.2f,7.2f),warm,new Vector3(3,0,0));Room(rs,"corridor","中央走廊",Vector2.zero,new Vector2(3,21.6f),floor,new Vector3(0,0,1.5f));chapter.rooms=rs.ToArray();
  Wall("西外墙",new Vector3(-9.7f,1.6f,0),new Vector3(.18f,3.2f,21.6f));Wall("北端外墙",new Vector3(0,1.6f,10.8f),new Vector3(19.4f,3.2f,.18f));Wall("西南端外墙",new Vector3(-4.1f,1.6f,-10.8f),new Vector3(11.2f,3.2f,.18f));Wall("办公室南墙",new Vector3(5.6f,1.6f,-3.6f),new Vector3(8.2f,3.2f,.18f));Wall("东南设施墙",new Vector3(1.5f,1.6f,-7.2f),new Vector3(.18f,3.2f,7.2f));Wall("控制档案隔墙",new Vector3(-5.6f,1.6f,-3.6f),new Vector3(8.2f,3.2f,.18f));Wall("办公会议隔墙",new Vector3(5.6f,1.6f,3.6f),new Vector3(8.2f,3.2f,.18f));
  HorizontalDoorWall();CorridorWall(-1.5f,-10.8f,10.8f,new[]{-7.2f,0,7.2f},true);CorridorWall(1.5f,-3.6f,10.8f,new[]{0f,7.2f},false);ExteriorWindowWall(9.7f,-3.6f,3.6f,1,"办公室窗");ExteriorWindowWall(9.7f,3.6f,10.8f,7.5f,"会议室窗");WindowLight(1,"办公室");WindowLight(7.5f,"会议室");
  foreach(float z in new[]{-9f,-4.5f,0,4.5f,9f}){Model("PendantLight",new Vector3(0,2.83f,z),90);var l=LightAt("走廊照明",new Vector3(0,2.73f,z),new Color(.85f,.91f,.94f),2.2f,5,LightType.Spot,false);l.transform.rotation=Quaternion.Euler(90,0,0);l.spotAngle=105;}
  foreach(float x in new[]{-1.36f,1.36f})for(int z=-10;z<=10;z+=2)Box("走廊金属踢脚",new Vector3(x,.07f,z),new Vector3(.035f,.14f,1.98f),metal,false);Box("走廊顶线槽",new Vector3(1.24f,2.94f,0),new Vector3(.14f,.12f,21.1f),metal,false);
  foreach(float z in new[]{-7.2f,0,7.2f}){Box("齐平过渡条",new Vector3(-1.5f,.004f,z),new Vector3(.28f,.008f,1.4f),metal,false);if(z>=0)Box("齐平过渡条",new Vector3(1.5f,.004f,z),new Vector3(.28f,.008f,1.4f),metal,false);}
  RoomPlaque("L02 材料实验室",new Vector3(-1.37f,1.85f,6.1f),Vector3.right);RoomPlaque("C03 控制与维护",new Vector3(-1.37f,1.85f,-1.1f),Vector3.right);RoomPlaque("A01 原始档案",new Vector3(-1.37f,1.85f,-8.3f),Vector3.right);RoomPlaque("M01 会议与评审",new Vector3(1.37f,1.85f,6.1f),Vector3.left);RoomPlaque("O02 林致远办公室",new Vector3(1.37f,1.85f,-1.1f),Vector3.left);
 }
 static void Room(List<ChapterRoomRegion> list,string id,string title,Vector2 center,Vector2 size,Material material,Vector3 safe)
 {
  Box(title+"地板",new Vector3(center.x,-.10f,center.y),new Vector3(size.x,.2f,size.y),material,true);Box(title+"顶板",new Vector3(center.x,3.27f,center.y),new Vector3(size.x,.14f,size.y),wall,true);list.Add(new ChapterRoomRegion{id=id,displayName=title,bounds=new Bounds(new Vector3(center.x,1.6f,center.y),new Vector3(size.x,3.2f,size.y)),safePoint=WorldPoint(title+"安全点",safe)});if(id=="corridor")return;
  for(int s=-1;s<=1;s+=2){float x=center.x+s*1.85f;Model("PendantLight",new Vector3(x,2.89f,center.y+.3f),0);var l=LightAt(title+"顶光",new Vector3(x,2.76f,center.y+.3f),id=="office"?new Color(1,.87f,.69f):new Color(.81f,.9f,1),3.6f,7,LightType.Spot,s==1);l.spotAngle=132;l.transform.rotation=Quaternion.Euler(90,0,0);}
  foreach(float z in new[]{center.y-size.y*.5f+.12f,center.y+size.y*.5f-.12f})Box(title+"墙脚",new Vector3(center.x,.07f,z),new Vector3(size.x-.22f,.14f,.035f),metal,false);
 }
 static void Wall(string n,Vector3 p,Vector3 s){Box(n,p,s,wall,true);}
 static void HorizontalDoorWall()
 {
  Wall("实验控制隔墙左",new Vector3(-8,1.6f,3.6f),new Vector3(3.4f,3.2f,.18f));Wall("实验控制隔墙右",new Vector3(-3.2f,1.6f,3.6f),new Vector3(3.4f,3.2f,.18f));Wall("维护门门楣",new Vector3(-5.6f,2.77f,3.6f),new Vector3(1.4f,.86f,.18f));
  for(int s=-1;s<=1;s+=2)Box("维护门立框",new Vector3(-5.6f+s*.72f,1.17f,3.6f),new Vector3(.055f,2.34f,.25f),metal,true);Box("维护门横框",new Vector3(-5.6f,2.35f,3.6f),new Vector3(1.5f,.065f,.25f),metal,false);
  var leaf=Model("DoorLeaf",new Vector3(-4.84f,0,4.35f),90);Collider(leaf,new Vector3(0,1.15f,0),new Vector3(1.38f,2.3f,.08f));
 }
 static void CorridorSegment(float x,float lo,float hi,bool west)
 {
  if(west && lo<4.4f && hi>5.8f){Wall("观察窗前墙",new Vector3(x,1.6f,(lo+4.4f)/2),new Vector3(.18f,3.2f,4.4f-lo));Wall("观察窗后墙",new Vector3(x,1.6f,(hi+5.8f)/2),new Vector3(.18f,3.2f,hi-5.8f));Wall("观察窗底墙",new Vector3(x,.45f,5.1f),new Vector3(.18f,.9f,1.4f));Wall("观察窗顶墙",new Vector3(x,2.9f,5.1f),new Vector3(.18f,.6f,1.4f));observationWindow=Box("真实夹胶观察窗",new Vector3(x,1.75f,5.1f),new Vector3(.025f,1.7f,1.4f),glass,true);foreach(float z in new[]{4.4f,5.8f})Box("观察窗竖框",new Vector3(x,1.75f,z),new Vector3(.11f,1.74f,.045f),metal,false);foreach(float y in new[]{.9f,2.6f})Box("观察窗横框",new Vector3(x,y,5.1f),new Vector3(.11f,.045f,1.44f),metal,false);return;}
  Wall("走廊实墙",new Vector3(x,1.6f,(lo+hi)/2),new Vector3(.18f,3.2f,hi-lo));
 }
 static void CorridorWall(float x,float min,float max,float[] doors,bool west)
 {
  float cursor=min;foreach(float z in doors){float lo=z-.7f,hi=z+.7f;if(lo>cursor)CorridorSegment(x,cursor,lo,west);Wall("走廊门楣",new Vector3(x,2.77f,z),new Vector3(.18f,.86f,1.4f));for(int s=-1;s<=1;s+=2)Box("金属门立框",new Vector3(x,1.17f,z+s*.72f),new Vector3(.25f,2.34f,.055f),metal,true);Box("门横框",new Vector3(x,2.35f,z),new Vector3(.25f,.065f,1.49f),metal,false);
   if(west&&z==7.2f){var leaf=Model("DoorLeaf",new Vector3(x,0,z+1.48f),90);Collider(leaf,new Vector3(0,1.15f,0),new Vector3(1.38f,2.3f,.08f));visual.doorLeaf=leaf.transform;visual.closedPosition=new Vector3(x,0,z);visual.openPosition=new Vector3(x,0,z+1.48f);visual.doorOpen=true;}
   else{var leaf=Model("DoorLeaf",new Vector3(x+(west?-.75f:.75f),0,z+.76f),0);Collider(leaf,new Vector3(0,1.15f,0),new Vector3(1.38f,2.3f,.08f));}cursor=hi;}
  if(cursor<max)CorridorSegment(x,cursor,max,west);
 }
 static void ExteriorWindowWall(float x,float min,float max,float center,string name)
 {
  float lo=center-1.3f,hi=center+1.3f;Wall(name+"前柱",new Vector3(x,1.6f,(min+lo)/2),new Vector3(.18f,3.2f,lo-min));Wall(name+"后柱",new Vector3(x,1.6f,(hi+max)/2),new Vector3(.18f,3.2f,max-hi));Wall(name+"窗台",new Vector3(x,.46f,center),new Vector3(.18f,.92f,2.6f));Wall(name+"窗楣",new Vector3(x,2.91f,center),new Vector3(.18f,.58f,2.6f));Box(name+"玻璃",new Vector3(x,1.76f,center),new Vector3(.025f,1.68f,2.6f),glass,true);
  foreach(float z in new[]{lo,center,hi})Box(name+"竖框",new Vector3(x-.035f,1.76f,z),new Vector3(.09f,1.72f,.045f),metal,false);foreach(float y in new[]{.92f,2.60f})Box(name+"横框",new Vector3(x-.035f,y,center),new Vector3(.09f,.045f,2.66f),metal,false);
  Box(name+"室外光井",new Vector3(x+.35f,1.8f,center),new Vector3(.045f,2.8f,3),Mat("Exterior concrete",new Color(.30f,.36f,.37f),0,.1f),false);for(int i=0;i<12;i++)Box(name+"百叶",new Vector3(x-.09f,1+i*.13f,center),new Vector3(.12f,.022f,2.54f),metal,false);
 }
 static void WindowLight(float z,string name)
 {
  var light=LightAt(name+"窗侧漫射光",new Vector3(9.32f,2.32f,z),new Color(.78f,.87f,1),6.0f,8.0f,LightType.Spot,true);
  light.transform.rotation=Quaternion.LookRotation(new Vector3(-4.0f,-1.0f,0));light.spotAngle=135;light.innerSpotAngle=112;light.shadowStrength=.45f;light.shadowBias=.035f;light.shadowNormalBias=.25f;
 }
 static void Corridor()
 {
  Model("CorkBoard",new Vector3(1.34f,.91f,-5.2f),-90);var board=Box("项目公告板",new Vector3(1.285f,1.76f,-5.2f),new Vector3(.85f,.39f,.015f),dark,false);board.transform.rotation=Quaternion.Euler(0,-90,0);Hotspot(board,"notice_board","项目进展公告",InteractionKind.Observe,"会议安排、委托关系和贡献记录都留在公开公告上。",Vector3.zero,new Vector3(0,-1.76f,.85f));visual.recordDisplay=WorldText("归档计数","签字前的记录\n0份证据已归档\n0次追加测试",Vector3.zero,Vector3.forward,.75f,.31f,Readout);
  chapter.noticeText=WorldText("今日会议公告","今日会议：量子相干材料项目。\n核查范围与委托关系分别留痕。",new Vector3(1.27f,1.48f,-4.55f),Vector3.left,1.3f,.35f,Ink,"今日会议：量子相干材料项目。\n核查范围、独立来源和委托关系，\n分别保留材料与后续复核入口。\n个人署名需要清楚说明责任。");
  var water=Prop("WaterDispenser",new Vector3(1.13f,0,-8.4f),-90,new Vector3(.38f,1.45f,.42f),new Vector3(0,.72f,0));Hotspot(water,"water_dispenser","饮水机与便笺",InteractionKind.Observe,"纸杯旁有人写着：会议前请确认自己的贡献记录。",new Vector3(0,.9f,.23f),new Vector3(0,0,.85f));
  Prop("WaitingBench",new Vector3(-1.10f,0,-4.9f),90,new Vector3(1.62f,.98f,.59f),new Vector3(0,.49f,0));Prop("UtilityCart",new Vector3(1.08f,0,-10.15f),-90,new Vector3(.78f,.98f,.48f),new Vector3(0,.49f,0));
  var access=Model("WallControlPanel",new Vector3(1.35f,1,5.5f),-90);Hotspot(access,"access_gate","会议准备与通行记录",InteractionKind.Observe,"评审会议的准备清单：证据、主张、限制与责任说明。",new Vector3(0,.25f,.08f),new Vector3(0,-1,.85f));
  var reader=Model("WallControlPanel",new Vector3(-1.35f,1,6),90);Hotspot(reader,"laboratory_door","实验室滑门",InteractionKind.Door,"研究人员通行；此读卡器控制实验室的物理门。",new Vector3(0,.25f,.08f),new Vector3(0,-1,.85f));
  Hotspot(observationWindow,"observation_window","观察窗旁的实验摘要",InteractionKind.Observe,"三周实验曲线与预测相合；结果一致并不自动证明推导已由本人理解。",new Vector3(.07f,0,0),new Vector3(.85f,-1.75f,0));
  var summary=Box("观察窗摘要卡",new Vector3(-1.42f,1.42f,5.1f),new Vector3(.006f,.36f,.95f),paperMat,false);
  WorldText("观察摘要","三周观测与预测相合\n适用条件 292—302 K\n推导仍待独立复核",new Vector3(-1.411f,1.56f,4.67f),Vector3.right,.86f,.28f,new Color(.008f,.012f,.014f));
  RoomPlaque("研究中心 / 材料与相干态",new Vector3(.55f,2.43f,-10.65f),Vector3.forward);
 }
 static void Laboratory()
 {
  var apparatus=Prop("LabApparatus",new Vector3(-5.5f,0,9),180,new Vector3(2.4f,1.56f,1.28f),new Vector3(0,.78f,0));var socket=Hotspot(apparatus,"experiment_bench","相干态测试装置",InteractionKind.Socket,"安装S-17，保留本轮误差和范围，随后到控制室发起测试。",new Vector3(.64f,1.14f,.57f),new Vector3(.64f,0,1.25f));socket.contactPoint=NamedOrPoint(apparatus.transform,"SensorSocket",new Vector3(.64f,1.14f,.57f));socket.focus.position=socket.contactPoint.position;var stand=socket.contactPoint.position+apparatus.transform.forward*.45f;stand.y=0;socket.standPoint.position=stand;visual.sensorInSocket=Model("SensorS17",Vector3.zero,0,socket.contactPoint);visual.sensorInSocket.SetActive(false);
  var rack=Prop("Workbench",new Vector3(-8.35f,0,8.75f),90,new Vector3(1.8f,.8f,.78f),new Vector3(0,.4f,0));var cradle=Point(rack.transform,"SensorCradle",new Vector3(.45f,.8f,.32f));visual.sensorOnRack=Model("SensorS17",Vector3.zero,0,cradle);var sensor=Hotspot(rack,"sensor_rack","S-17传感器架",InteractionKind.Sensor,"校准后锁入接口；未校准则保留误差披露。",new Vector3(.45f,.9f,.32f),new Vector3(.45f,0,.67f));sensor.inspectModel=visual.sensorOnRack.transform;sensor.contactPoint=Point(cradle,"Grip",Vector3.up*.1f);
  var sample=Prop("SampleCabinet",new Vector3(-9.12f,0,6.1f),90,new Vector3(1.2f,2.16f,.48f),new Vector3(0,1.08f,0));Hotspot(sample,"sample_cabinet","样本批次与备选样本",InteractionKind.Observe,"批次和温区均已编号；准备台留有可开合的防尘托盘。",new Vector3(0,1.05f,.3f),new Vector3(0,0,.9f));
  var recycle=Prop("ReturnContainer",new Vector3(-8.25f,0,4.6f),0,new Vector3(.4f,.43f,.34f),new Vector3(0,.215f,0));Hotspot(recycle,"recycling_bin","维护标签回收盒",InteractionKind.Recycle,"空封装仍留着S-17零点+0.02的维护记录。",new Vector3(0,.33f,0),new Vector3(.65f,0,.3f));
  var prep=Prop("OfficeDesk",new Vector3(-5.5f,0,5.65f),0,new Vector3(1.8f,.78f,.82f),new Vector3(0,.39f,0));chapter.sampleTrayClosed=Model("SampleTray",new Vector3(0,.785f,0),0,prep.transform);chapter.sampleTrayClosed.name="封闭样本托盘";chapter.sampleTrayOpen=Model("SampleTray",new Vector3(0,.785f,0),0,prep.transform);chapter.sampleTrayOpen.name="开启样本托盘";var lid=NamedOrPoint(chapter.sampleTrayOpen.transform,"TrayLid",Vector3.zero);lid.localPosition+=new Vector3(0,.18f,-.22f);lid.localRotation=Quaternion.Euler(-70,0,0);chapter.sampleTrayOpen.SetActive(false);Model("BookStack",new Vector3(.58f,.785f,.1f),0,prep.transform);
  Prop("UtilityCart",new Vector3(-2.8f,0,10.05f),0,new Vector3(.78f,.98f,.48f),new Vector3(0,.49f,0));visual.deviceDisplay=WorldText("装置状态","STANDBY\n等待供电",Vector3.zero,Vector3.forward,.4f,.25f,Readout);visual.statusLight=LightAt("仪器状态光",new Vector3(-5.5f,1.2f,8.2f),new Color(.3f,.68f,.72f),.35f,1.6f,LightType.Point,false);visual.statusLight.enabled=false;
  assistant=Npc("Assistant","assistant","研究助手陈岚",new Vector3(-3.7f,0,7.1f),245);WorldText("实验室内墙识别","L / 02\n相干材料 · 研究与复核",new Vector3(-6.85f,2.6f,10.65f),Vector3.back,2.7f,.42f,new Color(.20f,.28f,.27f));
 }
 static void Control()
 {
  var console=Prop("ControlConsole",new Vector3(-3.35f,0,2.6f),180,new Vector3(2,.85f,.8f),new Vector3(0,.425f,0));var terminal=Hotspot(console,"main_terminal","主控终端",InteractionKind.Experiment,"设定参数，运行并保存读数；本轮测试是游戏内简化模型。",new Vector3(0,1.15f,.28f),new Vector3(0,0,.73f));terminal.contactPoint=Point(console.transform,"键盘接触",new Vector3(.2f,.88f,.2f));
  var calibration=Prop("CalibrationStation",new Vector3(-8.35f,0,.2f),90,new Vector3(1.3f,1.1f,.7f),new Vector3(0,.55f,0));var calibrate=Hotspot(calibration,"calibration_station","校准台与维护记录",InteractionKind.Calibration,"参考0.00，读数+0.02，修正量应抵消零点偏差。",new Vector3(0,1,.18f),new Vector3(0,0,.9f));calibrate.inspectModel=calibration.transform;calibrate.contactPoint=NamedOrPoint(calibration.transform,"SensorCradle",new Vector3(0,1,.18f));visual.calibrationDisplay=WorldText("校准读数","REFERENCE 0.00\nREADING +0.02",Vector3.zero,Vector3.forward,.22f,.13f,Readout);
  Prop("OfficeDesk",new Vector3(-8.6f,0,-2.5f),0,new Vector3(1.8f,.78f,.82f),new Vector3(0,.39f,0));var power=Prop("PowerCabinet",new Vector3(-8.6f,.78f,-2.5f),0,new Vector3(.8f,.76f,.6f),new Vector3(0,.38f,0));var supply=Hotspot(power,"backup_power","独立备用电源",InteractionKind.Power,"接通后实验室设备和控制台同时响应。",new Vector3(.22f,.65f,.34f),new Vector3(0,-.78f,.75f));supply.contactPoint=NamedOrPoint(power.transform,"BreakerHandle",new Vector3(.22f,.65f,.34f));visual.statusLens=Box("电源状态灯",new Vector3(-8.77f,1.41f,-2.17f),new Vector3(.06f,.035f,.012f),dark,false).GetComponent<Renderer>();visual.idleMaterial=dark;visual.poweredMaterial=cyan;
  var alarm=Model("WallControlPanel",new Vector3(-9.55f,1,1.6f),90);Hotspot(alarm,"alarm_panel","维护警报面板",InteractionKind.Observe,"确认维护提醒不会抹去误差记录。",new Vector3(0,.3f,.08f),new Vector3(0,-1,.9f));chapter.alarmActive=Box("待确认琥珀灯",new Vector3(-9.43f,1.47f,1.6f),new Vector3(.025f,.035f,.13f),Mat("Chapter amber",new Color(.75f,.39f,.08f),0,.4f,new Color(.6f,.19f,.025f)),false);chapter.alarmAcknowledged=Box("已确认青色灯",chapter.alarmActive.transform.position,new Vector3(.025f,.035f,.13f),cyan,false);chapter.alarmAcknowledged.SetActive(false);
  chapter.poweredDisplays=new[]{ScreenText(console,"ConsoleLeft_Display","供电与采样","备用供电待接入"),ScreenText(console,"ConsoleRight_Display","测试状态","本轮测试记录\n等待配置")};Prop("ArchiveShelf",new Vector3(-3,0,-2.95f),0,new Vector3(1.4f,2.15f,.44f),new Vector3(0,1.08f,0));
  Prop("OfficeChair",new Vector3(-4.35f,0,1.3f),20,new Vector3(.6f,1.06f,.64f),new Vector3(0,.53f,0));Model("CorkBoard",new Vector3(-5.5f,.85f,-3.45f),0);WorldText("维护简报","本轮设备记录\nS-17 / 零点 +0.02\n校准修正 −0.02\n操作与委托留痕",new Vector3(-5.13f,1.73f,-3.39f),Vector3.forward,.74f,.56f,new Color(.82f,.80f,.68f));
 }
 static void Archive()
 {
  foreach(float z in new[]{-8.8f,-5.7f})Prop("ArchiveShelf",new Vector3(-9.12f,0,z),90,new Vector3(1.4f,2.15f,.44f),new Vector3(0,1.08f,0));foreach(float x in new[]{-7.5f,-5.8f})Prop("ArchiveShelf",new Vector3(x,0,-10.3f),0,new Vector3(1.4f,2.15f,.44f),new Vector3(0,1.08f,0));
  var table=Prop("OfficeDesk",new Vector3(-5.6f,0,-6.3f),180,new Vector3(1.8f,.78f,.82f),new Vector3(0,.39f,0));var independent=Model("BookStack",new Vector3(-.48f,.785f,.12f),0,table.transform);var rep=Hotspot(independent,"independent_replication","独立复现材料",InteractionKind.Observe,"另一套仪器和分析链复现关键现象。核对来源、日期和校验摘要后作为独立支持。",new Vector3(0,.16f,0),new Vector3(0,-.785f,.72f));rep.inspectModel=independent.transform;
  var report=Model("BookStack",new Vector3(.47f,.785f,.10f),15,table.transform);var old=Hotspot(report,"old_report","旧报告与版本痕迹",InteractionKind.Observe,"草案保留删改；理论的可靠与个人能承担的主张分别记录。",new Vector3(0,.15f,0),new Vector3(0,-.785f,.72f));old.inspectModel=report.transform;
  var logs=Prop("Workbench",new Vector3(-3.05f,0,-9.25f),0,new Vector3(1.8f,.8f,.78f),new Vector3(0,.4f,0));Hotspot(logs,"raw_logs","原始日志与操作链",InteractionKind.Observe,"日期、批次、操作者、修正和异常均保持可追溯。",new Vector3(-.2f,1.1f,0),new Vector3(-.2f,0,.85f));
  var plot=Model("CorkBoard",new Vector3(-5.8f,.95f,-3.76f),180);Hotspot(plot,"boundary_plot","适用条件与空白区",InteractionKind.Observe,"密集观测覆盖292—302 K。空白区尚未充分测试。",new Vector3(0,.6f,.06f),new Vector3(0,-.95f,.85f));WorldText("边界图注","已有观测覆盖\n292—302 K\n空白格：\n尚未充分测试",new Vector3(-6.17f,1.85f,-3.83f),Vector3.back,.74f,.48f,new Color(.82f,.80f,.68f));for(int i=0;i<13;i++)Box("边界观测点",new Vector3(-6.25f+i*.075f,1.22f+.045f*Mathf.Sin(i*.7f),-3.835f),new Vector3(.018f,.018f,.003f),cyan,false);
  Prop("OfficeChair",new Vector3(-7.05f,0,-7.4f),35,new Vector3(.6f,1.06f,.64f),new Vector3(0,.53f,0));
 }
 static void Office()
 {
  var desk=Prop("OfficeDesk",new Vector3(7.1f,0,1.75f),180,new Vector3(1.8f,.78f,.82f),new Vector3(0,.39f,0));var derivation=Hotspot(desk,"handwritten_derivation","林致远的手写推导",InteractionKind.Observe,"第87页：第三行漏写负号。局部可以修正，整体关系仍待理解。",new Vector3(.35f,.83f,.15f),new Vector3(.35f,0,.74f));visual.originalPage=Paper(desk.transform,false);visual.correctedPage=Paper(desk.transform,true);visual.correctedPage.SetActive(false);derivation.inspectModel=visual.originalPage.transform;derivation.contactPoint=Point(desk.transform,"笔尖接触",new Vector3(.35f,.787f,.30f));
  Model("TaskLamp",new Vector3(-.62f,.785f,-.15f),0,desk.transform);LightAt("林致远暖桌灯",new Vector3(7.68f,1.42f,1.87f),new Color(1,.73f,.43f),1.5f,2.1f,LightType.Point,false);
  var analysis=Prop("OfficeDesk",new Vector3(7,0,-2.6f),0,new Vector3(1.8f,.78f,.82f),new Vector3(0,.39f,0));var notes=Model("BookStack",new Vector3(-.1f,.785f,.1f),0,analysis.transform);var annotation=Hotspot(notes,"annotated_paper","400页、60页与12页批注",InteractionKind.Observe,"解释逐次压缩，问题仍是第三步为何必须这样组合。",new Vector3(0,.16f,0),new Vector3(0,-.785f,.78f));annotation.inspectModel=notes.transform;
  var comm=Prop("Workbench",new Vector3(8.98f,0,-.45f),-90,new Vector3(1.8f,.8f,.78f),new Vector3(0,.4f,0));Hotspot(comm,"communication_terminal","通讯与委托终端",InteractionKind.Observe,"系统建议、助手整理和林致远复核分别保留贡献。",new Vector3(-.2f,1.1f,.1f),new Vector3(-.2f,0,.95f));
  var shelf=Prop("ArchiveShelf",new Vector3(3.15f,0,-2.98f),0,new Vector3(1.4f,2.15f,.44f),new Vector3(0,1.08f,0));Hotspot(shelf,"bookshelf","专业书架与未解问题",InteractionKind.Observe,"旧书、个人索引、阅读记录和问题纸签并存。",new Vector3(0,1.25f,.24f),new Vector3(0,0,.85f));
  Prop("WaitingBench",new Vector3(3.15f,0,1.75f),90,new Vector3(1.62f,.98f,.59f),new Vector3(0,.49f,0));Prop("OfficeChair",new Vector3(4.7f,0,1.0f),-90,new Vector3(.6f,1.06f,.64f),new Vector3(0,.53f,0));Model("CorkBoard",new Vector3(7.1f,.95f,3.45f),180);WorldText("个人问题索引","400 → 60 → 12 页\n第三步：为什么\n必须这样组合？\n先写清核查范围",new Vector3(6.73f,1.82f,3.39f),Vector3.back,.74f,.55f,new Color(.82f,.80f,.68f));
  chapter.director=Npc("Director","director","研究负责人沈衡",new Vector3(5.15f,0,2.65f),90);chapter.officeSpawn=WorldPoint("新游戏办公室站位",new Vector3(6.7f,.02f,.48f));chapter.titleCamera=WorldPoint("标题机位",new Vector3(4.3f,1.75f,-1.6f));chapter.titleLookAt=WorldPoint("标题焦点",new Vector3(7,1,1.7f));chapter.openingCamera=WorldPoint("开场机位",new Vector3(5.5f,1.5f,.15f));chapter.openingLookAt=WorldPoint("开场焦点",new Vector3(7.05f,.99f,1.6f));
 }
 static void Meeting()
 {
  var table=Prop("ConferenceTable",new Vector3(5.9f,0,7.3f),90,new Vector3(3,.8f,1.2f),new Vector3(0,.4f,0));var signing=Hotspot(table,"signing_table","待签文件与责任说明",InteractionKind.Observe,"最后的确认发生在这张纸上。",new Vector3(.65f,.815f,.4f),new Vector3(.65f,0,.92f));var sheet=Box("会议签字纸",Vector3.zero,new Vector3(.3f,.003f,.42f),paperMat,false);sheet.transform.SetParent(table.transform);sheet.transform.localPosition=new Vector3(.65f,.806f,.36f);sheet.transform.localRotation=Quaternion.identity;signing.contactPoint=Point(table.transform,"真实签名接触点",new Vector3(.65f,.86f,.62f));signing.contactPoint.localRotation=Quaternion.Euler(0,180,0);signing.focus.position=signing.contactPoint.position;
  chapter.signatureText=WorldText("签字纸内容","待签文件\n\n签名：________________",Vector3.zero,Vector3.up,.25f,.34f,new Color(.008f,.012f,.014f),"保留意见已归档\n\n签名：________________\n\n材料保留 · 个人署名延后");chapter.signatureText.transform.SetParent(sheet.transform);chapter.signatureText.transform.localPosition=new Vector3(-.125f,.0025f,.17f);chapter.signatureText.transform.localRotation=Quaternion.Euler(90,0,0);Box("签字笔",table.transform.TransformPoint(new Vector3(.86f,.814f,.39f)),new Vector3(.009f,.009f,.14f),dark,false);
  var projection=Model("ProjectionScreen",new Vector3(5.7f,0,10.55f),180);Hotspot(projection,"draft_projection","会议草案投影",InteractionKind.Observe,"显示实际提交的主张、材料、限制与责任说明。",new Vector3(0,1.45f,.05f),new Vector3(0,0,1.35f));chapter.projectionText=WorldText("真实报告投影",ChapterFlow.ProjectionPendingText,new Vector3(4.42f,2.22f,10.51f),Vector3.back,2.56f,1.42f,new Color(.008f,.012f,.014f),ChapterFlow.ProjectionFitSample);
  var review=Prop("Workbench",new Vector3(8.95f,0,8.6f),-90,new Vector3(1.8f,.8f,.78f),new Vector3(0,.4f,0));Hotspot(review,"review_terminal","评审终端",InteractionKind.Observe,"检查提交版本，明确遗漏或超范围的主张。",new Vector3(-.2f,1.1f,.1f),new Vector3(-.2f,0,.95f));
  var roster=Prop("OfficeDesk",new Vector3(3,0,5),0,new Vector3(1.8f,.78f,.82f),new Vector3(0,.39f,0));Model("BookStack",new Vector3(0,.785f,.12f),0,roster.transform);Hotspot(roster,"participants","参会人员与贡献名单",InteractionKind.Observe,"林致远、陈岚、沈衡和许遥的工作与授权列在这里。",new Vector3(0,.95f,.12f),new Vector3(0,0,.9f));
  foreach(float z in new[]{6f,7.3f,8.6f})Prop("OfficeChair",new Vector3(4.65f,0,z),90,new Vector3(.6f,1.06f,.64f),new Vector3(0,.53f,0));Prop("OfficeChair",new Vector3(7.18f,0,8.2f),-90,new Vector3(.6f,1.06f,.64f),new Vector3(0,.53f,0));chapter.reviewer=Npc("Reviewer","reviewer","独立评审许遥",new Vector3(7.5f,0,9.6f),240);chapter.meetingCamera=WorldPoint("会议机位",new Vector3(8.2f,1.85f,8.7f));chapter.meetingLookAt=WorldPoint("会议焦点",new Vector3(6.45f,1.03f,6.70f));chapter.meetingExit=WorldPoint("会议出口",new Vector3(1.7f,0,7.2f));
 }
 static void BindRuntime()
 {
  var playerObject=new GameObject("林致远");playerObject.transform.SetParent(root);playerObject.transform.position=chapter.officeSpawn.position;var cc=playerObject.AddComponent<CharacterController>();cc.height=1.7f;cc.radius=.25f;cc.center=new Vector3(0,.86f,0);cc.stepOffset=.18f;cc.skinWidth=.035f;cc.slopeLimit=42;
  var playerModel=Model("LinZhiyuan",Vector3.zero,0,playerObject.transform);var motor=playerObject.AddComponent<PlayerMotor>();motor.visual=playerModel.transform;motor.walkSpeed=1.4f;motor.fastSpeed=3.2f;motor.animator=SetupCharacter(playerModel,"LinZhiyuan");var contact=playerModel.AddComponent<ContactAnimation>();Layer(playerObject,8);
  var vc=new GameObject("探索与对话机位");vc.transform.SetParent(root);var orbit=vc.AddComponent<OrbitCamera>();orbit.player=playerObject.transform;orbit.distance=3.05f;orbit.pivotHeight=1.42f;orbit.shoulderOffset=1.0f;orbit.pitch=orbit.defaultPitch=20;var vcam=vc.AddComponent<CinemachineCamera>();vcam.Lens.FieldOfView=52;vcam.Lens.NearClipPlane=.06f;vcam.Lens.FarClipPlane=70;
  var camObject=new GameObject("Main Camera");camObject.transform.SetParent(root);camObject.tag="MainCamera";var camera=camObject.AddComponent<Camera>();camera.nearClipPlane=.06f;camera.farClipPlane=70;camera.cullingMask=~(1<<10);camObject.AddComponent<AudioListener>();var brain=camObject.AddComponent<CinemachineBrain>();brain.DefaultBlend.Time=.35f;camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;camObject.AddComponent<LowResolutionWorld>();
  var view=LaboratoryUI.Build(root,font);chapter.workbench=ReportWorkbenchUI.Build(root,font);var audio=root.gameObject.AddComponent<RoomAudio>();audio.effects=root.gameObject.AddComponent<AudioSource>();audio.effects.playOnAwake=false;audio.ambience=root.gameObject.AddComponent<AudioSource>();audio.ambience.clip=Clip("Ventilation");audio.ambience.loop=true;audio.ambience.playOnAwake=true;audio.ambience.volume=.42f;audio.footstep=Clip("Footstep");audio.footstepSoft=Clip("FootstepSoft");audio.footstepWood=Clip("FootstepWood");audio.paper=Clip("Paper");audio.confirm=Clip("TerminalAccept");audio.equipment=Clip("Equipment");audio.door=Clip("Door");
  var session=root.gameObject.AddComponent<LabSession>();session.player=motor;session.orbit=orbit;session.outputCamera=camera;session.view=view;session.inspection=Inspection(root,view);session.visuals=visual;session.sound=audio;session.assistant=assistant;session.contact=contact;session.spawnPoint=chapter.officeSpawn.position;session.chapter=chapter;session.objects=interactions.ToArray();session.input=AssetDatabase.LoadAssetAtPath<InputActionAsset>(Base+"Input/ChapterControls.inputactions");
  var walk=assistant.gameObject.AddComponent<AssistantWalk>();walk.session=session;walk.player=playerObject.transform;walk.animator=assistant.GetComponent<Animator>();walk.waypoints=new[]{new Vector3(-3.7f,0,7.1f),new Vector3(-3.9f,0,8.2f)};if(!session.input)throw new InvalidOperationException("输入配置未导入");visual.Apply(new GameState());
 }
 static Transform Npc(string model,string id,string title,Vector3 p,float yaw){var o=Model(model,p,yaw);SetupCharacter(o,model);Layer(o,8);var cc=o.AddComponent<CharacterController>();cc.height=model=="Director"?1.75f:1.66f;cc.center=Vector3.up*(cc.height*.5f+.01f);cc.radius=.25f;cc.skinWidth=.035f;cc.stepOffset=.15f;Hotspot(o,id,title,InteractionKind.Assistant,"讨论证据、贡献与各自能够承担的责任。",new Vector3(0,1.4f,0),new Vector3(0,0,.95f));return o.transform;}
 static GameObject Prop(string n,Vector3 p,float yaw,Vector3 size,Vector3 center){var o=Model(n,p,yaw);Collider(o,center,size);return o;}
 static Transform WorldPoint(string name,Vector3 p){return Point(root,name,p);}
 static void RoomPlaque(string value,Vector3 p,Vector3 normal){var plate=Box("房间导引牌",p,new Vector3(1.05f,.29f,.018f),dark,false);plate.transform.rotation=Quaternion.LookRotation(normal);WorldText("导引文字",value,p+normal*.013f+(Quaternion.LookRotation(-normal)*Vector3.right)*(-.46f)+Vector3.up*.10f,normal,.93f,.20f,Readout);}
 static TextMesh ScreenText(GameObject owner,string node,string name,string value)
 {
  var surface=owner.GetComponentsInChildren<Renderer>().First(r=>r.name==node);Bounds b=BoundsInOwner(surface,owner.transform);var plate=Box(name+"屏面",Vector3.zero,new Vector3(b.size.x-.01f,b.size.y-.01f,.006f),dark,false);plate.transform.SetParent(owner.transform);plate.transform.localPosition=new Vector3(b.center.x,b.center.y,b.max.z+.018f);plate.transform.localRotation=Quaternion.identity;
  Vector3 p=owner.transform.TransformPoint(new Vector3(b.center.x+b.size.x*.43f,b.center.y+b.size.y*.32f,b.max.z+.024f));var t=WorldText(name,value,p,owner.transform.forward,b.size.x*.86f,b.size.y*.64f,Readout,"验证记录已归档\n后续复核保持开放");t.transform.SetParent(owner.transform,true);return t;
 }
 static Bounds BoundsInOwner(Renderer renderer,Transform owner){var b=renderer.localBounds;Bounds result=new Bounds();bool first=true;for(int i=0;i<8;i++){var p=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));p=owner.InverseTransformPoint(renderer.transform.TransformPoint(p));if(first){result=new Bounds(p,Vector3.zero);first=false;}else result.Encapsulate(p);}return result;}
 static TextMesh WorldText(string name,string value,Vector3 p,Vector3 normal,float width,float height,Color color,string sample=null)
 {
  var o=new GameObject(name);o.transform.SetParent(root);o.transform.position=p;o.transform.rotation=Mathf.Abs(Vector3.Dot(normal,Vector3.up))>.99f?Quaternion.Euler(90,0,0):Quaternion.LookRotation(-normal,Vector3.up);var t=o.AddComponent<TextMesh>();t.font=font;t.fontSize=96;t.characterSize=.05f;t.color=color;t.anchor=TextAnchor.UpperLeft;t.alignment=TextAlignment.Left;t.richText=false;t.text=sample??value;font.RequestCharactersInTexture(t.text,t.fontSize,FontStyle.Normal);var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=textMaterial;Vector3 size=r.localBounds.size;float fit=Mathf.Min(width/Mathf.Max(.0001f,size.x),height/Mathf.Max(.0001f,size.y));t.characterSize*=Mathf.Min(fit,1);t.text=value;font.RequestCharactersInTexture(value,t.fontSize,FontStyle.Normal);return t;
 }
 static GameObject Paper(Transform parent,bool corrected)
 {
  var p=Box(corrected?"已修正手稿":"原始手稿",Vector3.zero,new Vector3(.3f,.003f,.42f),paperMat,false);p.transform.SetParent(parent);p.transform.localPosition=new Vector3(.35f,.785f,.15f);p.transform.localRotation=Quaternion.identity;var t=WorldText("笔记",corrected?"第三行：−δ\n第四行：局部成立\n\n整体关系仍待理解":"第三行： δ\n第四行：？\n\n第87页，再算一次",Vector3.zero,Vector3.up,.252f,.36f,new Color(.008f,.012f,.014f));t.transform.SetParent(p.transform);t.transform.localPosition=new Vector3(-.126f,.0025f,.18f);t.transform.localRotation=Quaternion.Euler(90,0,0);return p;
 }


        static InspectionViewer Inspection(Transform parent, ChapterView view)
        {
            var obj = new GameObject("物件检查摄影台"); obj.transform.SetParent(parent);
            var viewer = obj.AddComponent<InspectionViewer>(); viewer.image = view.inspectionImage;
            viewer.pivot = Point(obj.transform, "物件原点", new Vector3(100, 100, 100));
            var camera = new GameObject("检查相机"); camera.transform.SetParent(obj.transform);
            viewer.inspectionCamera = camera.AddComponent<Camera>(); viewer.inspectionCamera.cullingMask = 1 << 10;
            viewer.inspectionCamera.clearFlags = CameraClearFlags.SolidColor; viewer.inspectionCamera.backgroundColor = new Color(.035f, .055f, .062f, 1);
            viewer.inspectionCamera.fieldOfView = 32; viewer.inspectionCamera.nearClipPlane = .02f;
            var light = LightAt("物件检查柔光", new Vector3(99, 102, 98), new Color(.9f, .94f, 1), 2.5f, 5, LightType.Point, false); light.cullingMask = 1 << 10;
            viewer.inspectionCamera.enabled = false;
            return viewer;
        }

        static Animator SetupCharacter(GameObject obj, string source)
        {
            var animator = obj.GetComponent<Animator>() ?? obj.AddComponent<Animator>();
            string path = Base + "Generated/Animation/" + source + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var clips = new Dictionary<string,AnimationClip>();
            var all = AssetDatabase.LoadAllAssetsAtPath(Base + "Art/Models/" + source + ".fbx");
            string[] needed = { "Idle", "Walk", "Inspect", "Reach", "Terminal", "Turn", "Gesture" };
            foreach (var asset in all)
            {
                var clip = asset as AnimationClip;
                if (!clip || clip.name.StartsWith("__")) continue;
                foreach (string name in needed)
                    if (clip.name.IndexOf(name,StringComparison.OrdinalIgnoreCase) >= 0) clips[name] = clip;
            }
            foreach (string name in needed)
                if (!clips.ContainsKey(name)) throw new InvalidOperationException(source + " 缺少 " + name + " 动画。未创建空控制器。");
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float); controller.AddParameter("Turn", AnimatorControllerParameterType.Float);
                var machine = controller.layers[0].stateMachine;
                BlendTree blend;
                var state = controller.CreateBlendTreeInController("Locomotion", out blend);
                blend.blendParameter = "Speed"; blend.useAutomaticThresholds = false;
                foreach (string action in new[] { "Inspect", "Reach", "Terminal", "Turn", "Gesture" }) machine.AddState(action).motion = clips[action];
                blend.AddChild(clips["Idle"], 0); blend.AddChild(clips["Walk"], 1.4f); blend.AddChild(clips["Walk"], 1.8f);
                var children = blend.children; children[2].timeScale = 1.8f / 1.4f; blend.children = children;
                if (source == "LinZhiyuan")
                {
                    if (Mathf.Abs(clips["Turn"].length - .6f) > .04f)
                        throw new InvalidOperationException("Import the revised .6 s protagonist Turn before generating its controller.");
                    LocomotionPolish.Configure(controller, clips["Idle"], clips["Walk"], clips["Turn"]);
                }
                if (source == "Assistant") AssistantLocomotionPolish.Configure(controller, clips["Idle"], clips["Walk"]);
                machine.defaultState = state;
                var layers = controller.layers; layers[0].iKPass = true; controller.layers = layers;
            }
            else
            {
                bool validLocomotion = false;
                if (controller.layers.Length > 0)
                    foreach (var child in controller.layers[0].stateMachine.states)
                        if (child.state.name == "Locomotion" && child.state.motion != null)
                        {
                            var tree = child.state.motion as BlendTree;
                            validLocomotion = tree == null || tree.children.Length >= 2;
                            if (tree != null) foreach (var motion in tree.children) validLocomotion &= motion.motion != null;
                        }
                if (!validLocomotion) throw new InvalidOperationException("现有角色控制器缺少有效 Locomotion。已保留原文件，请修复后再构建：" + path);
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            return animator;
        }

        static GameObject Model(string name, Vector3 position, float yaw, Transform parent = null)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "Art/Models/" + name + ".fbx");
            if (!source) throw new InvalidOperationException("缺失模型 " + name);
            if (Vector3.Distance(source.transform.localScale, Vector3.one) > .001f || Quaternion.Angle(source.transform.localRotation, Quaternion.identity) > .01f)
                throw new InvalidOperationException("FBX 根变换必须先规范为单位缩放和零旋转，不能抹去单位或轴向转换：" + name);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(source);
            obj.transform.SetParent(parent ? parent : root); obj.transform.localPosition = position; obj.transform.localRotation = Quaternion.Euler(0, yaw, 0); obj.transform.localScale = Vector3.one;
            return obj;
        }
        static Interactable Hotspot(GameObject obj, string id, string title, InteractionKind kind, string description, Vector3 focus, Vector3 stand)
        {
            var item = obj.AddComponent<Interactable>(); item.stableId = id; item.title = title; item.kind = kind; item.description = description;
            item.focus = Point(obj.transform, "观察位置", focus); item.contactPoint = item.focus; item.standPoint = Point(obj.transform, "操作站位", stand);
            interactions.Add(item); return item;
        }
        static Transform Point(Transform parent, string name, Vector3 local)
        { var p = new GameObject(name).transform; p.SetParent(parent); p.localPosition = local; p.localRotation = Quaternion.identity; return p; }
        static Transform NamedOrPoint(Transform parent, string name, Vector3 fallback)
        { foreach (Transform t in parent.GetComponentsInChildren<Transform>()) if (t.name == name) return t; return Point(parent, name, fallback); }
        static void Collider(GameObject obj, Vector3 center, Vector3 size)
        { var c = obj.AddComponent<BoxCollider>(); c.center = center; c.size = size; }
        static void Layer(GameObject obj, int layer)
        { foreach (Transform t in obj.GetComponentsInChildren<Transform>()) t.gameObject.layer = layer; }
        static GameObject Box(string name, Vector3 position, Vector3 size, Material material, bool collider)
        {
            GameObject obj = new GameObject(name); obj.transform.SetParent(root); obj.transform.position = position;
            var filter = obj.AddComponent<MeshFilter>(); filter.sharedMesh = ArchitecturalMesh.Get(size);
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) obj.AddComponent<BoxCollider>().size = size;
            return obj;
        }
        static Material Mat(string name, Color color, float metallic, float smooth, Color emission = default(Color))
        {
            string path = Base + "Generated/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit shader 尚未完成导入。");
            m = new Material(shader); m.name = name;
            m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0) { m.SetColor("_EmissionColor", emission); m.EnableKeyword("_EMISSION"); }
            AssetDatabase.CreateAsset(m, path); return m;
        }
        static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        }
        static Light LightAt(string name, Vector3 p, Color color, float intensity, float range, LightType type, bool shadows)
        {
            var obj = new GameObject(name); obj.transform.SetParent(root); obj.transform.position = p;
            var l = obj.AddComponent<Light>(); l.type = type; l.color = color; l.intensity = intensity; l.range = range; l.shadows = shadows ? LightShadows.Soft : LightShadows.None; l.cullingMask = ~(1 << 10); return l;
        }
        static TextMesh Sign(string name, string value, Vector3 p, Vector3 rotation, float scale, Color color)
        {
            var obj = new GameObject(name); obj.transform.SetParent(root); obj.transform.position = p; obj.transform.eulerAngles = rotation;
            var text = obj.AddComponent<TextMesh>(); text.text = value; text.font = font; text.fontSize = 64; text.characterSize = scale; text.color = color; text.anchor = TextAnchor.UpperLeft;
            obj.GetComponent<MeshRenderer>().sharedMaterial = font.material; return text;
        }
        static AudioClip Clip(string name) { return AssetDatabase.LoadAssetAtPath<AudioClip>(Base + "Common/Audio/" + name + ".wav"); }

}
}
