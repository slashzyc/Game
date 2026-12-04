# 第一章科幻界面改版

更新：2026-12-04。目标工程 Unity 6000.3.29f1，继续使用工程已有 uGUI / TextMesh Pro；没有引入新 UI 包。

当前发布候选为 r8，最终原图见 [ScifiR8 实机画廊](Media/ScifiR8/README.md)。下文 r1—r6 是按实际版本保留的修改记录；当前包证据从“r8 当前发布候选的实际布局复核”开始。

## 视觉方向

界面取冷白、青蓝、深墨蓝作为结构色，琥珀用于当前行动和方向。使用直角面、细线和较窄的菜单层级。探索画面只呈现一个当前行动：序号、动作、下一步操作及目的地。资源退到右上；Shift 奔跑、Tab 记录、R 视角重置留在左下。

参考来源为用户指定的作品及其官方展示：[Quantic Dream《Detroit: Become Human》](https://www.quanticdream.com/en/detroit-become-human)、[Valve《Half-Life: Alyx》](https://www.half-life.com/en/alyx/)。本项目采用清楚的任务层级、节制的冷色提示和与物件相连的操作入口；没有复制商业游戏的界面贴图、字标、图标或声音。

## 具体改变

- `SciFiHud` 在原有 Canvas 上生成原生分辨率 HUD，保持低清世界和清晰文字分开渲染。
- `ChapterView.SetMission` 接收章节控制器给出的任务。HUD 不推进剧情，也不修改检查点。
- `ChapterView.SetTaskAction` 提供第一人称操作题头、短指令及进度。操作期间隐藏探索准星、普通任务及资源。
- 目的地方向标带距离；有对应的真实 E 提示时，目标 2.15 米内让现有交互标记接替；跨房间门点保留到 0.35 米。长路线名称分为两行。标签避开上方任务和地点行，临时记录反馈优先显示。
- 交互提示使用实际动作：复核第三行、取出 S-17、校准传感器、接通主回路、操作实验台、取出原始介质、核对来源编号、标出实测区间、核对提交版本、作出最后决定。
- 现有菜单、暂停、设置、日志、报告和检视保留原有交互。`UiPalette.ApplyTheme` 迁移旧色和圆角，不替换引用或剧情函数。按钮增加清楚的选择状态；报告只调整颜色和卡片拖拽样式。

## 字号和保留区

Canvas 使用原有 1920×1080 参考尺寸，宽高匹配 0.5。1280×720 和 1920×1080 的 16:9 构图一致。标准任务面板 570×218，大字 620×240；大字模式地点行下移。第一人称操作条为 850×138 / 930×146，底边距 84。第一人称操作控件应避开这块屏幕区域。

当前任务只保留两行操作说明；正文仍在可滚动的菜单和报告中。长标题、任务切换反馈、资源不足提示都需按实际中文字形测量，不能以字符数替代。

## 复核方法

只读工具：`Tools/UiValidation/SciFiUiReadOnlyProbe.cs`，入口 `SciFiUiReadOnlyProbe.Run`，无参数。由主任务在其已运行、未暂停的 Play 会话调用。工具不调整分辨率或设置，不点击、不传送、不推进任务、不写存档。它返回当前帧的文字边界、按钮边界、HUD 保留区和 `issues`。

检查包含：文字截断与首选尺寸超出、不可滚动内容越屏、选中按钮被滚动视口裁切、固定返回区越屏、HUD 元素交叠、HUD 抢占鼠标射线、第一人称操作条压到控件。报告中正常可滚动的内容越出视口单独标记，不作为不可操作故障。

两轮画面检查均以真实游戏画面为依据，首轮发现后修复，再以同一内容复核。每轮最少覆盖：

| 场景 | 720p / 1080p 检查点 | 大字检查点 |
| --- | --- | --- |
| 办公室探索 | 一项当前行动；纸面、角色和门口仍可见；方向、距离与 E 提示不重叠 | 两行任务说明完整；地点行有间距 |
| 朝向背离任务目标 | 屏幕边缘箭头方向正确，任务面板不盖导航标签 | 标题和距离不截断 |
| 第一人称手稿 / 校准 / 安装 | 仪器控件可点击，屏幕下方操作条不压住关键控件 | 取消入口完整；进度与短指令完整 |
| 暂停与设置 | 固定返回入口一直可见，滚动仍能到达末项 | 720p 中选中项目与返回键均可见 |
| 报告工作台 | 卡片、槽位、选中状态和拖拽影像可区分 | 长中文、提交与返回仍能操作 |
| 对话与检视 | 讲述者及物件可见，正文与按钮列分开 | 正文可滚动，动作按钮不裁切 |

几何检查与离线编译不是画面通过或正常操作通关证据。实机截图及两轮审查结果由本次集成验收记录补充。

## 第一人称仪器外观

`FirstPersonTask.Art.cs` 为操作面板添加仪器外形：金属边框、固定螺钉、读数窗、S-17 触点和握持壳、卡扣、三路电源拨杆及状态灯、调节刻度、档案介质与读槽、手稿和署名纸面。仅画面依照当前阶段变化；输入命中矩形、完成阈值、扣费、提交和剧情保留在任务主体中。

本轮任务面板是固定于第一人称观察画面的 Screen Space Overlay，不是世界空间 Canvas。所有新装饰不接收鼠标射线，既有手动矩形命中继续生效。装饰使用 uGUI 几何，不加载新的贴图或商业资产。

## 两个只读检查入口

`SciFiUiReadOnlyProbe.Run()` 观察当前 HUD、菜单、对话、检视及报告布局。`InstrumentUiReadOnlyProbe.Run()` 要求已通过正常游戏进入第一人称任务，观察 `FieldTaskCanvas/TaskSurface` 上的 DragPiece、DropSocket、DialTrack、DialHandle、LatchPad、PowerSwitch、SignatureLine、CancelButton 等实际命中矩形，并检查它们与屏幕操作条是否交叠。

主任务持有的 Play 会话运行时，可通过现有 Unity CLI 加载工具，不把检查脚本导入游戏 Assets。例如：

```powershell
& 'D:\UNITY\Tools\UnityCLI\unity-d.ps1' command script run --project-path 'D:\UNITY\SecondPersonUnity' --format json --result-only -- --file 'D:\UNITY\SecondPersonUnity\Tools\UiValidation\SciFiUiReadOnlyProbe.cs' --entry SciFiUiReadOnlyProbe.Run --args '[]' --timeout 20
& 'D:\UNITY\Tools\UnityCLI\unity-d.ps1' command script run --project-path 'D:\UNITY\SecondPersonUnity' --format json --result-only -- --file 'D:\UNITY\SecondPersonUnity\Tools\UiValidation\InstrumentUiReadOnlyProbe.cs' --entry InstrumentUiReadOnlyProbe.Run --args '[]' --timeout 20
```

这两个入口均不调整分辨率/字号、不发送输入、不改剧情或存档。画面尺寸与大字组合由主任务先按正常设置操作到位。工具返回的 `issues` 应与同一帧截图一起审查；例如滚动内容部分不可见并不意味着按钮无法滚动到达。

整体探针将 UnityEditor 专用的暂停和 GameView 尺寸读取放在 `#if UNITY_EDITOR` 中；仪器探针没有 UnityEditor 依赖。若要复用到原生包诊断，观察代码本身可运行于 Runtime，但这两份 Tools 文件不会自动进入发布包。

## 首轮实际画面复核

首包：`Builds/ReviewRelease/scifi-20261204-r1`。本轮实际读取了正常运行的办公室、第一人称手稿和走廊三张 1280×720 标准字截图；没有把这三张图扩大为全部设置组合通过。

- 办公室任务序号、主行动、说明、资源、地点、E 交互及底部键位提示可读，任务信息没有压到手稿入口。
- 走廊“沿中央走廊 / 前往实验室”的两行路线和距离完整；导航标签没有压住当前角色或左上任务信息。
- 手稿公式的等号被投放槽盖住，原因是原先用一个包含空格的居中文本定位公式。修订为左右独立标签，投放槽位置和命中范围保持不变。
- 手稿面板初始反馈与底部操作指令重复。任务主体将初始反馈留空，保留错误和操作过程反馈，主要动作说明由底部承担。

证据目录：`Builds/ReviewRelease/scifi-20261204-r1/Evidence/Acceptance/acceptance-scifi-r1-office-scifioffice/20261204-051604-220-ScifiOffice/`，文件为 `0005-office-new-mission-hud.png`、`0014-task-Manuscript-first-person.png`、`0050-corridor-service-spine.png`。

两份只读检查工具已对本地 Unity 6000.3.29f1 及项目实际程序集完成离线编译；日志为 `Evidence/UI/ScifiProbeCheck/probe-compile.log`。这验证工具可编译，并非已经执行所有布局组合。

## 同包独立版布局补充验收

为现有 `Quality` 验收新增 `Assets/SecondPerson/Acceptance/AcceptanceScifiLayout.cs`，入口 `AcceptanceScifiLayout.Run()`。准备阶段仅存 Tools 的 `.pending` 文件，主任务随后移入 Acceptance 并接在 Quality 之后；它不创建新的验收 host 或输入设备。

测试通过正常设置菜单依次选择 1280×720 / 1920×1080 与标准字 / 大字，共四组合。每组捕获设置首页、视角与操作页、暂停、主任务 HUD、未完成手稿、无效投放反馈、报告工作区、报告缺口回应；实际点击每个返回入口，取消手稿后确认任务仍未完成。报告检查基于此时未完成首任务的工作区，不能冒充已排满证据的最终报告验收。

全部改变经过 `AcceptanceInputDriver` 的虚拟键盘、鼠标、拖拽和滚轮，再进入正常游戏循环；没有偏好字段、Phase、Model、人物位置或按钮事件的直接写入。测试前后比较章节状态，最后仍通过设置按钮恢复进入时的显示与字号。几何警告单独输出，不把可滚动内容位于视口外直接判作故障。

文件输出到当前 `AcceptanceRun.RunDirectory/ScifiLayout/`，包括各帧截图和几何 JSON，以及 `layout-matrix-result.json`；记录实际包 Assembly-CSharp.dll 的 SHA-256。准备脚本已完成离线编译，尚未以编译成功充当实际矩阵通过。

## 第二轮实际画面复核

首轮修订后读取 `scifi-20261204-r2` 中 B 路线的 12 张实际画面：手稿、取出传感器、校准归零、电源、安装、采样、原始介质、独立来源、边界标记、组装报告、已提交报告及会议投影。截图均为 1280×720 标准字，本次不扩大为大字或 1080p 通过。

- `0039-task-Manuscript-first-person.png`：左右公式均独立可见，等号不再被槽遮住；初始反馈空白，动作说明保留在底部，首轮两处修订通过画面复核。
- 传感器触点、卡扣、三路拨杆、修正刻度、介质与保存槽在正常任务画面中可分辨；操作和取消文字清楚，底部指令没有遮住控件。
- `02-assembled-B.png` 与 `04-submitted-B.png`：工作台四类区域、当前选择和底部按钮可区分，长内容由滚动容器承载；没有把底部未滚动到的内容判作裁切故障。
- 新发现：`0267-task-Boundary-first-person.png` 的数值标签来自空格排版的整串文本，292 / 302 与发光区两端不对齐。待以固定短标签和同一温度坐标轴修正；不改投放目标或成功阈值。

证据根：`Builds/ReviewRelease/scifi-20261204-r2/Evidence/Acceptance/acceptance-scifi-r2-b-scifib/20261204-052330-106-ScifiB/`。报告图片位于其 `Reports/report-20261204-052655-974/` 子目录。该路线在评审 NPC 前的测试站位碰撞处退出，因此这些画面不代表本包完整通关或署名画面通过。

### 边界刻度的针对性修订

根据第二轮实图，`FirstPersonTask.cs` 中整串空格刻度拆成 286、292、302、308 四个固定标签；`FirstPersonTask.Art.cs` 的装饰轴使用相同映射：286 K 对应 x=-198，每 K 增加 28 个 UI 单位。于是 292 K / 302 K 正好落在既有实测区间 x=-30 / x=250 两端。数字下移至 y=-96，为端点留出间距；大字采用 30 号。现有拖动块、投放槽、实测范围矩形与任务成功条件没有修改。

源码修订已交给统一 r4 候选构建，尚待该包的实际 Boundary 任务画面复核；不将坐标核对记为实机画面通过。

## r3 布局补充的测试误报

r3 的首组 720p 标准字已实际完成设置、HUD、手稿无效投放与取消、报告缺口回应，并通过正常按钮返回 Explore。该组几何输出 `warningCount=0`。实际复看设置操作页、手稿错误反馈、报告缺口回应三图，文字和返回入口清楚。

随后补充验收将整份 GameState JSON 必须原样不变作为断言，误把正常报告关闭时的自动存档站位更新判成“报告改变剧情”。对隔离主档及 `.backup` 的只读比对证明，唯一差异为 SafeX、SafeY、SafeZ、SafeYaw；所有剧情字段与 Workspace 都相同，任务仍为 1。实际状态路径是 Report → Journal → Explore，退出没有失败。

修正仅在 `AcceptanceScifiLayout.cs`：保留全部剧情字段逐项相等保护，将 SafeRoom / SafeX / SafeY / SafeZ / SafeYaw 单独作为存档位置元数据；每次真实关闭报告后，严格检查它们与当时 Player.SafePosition、角色朝向和 RoomAt 对应，误差不超过 0.0001。每项原始差异及完整前后状态写入结果。手稿取消仍要求整份 Domain 原样不变。没有放宽资源、证据、实验、报告版本、任务、结局或交互成功条件，也没有改动产品保存行为。

r3 历史结果保持失败记录；修正后的矩阵须由新统一候选包重新运行，不能回填为 r3 全矩阵通过。

## r4 四组合布局验收与两处行高修订

r4 独立版完成四组合、32 张截图及几何记录，结果为 `passed_engine_virtual_input_matrix_with_layout_warnings`；真实返回、取消和报告关闭流程通过，原 1920×1080 标准字恢复成功。完整剧情事实不变，原始差异仅为真实自动存档的 SafeX/Y/Z/Yaw；r3 的测试误报未再出现。

实际复看 720p 与 1080p 大字的设置、HUD、未完成手稿和报告图。任务、资源、E 入口、手稿操作与取消均清楚，任务条没有压住手稿控件。几何检查共 8 条重复警告，归为两处：

1. 大字设置滑杆的名称和数值字体 32，真实首选高 46.34，原框高 42。已只将大字文本框增高到 50；字号、滑杆、数值与事件不变。
2. 责任说明槽的原句在大字下将最后一个“定”字折入下一行，首选高 76.86，原框高 35.51。已改为“提出、执行、核查与决定”，保持 26 号大字；大字说明区域增至约 42.61，滚动区上沿由 0.71 降至 0.69，给放入的卡片留出间距。标准字号的锚点仍保持原值。

这两处修改针对实际画面与首选字形高度，没有缩小字体、关闭警告或扩大检测容差。待 r5 同包矩阵重新确认。r4 证据：`Builds/ReviewRelease/scifi-20261204-r4/Evidence/Acceptance/acceptance-scifi-r4-layout-quality/20261204-054020-966-Quality/ScifiLayout/layout-matrix-result.json`；该包程序集 SHA-256 为 `994402CD28280FD7FC476E90C911442DBE2FD70BD96D303127D8C67D8A861B09`。


## r5 同包画面复核与原图画廊

本轮从 `Builds/ReviewRelease/scifi-20261204-r5/Evidence/Acceptance/` 读取实际独立程序截图。Office、A、B 已完成的运行结果均为 `passed_engine_virtual_input`，程序集 SHA-256 同为 `9290C80D2AC2C4F21012A0EF3E77061253570C2CF9B480536180CC47494E7F7B`。这是隔离配置下经过正常玩家循环的引擎虚拟键鼠验收，不等同于实体键盘验收。

实际复看 Office 的 HUD 和未完成手稿；A 的六区、校准归零、实测区间、投影、署名前纸面、结局首屏；B 的原始介质、有限署名前纸面及结局首屏。上述图片为 1280×720 标准字。

- `ScifiA/0238-task-Boundary-first-person.png`：286、292、302、308 数值与刻度对齐，292 / 302 正对青色区间端点。此前空格排版导致的错位已在当前包实际画面消失，投放区域未改。
- Office 的手稿公式、目标空位与负号互不遮挡；初始动作指令集中在底部，独立反馈区在操作前保持空白。
- `ScifiB/0231-task-Archive-first-person.png`：原始介质、只读槽、保持 E 和取消入口均可辨，底部任务条不压住仪器。
- A / B 的署名前画面分别显示委托说明和有限责任说明，纸面起落笔区和取消入口完整；结局首屏正文与继续入口可读。这里的署名画面仅确认操作界面呈现，不替代三维手指、笔尖接触动画的专项判断。
- 六区正常探索中的当前行动、资源和方向提示可读。会议投影保持短摘要；人物在某些探索角度会遮住部分投影，完整报告仍由终端打开，未把截图中被人物遮住的行宣称完全可读。

已将 11 张原 PNG 按字节复制到本机历史目录 `Docs/Media/ScifiR5/`（不随最终 Git 提交），覆盖六区、三项操作、投影和署名。每张均保留原图完整画幅，附原始相对路径、PNG SHA-256 与统一构建身份；没有裁切、调色或放大。当时预留清晰办公室图及四组合复测；r5 随后的实际矩阵与修正记录见下文。此历史图册不作为最终包的验收依据。


### r5 四组合复测与未激活层级修正

r5 的独立 Quality 补充已完成 32 张截图及四种分辨率/字号组合，结果为 `passed_engine_virtual_input_matrix_with_layout_warnings`，共 4 条警告；设置滑杆名称和数值不再报警。真实返回、取消、报告关闭与原显示状态恢复通过，剧情事实保持不变。

余下 4 条都来自大字责任说明。实际图仍显示旧句“谁提出、执行、核查和决定”，末尾“定”单独换行；几何记录仍为旧文本框高 35.51、首选高 76.86。不是字体尾部带来的假警告，而是上一轮应用路径没有运行。

只读核对 `ChapterOne.prefab`：slotContents[3] 正确连接到“责任说明/可滚动区域/Viewport/Content”，报告工作台根默认不激活。`SetLargeText` 在打开工作台之前以及设置页面调用；原 `GetComponentInParent<ScrollRect>()` 排除了 inactive 层级，导致短文案和高 42.61 的调整一起跳过。现只改为 `GetComponentInParent<ScrollRect>(true)`，字号、原拟定布局、卡片逻辑和探针阈值均未改。

r5 历史警告保留；修正需由 r6 实际矩阵确认。证据：`Builds/ReviewRelease/scifi-20261204-r5/Evidence/Acceptance/acceptance-scifi-r5-layout-quality/20261204-060317-205-Quality/ScifiLayout/layout-matrix-result.json`；实图 `015-1280x720-large-report-workspace.png`、`031-1920x1080-large-report-workspace.png`。


## r6 历史候选布局矩阵

r6 同一 Windows 独立包完成 1280×720 / 1920×1080 × 标准 / 大字四组合，每组八种界面，共 32 张 PNG 与 32 份几何记录。结果 `passed_engine_virtual_input_matrix`，`warningCount=0`，没有失败或恢复失败。进入时的 1920×1080、标准字、窗口模式已通过正常设置菜单恢复。完整剧情事实保持相等，原始状态差异只有真实存档的 SafeX/Y/Z/Yaw。

实际复看两种分辨率的大字报告和视角设置页：责任说明已正确显示“提出、执行、核查与决定”，保留 26 号字、单行，无末尾孤字。实测文本框高 42.612，首选字形高 37.65，几何与画面一致；卡片滚动区域从说明下方开始。灵敏度名称与数值保留 32 号字，实际框高足够，滑杆、反转项及返回入口清楚。另看大字 HUD 和未完成手稿，当前行动、资源、操作与取消入口没有重叠。

证据根：`Builds/ReviewRelease/scifi-20261204-r6/Evidence/Acceptance/acceptance-scifi-r6-final-quality/20261204-061212-283-Quality/ScifiLayout/`。实际修复对照为 `010` / `026` 的 settings-controls 和 `015` / `031` 的 report-workspace；结果文件 `layout-matrix-result.json`。

该包 Assembly-CSharp.dll SHA-256：`F310E8A47CAF0F430EE058B1BA93F824CC485E09AC737A4D3C69B18E9A730714`。以上为独立版的引擎虚拟键鼠矩阵；报告截图是未完成首任务时的工作区，其结论不扩展为已排满证据卡的大字报告验收。最终画廊另收录本包正常路线画面，历史 r5 原图留在本机而不冒充 r6。


### r6 正常路线画面

C 路线在同包完成，结果为 `passed_engine_virtual_input`。实际复看其六区探索、手稿、校准归零、原始介质、边界标记、会议投影以及保留意见结局和归档页。边界数值仍准确落在对应端点；归档介质、只读槽与取消入口可读。保留意见结局明确保留空白签名线的语义，归档页的继续查看、报告和返回标题入口完整。

C 来源：`Builds/ReviewRelease/scifi-20261204-r6/Evidence/Acceptance/acceptance-scifi-r6-final-scific/20261204-061502-642-ScifiC/`。保留意见结局为 `0311-ending-C-first-page.png`，归档页为 `0317-ending-C-actual-branch-review.png`。这些记录不借用 r5 的旧通过结果。

r6 历史图册位于本机 `Docs/Media/ScifiR6/`，共 12 张同包截图及逐项 SHA 校验；该目录与 r5 一并保留本机，不随最终 Git 提交。


A 路线随后在同一 r6 包完成。实际复看 `0314-signature-partial-uncommitted.png`、`0325-signature-before-full-stroke.png` 和 `0330-ending-A-first-page.png`：中途松手反馈与重新起笔提示完整，委托说明、签名起落笔区和离开入口可读，结局首屏正文与继续入口正常。来源目录 `Builds/ReviewRelease/scifi-20261204-r6/Evidence/Acceptance/acceptance-scifi-r6-final-scifia/20261204-062010-752-ScifiA/`。

ScifiR6 图册现已收齐 12 张，署名图为第 11 项、1080p 原生办公室为第 12 项。全部原图与复制件 SHA-256 再次匹配。该版本现为本机历史，公开索引改用后续 r8；ScifiR5 / ScifiR6 仅保留文字路径及本机文件。


B 路线也在同一 r6 包完成，状态 `passed_engine_virtual_input`、1280×720 标准字、程序集 SHA 与上文一致。实际复看 `0355-signature-before-full-stroke.png`、`0360-ending-B-first-page.png`、`0365-ending-B-actual-branch-review.png`：有限范围和责任说明清楚，署名操作/取消入口完整，有限签名结局与实际记录页正文、继续查看和报告入口可读。来源目录 `Builds/ReviewRelease/scifi-20261204-r6/Evidence/Acceptance/acceptance-scifi-r6-final-scifib/20261204-062422-584-ScifiB/`。

至此 r6 UI 侧的实际复核完成：同包四组合 32 图零几何警告，六区与主要操作画面、A/B 署名及 C 保留意见/归档页均已查看。图库维持 12 张，未因后续复核增加重复图片；运行时产品文件保持冻结。移动连续性、真实帧时间、音频和跨进程续读由对应专项记录负责，静图不替代这些判断。


## r8 当前发布候选的实际布局复核

最终发布候选已转为 r8。r6 的 UI 通过记录按版本保留；后续独立移动检查发现的奔跑资产问题由移动专项修正并重建，因此 r6 图片不充当当前包证据。

r8 同包 Quality 已完成 720p / 1080p × 标准 / 大字四组合，32 张 PNG 与 32 份几何记录齐全：`passed_engine_virtual_input_matrix`、`warningCount=0`，原显示模式和字号恢复成功。实际重新查看两种分辨率的大字责任说明、视角设置及原生 1080p 办公室，责任短句单行、灵敏度名称/数值完整，取消/返回入口清楚。结论来自 r8 新图，未复用旧版截图。

证据根：`Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-quality/20261204-070150-218-Quality/ScifiLayout/`。程序集 SHA-256：`67182C4CB55803B76D5C8911C92AC62821F58A20F9F60B2DB5B70446C57F322E`。这是独立版的引擎虚拟键鼠矩阵；首任务未完成报告的布局结论仍不替代已排满证据卡的大字报告验收。

当前实图入口为 [ScifiR8 画廊](Media/ScifiR8/README.md)。路线截图按对应阶段实际完成后收录，原图保留源路径、逐项 SHA 和画面范围；全部来自 r8，未以其他版本图补位。


### r8 正常路线画面复核

C 路线在同一 r8 包完成后，实际复看六区、手稿、校准归零、区间标记、已提交报告工作台、会议投影及保留意见结局。方向与任务条可读；公式与投放槽没有遮挡；292 / 302 数字对齐目标端点；报告责任说明和材料卡片没有重叠。此 C 路线包含未消除偏差和资源用尽的情况，画面按实际状态保留这些限制，并仍引导玩家保存原始材料。没有将这组图描述为已完成正确校准的 B 路线。

C 证据：`Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scific/20261204-070336-310-ScifiC/`；已提交报告为 `Reports/report-20261204-070709-225/04-submitted-C.png`，结局为 `0338-ending-C-first-page.png`。图库中的这些画面均由本包原图复制；其后加入同包 A 署名，最终共 12 张。


A 路线同包完成后，实际复看 `0292-signature-partial-uncommitted.png`、`0303-signature-before-full-stroke.png`、`0307-ending-A-first-page.png`：委托责任说明、纸面起落笔区、收笔反馈与取消入口清楚，结局首屏正文和继续入口正常。来源：`Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scifia/20261204-070839-399-ScifiA/`。

r8 原图画廊已收齐 12 张（六区、三项操作、报告、署名、设置），每项原图和复制件 SHA-256 一致。根 README 与当前视觉说明都链接 ScifiR8；ScifiR5 / ScifiR6 原文件保留本机并由 `.gitignore` 排除，历史图片没有改名冒充当前版本。移动预览已由本包 Motion 原始帧和时标导出，详情见下方；静图结论不替代移动连续性或实际帧时间测量。


B 路线在同一 r8 包完成，实际复看 `0334-signature-before-full-stroke.png`、`0339-ending-B-first-page.png`、`0345-ending-B-actual-branch-review.png`。有限范围和责任说明、署名起落笔与取消入口完整；有限签名结局和实际记录页正文、报告与继续查看入口可读。来源：`Builds/ReviewRelease/scifi-20261204-r8/Evidence/Acceptance/acceptance-scifi-r8-final-scifib/20261204-071227-388-ScifiB/`；其结果为 `passed_engine_virtual_input`，1280×720 标准字，程序集 SHA 与当前候选一致。

当前 UI 交付已完成：r8 四组合 32 图零几何警告、六区与三类路线相关界面的实际复核，以及 12 张同包原图画廊。后续原生输入、移动视频、跨进程续读与最终打包结果由总验收记录补充；这里不将静图当作这些项目的通过证据。


r8 [移动实机预览](Media/ScifiR8/scifi-movement-final.mp4) 已加入图册；[时标和校验信息](Media/ScifiR8/scifi-movement-final.json)记录 418 源帧/418 解码帧、42.9925711 秒实际跨度、约 10 Hz 采样、无音轨。仅核对生成元数据、源序列及文件 SHA，没有把此采样视频当作原生帧率、音频或性能验收。MP4 SHA-256：`12FD23B7CF536AD671B67C41AD020785EBE9B0E26871628F98FC2AC4CBFECC11`。源序列与成片信息已并入画廊 manifest；`.ffconcat` 中间文件留本机并忽略上传。
