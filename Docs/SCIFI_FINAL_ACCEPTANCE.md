# 第一章《签字》Scifi r8 同包验收记录

r8 同一 Windows 包的 **8/8 项引擎虚拟输入验收通过**，A/B/C 三条结局和真实退出后续读均完成。正常机位移动复看确认奔跑人物持续可见。本报告只计本包新证据。原生鼠标与失焦恢复检查通过；自动键盘测试受阻，本包实体键盘与音频验听未测。独立包及本地启动入口已就绪。

更新时间（UTC）：2026-12-04T07:24:27.822040+00:00。

## 包身份与证据边界

- 工程：`D:/UNITY/SecondPersonUnity`；Unity：`6000.3.29f1`。
- 验收目录：`Builds/ReviewRelease/scifi-20261204-r8`；套件 ID：`scifi-r8-final`。
- Release 构建：`Succeeded`，错误 `0`、警告 `0`；构建完成 UTC `2026-12-04T06:59:54.1044790Z`。
- `SecondPerson_Data/Managed/Assembly-CSharp.dll` SHA-256：`67182C4CB55803B76D5C8911C92AC62821F58A20F9F60B2DB5B70446C57F322E`。
- 执行顺序：Motion、Quality、ScifiC、ScifiOffice、ScifiA、ScifiB、CPrepare、CResumeVerify。
- 套件通过 Unity Input System 队列发送虚拟键鼠，经正常移动、UI 命中和任务操作推进；不直接写结局、修改存档状态、传送角色或调用剧情完成函数。
- 每个阶段使用独立进程及隔离存档/设置；配对续读沿用同一隔离 profile。阶段摘要通过且主进程被观察到以退出码 0 结束后，才记为操作验收通过。
- **引擎虚拟输入不能代替实体键鼠、Windows 原生输入或实际画面与声音复核。** 截图数量或固定采集频率也不能代替帧时间测量。

来源：[r8 构建报告](../Builds/ReviewRelease/scifi-20261204-r8/review-build.json)。[r8 套件记录](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/suite-scifi-r8-final.json) 按已完成阶段逐项核对。

## 本轮修改与实现位置

| 内容 | 主要源文件 |
|---|---|
| 13 步顺序行动、跨房间门口引导、旧档按已发生事实承接 | `Runtime/ChapterMissionPlan.cs`、`Runtime/LabSession.Missions.cs` |
| 手稿、卡扣、旋钮、供电、插装、采样、档案介质、来源、范围与署名操作 | `Runtime/FirstPersonTask.cs`、`Runtime/FirstPersonTask.Art.cs` |
| 从玩家眼位进入任务，完成/取消后恢复探索取景 | `Runtime/OrbitCamera.cs`、`Runtime/LabSession.cs` |
| 冷白/青蓝界面、单一当前行动、方向距离与仪器操作面板 | `Runtime/ChapterView.cs`、`Runtime/SciFiHud.cs`、`Runtime/UiPalette.cs`、`Runtime/ReportWorkbench.cs` |
| 左右 Shift 奔跑、步频与加减速、独立 Run 动画 | `Runtime/PlayerMotor.cs`、`Input/ChapterControls.inputactions`、`Generated/Animation/LinZhiyuan.controller` |
| 六区设施、设备外形、灯光与材质 | `Editor/ChapterScifiArtPass.cs`、`Prefabs/ChapterOne.prefab` |
| 报告改版后重新提交与质询，保留 A/B/C 责任规则 | `Runtime/LabSession.Chapter.cs`、`Runtime/Domain/ChapterModel.cs` |

上表相对路径以 `Assets/SecondPerson/` 为根。任务界面为现场视角之上的仪器与纸面操作面板，不将其称作已完成三维手指接触验收。

r8 包含两项后续修复：Run FBX 附带现有 CC0 来源的身体蒙皮网格作为 BindPose 参考，实际游戏只使用动画片段，避免旧导入产生巨大髋部位移；首次校准时段不足提前显示成本，并保留免费记录偏差入口。已完成复核不重复收费，未完成任务取消不消耗资源。资产与许可见 [资产说明](ASSETS.md) 及 [许可清单](../Assets/SecondPerson/Art/ASSET_LICENSES.csv)。

## r8 阶段结果

| 模式 | 当前状态 | 进程 PID | 完成 UTC | 本包证据 |
|---|---|---:|---|---|
| Motion | 引擎虚拟输入通过 | 47216 | 2026-12-04T07:01:46.7895404Z | [本包摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-motion/20261204-070040-391-Motion/acceptance-summary.json) |
| Quality | 引擎虚拟输入通过 | 53180 | 2026-12-04T07:03:32.9551470Z | [本包摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-quality/20261204-070150-218-Quality/acceptance-summary.json) |
| ScifiC | 引擎虚拟输入通过 | 18060 | 2026-12-04T07:07:41.2072607Z | [本包摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scific/20261204-070336-310-ScifiC/acceptance-summary.json) |
| ScifiOffice | 引擎虚拟输入通过 | 43184 | 2026-12-04T07:08:36.0960169Z | [本包摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scifioffice/20261204-070744-531-ScifiOffice/acceptance-summary.json) |
| ScifiA | 引擎虚拟输入通过 | 50008 | 2026-12-04T07:12:24.0913811Z | [本包摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scifia/20261204-070839-399-ScifiA/acceptance-summary.json) |
| ScifiB | 引擎虚拟输入通过 | 47156 | 2026-12-04T07:16:20.2325891Z | [本包摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scifib/20261204-071227-388-ScifiB/acceptance-summary.json) |
| CPrepare | 引擎虚拟输入通过 | 43268 | 2026-12-04T07:16:28.6629572Z | [本包摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-c/20261204-071623-965-CPrepare/acceptance-summary.json) |
| CResumeVerify | 引擎虚拟输入通过 | 57152 | 2026-12-04T07:16:36.1782550Z | [本包摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-c/20261204-071632-343-CResumeVerify/acceptance-summary.json) |

套件开始 UTC 2026-12-04T07:00:24.7886805Z，完成 UTC 2026-12-04T07:16:36.1948225Z；状态 passed_engine_virtual_input_suite。八个 PID 均不同，主进程实际退出码均为 0；摘要与当前磁盘 DLL 哈希一致、输入设备恢复，隔离存档与设置 profile 匹配。没有阶段安装剧情状态 fixture。

八阶段的保护检查均无违规；核对对象为本验收包目录的默认检查点、备份与设置文件，前后均不存在，测试写入各自 acceptance profile。此保护记录不冒充对其他历史安装目录所有文件的完整审计。

## 移动操作与实际画面

本包 Motion 已完成并真实退出，共采集 418 张正常游戏合成画面。独立复看 57 张，其中奔跑与停下连续序列全部 21 张均看见人物；r6 的整个人物消失没有在本段重现。另复看慢走、90/180 度转身、短按、急停、撞墙和两种机位过门，无明显整体变形或穿墙。普通游戏输入经过真实控制器，没有移动角色根位置制造动作结果。

位姿守卫记录 197 个跑动帧，其中 129 帧达到全速区间，异常帧 0。守卫检查骨点、世界范围和渲染条件；人物是否实际可见由上述画面复核另行确认。

边界：暗鞋与暗地面、最高 10 Hz 的截图不适合确认细微脚滑或精确支撑脚锁定；部分角度导航标签遮住人物，侧向过门曾短时出现近景。所见侧面镜架和胸牌未明显脱离，但不扩展为四名角色、所有对话角度或眼睛细节全通过。截图序列不是性能测量。

来源：[r8 移动独立复核](../Evidence/ScifiArt/r8-motion-review.json)、[实际画面序列](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-motion/20261204-070040-391-Motion/motion-frame-sequence.json)。


可回看 [r8 移动片段](Media/ScifiR8/scifi-movement-final.mp4)；[生成清单](Media/ScifiR8/scifi-movement-final.json) 对应 418 帧、实际采样跨度 42.9926 秒，按原时间戳播放。约 10 Hz 采样，无音频，不证明原生帧率流畅度或声音验收；原始帧继续保留，视频及源序列哈希已复核。
## 顺序、结算与三条路线

- **ScifiOffice 通过**：无效手稿投放、鼠标和 Esc 取消不提交；正确完成只记一次。提前校准被顺序门控拦截并提示当前目标，暂停/日志返回完成。实际步行峰值 1.4000 m/s，Shift 奔跑峰值 3.2000 m/s，释放后停止。本阶段没有通关。[证据](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scifioffice/20261204-070744-531-ScifiOffice/scifi-result.json)

- **ScifiA 通过**：最终 DelegatedSignature，报告版本 10 / 已提交 10；实验 1 组，剩余 3 时段 / 2 样本；截图覆盖六个区域。当前版本质询门控、草案修改后重新提交、最终确认取消均完成。[证据](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scifia/20261204-070839-399-ScifiA/scifi-result.json)

半段笔迹与 Esc 取消不结算，完整笔迹只提交一次对应署名结果。

- **ScifiB 通过**：最终 LimitedSignature，报告版本 9 / 已提交 9；实验 2 组，剩余 1 时段 / 0 样本；截图覆盖六个区域。当前版本质询门控、草案修改后重新提交、最终确认取消均完成。[证据](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scifib/20261204-071227-388-ScifiB/scifi-result.json)

半段笔迹与 Esc 取消不结算，完整笔迹只提交一次对应署名结果。

B 正常完成第二组实验；首条记录未被覆盖。样本不足的第三次实验被拒绝，未进入任务也未扣资源。

- **ScifiC 通过**：最终 Reserved，报告版本 7 / 已提交 7；实验 2 组，剩余 0 时段 / 0 样本；截图覆盖六个区域。当前版本质询门控、草案修改后重新提交、最终确认取消均完成。[证据](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scific/20261204-070336-310-ScifiC/scifi-result.json)

C 以正常操作先披露偏差，再进行两次扩展重复扫描，确实耗尽 6 时段 / 4 样本。返回校准台后，资源提示在第一人称调零之前出现；免费披露按钮连续使用两次，状态与资源均不重复改变，两条原始记录保留 +200 basis points 偏差，仍为未校准记录。此后完成原始材料保存、报告与保留意见归档，未进入署名任务、纸面签名线留空。

## 同机位画质、界面与性能

Quality 已通过正常输入画质切换与布局矩阵。独立复算 3567 条原始帧记录中的 3561 个有效 Update 间隔，六档数值与本包报告一致，机位及角色位置一致。

| 输出 / 世界比例 | 有效帧数 | 平均 ms | 中位 ms | P95 ms | 最大 ms | >33.33 ms |
|---|---:|---:|---:|---:|---:|---:|
| 1280x720-50 | 591 | 6.081 | 6.063 | 6.267 | 18.337 | 0 |
| 1280x720-75 | 594 | 6.060 | 6.063 | 6.329 | 7.272 | 0 |
| 1280x720-100 | 594 | 6.060 | 6.059 | 6.298 | 7.159 | 0 |
| 1920x1080-50 | 594 | 6.060 | 6.058 | 6.290 | 7.127 | 0 |
| 1920x1080-75 | 594 | 6.060 | 6.063 | 6.271 | 7.355 | 0 |
| 1920x1080-100 | 594 | 6.061 | 6.064 | 6.265 | 6.701 | 0 |

每档仅约 3.6 秒办公室样本，包含验收输入与采样开销；没有任何有效比较帧超过 33.33 ms，最慢 18.338 ms。此结果不保证全章或长时间运行性能。整个 Quality 会话另有 129.053 ms 的峰值，包含界面、切换、导航等阶段；不能把短样本结果写成整次运行无卡顿。默认画质保持 75%，不覆盖用户已保存设置。

CPU/GPU 独立耗时与进程 working set 不可用。271 次 Unity 内存快照中 allocated 115.98—126.97 MiB、reserved 201.06—223.13 MiB；这是 Unity 分配器信息，不是进程总内存，也不是泄漏耐久测试。

720p/1080p × 标准/大字 × 8 个界面形成 32 组记录，布局几何警告 0，原分辨率和字号恢复成功。范围为设置首页、视角设置、暂停、任务 HUD、手稿初始/错误反馈、未完成报告工作区及缺口响应；不宣称所有后续任务或填满的最终报告均包含在此矩阵，也不把几何检查等同于逐像素审美验收。

来源：[r8 性能与布局独立复算](../Evidence/ScifiArt/r8-quality-evidence-audit.json)、[Quality 实测记录](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-quality/20261204-070150-218-Quality/visual-result.json)。

## 真实退出后续读

**CPrepare / CResumeVerify 通过。** 前进程 PID 43268，于 2026-12-04T07:16:20.2905020Z 启动；正常 UI 准备未完成报告并保存后退出码 0。后进程 PID 57152，于 2026-12-04T07:16:28.7247499Z 启动，使用同一 DLL 与同一隔离 profile；正常点击“继续上次的记录”恢复，没有执行旧 C 路线或直接完成剧情。

检查点 SHA-256：F4109135EA7AE206CDE7B548B7F54F655BA33F406A9EF2A9B9D90B559372BED4。已独立复算退出前字节副本、后进程清单和本 profile 当前检查点，三者一致；退出前后工作区 JSON 逐项相同。

恢复内容：角色位置 (6.7000, 0.0200, 0.4800)，镜头 yaw 0 / pitch 20；主张为保留意见，推导缺口卡位于 Limitations，责任仍为“请选择”，6 时段 / 4 样本。ReportRevision=0、SubmittedRevision=-1、Outcome=None，确实是未完成报告，而非已提交结果。

来源：[前进程清单](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-c/Resume/restart-manifest.json)、[退出前工作区](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-c/Resume/before.json)、[恢复后工作区](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-c/Resume/after.json)、[后进程实际输入与断言](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-c/20261204-071632-343-CResumeVerify/result.json)。

## 领域与工作区检查

本轮源码检查完成 `Tools/MissionTests` 42 项、`Tools/DomainTests` 26 用例 / 328 断言、`Tools/ChapterFlowTests` 13 项。它们覆盖顺序推导、旧档承接、资源边界、报告版本及 A/B/C 与协作方式；不计入上表的独立包通关。

## 原生操作、声音与交付

| 检查 | 本包结果 | 依据 |
|---|---|---|
| Windows 鼠标菜单、继续与退出 | 通过 | @oai/sky 原生窗口操作实际加载办公室副本，返回标题并退出进程 |
| 切出窗口暂停、鼠标继续恢复 | 通过 | 两次切换焦点出现暂停，鼠标继续返回 Explore |
| Windows 自动键盘 | 受阻 | Tab、E、Shift_L+W 及恢复后 Tab 未形成 Unity 原始按键或 Action 事件，计数均为 0 |
| r8 实体键盘 | 未测 | 先前用户实体按键确认属于旧包，不算本包通过 |
| 音频现场验听 | 未测 | 本轮没有直接验听；移动视频也没有音轨 |

原生检查使用隔离 profile acceptance-scifi-r8-native、PID 50612，DLL 与八项套件相同。诊断时 Keyboard 设备 1 已启用，动作映射启用，等待输入归零状态为 false，探索时窗口有焦点。本次自动键盘没有抵达 Unity 输入层；这不足以诊断游戏键盘已坏，也不构成原生键盘整章通关。产品按键设计保持原实现。

来源：[原生窗口检查](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/native-r8-review.json)、[输入诊断摘要](../Builds/ReviewRelease/scifi-20261204-r8/Evidence/native-r8-summary.json)。

独立游戏包已创建，启动入口已更新：

- 试玩程序：[SecondPerson.exe](../Builds/ReleaseArtifacts/SecondPerson-Chapter1-Scifi-20261204-072103-511-d0457bfd/SecondPerson.exe)；完整路径：D:\UNITY\SecondPersonUnity\Builds\ReleaseArtifacts\SecondPerson-Chapter1-Scifi-20261204-072103-511-d0457bfd\SecondPerson.exe。
- 当前入口清单：[active-player.json](../Builds/active-player.json)。
- 分享压缩包：[SecondPerson-Chapter1-Scifi-Windows-20261204-072103-511-d0457bfd.zip](../Builds/ReleaseArtifacts/SecondPerson-Chapter1-Scifi-Windows-20261204-072103-511-d0457bfd.zip)。
- ZIP 大小 104,707,290 字节，185 个条目逐项 SHA-256 校验通过。ZIP SHA-256：54066fe1a57e4643de52a739c8de93c77e8877f72b3a9a23e4bbf998504dd4d5。
- ZIP 不含 UserData、隔离测试档或个人存档。只在本地试玩目录复制原有主检查点及 backup 的原始字节；8 个受保护原文件保持不变，分享 ZIP 哈希未改变。

收据：[干净打包](../Evidence/ScifiPackages/20261204-072103-511-d0457bfd/package-receipt.json)、[入口切换与本地存档保护](../Evidence/ScifiPackages/20261204-072103-511-d0457bfd/promotion-receipt.json)。打包收据本身记录 uploaded=false；它证明本地包已完成，不作为网络上传凭据。

源码仓库：[slashzyc/Game](https://github.com/slashzyc/Game)；本轮工作分支 codex/scifi-action-chapter。最终提交、推送及网络发布状态以仓库记录为准，本节不预填尚未确认的提交号或 PR。

## 候选版历史与范围

r6 的八项引擎虚拟输入操作断言通过，但实际 Motion 图 30、33、37 中奔跑人物整体消失，故 r6 视觉验收失败，不可交付。原始 FBX 位移曲线正常，导入后的 Humanoid 髋部却达到约 34211–36010；补入原有蒙皮身体的 BindPose 参考后，克隆角色预览采样恢复正常。对应 r6 原始证据保留在 [旧套件](../Builds/ReviewRelease/scifi-20261204-r6/Evidence/suite-scifi-r6-final.json)，不能算作 r8 通过。

r7 仅 Motion 中间验证通过；Quality 为纳入校准入口源码补丁而主动中断，未作为最终包。本报告中的 r8 八项结果全部来自重新执行，实际画面另行复核。此前 r5 导航切角进入 NPC 胶囊与大字布局问题已在各自证据中保留；本报告不将旧候选失败改写为通过。
