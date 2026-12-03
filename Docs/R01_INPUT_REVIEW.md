# R01：Windows 独立版输入诊断

审查日期：2026-12-03（America/New_York，美国东部时间）。本轮仅处理 R01，R02–R15 未在本轮实施或验收。本报告区分用户实体键盘反馈、自动化窗口操作、独立版诊断记录和源码审查。

## 当前结论

用户已确认：同一正式发布包的隔离副本中，实体键盘 E、Esc、Tab、WASD、Shift+W 可以操作。该结论是**用户报告**，不是开发助手独立测量的按键、速度或全部恢复流程证明。

开发助手在基线副本复现了自动化 `e`、`Tab`、`Escape` 均未触发相应游戏界面。随后在独立开发诊断版中，通过鼠标正常读取检查点进入办公室，再依次发送 `e`、`Tab`、`Escape`、`w`、`Shift_L+w`。固定日志快照中没有记录到这些游戏键的 Input System 状态变化，也没有对应 Action 回调；探索状态、焦点及输入启用状态正常。

追加实体对照后，同一诊断进程实际记录到 S 的一次按下/抬起、对应 Move 回调，以及 Tab 的四次按下/抬起、对应 Journal 回调。日志显示日志界面往返、报告工作台往返，以及 Tab 松开后等待输入归零的门控解除。这证明观察器能捕获键盘事件，且本包的 Tab 接收、Action 和状态处理链路工作。

同一诊断进程中，自动化 Tab 没有进入观察器可见的 Input System 状态事件，实体对照的 Tab 则有完整记录。因此本次差异已缩小到 CUA 至 Unity 输入事件接收之前的路径，不能归因于本次已正常工作的 Journal Action 或等待归零门控。具体 Windows 或工具内部原因仍未定位，不修改产品输入逻辑来迁就工具。

用户的“都响应”反馈仍作为用户报告保留。诊断记录没有 E、Esc、W/A/D、Shift，亦没有 Inspect 或 Settings 阶段；不能将这些项目或完整恢复矩阵改成日志验证通过。第一轮反馈与日志覆盖不一致，曾有同名游戏窗口混淆的可能，但未证实。本轮保留差异记录，不将它解释为用户操作错误或游戏输入失败。

## 版本身份与隔离范围

| 项目 | 记录 |
| --- | --- |
| 工程 | `D:\UNITY\SecondPersonUnity` |
| 工作分支 | `codex/r01-input-diagnostics` |
| 修改前基线提交 | `215550721a1a3073e87939871cda747bbe06c879` |
| Unity / Input System | `6000.3.29f1` / `1.20.1` |
| 正式程序集 SHA-256 | `B25F950FBA091C8ED21316EEA40EF4D88316FD260D54367B4EE72E6C6AD71448` |
| 同包基线副本 | `Builds/InputAcceptance/20261203-073154/SecondPerson.exe` |
| 新开发诊断程序 | `Builds/InputAcceptance/R01-diagnostic-20261203/SecondPerson.exe` |
| 诊断程序集 SHA-256 | `BDD53F979A64745B37BE4691181069A7C4F07300BEE673BDC8DD1188103E8090` |
| 诊断 EXE SHA-256 | `422066480148F2688A552210D010008BCC5C212B1CABC28DB190AC527AC1C7D9` |
| 诊断 buildGUID | `41a1ddfc0f08400fb6887a224e00eeea` |
| 诊断构建完成 | 2026-12-03 02:42:32（美国东部时间）；UTC `2026-12-03T07:42:32.5776308Z` |
| 构建结果 | Succeeded；0 errors、0 warnings；304,763,898 bytes |
| 诊断模式 | Development；没有开启脚本调试或连接 Profiler；另须显式 `-input-diagnostics` 参数 |

诊断包与正式包的程序集不同。诊断包结果必须按上表身份记录，不能自动算作原正式包已完成同样的内部观测。正式包没有被本次诊断构建覆盖。

所有证据路径均以工程目录为根。基线清单为 `Evidence/R01/20261203-073154/manifest.json`，新构建报告为 `Builds/InputAcceptance/R01-diagnostic-20261203/input-build.json`。

## 存档保护

先复制并校验 Editor、正式 Windows 包的主检查点及 `.backup`，备份位于 `Evidence/R01/20261203-073154/OriginalSaves`。两个试玩副本使用各自程序目录下的 `UserData/Saves`，只从保护副本复制初始检查点，没有改写人物坐标、剧情事件或结局来推进测试。

| 原文件 | 备份时 SHA-256 |
| --- | --- |
| Editor 主检查点 | `6D348C08D6245D3D23A399153D5AEBCCC91A59DEF0AAB336D26EED29973822C6` |
| Editor `.backup` | `4688827AF654B251A09058B8F28752EE2524772AFB73225DD6A19798C4FCD1F4` |
| 正式 Windows 主检查点 | `605669B07EBCF649664BE5D276B0B0D9F66C7AD3AC4470AE2525B304AB888F00` |
| 正式 Windows `.backup` | `605669B07EBCF649664BE5D276B0B0D9F66C7AD3AC4470AE2525B304AB888F00` |

本轮终检已完成：`Evidence/R01/20261203-073154/final-save-check.json` 中四个原文件均为 `unchanged: true`，终检 SHA-256 与上表一致。正式 Windows 程序集仍为上文的 `B25F950F…71448` 完整校验值；产品 `LabSession.cs`、`ChapterControls.inputactions`、`PlayerMotor.cs` 没有字节或提交差异。本次隔离测试没有覆盖正式进度。后续仍不得用旧备份覆盖用户产生的新进度。启动工具遇到已有隔离存档时，会拒绝再次复制覆盖；省略 `CheckpointDirectory` 可继续隔离副本现有进度。

## 已执行检查

| 检查 | 状态 | 实际依据与范围 |
| --- | --- | --- |
| 同包实体 E、Esc、Tab、WASD、Shift+W | 通过（用户报告） | 用户回复“测试完了，是的”；未采集该时段诊断日志，不推算移动速度 |
| 同包自动化 E、Tab、Esc | 受阻 | 窗口操作调用执行后，办公室仍在探索，没有打开手稿、日志或暂停 |
| 正式存档终检 | 通过 | Editor 与正式 Windows 主档及 backup 四份 SHA-256 均与进入时一致；见 final-save-check.json |
| 诊断组件编译与构建 | 通过 | 独立构建报告 0 errors、0 warnings；这不是玩法通过证明 |
| 独立版观察器自动挂载 | 通过 | 实际生成 build、configuration、heartbeat；后续也捕获到 S、Tab 的状态事件和 Action |
| 诊断版鼠标读取检查点 | 通过 | 正常标题菜单点击后由 Title 进入 Explore，目标为 `handwritten_derivation` |
| 诊断版自动化 E、Tab、Esc、W、Shift+W | 受阻 | 自动化固定区间内 0 raw_keys、0 action；同进程实体 Tab 阳性对照进一步支持自动化接收限制 |
| 诊断版实体 S 输入链路 | 通过（限定输入接收） | 一次按下/抬起与 Move Started/Performed/Canceled；帧样本 move=(0,-1)；未记录位移或测量步速 |
| 诊断版实体 Tab 与日志往返 | 通过 | 四次按下/抬起及 Journal 回调；实际 Explore→Journal→Explore→Journal；最后一组 Tab 在 Report 中不引起探索快捷键跳转 |
| 日志返回后的等待归零 | 通过 | Journal→Explore 时 waitingForNeutral=true，Tab 抬起同帧变为 false，下一次 Tab 可再次打开 Journal |
| 报告工作台往返 | 通过（限定界面状态） | Journal→Report→Journal→Explore，workbenchOpen 随进入/退出改变；不代表报告内容或提交规则已验收 |
| 失焦暂停、恢复后 Tab | 通过（限定子项） | focused=false 时进入 Pause、timeScale=0；恢复 Explore 后实体 Tab 打开 Journal。无 Esc 事件，不能记作 Esc 暂停通过 |
| Alt+Tab 组合及其他恢复按键 | 未测 | 状态记录证明失焦/恢复，不能单独确认触发失焦的组合键或全部恢复按键 |
| 读档后 S、Tab | 通过（限定两键） | 同进程从正常读档进入探索后捕获到两键与对应 Action；不扩展为全部按键通过 |
| 诊断版 E、Esc、W/A/D、Shift | 未测（未取得本包可归属记录） | 用户广义反馈为“都响应”，固定诊断日志没有这些键；两类证据分别保留 |
| 设置返回后键盘 | 未测 | 本包固定日志无 Settings 阶段，不能将用户广义反馈算成完整流程记录 |
| 检视退出后键盘 | 未测 | 本包固定日志无 E 或 Inspect 阶段，尚无可归属流程证据 |

此表使用通过、失败、受阻、未测四种状态。通过项限定于表内实际证据范围；当前没有证据将产品输入标为“失败”，完整 R01 恢复矩阵也尚未全部通过。本轮不再重复请求更多实体按键，保留尚未覆盖的项目。

## 自动化阶段固定证据

固定副本：`Evidence/R01/20261203-073154/automated-before-manual.jsonl`。

- SHA-256：`5A418E6F2ED1B7E3A1F2206FA75B42803AA9E7F861F4BB780C530323E88588F5`。
- 区间：美国东部时间 2026-12-03 02:43:12 至 02:44:28；对应 UTC `07:43:12.0091491Z` 至 `07:44:28.8509494Z`。
- 52 条记录：1 build、1 configuration、3 focus、39 heartbeat、8 state_changed。
- 0 条 `raw_keys`，0 条 `action`，0 条 `input_update`。
- 配置中 Keyboard 为 native、enabled、current；更新模式为 `ProcessEventsInDynamicUpdate`。
- Move、Fast、Interact、Journal、Pause 的 Action 和 Map 均启用，无设备限制，已解析到对应键盘控件。
- 鼠标读取检查点后的第 5917 帧已是 Explore；第 5919 帧起快捷键等待期已过。其后记录显示 focused=true、waitingForNeutral=false、workbenchOpen=false、Model 存在、会话启用、目标为手稿。
- 最后记录到第 12185 帧，证明观察器持续更新；这些帧数不用于推导 FPS 或性能。

汇总文件：`Evidence/R01/20261203-073154/automated-summary.json`。汇总器只统计记录，不自动作通过或失败判定。自动化按键来源由对应 CUA 调用记录确定，JSONL 自身不包含可靠的“人手/工具”来源标签。

后续实体测试必须使用独立快照与明确时间区间。不得把仍在追加的日志整体覆盖到此固定自动化快照中，或将两个来源混成一个通过结论。

## 实体对照固定证据与覆盖差异

实体阶段快照是同一进程从启动开始累计的日志，包含前述自动化阶段。它们独立保存，未覆盖自动化快照；下述计数不能与自动化计数相加。

### 第一轮：用户报告与本包记录未完全匹配

固定副本 `Evidence/R01/20261203-073154/with-manual-control.jsonl`，SHA-256 为 `04E74CAB1EDAD668DCF90B75D021FF040A61E8EE26AFB85C5B646CDFBC606D36`；汇总为同目录的 `manual-summary.json`。

用户回复“测试完了，都响应”，但截至美国东部时间 02:48:57 的 193 条累计记录仅含 2 条 raw_keys 和 3 条 Action：S 按下一次、抬起一次，以及 Move Started、Performed、Canceled。S 按下时为 Explore、focused=true、waitingForNeutral=false，处理后 move=(0,-1)。这提供局部正向对照，没有证明所有按键、位移或步速。

同一快照还有 Explore→Pause→Explore，Pause 与失焦同时出现；没有 Inspect、Journal、Settings，也没有 E、Tab 或 Esc。不能以用户总体反馈替代缺失的本包流程记录。同名窗口混淆曾作为待查假设；随后关闭基线副本，并确认正式版已最小化，让诊断版成为唯一可见游戏窗口进行追加确认。窗口混淆本身并未被证明。

### 第二轮：唯一可见诊断窗口中的 Tab 链路

用户追加回复“已打开”。固定副本 `Evidence/R01/20261203-073154/focused-manual-control.jsonl`，SHA-256 为 `53071E460E6FD4F338D3D6731DD6B6F64EDB1415655CAE7CB1E0B4855B84643F`；汇总为同目录的 `focused-manual-summary.json`。

该累计快照截至美国东部时间 02:52:13（UTC `07:52:13.8353899Z`），共 330 条记录、10 条 raw_keys、15 条 Action、10 条 input_update。沿用相同 buildGUID、程序集 SHA-256 和进程 PID 10996。

- S 仍为一次按下、一次抬起，与第一轮相同；不是新增移动测试。
- Tab 新增四次按下、四次抬起；Journal 的 Started、Performed、Canceled 各四次。
- UTC 07:52:01 恢复 Explore；07:52:02 的 Tab 原始事件后同帧进入 Journal。
- 下一次 Tab 返回 Explore 时 waitingForNeutral=true；在 UTC 07:52:02.823 的抬起事件后，同帧门控变为 false。07:52:03 的下一次 Tab 可再次进入 Journal。
- 随后 Journal→Report→Journal→Explore，Report 时 workbenchOpen=true，退出后为 false。Report 中的第四组 Tab 虽有 Journal Action 回调，但没有立即改变 Phase，符合工作台接管输入的边界；不能误记成探索快捷键失效。
- 快照仍没有 E、Esc、W/A/D 或 Shift 事件，没有 Inspect 或 Settings 阶段。

由同进程的“自动化 Tab 无状态事件”与“实体 Tab 有状态事件、Action、状态变化”对照，可以把本次差异限定在 CUA 至 Unity 状态事件接收之前。日志不能进一步识别具体的 Windows 消息、驱动或工具实现原因。产品逻辑保持不变，R01 未覆盖项继续保留。

## 源码核查与最小修改

`LabSession.Awake` 统一启用输入；暂停、恢复、读档和检视流程没有主动禁用这些 Action。`waitForNeutralInput` 只阻挡探索移动、Look 与 E，Tab/Esc 的处理在它之前，因此不能用该门控解释三种快捷键共同持续失效。`Resume` 的快捷键忽略期约为 1–2 帧，不是持久关闭输入。报告工作台打开时会在会话 Update 中提前返回，诊断记录因此单独包含 `workbenchOpen`。

本轮没有改动上述产品输入设计、按键绑定或剧情规则，只新增四个诊断工具源码文件及一个 Unity 元文件：

| 文件 | 用途 |
| --- | --- |
| `Assets/SecondPerson/Runtime/LabSession.InputDiagnostics.cs` | 仅开发模式编译、显式参数开启的只读观察器 |
| `Assets/SecondPerson/Runtime/LabSession.InputDiagnostics.cs.meta` | Unity 脚本资源标识 |
| `Tools/Native/BuildInputDiagnostics.cs` | 构建到新的 `Builds/InputAcceptance` 子目录；拒绝覆盖已有 EXE |
| `Tools/Native/Start-InputDiagnostics.ps1` | 从隔离目录启动诊断版，日志与临时路径放在 D 盘，可复制保护后的初始检查点 |
| `Tools/Native/Summarize-InputDiagnostics.ps1` | 对固定 JSONL 快照统计构建身份、按键、Action 和状态变化 |

另新增本报告 `Docs/R01_INPUT_REVIEW.md`。项目中的主输入、镜头、移动、剧情和存档实现没有因为自动化工具限制而被修改。

## 诊断日志边界

- 条件编译为 `UNITY_EDITOR || DEVELOPMENT_BUILD`，再要求命令行精确包含 `-input-diagnostics`。正式发布构建不编译此观察器。
- 日志写入当前程序旁的 `Evidence/InputDiagnostics`，使用唯一文件名，不覆写检查点或历史日志。
- 仅观察游戏聚焦时的 W/A/S/D、左右 Shift、E、Tab、Esc；不订阅文本输入，不记录其他按键。
- `raw_keys` 指 Unity Input System 的 State/DeltaState 事件，不是直接读取 Windows 原始键盘接口。
- raw/action 同时记录处理时的会话状态，LateUpdate 记录处理后状态；两秒一次 heartbeat 用于确认观察器仍在运行。没有增加输入注入、设备筛选、状态门控赋值或剧情调用。
- 日志写入有 20 MiB 限制，发生异常时关闭诊断并释放订阅；观察器本身和同步写盘可能影响帧时间，所以本包日志不充当性能证据。
- 观察器不能自行判定事件来自实体键盘或自动化工具。没有收到记录，也不能单独证明具体故障属于 OS、工具或游戏的哪个内部实现。

## 复现方式

以下示例在工程目录执行，所有输出留在 D 盘。构建前应完成编译、退出 Play Mode，选择此前未用过的目录。命令不会直接推进剧情。

```powershell
Set-Location 'D:\UNITY\SecondPersonUnity'
& 'D:\UNITY\Tools\UnityCLI\unity-d.ps1' command script run `
  --project-path 'D:\UNITY\SecondPersonUnity' --format json --result-only --timeout 600 -- `
  --file 'Tools/Native/BuildInputDiagnostics.cs' --entry 'BuildInputDiagnostics.Run' `
  --args '["D:/UNITY/SecondPersonUnity/Builds/InputAcceptance/R01-recheck-new"]' --timeout 570
```

首次启动新诊断目录，可从本轮保护副本复制检查点；已有测试存档时省略 `CheckpointDirectory`：

```powershell
& '.\Tools\Native\Start-InputDiagnostics.ps1' `
  -BuildRoot 'D:\UNITY\SecondPersonUnity\Builds\InputAcceptance\R01-recheck-new' `
  -CheckpointDirectory 'D:\UNITY\SecondPersonUnity\Evidence\R01\20261203-073154\OriginalSaves\Windows'
```

以鼠标正常读取检查点，确认探索与目标提示，再分别记录自动化和实体测试区间。保存各自的日志快照后运行汇总器，例如重新核对已固定的自动化证据：

```powershell
& '.\Tools\Native\Summarize-InputDiagnostics.ps1' `
  -LogPath 'D:\UNITY\SecondPersonUnity\Evidence\R01\20261203-073154\automated-before-manual.jsonl' `
  -OutputPath 'D:\UNITY\SecondPersonUnity\Evidence\R01\20261203-073154\automated-summary-recheck.json'
```

同诊断包 S、Tab 的实体正向对照和已记录的状态往返见上文；其余按键、设置与检视返回仍待后续验收，本轮不再重复请求用户操作。正式存档终检已通过，四份原检查点未变化。即使 R01 最终通过，也不代表六区探索、三条结局、接触动作、性能或声音已经验收；这些属于 R02–R15 的后续任务。