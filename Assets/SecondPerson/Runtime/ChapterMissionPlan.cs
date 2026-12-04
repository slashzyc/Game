using System;
namespace SecondPerson.UnityRuntime
{
    public sealed class MissionStep
    {
        public int Index, Total = 13;
        public string Title, Instruction, Destination, TargetId;
        public bool Complete;
        public MissionStep(int index, string title, string instruction, string destination, string target)
        { Index=index;Title=title;Instruction=instruction;Destination=destination;TargetId=target; }
    }

    // Derived from committed facts, so a cancelled operation cannot advance the order.
    public static class ChapterMissionPlan
    {
        public static MissionStep Resolve(ChapterModel model)
        {
            GameState s=model.State;
            bool modern=model.HasEvent("field:sequence");
            if(s.Outcome!=ChapterOutcome.None)return new MissionStep(13,"记录已归档","在日志中回看本次行动。","会议室",null){Complete=true};
            // Older checkpoints did not record physical-task acknowledgements. Honor their actual progress.
            bool lateLegacy=!modern&&(s.ReportRevision>0||s.RawLogsPreserved);
            bool labLegacy=!modern&&(s.Experiments.Count>0||s.SensorLocation!=SensorPosition.Rack||s.Calibrated||s.PowerOn);
            if(!lateLegacy&&!labLegacy&&!(s.MinusSignCorrected||(!modern&&s.Examined.Contains("handwritten_derivation"))))
                return new MissionStep(1,"复核手稿第三行","靠近桌面，按 E；把负号拖回第三行的空位。","办公室","handwritten_derivation");
            if(!lateLegacy&&!labLegacy&&!(modern?model.HasEvent("field:briefing"):s.AssistantCredited))
                return new MissionStep(2,"领取复验工作单","沿走廊进入实验室，与陈岚确认分工。","实验室","assistant");
            bool noResources=s.TimeSlots<1||s.Samples<1;
            if(!lateLegacy&&s.Experiments.Count==0&&!noResources)
            {
                if(s.SensorLocation==SensorPosition.Rack)return new MissionStep(3,"取出 S-17","打开固定卡扣，再握住传感器把它取出。","实验室","sensor_rack");
                if(!s.Calibrated&&!s.ErrorDisclosed)return new MissionStep(4,"把参考读数调到零","控制室校准台：转动修正旋钮，读数归零后保持 E。","控制室","calibration_station");
                if(!s.PowerOn)return new MissionStep(5,"接入装置电源","依次接通隔离开关、稳压器和主回路。","控制室","backup_power");
                if(s.SensorLocation!=SensorPosition.Installed)return new MissionStep(6,"安装并锁紧 S-17","把传感器沿导轨拖入接口，再压紧锁扣。","实验室","experiment_bench");
                return new MissionStep(7,"采集一组实际读数","选择范围与采样；调到目标温度并保持采样。","实验室","experiment_bench");
            }
            if(!s.RawLogsPreserved)return new MissionStep(8,"保留原始材料",noResources?"实验资源不足。前往档案室取出原始介质，保留后续复核入口。":"前往档案室，把原始数据介质移入只读保存槽。","档案室","raw_logs");
            if(!model.HasEvidence("independent_replication"))return new MissionStep(9,"核对独立来源","把来源卡与另一套仪器的编号配对。","档案室","independent_replication");
            if(!model.HasEvidence("boundary_limit")||(modern&&!model.HasEvent("field:boundary")))return new MissionStep(10,"标出已验证温区","拖动范围框，对齐有实测点的 292—302 K 区间。","档案室","boundary_plot");
            if(s.ReportRevision==0||s.SubmittedReportRevision!=s.ReportRevision)return new MissionStep(11,"整理并提交报告","前往会议投影终端，放入证据并选定主张和责任。","会议室","draft_projection");
            if(modern&&!model.HasEvent("field:review:"+s.ReportRevision))return new MissionStep(12,"完成提交前质询","在评审终端核对当前版本与主张范围。","会议室","review_terminal");
            return new MissionStep(13,"作出最后决定","到签字台核对报告，选择署名或归档保留意见。","会议室","signing_table");
        }
        public static int HotspotOrder(string id, GameState state)
        {
            switch(id)
            {
                case "handwritten_derivation":return 1;
                case "assistant":return 2;
                case "sensor_rack":return 3;
                case "calibration_station":return 4;
                case "backup_power":return 5;
                case "experiment_bench":return state.SensorLocation==SensorPosition.Installed?7:6;
                case "raw_logs":return 8;
                case "independent_replication":return 9;
                case "boundary_plot":return 10;
                case "draft_projection":return 11;
                case "review_terminal":return 12;
                case "signing_table":return 13;
                default:return 0;
            }
        }
    }
}
