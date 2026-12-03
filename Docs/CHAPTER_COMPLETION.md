# 第一章整合与验收进度

状态更新：2026-12-03 UTC。新版移动功能片、A/C 正常输入路线、C 的真实 Play 重启恢复及最新 Windows 构建已通过；历史 B2 已达成第三种结果。最新画面、独立程序原生键盘和 90 秒演示尚未完成，当前不能标为第一章最终完成。全部项目、工具、源资产、备份和证据继续放在 D:/UNITY。

## 已明确通过

| 检查 | 证据与范围 |
|---|---|
| 新版主角移动 | 20.03 秒、1920×1080、30fps 影片解码无错；W/S、短 A/D 换向、Shift、停止完成。站姿、足距和摆臂改善，尚无足底锁定。 |
| A 委托式署名 | Evidence/Chapter/A3/A-20261203-031324-676/result.json：95 操作，正常新游戏至分支回顾；报告第 8 版，结局一次。 |
| B 有限范围署名 | 历史 Evidence/Chapter/B2/validation-summary.json：123 输入记录、16 图，包含拿取、校准、安装、电源、实验、报告和评审；早于最终修订。 |
| C 保留意见 | CPrepare 031513-141 的 18 操作、CFinish 031651-204 的 67 操作通过。真实停/启 Play 后从标题继续，部分报告工作区 DeepEquals 通过；最终第 4 版、Reserved。 |
| 报告工作台 | 实际点击/拖拽/滚轮、过度主张拒绝、提交、评审完整主张、部分工作区重启恢复通过，中文清楚。 |
| 四人眼部 | Unity 031816—031818 临时诊断相机中虹膜/瞳孔通过；明确标为 DIAGNOSTIC，不冒充正常 Game View。 |
| 镜框与胸牌源 | 镜框真实蒙皮问题已修，新版胸牌离线源检查通过；正常游戏最终观感待复测。 |
| Windows 构建 | 03:33:18Z Succeeded，0 errors / 0 warnings，238753119 bytes，完整包检查与 PackageWindows 完成；SecondPerson.exe 为 667136 bytes。尚未独立原生输入验收。 |

路线使用 Unity Input System 事件进入原有 UI 与游戏循环，无直接剧情/位置写入或按钮回调调用；产品失焦暂停保留。它们不是 Windows OS 原生按键证明。具体指标与文件链接见 [TEST_REPORT.md](TEST_REPORT.md)。

## 已实施但尚待最终画面复测

旧 A3 的新机位暴露出签字手指反向、手停在纸边，腕部阈值通过不足以证明纸面接触。签字专用腕目标、掌向与脊柱前倾已改代码及 Scene/Prefab，仍需复拍指尖、纸面、桌面与单次提交。

旧世界投影按 24 行长文适配字号，实际低清画面不可读。现改为七行真实摘要并局部保存 Scene/Prefab，字号约为旧版 3.43 倍；报告工作台及评审保留完整报告和原有完整主张断言。新投影正常画面仍待复测。

最新签字、投影、胸牌整合后的 A 复跑 A-20261203-032806-648 在早期导航因 focused=false 进入 Pause，7 操作后失败；同时桌面 GetCursorPos 拒绝访问。它尚未到达新验收点，不能记为修复通过。旧 A/C 成功保留为各自版本的证据。

首轮 Windows 构建曾出现 1 条临时 URP 缓存对象 destroyed 错误，已在构建入口清理并重采集当前管线资产后重构成功；旧报告保留为 windows-build-first-with-error.json，最新成功报告为 Evidence/Chapter/windows-build.json、windows-package-check.json。

## 待完成的硬验证

- [ ] 桌面恢复后，最终资产的正常移动、负责人近景、新签字和投影可读性复测。
- [ ] 新胸牌贴衣、镜框随头、四人眼睛在正常走动/对话镜头中的检查。
- [ ] 90 秒连续演示。正常新游戏准备和一次录制焦点恢复脚本已备，尚未运行。
- [ ] 独立 Windows 程序启动、OS 原生 WASD/Shift/E/Tab/Esc 和菜单不穿透。
- [ ] 独立程序保存、退出、重开续读。
- [ ] 最新构建真实帧时间、硬件记录、六区最终图与视觉评分。
- [x] 已恢复用户本轮入口 main/backup 存档并核对 SHA-256。

## 设计与版本方向

真实比例的研究机构、设备和人物，保留积累纸张、线缆、磨损及生活痕迹；低分辨率世界渲染表达现实空间，UI 保持原生尺寸。默认三维 renderScale=.5、Point 上采样，另有 .75 与 1.0 档。深墨蓝、冷灰、低饱和青、暖纸和木色构成统一色调，照明来自窗、顶灯、桌灯与设备。

移动采用 CharacterController、加减速、制动转身及实际速度反馈动画/脚步，参考人的节奏，不声明完整肌肉骨骼仿真。参见 [MOVEMENT_AND_VISUAL_DIRECTION.md](MOVEMENT_AND_VISUAL_DIRECTION.md)。保持 Unity 6000.3.29f1 / URP17.3 / Input System1.20.1，不更换 Editor；沿用 craft-game-floors、create-ui、unity-cli 与既有艺术/照明/声音参考，按用户要求使用写实 FBX 人形。

## 恢复与回退

本轮默认恢复源为 [ReopenedSession/20261203-024327](D:/UNITY/SecondPersonUnity/Evidence/Chapter/ReopenedSession/20261203-024327/checkpoint-manifest.json)，保护用户最近试玩的办公室探索进度。测试收尾、停止 Play/独立程序后由主任务恢复其 main 和 backup 到 UserData/Saves，并按 TEST_REPORT 的 SHA-256 核对。主任务已完成恢复；记录见 Evidence/Chapter/latest-user-checkpoint-restored.json。

旧 Evidence/Chapter/OriginalCheckpoint 永久保留、绝不覆盖；它是历史回退，不是本轮默认恢复源。D:/UNITY/Backups/chapter-integration-20261201 与后续 D 盘迁移前备份保留。Unity 可能清理 project/Temp，不能把它作为持久备份。
