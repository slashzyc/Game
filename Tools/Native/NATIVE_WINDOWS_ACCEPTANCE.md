# Windows 原生键鼠最小验收

更新日期：2026-12-03（America/New_York）。本文件保留完整待执行方案。R01 已有用户实体操作反馈，以及同一开发诊断包的 S/Tab 正向记录；CUA 自动化按键在该包内没有对应 Unity 键盘事件，不能据此宣称游戏键盘损坏。实际覆盖与未测项目见 [R01_INPUT_REVIEW.md](../../Docs/R01_INPUT_REVIEW.md)。构建、启动、实体输入、OS 自动化与引擎虚拟设备测试继续分别记录。

## 当前原生接口

使用 **mcp__cua_repl** 的原生应用控制接口。首次初始化按工具要求调用 `cua.getState()` 取得当前应用/窗口清单；依据真实返回的窗口 ID 选择本次 SecondPerson.exe，再通过 `cua.getApp({windowId: selected.id})` 获取该应用。不能猜窗口 ID，也不能沿用已经退出进程的绑定。

选定应用后，使用当前初始化文档描述的 `app.getAXStateAndScreenshot` 观察、`app.pressKey` 发送按键、`app.click` 操作实际可见按钮。具体参数、键名与截图坐标体系以该会话返回的API文档为准；先观察，再执行一个状态相关动作，再刷新。不要沿用旧截图坐标。

**原生 Window 不支持 durationMs。** 不传入猜测的持续按键参数，不并发重叠短按模拟长按，不调用其他输入注入方式、P/Invoke SendInput、PowerShell UIAutomation、自建helper协议或文本输入来冒充按键。当前公开按键调用只能按实际能力记录为短按。

单次W若在正常保存坐标中留下方向一致的位移，即可配合CUA动作记录证明原生按键路径。短按可能主要完成转身，或未跨过有效移动帧；先确认Explore、真实焦点和开阔位置，再进行最多3–5次逐次观察的短按，记录次数。不能把短按位移推算成1.4/1.8m/s持续速度。需要持续原生走路证据时，由用户正常键盘操作或使用未来明确支持的正式API。

鼠标旋转和缩放只使用当前原生app文档确实提供的能力；若没有对应方法，记录为尚未验证，不改用另一套注入。进入非CUA工具或结束回复前，按mcp__cua_repl要求完成活动状态标记。

## 启动与文件隔离

构建入口为 `SecondPerson.EditorTools.ChapterDelivery.BuildWindows()`，输出：
`D:\UNITY\SecondPersonUnity\Builds\Windows\SecondPerson.exe`。

先确认实际windows-build.json为Succeeded、错误数0、完整ChapterOne，并核对EXE及运行库。正式构建为非Development，运行时Pipeline关闭。本原生验收不连接运行时Pipeline。

独立Player存档为：
`D:\UNITY\SecondPersonUnity\Builds\Windows\UserData\Saves\chapter1-checkpoint.json`。
它与Editor项目根的UserData/Saves分开。新游戏前保护Windows目录已有存档，不能把B2结局档复制进去代替初始正常流程。

本次Editor用户存档的最终恢复点为：
`Evidence/Chapter/ReopenedSession/20261203-024327`。

主文件SHA-256：
`6D348C08D6245D3D23A399153D5AEBCCC91A59DEF0AAB336D26EED29973822C6`。

backup文件SHA-256：
`4688827AF654B251A09058B8F28752EE2524772AFB73225DD6A19798C4FCD1F4`。

已只读核对该目录的checkpoint-manifest.json和实际文件哈希。最终由root停止Play后恢复；2026-12-01的OriginalCheckpoint仅作为历史保留，不覆盖最新用户状态。

准备好的启动器（本方案尚未执行）：

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\Native\Start-PlayerForNativeCheck.ps1' -RunId 'native-01' -Width 1920 -Height 1080
```

该启动器将子进程TEMP/TMP和-logFile指向D盘，不改持久系统变量，不开启调试服务器。它初始以Hidden启动；后续通过CUA返回的真实Player应用窗口进入可见交互。确认画面正常显示，不能用batchmode/nographics替代。启动记录包含EXE哈希、PID和参数，日志位于Windows/Evidence。

通过CUA清单确认窗口属于本次构建的SecondPerson.exe，不能误选Unity Editor、Hub或同名旧程序。若当前接口不能让该窗口正常显示/接收输入，停止原生步骤并记录，保留其他工作成果。

## 标题、开场与基线

1. 使用app.getAXStateAndScreenshot观察标题与当前选中项。
2. 使用app.pressKey进行方向键/Tab导航，并用确认键激活已观察的按钮；键名按当前文档。不能按未经确认的按钮顺序盲操作。
3. 正常“开始新的记录”，逐页走完开场，确认办公室Explore。默认相机yaw约15°，方向比较仍以真实存档值为准。
4. 正常Esc进入Pause，app.click点击“保存检查点”，观察保存提示。
5. 使用下列被动快照工具保存baseline；它只读/复制磁盘存档，不调用游戏保存函数，不改坐标。

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\Native\Snapshot-PlayerCheckpoint.ps1' -Stage '00-baseline'
```

原生测试期间由同一操作者控制窗口，避免将别的输入记入验收。已获得用户本次测试授权时不重复请求。

## WASD 与 Shift

对W/A/S/D分别执行以下流程：

1. Pause下取得before快照，正常点击“继续”，观察Explore。
2. app.pressKey短按目标键，再刷新画面。
3. 正常Esc、保存检查点，再取得after快照。
4. 比较位移在相机forward/right上的投影：W前、S后、D右、A左。yaw变化小于2°且对应位移大于0.1mm才报告directionConsistent。
5. 若短按只造成转身，补少量逐次观察的同键短按并记录总数；遇障碍时通过正常输入调整位置，不能写transform。

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\Native\Snapshot-PlayerCheckpoint.ps1' -Stage '01-after-w'
& 'D:\UNITY\SecondPersonUnity\Tools\Native\Compare-PlayerCheckpoints.ps1' -Before 'D:\UNITY\SecondPersonUnity\Evidence\NativeWindows\00-baseline\snapshot.json' -After 'D:\UNITY\SecondPersonUnity\Evidence\NativeWindows\01-after-w\snapshot.json' -Key W -OutputPath 'D:\UNITY\SecondPersonUnity\Evidence\NativeWindows\w-delta.json'
```

随后按实际保存顺序连续比较A/S/D。比较器只证明存档差值，原生输入来源必须同时有CUA动作记录。Shift+W只在当前文档明确支持组合键时测试，记录组合键是否响应；一次短按不能证明速度倍率。

## 阻断、交互与画面

- Esc：Explore → Pause；Pause下短按W后再正常保存，位置应不变，正常返回探索。
- Tab：Explore → 日志，正文和报告入口可见；日志下短按W，正常保存后检查位置不变。
- E：初始手稿附近按E打开真实手稿检视；不调用OpenObject或直接按钮回调。
- 检视：用当前原生app支持的鼠标能力验证模型旋转、缩放和“重置视角”。不支持的操作明确保留为待验证。
- 检视下W应不移动；正常返回并保存后比较坐标。阅读证据可以变化，移动/阅读不应误扣资源。
- F12：按下后核对Windows/Evidence中新建的game-UTC.png、时间及实际尺寸。该文件是玩家渲染画面，CUA窗口截图用于互证。
- 关闭菜单后观察相机是否突跳，按实际构建行为记录。

## 保存、正常退出、重启续读

1. Explore中正常移动一小段，Esc → 保存，快照20-before-exit。记录位置、相机、资源、证据和报告版本。
2. Pause正常返回标题，标题正常“退出”。观察Player窗口消失，并只读核对本次启动PID退出。不能用kill代替正常退出通过。
3. 用新RunId再次启动同一构建。重新取得CUA清单与应用对象，不能复用旧窗口。
4. 正常“继续上次的记录”，未发送移动前观察恢复房间，再Esc → 保存，快照21-after-reload。
5. Compare工具以Key None比较位置、相机yaw、资源与报告版本；另核对pitch、证据与报告内容。字节哈希变化不能单独判为恢复失败。
6. 正常退出。记录两次启动/退出、Player日志、F12画面、CUA动作与存档快照。

性能另在正常聚焦Explore/Action累计至少60秒采样，不录制固定时钟。明确机器、输出分辨率、世界渲染比例、focusedFrames和实际帧时间。静置样本不冒充持续行走性能，恒定30fps视频不作性能证据。

## 结果归档

原生短按、引擎跨帧hold、连续录像与实际性能分别归档。当前本文件仍是待执行方案，没有原生通过记录。最终报告须包含实际构建哈希、测试窗口、动作、前后存档和失败/恢复情况。

被动快照与比较器只写D盘新证据，不改游戏存档。现有B2引擎完整路线与20.03秒动作录像可以引用，但不能替代本方案的Windows原生测试。
