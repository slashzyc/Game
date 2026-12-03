using System;
using System.Text;
using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    public sealed partial class LabSession
    {
        bool checkpointRecoveryVisible;
        Action checkpointRecoveryBack;

        // Called by Load before changing the current model, camera or workspace.
        Checkpoint ReadCheckpointOrOfferRecovery()
        {
            CheckpointReadResult found = CheckpointStore.ReadWithRecoveryInfo();
            if (found.Primary.IsValid) return found.Primary.Data;
            checkpointRecoveryBack = Phase == InputPhase.Title ? (Action)StartMenu : Pause;
            ShowCheckpointRecovery(found, null);
            return null;
        }

        void ShowCheckpointRecovery(CheckpointReadResult found, string error)
        {
            checkpointRecoveryVisible = true;
            CancelContact();
            inspection.Close();
            SetPhase(InputPhase.Pause);
            ignoreUiShortcutsUntilFrame = Time.frameCount + 1;
            if (found.Primary.IsValid)
            {
                view.Present("检查点恢复", "检查点已更新", "确认期间出现了新的有效检查点。可以读取当前记录，或保留当前游戏状态。" + (string.IsNullOrEmpty(error) ? "" : "\n\n" + error));
                view.Option("读取当前检查点", delegate { checkpointRecoveryVisible = false; Load(); }, style: ChoiceStyle.Primary);
            }
            else if (found.CanRecover)
            {
                Checkpoint backup = found.Backup.Data;
                var description = new StringBuilder();
                description.Append("当前检查点无法读取。可选择下面这份已校验的备份：\n\n");
                description.Append("记录时间：").Append(found.Backup.SavedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")).Append("（本机时间）\n");
                description.Append("章节：第一章 · 签字").Append(backup.FileVersion == 1 ? "（早期实验室记录）" : "").Append("\n");
                description.Append("位置：").Append(CheckpointRoomName(backup.State.SafeRoom)).Append("\n");
                description.Append("进度：").Append(CheckpointProgressName(backup)).Append(" · ").Append(backup.State.TimeSlots).Append(" 研究时段 · ").Append(backup.State.Samples).Append(" 样本\n");
                if (backup.Workspace != null)
                    description.Append("报告工作区：").Append(backup.Workspace.Placements.Count).Append(" 张已摆放证据\n");
                description.Append(found.Primary.Exists ? "\n确认后从这份记录继续，原检查点会另存保留。" : "\n确认后从这份记录继续，备份仍会保留。");
                if (!string.IsNullOrEmpty(error)) description.Append("\n\n").Append(error);
                view.Present("检查点恢复", "找到一份可用备份", description.ToString());
                view.Option("从备份恢复", delegate
                {
                    try
                    {
                        CheckpointStore.RecoverBackup(found);
                        checkpointRecoveryVisible = false;
                        Load();

                    }
                    catch (Exception e)
                    {
                        ShowCheckpointRecovery(CheckpointStore.ReadWithRecoveryInfo(), e.Message);
                    }
                }, style: ChoiceStyle.Primary);
            }
            else
            {
                string message = "当前检查点和备份都未通过校验。现有文件已保留。\n\n" +
                    "当前记录：" + found.Primary.Error + "\n备份记录：" + found.Backup.Error;
                if (!string.IsNullOrEmpty(error)) message += "\n\n" + error;
                view.Present("检查点恢复", "暂时无法恢复这份记录", message);
            }
            view.Option("保留现状，返回", LeaveCheckpointRecovery, style: ChoiceStyle.Back);
        }

        void LeaveCheckpointRecovery()
        {
            checkpointRecoveryVisible = false;
            Action back = checkpointRecoveryBack;
            checkpointRecoveryBack = null;
            if (back != null) back(); else StartMenu();
        }

        // Run before the normal pause shortcut: Esc cancels recovery, never resumes an un-loaded game.
        bool HandleCheckpointRecoveryInput()
        {
            if (!checkpointRecoveryVisible) return false;
            if (Time.frameCount > ignoreUiShortcutsUntilFrame && pause.WasPressedThisFrame()) LeaveCheckpointRecovery();
            if (player && orbit) player.Tick(Vector2.zero, orbit.yaw, false, false);
            return true;
        }

        static string CheckpointProgressName(Checkpoint checkpoint)
        {
            switch (checkpoint.State.Outcome)
            {
                case ChapterOutcome.DelegatedSignature: return "已作委托式署名";
                case ChapterOutcome.LimitedSignature: return "已作有限范围签名";
                case ChapterOutcome.Reserved: return "已保留意见，延后署名";
                default: return checkpoint.OpeningComplete ? "调查中" : "开场未结束";
            }
        }

        static string CheckpointRoomName(string room)
        {
            switch (room)
            {
                case "office": return "林致远办公室";
                case "corridor": return "中央走廊";
                case "laboratory": return "实验室";
                case "control": return "控制室";
                case "archive": return "档案室";
                case "meeting": return "会议室";
                default: return "研究中心";
            }
        }
    }
}