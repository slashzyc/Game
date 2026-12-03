# 《第二人称》第一章《签字》修订与最终验收

更新日期：2026-12-03。工程：`D:/UNITY/SecondPersonUnity`。Unity：`6000.3.29f1`。

**r4 同一 Windows 包的 13 个隔离模式已通过引擎虚拟输入验收，A/B/C 三路线与跨进程设置、报告和恢复链路均有本包证据。** 最终实体键盘复测、现场验听及未逐项覆盖的画面矩阵仍按下表列出，不包含在这项通过中。r1–r3 仅保留为候选记录。本轮实现与可自动完成的验收已落地；以下按实际覆盖记录通过和剩余限制。

## 最终交付身份

| 字段 | 最终值 |
| --- | --- |
| 分支 / 提交 | `codex/chapter1-review-completion`；具体提交以该文档所在 Git 提交为准 |
| EXE 路径 | `D:/UNITY/SecondPersonUnity/Builds/ReleaseArtifacts/SecondPerson-Chapter1-r4-20261203-102528-932-51b0aeeb/SecondPerson.exe` |
| Unity 构建报告 / 完成时间 | `Builds/ReviewRelease/review-20261203-r4/review-build.json`；2026-12-03 05:06:28 美国东部时间（10:06:28 UTC）；Succeeded、0 errors、0 warnings |
| `Assembly-CSharp.dll` SHA-256 | `0342A0D7BD5ACF1351DC70E0F5E2C4A99B3B79C6007E7BD800E0F9F47E7B7B29`（r4 实测包） |
| 内容与测试包是否完全相同 | 173个运行文件逐项SHA-256与r4相同；184项分享ZIP逐条解压哈希通过。新增启动器/玩法/许可与包清单不改游戏内容 |
| 启动方式 / 独立测试配置 | `D:/UNITY/游玩第二人称.cmd` → Play-Chapter.ps1 → `Builds/active-player.json` 指向本包；自动验收仅显式参数启用，普通玩家启动不创建测试输入 |
| 原用户检查点保护核对 | 最后核验六份原文件及六份保留副本均一致；`Evidence/ReviewCompletion/FinalDelivery/protected-saves-final.json` |

最终状态只使用**通过、失败、受阻、未测**。每项通过必须附本最终包的证据路径与执行方式。

## 证据与输入边界

- **S**：本轮源码检查，不等于运行复现。
- **L**：实际游戏画面或 UI 的目视观察；需记录是哪一个包与正常机位。
- **H**：已有记录，未自动转移为本包通过。
- **V**：仍需执行或补齐的验收。
- **实体键盘**：用户操作或 Windows 原生输入记录，单列覆盖范围。
- **引擎虚拟输入**：最终 EXE 内的隔离 Keyboard/Mouse 设备，经正常 Input System、UI 射线和玩家循环触发。它能证明相应正常玩法链路，不能改写成 Windows 实体键盘验收。

禁止以直接调用剧情回调、改 Model/Phase、传送人物、修改存档结局、诊断近景或旧构建结果充当正常通关。本轮恢复测试中的故意损坏文件只用于隔离容错试验，不作为剧情路线证据。固定帧率录像不作为帧时间数据；音量数值正确不等于现场验听通过。

## R01–R15 修改与最终包状态

| ID | 实际问题与依据 | 本轮修改 / 保留决定 | 主要文件 | 最终包状态 / 必需证据 |
| --- | --- | --- | --- | --- |
| R01 | 自动化 E/Tab/Esc 无响应；用户实体操作可响应，诊断同进程记录支持工具输入链路差异（L/S/H） | 保留正常 E/Tab/Esc/WASD/Shift 产品绑定。新增 R/中键由 R04 单独验收。自动化限制单列，未把产品键盘判坏 | `Runtime/LabSession.cs`、`Input/ChapterControls.inputactions`；`Evidence/R01/20261203-073154/result.json` | **通过**：Office、三路线及设置/恢复经引擎虚拟输入运行；**未测**：r4 实体键盘完整矩阵。历史用户实体确认有效不改写成本包通过；Windows 自动化输入仍受阻 |
| R02 | 50% Point 风格颗粒明显，原生边缘更清楚（L/S） | 保留 50%/75%/100% 三档，改为直接选取并解释差别。新用户默认细腻 75%；现有 JSON 和显式 legacy PlayerPrefs 选择保留 | `Runtime/LowResolutionWorld.cs`、`GamePreferences.cs`、`LabSession.Settings.cs` | **通过**：r4 Quality 六组同机位实测与截图，Settings 三进程保存往返；Office 两行板字可读、75%边缘更清楚。实际帧时间汇总另列 |
| R03 | 办公室板字、门牌等正常距离可读性不足（L） | 办公室板卡收为“第三步 / 待复核”两行；门牌及维护、档案短标识简化加大；长文仍在检视 UI | `Editor/ChapterReviewVisualPolish.cs`、场景/材质、现有检视入口 | **通过**：办公室短板字、手稿检视、维护/档案长文和三路线投影已看；**未测**：六区全部门牌 720/1080 × 低清/原生逐项矩阵。B 路线到访六区不等于全矩阵可读性通过 |
| R04 | 桌前低仰角、人体挡手稿；穿墙本轮原审查未复现（L/S） | 调整默认调查取景、肩侧和注视点；R/中键主动回正。普通 UI 返回保留 yaw/pitch/肩侧；碰撞和近身隐藏保留 | `Runtime/OrbitCamera.cs`、`LabSession.cs`、Input 及场景镜头值 | **通过**：r4 Office 输入/返回流程及正常机位；R/中键主动回正、设置返回保留朝向。办公室与会议手稿/投影机位清楚，保留碰撞与近身隐藏；不是所有极端机位穷举 |
| R05 | 面部、任务桌面与鞋/桌椅接地层次弱（L） | 冷灰环境加暖任务灯，调整办公室灯层次、局部阴影偏移与其他房间填光；URP SSAO 增加接地层次 | `Editor/ChapterReviewVisualPolish.cs`、URP/Renderer/场景 | **通过**：r4 办公室同机位观察，任务纸面不过曝、人物/家具层次可辨；实验室/维护/档案/会议实际路线画面已看。六区逐项照明性能差分未测 |
| R06 | 木纹过强、细纹重复抢过手稿（L） | 原授权纹理转为低强度细节层，修正木/地面重复尺度及法线，区分布料、墙、金属粗糙度 | `Generated/Materials/Review`、视觉迁移脚本 | **通过**：r4 Office 六组正常站位纹理对比，木纹不再抢过纸面；低清与原生均已看。未作所有表面/运动角度的摩尔纹穷举 |
| R07 | 底部提示缺少与真实物件的明显联系；原审查未复现目标抖动（L/S） | 为当前实际 Focus 投影克制菱形标记；“查看手写推导 / 交谈 / 查看”动作提示；非探索隐藏。保留原距离/朝向/遮挡与最近目标算法 | `Runtime/ChapterView.cs`、`LabSession.cs` | **通过**：r4 Office 实际目标标记、明确动词及非探索隐藏，普通 UI 输入流程可用；办公室手稿菱形在正常机位可定位 |
| R08 | 操作设置缺灵敏度/反转/直接画质与数值音量（L/S） | 五分页、灵敏度/音量滑杆与方向键、Y反转、重置说明、窗口/无边框、文字/动作选项；按 LayoutElement 实际高度布局，保留滚动和固定返回 | `Runtime/LabSession.Settings.cs`、`ChapterView.cs`、`GamePreferences.cs` | **通过**：r4 SettingsPrepare 的 20 个分页/字号/分辨率组合，84 次固定返回可见检查；滑杆拖动/键盘调整、窗口/无边框及设置跨进程复核 |
| R09 | 阴影没有完整持久化；源码审计另发现写失败后页面可能仍显示旧值（S） | 独立 settings JSON 原子保存，启动加载，阴影实际作用于 URP 距离且换档不覆盖。保存失败时按当前临时值重绘并保留未保存提示，大字/显示仍一致应用 | `GamePreferences.cs`、`LowResolutionWorld.cs`、`RoomAudio.cs`、`LabSession.Settings.cs` | **通过**：r4 SettingsPrepare → Finish → VerifyOn 三个真实 PID 的 off/on 往返及读档独立性；SettingsFault 七类失败反馈、原文件保持和恢复正常保存均通过 |
| R10 | 已有 .backup 但无读取恢复入口（S） | 主档失败时只读验证备份，明确显示时间/位置/工作区，选择恢复前再次核验 bytes；保留损坏主档与 backup。Esc/返回回原入口，不静默新游戏 | `CheckpointStore.cs`、`LabSession.Recovery.cs`、`LabSession.Load` | **通过**：r4 RecoveryPrepare/Finish 明确恢复、Esc/返回、坏档保留、备份原 bytes、未完成报告及重复正常加载；隔离文件测试 11 项/68 断言另覆盖有效主档、双损、旧版和安全路径 |
| R11 | 历史转身仍有围中心旋转感；本轮录像确认仍需改善（H/L） | Turn 阶段使用真实鞋网格足底校准和有限足 IK 支撑/释放；纠正模型视觉离地；保持原移动加减速、碰撞与脚步 | `Runtime/TurnFootSupport.cs`、`PlayerMotor.cs` | **通过**：r4 Motion 正常相机连续序列复核慢/快走、90/180换脚、短A/D、急停、顶墙/过门；未见明显膝反折、脚跳位或停后持续滑行。捕获约10Hz，不宣称毫米级零脚滑 |
| R12 | 眼睛/镜架/胸牌已有修订但常规机位未最终验收（H/L） | 保持人物设计和已有附件修复；对话时玩家朝对话者，不在结局强迫改站向。评审入口明确选择 reviewer；Dialogue 屏幕遮罩调为 0.22，离开后恢复首次缓存的原值 0.50，使对话面部更清楚，此项未增加新灯 | 现有人物资产、视觉灯光、`LabSession.Chapter.UpdateConversation` | **通过**：r4 四人正常探索/对话静帧未见纯白眼或附件脱离；主角 Motion 连续序列镜架/胸牌稳定。**未测**：其余三人全部动态附件矩阵 |
| R13 | 腕目标修订待实机；源码本轮发现 C 保留意见仍走签字接触（H/S） | C 确认归档保留意见，不演正式签字；A/B 保留接触/纸面和单次结果规则，未放宽接触条件。增加中断/重试验收 | `LabSession.Chapter.FinishFromWorkbench`、现有 Contact 链路及验收工具 | **通过**：r4 A/B 正常1080机位手/指在纸内且无明显穿桌，结果单次提交；A正常Esc中断/重试、C保留意见语义通过。精细握笔不可分辨，真实OS失焦中断未测 |
| R14 | 七行摘要已在源码中，旧长文问题不能当新版本仍失败（S/H） | 保留七行摘要及报告版本规则、全文 UI；正常设置 UI 驱动会议投影四档截图，核对 A/B/C 当前实际内容 | `ChapterFlow.cs`、现有报告链路、`AcceptanceSettings.CaptureWorldMatrix` | **通过**：r4 A/B/C 七行投影12图（720/1080 × 50%/原生）逐张目视可读，无HUD/玩家遮挡；报告版本/卡数/责任及草稿重交链路随路线核对 |
| R15 | 构建成功、源码/领域检查不能证明整章同包通关（H/V） | 仅显式启动隔离验收；A/B/C 正常虚拟输入路线、跨进程续读、资源/重复提交/偏差保留、截图、真实 Update 帧时间与内存 | `Assets/SecondPerson/Acceptance`、`Tools/Review` | **通过**：r4 同 DLL 的13模式、A/B/C路线、跨进程续读、设置/恢复与资源边界；B实际到访六区。**未测**：最终实体全流程、现场验听及表中列出的剩余视觉矩阵；性能按实际采样另列 |

## 新用户默认画质决定

新配置选“细腻 75%”。已有 `preferences.json` 内的明确值及 legacy `graphics.worldDetail` 的明确值仍按用户选择加载，包括已有的低清值 1。

r4 本包复核720p/1080p各三档、每组约3.6秒：中位数6.058–6.062 ms，p95 6.228–6.250 ms，均无超过33 ms帧；处于约165 Hz运行节奏。75%细边较50%更清楚，因此选择75%作为新玩家默认。CPU/GPU timing不可用，不能据此认定三档GPU开销相等，也不外推其他设备或长期性能。

候选来源：`Builds/ReviewRelease/review-20261203-r2/Evidence/Acceptance/acceptance-r2-quality/20261203-093233-020-Quality/visual-result.json` 与实际六张图。候选 r2 DLL：`3A6646FED0EC88A0E4091A5755F3983F90635BFC2503B1DC936BD41B1C6CB29E`。

## 候选包记录（不可转记为最终包通过）

r1：`Builds/ReviewRelease/review-20261203-r1`；DLL SHA-256：`8B4E8FAA4FF2D384480393085C7D9C332814671450F08D4CFFCC883F564783EC`。共同证据根：该包的 `Evidence/Acceptance/`。

| 候选运行 | 已观察结果 | 证据目录 / 边界 |
| --- | --- | --- |
| SettingsPrepare，PID 54100 | 引擎虚拟输入通过；423 actions，32 图 | `acceptance-r1-settings/20261203-091258-759-SettingsPrepare`；声音页初版高度和截图淡入时机后来又修订，必须重测 |
| SettingsFinish，PID 51504 | 新 PID、同 DLL、设置原 bytes 与加载值匹配；读档不改偏好；灵敏度/反转/R；阴影改回 on | `acceptance-r1-settings/20261203-091355-681-SettingsFinish` |
| SettingsVerifyOn，PID 42020 | 第三进程开启状态、实际 URP 值及读档独立性通过 | `acceptance-r1-settings/20261203-091457-777-SettingsVerifyOn` |
| RecoveryPrepare，PID 46432 | 普通 UI 创建部分报告、两次保存形成有效备份；原始两份 bytes 留存 | `acceptance-r1-recovery/20261203-091526-306-RecoveryPrepare`；退出后安装隔离损坏样本，不作剧情证据 |
| RecoveryFinish，PID 43384 | 恢复页大字可见；Esc/返回回标题；明确恢复；原坏档保留；备份原 bytes 与报告布局一致；再次正常读取通过 | `acceptance-r1-recovery/20261203-092152-802-RecoveryFinish`；4 图已目视查看 |
| A | 该候选正常虚拟输入路线通过 | `acceptance-r1-a/20261203-091843-296-A`；后续签字中断、对话取向和四档图修改不继承本次通过 |
| CPrepare / CFinish | 该候选跨进程部分工作区及保留意见路线通过 | `acceptance-r1-c/20261203-092443-482-CPrepare`、`20261203-092519-415-CFinish` |
| Office / B | 候选失败，已交对应开发者诊断 | `acceptance-r1-office/20261203-090205-188-Office`、`acceptance-r1-b/20261203-092227-390-B`；不得记为通过 |

候选 r1 各设置/恢复运行的包内普通主档、备份、设置及设置备份均保持原哈希（该包默认路径均未创建）；真实原用户文件另按下一节核验。

### r3 候选复测

r3：`Builds/ReviewRelease/review-20261203-r3`；DLL SHA-256：`DF2CBBFE966689F560BE1B8198A2D3F101DFA3191AD53224D5AF1EEE06649652`。`Evidence/suite-r3-final.json` 的 12 个顺序模式均为 `passed_engine_virtual_input`；A 由该包另一次独立运行覆盖，最终汇总仍以 r4 的实际运行作为准据。

- `acceptance-r3-final-settingsfault/20261203-095834-747-SettingsFault`：PID 45960，111 次普通输入动作、5 张截图。七类保存失败检查与恢复正常保存通过，普通路径保护检查未发现变化。已目视 1080p 大字显示页：未保存提示在尺寸变化后仍可见，当前显示及选项一致，返回入口完整。
- `acceptance-r3-final-recovery/20261203-095856-865-RecoveryFinish`：PID 50824，47 次普通输入动作、4 张截图。取消、明确恢复、再次正常加载通过；恢复后的未完成报告仍保留一张限制证据，责任未选。已目视 720p 大字恢复页，时间、地点、工作区及恢复/返回按钮均清楚。

上述路径相对于该候选包的 `Evidence/Acceptance/`。候选截图和结果只支持本段观察，不将 r3 的通过自动计入 r4。

## 存档与设置独立审计

审计结果：没有发现本轮新引入的错误目录写入、Load 改写设置、备份恢复绕过工作区校验或恢复取消后误进入未加载剧情的回归。`Checkpoint` 不包含画面/音量/文字设置；Load 在验证后还原领域状态和报告工作区，再更新世界。未选齐主张/责任的报告仍以独立工作区保存和恢复。

存档与设置 profile 都拒绝路径字符、越界、重复或缺失值、错误等号语法、以连字符开头的值及 Windows 保留名；验收宿主还要求两个 `acceptance-` 前缀。主档不合法不会自动覆盖；明确恢复前复验主/备份 bytes，损坏原件留在 profile 内 Recovery 目录。

发现的 **P2-SAVE-FEEDBACK**：写权限丢失或磁盘写入失败后，内存/运行值可能已改变，而旧页面没有重绘。已按最小方案修订；新增 `SettingsFault` 在专用 profile 的 `.pending` 路径创建空目录模拟失败，校验原设置 bytes 不动、临时值/实际画面/提示一致、删除自己空目录后普通保存恢复。**r4 专项故障复测已通过**：SettingsFault PID 41280；七类失败检查及随后正常保存通过，证据见最终模式表。

只读复核时，`Evidence/ReviewCompletion/20261203-080246/protected-saves.json` 列出的六个原用户检查点（Editor、Windows、R01 诊断副本各主档与备份）及其保留副本均匹配最初 SHA-256。未恢复、改写或删除这些文件。新审计记录与源码哈希：`Evidence/ReviewCompletion/SaveSettingsAudit/20261203-094443/audit.json`。

恢复安装脚本：`Tools/Review/InstallRecoveryFixture.ps1`。默认只读预检；`-Install` 必须确认准备进程/该包 Player 已退出、精确 profile/包路径、成功准备报告及所有原哈希。只替换该隔离主档，额外保留替换前原件；不修改普通用户目录。

## 最终同包验收

实测包：`D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4`。顺序套件 `Evidence/suite-r4-final.json` 于 2026-12-03 10:07:28–10:18:26 UTC 运行，结果为 `passed_engine_virtual_input_suite`，13/13 模式通过。各模式新进程实际退出后才启动下一模式；全部摘要 DLL 哈希一致、`devicesRestored=true`、`protectedUserFiles.integrityViolation=false`。

以下证据目录相对于该包 `Evidence/Acceptance/`；每目录均含 `acceptance-summary.json`。模式的“通过”限定为引擎虚拟输入和其明确断言，画面由下文目视核查补充。

| 模式 | PID | 状态 | 证据目录 |
| --- | --- | --- | --- |
| Quality | 53420 | 通过 | `acceptance-r4-final-quality/20261203-100742-802-Quality` |
| Office | 44268 | 通过 | `acceptance-r4-final-office/20261203-100841-591-Office` |
| Motion | 11792 | 通过 | `acceptance-r4-final-motion/20261203-100920-258-Motion` |
| A | 42140 | 通过 | `acceptance-r4-final-a/20261203-101026-735-A` |
| B | 45340 | 通过 | `acceptance-r4-final-b/20261203-101230-218-B` |
| CPrepare | 41908 | 通过 | `acceptance-r4-final-c/20261203-101536-912-CPrepare` |
| CFinish | 22636 | 通过 | `acceptance-r4-final-c/20261203-101544-900-CFinish` |
| SettingsPrepare | 53128 | 通过 | `acceptance-r4-final-settings/20261203-101710-526-SettingsPrepare` |
| SettingsFinish | 50328 | 通过 | `acceptance-r4-final-settings/20261203-101741-647-SettingsFinish` |
| SettingsVerifyOn | 47656 | 通过 | `acceptance-r4-final-settings/20261203-101751-597-SettingsVerifyOn` |
| SettingsFault | 41280 | 通过 | `acceptance-r4-final-settingsfault/20261203-101758-870-SettingsFault` |
| RecoveryPrepare | 38796 | 通过 | `acceptance-r4-final-recovery/20261203-101810-950-RecoveryPrepare` |
| RecoveryFinish | 50548 | 通过 | `acceptance-r4-final-recovery/20261203-101821-141-RecoveryFinish` |

| 项目 | 最终状态 | 本包实际证据 / 边界 |
| --- | --- | --- |
| 原生输入矩阵及自动化限制 | **未测 / 受阻** | r4 实体完整矩阵未重做；原自动化无响应与用户历史实体响应分别保留，不判产品键盘故障 |
| Office 正常移动与 UI 返回 | **通过** | Office 模式及正常机位截图；正常输入循环与 UI 返回 |
| A 委托式署名与接触提交 | **通过** | A 模式，正常路线、明确责任、最终确认；Esc接触中断/重试；接触位置目视通过，精细握笔不可辨 |
| B 有限签名与资源边界 | **通过** | B 模式到访全部六区；S-17、校准、安装、供电、重复实验、资料/质询、报告与最终签名；资源不足、重复操作、旧偏差保留断言 |
| C 真实退出续读与保留意见 | **通过** | CPrepare PID 41908 → CFinish PID 22636；未完成工作区跨进程保持，保留意见不演正式签字 |
| SettingsPrepare / Finish / VerifyOn | **通过** | PID 53128 → 50328 → 47656；阴影off/on、真实URP应用、灵敏度/反转/音量/文字/显示重启一致；读检查点不改偏好 |
| SettingsFault | **通过** | PID 41280；110动作、5图，七类写失败后旧文件保持/当前页面与实际值一致/未保存提示，恢复可写后正常保存 |
| RecoveryPrepare / 安装隔离样本 / RecoveryFinish | **通过** | PID 38796 → 50548；进程退出后仅损坏隔离主档；取消不覆盖、明确恢复、原坏档保留、backup原bytes、工作区和再次正常加载一致 |
| 六区可达、关键文字与完整四档矩阵 | **通过 / 未测** | B到访六区，办公室/维护/档案长文与会议投影已看；六区全部门牌四组合逐项矩阵未测 |
| 四人物眼睛、眼镜、胸牌与对话 | **通过 / 未测** | 四人正常静帧未见纯白眼或附件脱离；主角连续运动通过；其他三人完整动态附件矩阵未测 |
| 转身、急停、慢/快走、碰撞与脚底连续画面 | **通过** | Motion 模式；专门沿门观察段双鞋可见，无卡门/穿墙；近身隐藏和裁脚片段不用于足底判断 |
| 会议投影 A/B/C 四档与版本 | **通过** | 12张正常机位投影均可读；A版本10支持2/限制2、B版本10支持1/限制3、C版本6支持0/限制1；责任语义与实际报告相符 |
| UI 大字、滑杆/滚动/拖拽/固定返回 | **通过** | SettingsPrepare20组合、84次固定返回检查、4次滑杆拖动与4次方向键调整；C/Recovery普通报告拖拽及续读 |
| 实际帧时间、卡顿、内存与采样开销 | **通过（测量完成）** | r4实测表见下节；存在个别长帧，不声称完全无卡顿，CPU/GPU和进程总内存未取得 |
| 脚步、设备、环境和菜单现场验听 | **未测** | 音量数值和持久化已经验证；现场听测等待用户反馈 |
| 原用户存档保护 | **通过（核验时）** | 原清单六个检查点及保留副本均匹配；r4十三模式普通四文件路径均保持 absent；独立交付额外复制原Windows的2份检查点并前后比对，原件未变；不覆盖仍在运行的旧Windows目录 |

### 设置与恢复的画面/文件复核

r4 设置准备完成547个普通输入动作、32张图，覆盖5页 × 720p/1080p × 标准/大字。声音页两个滑杆、39%总音量/28%环境音及固定返回均可见；这只能证明控件和值正确，不能代替听测。两个重启模式分别核对相同DLL、新PID、保存JSON与加载值一致，再经正常读取检查点确认设置独立。

r4 保存故障在专用 `acceptance-r4-final-settingsfault` profile 内用空 `.pending` 目录制造，不触碰普通路径。已查看1080p大字显示页：尺寸变化后“设置暂未保存”提示仍在、当前分辨率/选项一致、返回完整。旧设置及备份 bytes 未改；移除测试自身的空阻挡目录后，普通设置操作恢复保存。

r4 恢复页在720p大字下清楚显示备份时间、办公室位置、6研究时段/4样本和1张已摆放证据，两个明确按钮都可见。Esc及“保留现状，返回”回到标题，不加载不一致状态；确认后主档等于原备份bytes，原损坏主档恰有一份留存，原备份不变。恢复工作台仍为保留意见主张、限制栏1张证据、责任未选；再次普通读取不重复恢复。目视图为 `0007-recovery-large-text-explicit-offer.png` 与 `0038-recovery-restored-partial-workspace.png`。

隔离文件层回归另有 `Evidence/R10/standalone-20261203-083831-628/summary.json`，11项、68断言、0失败，覆盖有效主档、主损备好、双损、旧版兼容、工作区验证、字节保留和profile路径边界。这是文件/领域层证据，未冒称所有样本在Windows恢复UI中重复执行。

### 人物、签字与投影目视复核

r4 Motion 正常720p原生相机序列中慢/快峰值约1.400062/1.800029 m/s；目视起停、90/180度换脚、短A/D、顶墙和过门，未见明显膝反折、脚跳位或停止后持续滑行。主角镜架随头对齐、眼睛非纯白、胸牌贴近衣服。侧向门口及返回共8/405帧触发近身隐藏，这些帧不作足底证据；另一个正常沿门观察段34帧没有隐藏，中段14–24帧双鞋可见。

运动预览：`Evidence/ReviewCompletion/FinalDelivery/Motion/chapter-motion-r4-final.mp4` 及旁边JSON。405原始帧、41.6729秒、1280×720，无声VFR、无插帧，编码405帧，时间戳最大误差0.64ms。捕获约10Hz且有开销，用于动作观察，不是原生视频流畅度或帧时间测量，不宣称毫米级零脚滑。

A/B正常1080签字峰值手/指在纸内，无明显穿桌；细握笔不可分辨，因此只确认接触位置。C保持归档保留意见与延后个人署名。四人正常对话/探索静帧未见纯白眼或附件脱离；连续附件稳定判断目前来自主角Motion素材。

A/B/C投影12图逐张目视：720p/1080p × 50%/原生下七行摘要均可读，HUD及玩家不遮字；A委托披露、B校准后重复实验、C保留意见/延后署名与各自报告一致。办公室六档画面中两行板字、手稿目标标记及收敛后的木纹正常。详细图片见 `Docs/REVIEW_OFFICE_COMPARISON.md` 与 `Docs/REVIEW_VISUAL_IMPLEMENTATION.md`。

## 最终包帧时间与内存

来源：[本机数据汇总](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/FinalDelivery/performance-r4.json)。使用实际 Windows Player Update 间的 Stopwatch 时间；下表只纳入聚焦的 Explore，排除已标记的截图/路径规划。路线中会经正常菜单切换画质，故不作为同一画质的跨路线性能排名。

| 路线 | 采样帧数 | 中位数 ms | p95 ms | p99 ms | 最大 ms | >33 ms / >50 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 14258 | 6.063 | 6.336 | 12.043 | 46.447 | 5 / 0 |
| B（六区） | 23573 | 6.060 | 6.261 | 6.584 | 73.373 | 8 / 1 |
| C续读 | 9696 | 6.060 | 6.259 | 6.627 | 38.647 | 2 / 0 |

各路线 Unity 已分配内存峰值约131.5–135.7 MiB、保留池峰值223.1–227.1 MiB；这是Unity分配器统计，进程WorkingSet返回0，不能称整个游戏只占这些内存。CPU/GPU timing均未返回有效样本。测试工具仍有采样和输入开销，A/B时段还与素材编码工作有重叠；无截图的办公室专门Quality样本在编码前完成。全记录包含截图/规划长帧，B最大约1066 ms，排除后最大73.373 ms；两者分别保留，不隐去卡顿。固定或约10Hz复核视频均不作为性能证据。

## 最终限制与交付说明

r4 的引擎虚拟输入验收及已标明范围的画面检查通过。尚未完成 r4 实体键盘完整矩阵、现场验听、六区全部门牌四组合逐项截图及其余三人物完整动态附件矩阵；精细握笔当前画面不可分辨。Windows自动化键盘限制与历史用户实体成功记录分列。2026-12-03收尾时窗口工具再次返回 `GetCursorPos failed: 拒绝访问 (0x80070005)`，无法完成当前桌面原生操作；已向用户请求关闭旧窗口并听测，尚未获得本轮新反馈。若内容再次修改并重打包，应重新记录DLL并重跑受影响流程。
## 试玩与分享交付

- 本机入口：[游玩第二人称.cmd](D:/UNITY/游玩第二人称.cmd)。入口已选择上述r4，可继续原检查点。旧窗口若尚未关闭，仍显示旧画面；再次打开入口才会启动新版本。
- 可分享ZIP：[SecondPerson 第一章 Windows](<D:/UNITY/SecondPersonUnity/Builds/ReleaseArtifacts/SecondPerson-Chapter1-Windows-20261203-102528-932-51b0aeeb.zip>)，104,548,183 bytes（约99.7 MiB）；SHA-256 `c236fdfe5830a562b4a391b312245ac1f4f4c0d86a53187fcb33329c64ecaf42`。完整解压后运行StartGame.cmd，无需Unity Editor。
- 游戏包核验：[package-receipt.json](D:/UNITY/SecondPersonUnity/Evidence/Packages/20261203-102528-932-51b0aeeb/package-receipt.json)。ZIP包含184项公开文件，没有UserData、Evidence、测试存档、日志或调试符号。
- 包生成后，本机独立试玩目录额外复制了原Windows的主检查点和备份；两份源与目标哈希一致，分享ZIP保持原哈希。这是本机续玩准备，未把私存放入ZIP或Git。记录：[local-save-carryover.json](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/FinalDelivery/local-save-carryover.json)。
- 旧 `Builds/Windows` 及旧诊断进程因桌面控制受阻仍保持原样。新程序使用独立版本目录，避免替换被占用文件。完成修改的源码、工具、文档和精选游戏画面提交到 `codex/chapter1-review-completion`；原始用户资料和完整证据目录不上传。
- [可公开的实际画面与移动预览](Media/ReviewR4/README.md)；完整测试材料仍在D盘。

发布包冻结后仅整理了文档、公开画面、打包/启动脚本，以及验收源文件行末空白；未修改游戏逻辑、场景或运行资产。包内173项运行文件仍与r4验收源逐字节相同。

独立试玩目录另做了一次打包后 Office 冒烟：PID 18408、exit 0、同DLL，手稿、日志、设置返回和移动流程通过；主检查点及备份前后均为 `605669B07EBCF649664BE5D276B0B0D9F66C7AD3AC4470AE2525B304AB888F00`，默认设置文件仍未创建。记录：[packaged-smoke.json](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/FinalDelivery/packaged-smoke.json)。这是同包额外的隔离引擎输入检查，仍不作为实体键盘证明。

GitHub 交付审阅：[PR #1](https://github.com/slashzyc/Game/pull/1)。源码、文档与精选实际画面均在仓库；Windows ZIP保存在本机D盘供分享。
