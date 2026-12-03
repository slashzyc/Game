# 第一章测试报告

> 2026-12-03 更新：下文保留较早阶段的实际记录；本轮 R01–R15 修改、最终 Windows 包和验收边界以 [REVIEW_FINAL_ACCEPTANCE.md](REVIEW_FINAL_ACCEPTANCE.md) 为准。旧记录中的“待验”或“未实现”不代表此后的最终状态。

更新依据：2026-12-03 UTC 本轮记录。状态：整章验收进行中，不能标为第一章最终完成。新版移动功能片、A/C 引擎输入路线和 C 的真实 Play 重启续读已通过；最新签字、投影与胸牌的完整游戏画面因桌面中断未验收。最新 Windows 构建和完整包检查已通过；独立程序原生输入的 R01 对照已进行：用户确认实体操作可用；同一开发诊断进程记录到 S 与 Tab 的真实输入及日志往返，而 CUA 自动化按键未进入 Unity 键盘事件流。其余输入矩阵仍有未取证项目，90 秒演示未运行。详见 [R01_INPUT_REVIEW.md](R01_INPUT_REVIEW.md)。

## 新版移动功能片

[实际影片](D:/UNITY/SecondPersonUnity/Evidence/Recordings/SecondPerson_GameView_20261203_030455_043.mp4) 长 20.03 秒、1920×1080、30fps，H.264 解码 exit 0、无解码错误，AAC 音轨存在，Recorder 正常完成配置区间。固定录制帧率不作为运行性能。

[输入记录](D:/UNITY/SecondPersonUnity/Evidence/Recordings/Input/locomotion-revised-20261203-030447-962.json) 的 failure=null。正常开场和导航后完成 W/S、A/D 短按快速换向、Shift 快走与停止。峰值常速 1.4000057 m/s、快走 1.80001247 m/s。隔离记录为 403 个专用虚拟事件、0 个外部事件，全程 focused=true，结束恢复路由。

已看全幅关键帧及 90 张连续人物裁切：站姿更直、足距收窄、对侧摆臂和停止回 Idle 改善，未见 T Pose、瞬移或瞬间 180° 翻转。原地转向仍有绕中心旋转感，没有足底锁定；脚骨候选不是鞋底接触测量。详见 [MOTION_REVIEW.md](D:/UNITY/SecondPersonUnity/Evidence/Recordings/SecondPerson_GameView_20261203_030455_043-verification/MOTION_REVIEW.md)。本片早于最终镜框、胸牌和签字调整。

## A、C 本轮路线

- [A3 031324-676](D:/UNITY/SecondPersonUnity/Evidence/Chapter/A3/A-20261203-031324-676/result.json)：95 项操作，passed_engine_virtual_input_segment、failure=null。正常新游戏、负责人、档案、报告与评审、确认及分支回顾完整到达 DelegatedSignature；报告第 8 版正式提交，结局事件一次。
- [CPrepare 031513-141](D:/UNITY/SecondPersonUnity/Evidence/Chapter/C/CPrepare-20261203-031513-141/result.json)：18 操作通过，保存未完成报告后，实际停止并重新开始 Play。
- [CFinish 031651-204](D:/UNITY/SecondPersonUnity/Evidence/Chapter/C/CFinish-20261203-031651-204/result.json)：67 操作通过。从新 Play 标题正常继续，部分报告工作区 JToken.DeepEquals 通过，再保留原始日志、提交第 4 版并达成 Reserved。

C 的 [before](D:/UNITY/SecondPersonUnity/Evidence/Chapter/C/PartialRoundTrip/before.json) 与 [after](D:/UNITY/SecondPersonUnity/Evidence/Chapter/C/PartialRoundTrip/after.json) 均为 derivation_gap→Limitations、保留意见主张、责任未选、reportRevision=0、submittedRevision=-1、6 时段/4 样本。这是实际 Play 重启后的工作区恢复证明，Windows 独立程序重启仍待测试。

这些路线使用 Unity Input System 虚拟键鼠进入原有 UI 和游戏循环，无直接剧情/位置写入或按钮回调调用，产品失焦暂停保留。它们属于引擎输入验证，OS 原生键盘另测。

## B2 历史路线与基础回归

[B2](D:/UNITY/SecondPersonUnity/Evidence/Chapter/B2/validation-summary.json) 在 2026-12-01 通过：正常新游戏经办公室手稿、拿取、校准、安装、电源、实验、档案、报告与评审，到达 LimitedSignature；123 份输入、16 图，报告第 7 版，结局一次。拖拽、点击、滚轮、过度主张拒绝、报告阻断位移有实际证据。

旧版还包含起停、顶墙停止脚步、斜向滑墙、暂停/日志阻断位移与贴墙相机恢复。历史通过不能自动覆盖最终资产和接触修改后的复测。B2 签字腕部距离阈值通过也不能证明指尖接触纸面。

## 人物、签字与投影

四名角色 Unity 脸部诊断近景的虹膜/瞳孔检查通过。证据在 Evidence/CharacterFace：DIAGNOSTIC_UnityFace_LinZhiyuan_20261203-031816-607、Assistant_20261203-031817-147、Director_20261203-031817-663、Reviewer_20261203-031818-163 的 PNG/JSON。它们是现有材质、姿态、灯光下的 512×512 临时诊断相机渲染，明确标为 DIAGNOSTIC，不冒充正常 Game View。

镜框漏蒙皮已修并验证真实骨骼蒙皮；新版胸牌离线源检查通过并已整合。最终走动、侧身、对话中的胸牌、镜框和眼睛画面仍待复测。

旧 A3 的 NE 签字镜头能看清手纸，但手指朝向人物、手停纸边，最小手腕距离约 0.1856 m，不能记为接触通过。旧世界投影因 24 行长文适配字号而不可读；报告和评审 UI 中文清楚。见 [实际视觉审查](D:/UNITY/SecondPersonUnity/Evidence/Chapter/A3/A-20261203-031324-676/VISUAL_REVIEW.md)。

签字专用腕目标、掌向与脊柱前倾已修改代码及 Scene/Prefab，拿取保持原配置。投影改为真实主张、支持/限制卡数和责任说明的七行摘要；完整报告 UI 保留。[投影迁移](D:/UNITY/SecondPersonUnity/Evidence/ProjectionRevision/20261203-032745-357/projection-migration.json) 已保存 Scene/Prefab，characterSize 从 .00425635 到 .0145932。以上改动尚待完整游戏画面复测。

## 最新中断与待项

[032806-648 失败记录](D:/UNITY/SecondPersonUnity/Evidence/Chapter/A3/A-20261203-032806-648/result.json)：共 7 操作，导航预期 Explore、实际 Pause，focused=false；同时桌面 GetCursorPos 拒绝访问。未到新签字/投影检查，不能称修复通过。主任务已停 Play 并请求桌面恢复。

- [ ] 新签字指尖/纸面、桌面穿插与单次提交复测。
- [ ] 新七行投影在正常低清画面的可读性。
- [ ] 新胸牌、镜框、四人眼睛在走动与对话镜头中的最终画面。
- [ ] 90 秒连续演示；准备脚本已完成，本次未运行。
- [x] Windows 最新构建及完整包检查通过；独立启动与操作另列待项。
- [ ] 独立启动，OS 原生 WASD/Shift/E/Tab/Esc，保存、退出、重开续读。
- [ ] 最新独立构建性能、六区最终图和视觉评分。
- [x] 已恢复本轮入口 main/backup 存档，两个 SHA-256 与交接前一致。

## Windows 构建

[最新 BuildReport](D:/UNITY/SecondPersonUnity/Evidence/Chapter/windows-build.json) 于 03:33:18Z 完成：Succeeded、0 errors、0 warnings，238753119 bytes。完整包检查 passed=true、issues=[]，PackageWindows 完成；[SecondPerson.exe](D:/UNITY/SecondPersonUnity/Builds/Windows/SecondPerson.exe) 为 667136 bytes。[包检查记录](D:/UNITY/SecondPersonUnity/Evidence/Chapter/windows-package-check.json) 包含关键运行文件及 SHA-256。构建和结构检查通过，不代表独立启动、原生键盘或性能通过。

首构建曾出现 1 条临时 URP 缓存对象 destroyed 错误，已在 ChapterDelivery.BuildWindows 通过 CoreBuildData.instance.Dispose 清理缓存，重采集恢复后的项目资产再构建成功。首轮报告保留为 Evidence/Chapter/windows-build-first-with-error.json；后续 console since75 无新 error，groundTruth=0。
## 结构、逻辑与性能证据范围

此前结构审计包含六区、24 基础热点及门/NPC 额外交互，无缺失脚本、重复 ID 或绑定；1425 Renderer、213 材质无占位/缺失/不支持 shader，56 TMP 文本使用中文字体，27 FBX、78 实例贴图引用存在。本轮再次运行领域测试 26 项/328 断言、工作区序列化 13 项、保存路径 18 项，全部通过。这些记录不替代最终画面。

旧 Evidence/frame-times-20261201-205450.json：1920×1080、renderScale=.5、RTX4060 Laptop/i9-14900HX、vSync1，60.005 秒平均 58.528fps，P99 18.246ms。它早于最终修订，且不是 Windows 玩家构建性能。

## 用户存档保护与恢复

本轮优先恢复 [ReopenedSession/20261203-024327](D:/UNITY/SecondPersonUnity/Evidence/Chapter/ReopenedSession/20261203-024327/checkpoint-manifest.json)，保留用户近期试玩进度。main/backup 均为办公室探索、开场完成、未结局，已补负号并记录助手贡献；main 另已看批注论文。

| 文件 | SHA-256 |
|---|---|
| chapter1-checkpoint.json | 6D348C08D6245D3D23A399153D5AEBCCC91A59DEF0AAB336D26EED29973822C6 |
| chapter1-checkpoint.json.backup | 4688827AF654B251A09058B8F28752EE2524772AFB73225DD6A19798C4FCD1F4 |

主任务在停止 Play 和独立测试程序后恢复两文件到 D:/UNITY/SecondPersonUnity/UserData/Saves，并核对 SHA-256。主任务已完成恢复；记录见 Evidence/Chapter/latest-user-checkpoint-restored.json。旧 Evidence/Chapter/OriginalCheckpoint 永久保留为历史回退，不覆盖，也不作为本轮默认恢复源。全部证据、工具、备份与构建继续保存在 D:/UNITY。
