# Windows 原生键鼠最小验收

准备时间：2026-12-01。此文件是执行方案，尚不构成 Windows 实测通过记录。本代理只读取公开 API、游戏保存实现并创建离线工具；没有启动程序、列窗、聚焦或发送任何键鼠。

## 公开输入能力核对

已完整读取 computer-use 26.1120.50957 的 SKILL.md、docs/api.md、guidance.md、confirmations.md。公开的 `Window2ComputerUseClient` 提供 `press_key({key,window})`，key 为 keysym 或组合键，如 `w`、`Escape`、`Tab`、`Return`、`Shift_L+w`。它没有 hold/duration、独立 key-down/up 或输入序列持续时间参数。该插件全部公开 docs/skills 检索同样没有持续按键入口；当前工具列表也未提供另一套公开的原生 hold 工具。不要猜参数、构造 helper 协议、直接 P/Invoke SendInput 或用 PowerShell UIAutomation 替代。

`sky.click`、`sky.drag`、`sky.scroll` 是支持的原生鼠标路径。drag 没有可配置持续时长，不能据此计算鼠标速度。每次先观察当前返回的 Window 和截图，下一调用只执行一个动作，随即刷新；旧截图坐标不能跨状态复用。

单次原生 W 若产生可复查的保存坐标变化，即证明该键进入 Windows Player 的正常输入路径。若短按没有位移，先确认游戏已在 Explore、窗口聚焦、无障碍物；最多进行一组 3–5 次逐次观察的短按，再记录结果。短按可能没有跨过玩家帧，零位移不能自动判为键盘失效。不得用 `type_text("wwww")` 冒充按键，不得用多个重叠 `press_key` 伪造持续按住。需要持续按住的原生证据时，由用户正常键盘完成一次明确时段的走路，或等有正式 hold API；现有 1.4/1.8 m/s 持续速度证据归类为引擎跨帧事件测试。

文档位置：
- C:\Users\slash\.codex\plugins\cache\openai-bundled\computer-use\26.1120.50957\docs\api.md
- 同目录 guidance.md 与 confirmations.md。
- Unity 6.3 Player 参数：https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/command-line-arguments/player

## 启动与文件隔离

完整构建入口为 `SecondPerson.EditorTools.ChapterDelivery.BuildWindows()`，输出 `D:\UNITY\SecondPersonUnity\Builds\Windows\SecondPerson.exe`。root 应先确认 windows-build.json 的 Succeeded、exe 存在，以及非 Development 构建、不启用 Release Pipeline。本原生方案完全不连接运行时 Pipeline。

独立 Player 的保存位置由 Application.dataPath 父目录决定，因此是：
`D:\UNITY\SecondPersonUnity\Builds\Windows\UserData\Saves\chapter1-checkpoint.json`。
这与 Editor 项目根 `UserData\Saves` 分开。新游戏前保留 Windows 目录已有存档；项目原用户存档仍只由 root 从 Evidence/Chapter/OriginalCheckpoint 精确恢复。不要把 B2 结局存档复制进原生初始测试：结局档的 Esc 打开结局摘要，没有普通暂停保存按钮。

执行已准备的启动器（此处尚未执行）：

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\Native\Start-PlayerForNativeCheck.ps1' -RunId 'native-01' -Width 1600 -Height 900
```

它只向子进程传入 D 盘 TEMP/TMP 和 `-logFile`，不改账户目录或持久系统变量，不启用调试服务器。初始窗口以 Hidden 启动；随后使用 sky 返回的真实 Player Window 激活，进入可见交互。日志在 Windows/Evidence/native-native-01.log；启动记录含 exe SHA、PID、参数。图形窗口必须正常显示，不用 batchmode/nographics。1600×900 是方便桌面操作的实际渲染分辨率；如要求 1920×1080，启动参数改为对应值。

在 node_repl 初始化 `@oai/sky`，`list_windows` 后仅选择 app/path 确认属于新构建的 SecondPerson.exe 的唯一返回窗口，不能误选 Unity Editor、Hub 或标题同名的旧进程。再 activate_window、get_window_state。无需也不应关闭用户其他 Editor。

## 菜单与开场

1. 观察标题截图。原生按 Down/Up 或 Tab 观察选中项变化，再 Return 激活一个可见按钮；这验证原生菜单键盘路径。不要依据未确认顺序盲按。
2. 用正常按钮“开始新的记录”，再逐页 Return 走完三段开场，确认到办公室 Explore。新游戏默认相机 yaw 15°；方向判断用真实 checkpoint CameraYaw，不能把 W 一律认作世界 +Z。
3. 原生 Escape 应打开普通暂停；点击“保存检查点”，看到保存提示。执行下面被动快照 baseline。工具只读真实存档并复制到新证据目录，不调用游戏保存函数、不改坐标。
4. 若桌面用户也在使用键鼠，应约定当前仅 root 操作该窗口，避免将其他输入混入验收。

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\Native\Snapshot-PlayerCheckpoint.ps1' -Stage '00-baseline'
```

## WASD 原生输入

对每个 W/A/S/D 都采用同一短流程，初始办公室开阔点足够检验小位移，不必完整绕图：

1. 当前暂停时快照为 before；点击“继续”，刷新看到 Explore。
2. 原生 `sky.press_key({window: observedWindow, key:"w"})`，刷新。工具只有一次短按，不宣称持续时间。
3. 原生 Escape；确认普通暂停，再正常点击“保存检查点”。取得 after 快照。
4. 比较 before/after 坐标；W 与相机 forward 正点积，S 负点积，D 与 camera right 正点积，A 负点积。比较器保留世界 Δx/Δz 和相机坐标投影；只有 yaw 变化小于 2° 且对应位移大于 0.1 mm 才报告 directionConsistent。它不能独立证明输入来源，必须与 sky 动作记录共同使用。
5. 方向与截图一致才记录通过；若人物面向反向，短按可能只转身，补少量同键短按并记录总次数。与墙/桌接触时移到正常开阔位置重试，不能改 transform。

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\Native\Snapshot-PlayerCheckpoint.ps1' -Stage '01-after-w'
& 'D:\UNITY\SecondPersonUnity\Tools\Native\Compare-PlayerCheckpoints.ps1' `
  -Before 'D:\UNITY\SecondPersonUnity\Evidence\NativeWindows\00-baseline\snapshot.json' `
  -After 'D:\UNITY\SecondPersonUnity\Evidence\NativeWindows\01-after-w\snapshot.json' `
  -Key W -OutputPath 'D:\UNITY\SecondPersonUnity\Evidence\NativeWindows\w-delta.json'
```

随后将 01-after-w 当作 A 的 before，依次使用唯一 Stage。无需恢复坐标或重写测试存档。Shift_L+w 可作为组合键能够接受的原生冒烟检查，但速度倍率仍必须有持续按住或逐帧采样，不能从一次短按判定 1.8 m/s。

## Escape、Tab、交互与鼠标

- Escape：Explore → Pause；Pause 下短按 W，再保存，坐标应不变。另一次 Escape/“继续”返回调查。
- Tab：Explore → 调查日志，正文/报告入口可见；日志下短按 W 后点击日志自身“保存检查点”，坐标不变；正常返回。
- E：办公室初始手稿附近按 E，应打开现有真实手稿检视；不得直接调用 OpenObject。
- 鼠标：在新截图确定的模型预览框内使用原生 sky.drag；看到真实模型旋转，再 sky.scroll；看到缩放变化。点击“重置视角”检查回到原始角度。鼠标坐标来自当前原生窗口截图，不能沿用 Editor 的 1920×1080像素坐标。
- 检视下 W 应不移动；正常返回，再暂停保存，用坐标证明。检视本身会更新证据，资源仍不应被行走/阅读扣除。
- 原生 F12 会经现有 RuntimeEvidence 保存真实玩家画面至 `Builds\Windows\Evidence\game-UTC.png`。按键后核对新文件创建时间和尺寸；该文件是游戏渲染截图，可与 sky 原生窗口截图互证。F12 文件按秒命名，连续截图需使用不同秒。
- Escape/菜单切回调查后先观察相机是否突跳。当前源码已增加 3 帧过渡抑制；实测仍按当前构建行为记录。

## 保存、退出、重启与续读

1. 在正常 Explore 完成一次轻微位移，Esc → 保存检查点，快照 `20-before-exit`；保存其 SHA、PlayerPosition、CameraYaw/Pitch、资源、证据、ReportRevision。
2. 普通暂停点“返回标题”，再标题点“退出”。观察该 Player 窗口消失，并只读确认启动记录的 PID 已退出。不要用进程 kill 代替正常退出通过。
3. 以新的 RunId `native-02` 重启同一构建，重新 list_windows 选择新 Window，不能复用旧句柄。标题应有“继续上次的记录”。
4. 原生 Return 或真实鼠标进入“继续上次的记录”，看到恢复提示和相同房间；不发送移动。Esc → 保存，再快照 `21-after-reload`。
5. 用 Compare -Key None 比较位置、camera yaw、资源和报告版本。应近似相同；字节哈希可以因为其他序列化字段变化不同，不能只依赖 hash 判定恢复失败。若位置因有效性检查回安全点，应如实报告触发原因，不篡改存档补齐。
6. 正常退出。记录独立 Player 日志中的异常/错误、两次退出状态、F12文件、sky动作及 before/after JSON。若需性能报告，让正常聚焦 Explore/Action累计至少60秒（不录制固定时钟）产生 frame-times-*.json，再看source、focusedFrames、分辨率；静置或窗口失焦的统计不冒充持续行走性能。

## 证据边界与工具状态

- 三个 PowerShell 工具仅通过语法解析；启动器未执行，真实 Windows 构建/原生键鼠验收由 root 后续执行。
- 快照和比较器不写实际存档，不连接 Editor，不操作 UI；它们只写 D:\UNITY 下的新证据路径。
- 原生 tap、跨帧 InputSystem hold、连续视频、逐帧性能是四种不同证据，最终报告各自标注。
- 当前已通过引擎输入全 B 路线的结果：Evidence/Chapter/B2/validation-summary.json。
