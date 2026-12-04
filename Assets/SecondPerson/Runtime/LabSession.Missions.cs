using System;
using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    public sealed partial class LabSession
    {
        FirstPersonTask fieldTask;
        bool fieldView;
        string fieldTitle;
        public MissionStep CurrentMission { get { return Model==null?null:ChapterMissionPlan.Resolve(Model); } }
        public bool TaskOn { get { return fieldTask&&fieldTask.Active; } }

        Interactable MissionObject(string id)
        {
            foreach(var item in objects)if(item&&item.stableId==id)return item;
            return null;
        }
        void UpdateMissionGuidance()
        {
            if(!chapter)return;
            MissionStep mission=CurrentMission;
            Interactable target=mission.Complete?null:MissionObject(mission.TargetId);
            string destination = mission.Destination;
            Vector3 guidance = target ? MissionWaypoint(target, ref destination) : Vector3.zero;
            view.SetMission(mission.Index,mission.Total,mission.Title,mission.Instruction,destination,
                guidance,player.transform,outputCamera,target!=null);
            if(TaskOn)view.SetTaskAction(fieldTitle,fieldTask.Instruction,fieldTask.Progress,true);
        }
        Vector3 MissionWaypoint(Interactable target, ref string destination)
        {
            ChapterRoomRegion current=chapter.RoomAt(player.transform.position+Vector3.up*.1f);
            ChapterRoomRegion goal=chapter.RoomAt(target.Focus);
            ChapterRoomRegion corridor=null;
            foreach(var room in chapter.rooms)if(room!=null&&room.id=="corridor"){corridor=room;break;}
            if(current==null||goal==null||corridor==null||current.id==goal.id)return target.Focus;
            float centerX=corridor.bounds.center.x;
            if(current.id!="corridor")
            {
                float side=Mathf.Sign(current.bounds.center.x-centerX);
                destination="先回中央走廊 · 前往"+destination;
                return new Vector3(centerX+side*(corridor.bounds.extents.x-.5f),1.15f,current.bounds.center.z);
            }
            float doorZ=goal.bounds.center.z;
            if(Mathf.Abs(player.transform.position.z-doorZ)>.65f)
            {
                destination="沿中央走廊前往"+destination;
                return new Vector3(centerX,1.15f,doorZ);
            }
            float goalSide=Mathf.Sign(goal.bounds.center.x-centerX);
            destination="穿过门口 · "+destination;
            return new Vector3(centerX+goalSide*(corridor.bounds.extents.x+.65f),1.15f,doorZ);
        }
        bool TryOpenMissionInteraction(Interactable item)
        {
            if(!chapter||Model.State.Outcome!=ChapterOutcome.None)return false;
            MissionStep mission=CurrentMission;
            int order=ChapterMissionPlan.HotspotOrder(item.stableId,Model.State);
            if(order>mission.Index)
            {
                view.Notify("先完成当前行动："+mission.Title+"。前往"+mission.Destination+"。");
                return true;
            }
            switch(item.stableId)
            {
                case "handwritten_derivation":
                    if(Model.State.MinusSignCorrected)return false;
                    StartFieldTask(item,FieldTaskKind.Manuscript,"复核手稿","把遗漏的负号放回原位。这里只修正局部符号。",
                        delegate { Model.Inspect(item.stableId); return Model.CorrectMinusSign(); });return true;
                case "sensor_rack":
                    if(Model.State.SensorLocation!=SensorPosition.Rack)return false;
                    StartFieldTask(item,FieldTaskKind.TakeSensor,"取出 S-17","打开卡扣后握持取出。操作完成后传感器才进入随身物品。",Model.TakeSensor);return true;
                case "calibration_station":
                    if(Model.State.Calibrated||Model.State.ErrorDisclosed)return false;
                    StartCalibrationTask(item);return true;
                case "backup_power":
                    if(Model.State.PowerOn)return false;
                    StartFieldTask(item,FieldTaskKind.Power,"接入实验电源","确认隔离、稳压，再接通主回路。",Model.EnablePower);return true;
                case "experiment_bench":
                    if(Model.State.SensorLocation==SensorPosition.Carried)
                    {StartFieldTask(item,FieldTaskKind.InstallSensor,"安装 S-17","把传感器沿导轨推入接口；锁紧后才能采样。",Model.InstallSensor);return true;}
                    if(Model.State.SensorLocation==SensorPosition.Installed){Experiment();return true;}return false;
                case "raw_logs":
                    if(Model.State.RawLogsPreserved)return false;
                    StartFieldTask(item,FieldTaskKind.Archive,"提取原始材料","保存原始字节与来源；校准后的新读数不能覆盖旧记录。",
                        delegate {Model.Inspect(item.stableId);return Model.PreserveRawLogs();});return true;
                case "independent_replication":
                    if(Model.HasEvidence("independent_replication"))return false;
                    StartFieldTask(item,FieldTaskKind.Source,"核对独立来源","对照原始记录上的仪器编号 B-04；它与本轮 S-17 记录分开保存。",
                        delegate{return Model.Inspect(item.stableId);});return true;
                case "boundary_plot":
                    if(Model.HasEvent("field:boundary"))return false;
                    StartFieldTask(item,FieldTaskKind.Boundary,"标记实测区间","来源档案覆盖 292—302 K。灰色区域仍需要新的验证。",
                        delegate{Model.Inspect(item.stableId);return Model.RecordFieldOperation("boundary");});return true;
                case "review_terminal":
                    if(Model.State.ReportRevision>0&&Model.State.SubmittedReportRevision==Model.State.ReportRevision&&!Model.HasEvent("field:review:"+Model.State.ReportRevision))
                    {StartReportReviewTask(item);return true;}return false;
            }
            return false;
        }
        bool CanBeginOperationReview(string operationId)
        {
            if(Model.HasEvent("review:"+operationId))
            {view.Notify("这项复核已记入掌握记录，无需再次操作，也不会重复扣费。");return false;}
            if(Model.State.TimeSlots<1)
            {view.Notify("复核需要 1 个研究时段。当前时段不足；已有材料和结局资格保持不变。");return false;}
            return true;
        }
        void StartCalibrationTask(Interactable item, bool review=false)
        {
            if(review&&!CanBeginOperationReview("calibration"))return;
            if(!item){view.Notify("请前往控制室的校准台。");return;}
            if(!review&&!Model.State.Calibrated&&Model.State.TimeSlots<1)
            {
                if(!item.AvailableFrom(player.transform,outputCamera.transform))
                {view.Notify("请回到校准台前，靠近并看向操作部件。");return;}
                inspection.Close();SetPhase(InputPhase.Experiment);
                view.Present("S-17 / 校准资源", "校准需要 1 个研究时段",
                    "当前剩余 "+Model.State.TimeSlots+" 个研究时段。可免费核对并记录 +0.02 偏差，再保留原始材料、整理报告。\n\n"
                    +(Model.State.ErrorDisclosed?"偏差已经披露；再次核对不会收费，未校准记录继续保留。":"偏差尚未披露。下面的免费入口会把已知偏差写入记录；说明偏差不等于完成校准。"));
                view.Option("记录 +0.02 偏差（免费）", delegate
                {
                    ActionResult inspected=Model.Inspect("calibration_station");
                    ActionResult disclosed=Model.DiscloseError();Result(disclosed);
                    if(disclosed.Success&&!disclosed.Changed&&inspected.Success&&inspected.Changed)Save(false);
                });
                view.Option("返回调查", Resume, style:ChoiceStyle.Back);
                return;
            }
            StartFieldTask(item,FieldTaskKind.Calibration,review?"复核参考零点":"校准参考零点",
                review?"用已知参考值复核修正关系。成功后使用 1 个研究时段。":"仪表存在 +0.02 偏差。成功校准使用 1 个研究时段；取消不收费。",
                delegate{Model.Inspect("calibration_station");return review?Model.ReviewOperation("calibration",1):Model.Calibrate(Model.State.Collaboration,-2);},
                review?null:(Func<ActionResult>)delegate{Model.Inspect("calibration_station");return Model.DiscloseError();});
        }
        void StartMeasurementTask(TestRange selectedRange,SamplingPlan selectedSampling,AiMode mode,string request,bool review=false)
        {
            if(review&&!CanBeginOperationReview("experiment"))return;
            Interactable bench=MissionObject("experiment_bench");
            if(!review&&(Model.State.SensorLocation!=SensorPosition.Installed||!Model.State.PowerOn))
            {view.Notify("先安装传感器并接通电源。");return;}
            if(!review&&(Model.State.TimeSlots<ChapterModel.ExperimentTimeCost(selectedRange,selectedSampling)||Model.State.Samples<ChapterModel.ExperimentSampleCost(selectedRange,selectedSampling)))
            {view.Notify("当前资源不足。可选择单次或较小范围，或前往档案室保留原始材料。");return;}
            StartFieldTask(bench,FieldTaskKind.Sample,review?"复核采样范围":"采集实际读数",
                (selectedRange==TestRange.Core?"核心区间 292—302 K":"扩展区间 286—308 K")+"  /  "+(selectedSampling==SamplingPlan.Repeated?"3 次扫描":"单次扫描")
                    +(review?"。成功复核使用 1 个时段，不消耗样本；取消不收费。":"。完成整组后提交记录，取消不消耗资源。"),
                delegate{return review?Model.ReviewOperation("experiment",1):Model.RunExperiment(selectedRange,selectedSampling,mode,request);},null,
                selectedSampling==SamplingPlan.Repeated?3:1,selectedRange==TestRange.Extended);
        }
        string FieldResponsibilityLabel()
        {
            switch(Model.State.Draft.Responsibility)
            {
                case "verified_delegation":return "实证核查 · 委托关系已披露";
                case "limited_verification":return "仅对本轮实测范围承担责任";
                case "reserve":return "原始材料保留 · 个人署名延后";
                default:return "请核对报告中的责任说明";
            }
        }
        void StartReportReviewTask(Interactable item)
        {
            if(Model.State.ReportRevision<=0||Model.State.SubmittedReportRevision!=Model.State.ReportRevision||!Model.ValidateReport().Valid)
            {view.Notify("先在投影终端提交当前有效报告。");return;}
            StartFieldTask(item,FieldTaskKind.Review,"核对提交版 r"+Model.State.ReportRevision,
                ChapterCatalog.ClaimTitle(Model.State.Draft.Claim)+"  /  "+FieldResponsibilityLabel(),
                delegate{return Model.RecordFieldOperation("review");});
        }
        void AcceptFieldBriefing()
        {
            if(CurrentMission.Index<2){view.Notify("先在办公室复核手稿第三行。");return;}
            Model.CreditAssistant();ActionResult result=Model.RecordFieldOperation("briefing");ApplyWorld();
            if(result.Success&&result.Changed)Save(false);
            Resume();view.Notify("工作单已领取。先到实验室储存架取出 S-17。");
        }
        void StartFieldTask(Interactable item,FieldTaskKind kind,string title,string context,Func<ActionResult> commit,
            Func<ActionResult> alternate=null,int scans=1,bool extended=false,Action afterSuccess=null)
        {
            if(TaskOn)return;
            if(!item||!item.AvailableFrom(player.transform,outputCamera.transform))
            {view.Notify("请回到"+(item?item.title:"操作台")+"前，靠近并看向操作部件。");return;}
            CancelContact();inspection.Close();view.Hide();SetPhase(InputPhase.Action);
            player.Tick(Vector2.zero,orbit.yaw,false,false);
            Vector3 lookAt=item.contactPoint?item.contactPoint.position:item.Focus;
            bool desk=kind==FieldTaskKind.Manuscript||kind==FieldTaskKind.Signature||kind==FieldTaskKind.InstallSensor;
            Vector3 eye=player.transform.position+Vector3.up*(desk?1.43f:1.57f);
            orbit.BeginTaskView(eye,lookAt);fieldView=true;fieldTitle=title;
            if(!fieldTask)fieldTask=gameObject.AddComponent<FirstPersonTask>();
            fieldTask.Begin(kind,view.heading.font,largeText,scans,extended,title,context,
                delegate{CompleteFieldTask(commit,afterSuccess);},Resume,
                alternate==null?null:(Action)delegate{CompleteFieldTask(alternate,afterSuccess);});
            view.SetPrompt("");view.SetTaskAction(title,fieldTask.Instruction,0,true);
        }
        void CompleteFieldTask(Func<ActionResult> commit,Action afterSuccess)
        {
            // FirstPersonTask latches before invoking us. Repeated pointer events cannot reach this commit again.
            ActionResult result=commit();ApplyWorld();
            if(result.Success&&result.Changed){Save(false);sound.Play(sound.equipment);}
            if(result.Success&&afterSuccess!=null){CancelFieldTask();afterSuccess();}
            else Resume();
            view.Notify(result.Message);
        }
        bool CancelFieldTask()
        {
            bool hadView=fieldView;
            if(fieldTask)fieldTask.Close();
            if(fieldView&&orbit)orbit.EndTaskView();fieldView=false;
            if(view)view.SetTaskAction("","",0,false);
            return hadView;
        }
    }
}
