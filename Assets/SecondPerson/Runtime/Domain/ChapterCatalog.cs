using System;

namespace SecondPerson
{
    public static class ChapterCatalog
    {
        public static readonly EvidenceCard[] Evidence =
        {
            new EvidenceCard("observed_fit", "原始观测", "观测", "三周实验的关键峰位与预测一致。这支持已测条件下的结果，不等于林致远已理解完整推导。"),
            new EvidenceCard("independent_replication", "独立复现", "复现", "另一套仪器和分析链复现了关键现象。来源与校验摘要已核对；本轮将它作为独立支持。"),
            new EvidenceCard("derivation_gap", "第三步仍未贯通", "未知项", "400页、60页、12页解释都被保留。局部步骤能够重做，第三步为何必须这样组合仍不能独立说明。"),
            new EvidenceCard("calibration_record", "S-17校准记录", "误差", "参考输入为0.00，S-17读数为+0.02。应施加-0.02修正；该误差属于本轮仪器，不反驳原作理论。"),
            new EvidenceCard("sensor_error", "仪器误差说明", "误差", "S-17未校准时存在+0.02的系统偏差。未校准数据必须保留偏差说明，并限制用于新主张的范围。"),
            new EvidenceCard("boundary_limit", "适用条件图", "适用条件", "原有密集观测覆盖292—302 K。边界测试仍有限，不能外推到所有温度或所有晶格。"),
            new EvidenceCard("operation_trace", "操作与委托记录", "责任记录", "系统提出方案；助手整理样本；林致远核对材料并作出选择。具体操作、委托与复核分别留痕。"),
            new EvidenceCard("local_trial", "本轮追加验证", "推论", "游戏内简化模型的读数、范围、采样、偏差与操作者记录共同限定本轮可以主张的内容。")
        };

        public static readonly string[] HotspotIds =
        {
            "access_gate", "notice_board", "water_dispenser", "observation_window",
            "sample_cabinet", "experiment_bench", "sensor_rack", "recycling_bin",
            "main_terminal", "calibration_station", "alarm_panel", "backup_power",
            "independent_replication", "raw_logs", "old_report", "boundary_plot",
            "handwritten_derivation", "annotated_paper", "communication_terminal", "bookshelf",
            "draft_projection", "signing_table", "review_terminal", "participants"
        };

        public static EvidenceCard FindEvidence(string id)
        {
            foreach (EvidenceCard card in Evidence) if (card.Id == id) return card;
            return null;
        }

        public static string ModeTitle(AiMode mode)
        {
            switch (mode)
            {
                case AiMode.Delegate: return "直接答案／委托";
                case AiMode.Explain: return "解释与示范";
                case AiMode.Hint: return "仅给提示";
                default: return "独立完成";
            }
        }

        public static string ModeGuidance(AiMode mode)
        {
            switch (mode)
            {
                case AiMode.Delegate: return "建议将修正量设为−0.02。你确认后由系统执行，委托记录会保留。之后仍可亲自复核。";
                case AiMode.Explain: return "参考值为0.00，读数为+0.02。校正值 = 读数 + 修正量；要消除正偏差，修正量应为−0.02。请确认后执行。";
                case AiMode.Hint: return "看看校准记录上的参考值和读数差；修正量的方向应该抵消这段差值。";
                default: return "按自己的判断设置修正量。已取得的记录仍可查阅，独立尝试本身不代表已经掌握。";
            }
        }

        public static string ClaimTitle(ClaimScope claim)
        {
            switch (claim)
            {
                case ClaimScope.VerifiedResult: return "已有验证范围内的结果可靠，理论推导由系统提供";
                case ClaimScope.LimitedRange: return "仅签署本轮重复验证所支持的有限范围";
                case ClaimScope.UniversalTheory: return "完整理论已由本人独立证明，适用于全部条件";
                default: return "保存证据与具体保留意见，延后个人署名";
            }
        }

        public static string ResponsibilityText(string id)
        {
            switch (id)
            {
                case "verified_delegation": return "我负责核对观测、独立来源和适用范围；披露方案与推导的系统委托，不声称已独立重建全部理论。";
                case "limited_verification": return "我只为本轮追加验证的范围、操作记录和误差披露负责；范围外需补测，完整推导仍待复核。";
                case "reserve": return "我保留仍不能承担的部分并延后个人署名；保存材料和复核入口，其他团队可以继续推进。";
                case "complete_theory": return "我已独立理解和证明全部理论。";
                default: return "尚未选择责任说明。";
            }
        }

        public static string OutcomeTitle(ChapterOutcome outcome)
        {
            switch (outcome)
            {
                case ChapterOutcome.DelegatedSignature: return "委托式署名";
                case ChapterOutcome.LimitedSignature: return "有限范围的签名";
                case ChapterOutcome.Reserved: return "保留意见";
                default: return "尚未决定";
            }
        }

        public static string OutcomeText(ChapterOutcome outcome)
        {
            switch (outcome)
            {
                case ChapterOutcome.DelegatedSignature: return "论文进入提交。独立复现、助手贡献与委托说明随文保存。林致远承担验证责任，尚未贯通的第三步仍留在研究计划里。";
                case ChapterOutcome.LimitedSignature: return "项目获得阶段批准。签名旁写明测试范围和复核条件；后续资源转向边界补测，完整理论的理解仍未完成。";
                case ChapterOutcome.Reserved: return "签名线保持空白，旁边留下具体保留意见。原始材料继续开放；其他团队按自己的授权继续，项目不会无限等待林致远。";
                default: return "会议尚未结束。";
            }
        }
    }
}
