# 步行与低清写实的实现依据

> 2026-12-03 更新：下文保留较早阶段的实际记录；本轮 R01–R15 修改、最终 Windows 包和验收边界以 [REVIEW_FINAL_ACCEPTANCE.md](REVIEW_FINAL_ACCEPTANCE.md) 为准。旧记录中的“待验”或“未实现”不代表此后的最终状态。

本轮状态（2026-12-03 UTC）：新版主角移动的 20.03 秒实际功能片已通过并逐帧检查；A/C 引擎输入路线、真实 Play 重启工作区恢复和最新 Windows 构建通过。最终签字、投影、胸牌画面因桌面失焦中断尚未复测，原生键盘与 90 秒连续演示未运行，不能由设计说明宣称第一章最终完成。

## 步行参照与控制实现

Obuchi、Kawai、Murakawa（2020）在 8429 名日本成年人日常步行数据中报告平均速度 1.30 m/s、步长 65.55 cm。这是特定样本人群的均值，不是所有人的固定步态。原始研究：[Reference value on daily living walking parameters among Japanese adults](https://pubmed.ncbi.nlm.nih.gov/32378318/)，DOI 10.1111/ggi.13931。

游戏采用约 0.65 m 的步距量级，普通速度 1.4 m/s、快走 1.8 m/s。CharacterController 将输入转换成期望速度，按加减速过渡，反向先制动再转身，碰撞后的实际位移反馈给动画速度和脚步。接地、坡面、台阶、重力、跌落恢复独立处理。加速度、转向平滑和贴地辅助是游戏控制参数，不是从上述研究提取的人体测量，也不是全身肌肉骨骼仿真。

脚步声累计接地后的实际水平位移，顶墙停住不继续踏步。实际巡游助手使用其自身步长/速度动画，在玩家或通路被占用时让行；负责人和评审的静态站位不作为 NPC 行走已验收的证据。主角/助手新版 Walk、Idle 与主角 Turn 控制器已真实导入；接触 Reach 使用独立动作通路。

## 本轮移动实片结论

影片为 [SecondPerson_GameView_20261203_030455_043.mp4](D:/UNITY/SecondPersonUnity/Evidence/Recordings/SecondPerson_GameView_20261203_030455_043.mp4)：20.03 秒、1920×1080、30fps、H.264 解码 exit 0、音轨存在。对应正常开场/导航和 W/S/短 A/D/Shift/停止的输入记录 failure=null；403 个专用虚拟输入事件、0 外部事件，focused=true，路由已恢复。它属于 Unity Input System 正常事件路径证明，Windows 原生键盘仍待测试。

实际检查全幅关键帧及 0–15 秒每秒 6 帧、共 90 张人物裁切后，确认主角站姿更直、足距收窄、腿部交替屈伸和对侧摆臂更清楚，松键后稳定回 Idle。没有看到 T Pose、身体瞬移或 180° 瞬间翻转。原地转身仍有围绕身体中心旋转的观感，未实现精细足底锁定。

实际峰值常速 1.4000057 m/s、快走 1.80001247 m/s。短转向最大连续 30fps 单帧转角约 7.034°；稳定低位脚骨候选的 XZ 跨度约 1.1–1.3 cm，起步/掉头后首段约 5.25 cm。骨点会随脚掌滚动变化，不能把这些数值直接叫鞋底滑动或用它证明精确贴地。走廊接地阴影偏弱也限制目视判断。

完整审查及样本保存在 [MOTION_REVIEW.md](D:/UNITY/SecondPersonUnity/Evidence/Recordings/SecondPerson_GameView_20261203_030455_043-verification/MOTION_REVIEW.md)。片中的镜架亮色碎点和侧身胸牌间隙已触发后续修复；本片不代表后续资产的最终验收。Recorder 固定帧率不提供运行性能结论。

## 低清写实与文字层级

空间、设备、人体保持真实比例；冷灰墙面、低饱和设备光、木桌、纸张和暖色台灯呈现有来源的照明。文件夹、线缆、通风口和清洁设备提供使用痕迹。默认三维 renderScale=.5、Point 上采样：1920×1080 输出对应约 960×540 三维内部画面，Canvas UI 仍用原生屏幕分辨率；另有 .75 细腻与 1.0 原生档。运行时克隆管线，避免游玩时改写项目原 URP 资产。

依据已安装的 URP 17.3 API 和 Unity 6000.3 文档：

- [URP Render Scale](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/universalrp-asset.html)
- [UpscalingFilterSelection](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/api/UnityEngine.Rendering.Universal.UpscalingFilterSelection.html)
- [QualitySettings.renderPipeline](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/QualitySettings-renderPipeline.html)

低清世界中的关键文字仍须可读。旧 A3 实图显示世界投影被 24 行长文样本缩得过小，报告/评审 UI 则清楚。现在投影使用七行真实摘要：实际主张、支持/限制卡数、责任说明和完整报告入口。Scene/Prefab 字号由 .00425635 改为 .0145932，完整 UI 报告及其断言保留。此项已实施但正常画面尚未重验。

## 人物附件、眼睛与接触

镜框源资产漏蒙皮已修，确认真实骨骼蒙皮；新版胸牌的离线源验证通过并整合。四名角色的 Unity DIAGNOSTIC 临时相机近景（Evidence/CharacterFace，031816—031818）显示虹膜/瞳孔通过。这类近景验证材质和眼球方向，不冒充正常走动、负责人对话中的最终外观。胸牌贴衣、镜架随头、低清正常镜头中的眼睛仍需复测。

旧 A3 签字 NE 镜头暴露手指反向并停在纸边；腕部最小距离 .1856 m 不能证明纸面接触。修复采用签字专用腕目标、旋转与脊柱前倾，不移动髋脚，不改变拿取目标；代码和 Scene/Prefab 已保存，待实际峰值指尖/纸面、穿插和单次提交验证。禁止用扩宽成功距离替代接触观感验收。

## 当前证据边界与收尾

A3 031324 的 95 操作通过；CPrepare 031513 的 18 操作和 CFinish 031651 的 67 操作在真正停止/重启 Play 后验证未完成报告工作区 DeepEquals。历史 B2 路线通过。最新 032806 复跑仅 7 操作即因失焦进入 Pause，同时桌面 GetCursorPos 拒绝访问，因此没有新的签字/投影/胸牌完整游戏验收结论。

Windows 03:33:18Z 构建 Succeeded，0 errors/0 warnings，完整包检查与 PackageWindows 完成；原生按键、独立程序重启续读、90 秒演示、最新性能和最终视觉评分仍待完成。详见 [TEST_REPORT.md](TEST_REPORT.md)。

测试收尾优先恢复 Evidence/Chapter/ReopenedSession/20261203-024327 的 main/backup，保护用户近期试玩进度，并核对其中 SHA-256；旧 Evidence/Chapter/OriginalCheckpoint 永久保留为历史回退，不覆盖、不作为默认恢复源。所有文件继续留在 D:/UNITY。
