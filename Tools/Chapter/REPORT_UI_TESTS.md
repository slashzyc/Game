# 报告工作台真实输入测试

当前文件状态：测试工具和三条路线已准备；此说明本身不代表已运行或已通过。离线编译日志与实际 Play Mode 操作证据分开保存。

## 所有权与存档

本次整章实测的用户原始存档已由 root 保护于 `Evidence/Chapter/OriginalCheckpoint/manifest.json`，最终由 root 从该备份精确恢复。当前运行目录为 root 正常新游戏生成的 preflight 检查点；之后用本工具 Capture 的 RunId 只代表该测试批次开始前的快照，不能称为用户原始存档。不要覆盖或自行恢复 root 的 OriginalCheckpoint。

同一 Editor 同时只能由一名操作者控制。获得主任务的独占交接后，先退出 Play Mode，并运行一次：

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\Chapter\Protect-PlaytestSave.ps1' -Action Capture -RunId report-routes-session
```

该命令复制当前存档、备份和 pending 文件，记录存在状态与 SHA256。三条路线共享一个保护批次，不能在每条路线开始时用相同 RunId 再 Capture。需要独立批次时使用新 RunId。正常 UI 的新游戏可能覆盖存档，必须先完成保护。

完成最后一条路线，保存截图、结果和结局后，先退出 Play Mode，再运行相同 RunId 的 `-Action Restore`。恢复会先保留测试产生的存档，再恢复原字节；原来不存在的具体存档文件会被移除。脚本只处理三个固定文件，不递归删除目录。测试期间不得手动改写游戏状态。

## 装载与操作入口

使用已经安装的 Unity CLI。项目始终指定 `D:\UNITY\SecondPersonUnity`，打开完整 `Assets/SecondPerson/Scenes/ChapterOne.unity`。按普通 UI 进入游戏。先运行当前通用输入驱动的 `snapshot`，使其脚本类型载入 Editor。Pipeline 1.0.1 在 Unity Mono 中将临时脚本程序集保留到 domain reload；重新编译或 Play Mode 的 domain reload 后须重新运行 snapshot 再载入报告探针：

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\Chapter\Invoke-ChapterInput.ps1' -Operation snapshot
```

通过普通 WASD、鼠标转向与 E 交互取得需要的证据，再在会议室草案投影处选择“整理报告并送入会议投影”。读取 `Evidence/Chapter/world-bindings.tsv` 及实际空间审计结果选择可走路点。`navigate-point` 通过真实按键移动；不写玩家坐标，也不直接调用热点动作。

报告操作入口为 `Tools/Chapter/ReportUiDriver.cs` 的 `ReportUiDriver.Run(string operation,string arguments)`。示例参数为字符串数组；先序列化再传给 CLI，以免 PowerShell 转义改变 JSON：

```powershell
$ReportArguments = ConvertTo-Json -InputObject @('scenario','{"route":"C","overclaim":true,"submit":true}') -Compress
& 'D:\UNITY\Tools\UnityCLI\unity-d.ps1' command script run --project-path 'D:\UNITY\SecondPersonUnity' --format json --result-only --timeout 120 -- --file 'D:\UNITY\SecondPersonUnity\Tools\Chapter\ReportUiDriver.cs' --entry ReportUiDriver.Run --args $ReportArguments --timeout 110
```

探针只读取模型、UI 与世界状态。所有互动经通用驱动转发跨帧 MouseState/KeyboardState，包含实际鼠标按下、移动和松开。卡片超出可见范围时使用滚轮，不写 ScrollRect 偏移。没有 `onClick.Invoke`、`ExecuteEvents`、Model 修改、Phase 修改或传送。驱动每次操作结束释放输入并恢复临时焦点设置。

## 操作合同

| operation | arguments | 验证内容 |
| --- | --- | --- |
| snapshot | `{}` | 当前实际 UI、证据、草案版本、资源、结局；不修改游戏 |
| choose-claim | `{"value":"Reservation"}` | 点击主张选择器及相应可见按钮 |
| choose-responsibility | `{"value":"reserve"}` | 点击责任选择器及相应可见按钮 |
| place | `{"evidenceId":"derivation_gap","slot":"Limitations","method":"drag"}` | 实际拖放；method 为 click 时先选卡，再点槽 |
| overclaim | `{}` | 选择完整理论、验证明确缺口、资源不损失、无结局 |
| scenario | `{"route":"A","overclaim":true,"submit":true}` | 逐项选择与放卡，首张拖拽，其余点击；验证报告；只在真实会议位置提交 |
| finish | `{"route":"A"}` | 必须在签字桌打开；点击结局及最终确认，等待真实接触动作；结局事件恰好一次 |
| click-label | `{"label":"关闭工作台"}` | 从当前活动报告/模态按钮中准确匹配文字并点屏幕坐标 |
| capture | `{"label":"draft-before-reload"}` | 保存当帧游戏实际画面与状态 |

`scenario` 默认 `submit:false`，因此可在随身日志测试整理和禁止远程提交。正式提交不会自动署名。须关闭工作台，正常走到签字桌，再用“核对报告，决定是否署名”打开，才能运行 `finish`。

## 三条正常路线

精确互动列表在 `report-route-a.json`、`report-route-b.json`、`report-route-c.json`，这些是路线计划，不是假造完成记录。所有路线由新游戏的真实开场取得推导缺口与操作留痕，所有证据都必须从正常热点或实验取得。

- A 委托后署名：原始日志里的既有吻合记录、独立复现、边界图；选择“已验证的结果”与核查实证/披露委托；支持两项实证，限制推导缺口与适用边界，责任放操作留痕。
- B 限定范围署名：拿取并安装传感器，读取 S-17 校准单并校准 −0.02，接通设备，实际完成核心区间/复测；本地实验作支持，边界与推导缺口作限制。若此前有未校准实验，还需把传感器误差放入限制。完整实验路线由 root/env 实测。
- C 保留意见：原始日志中明确选择保留原始日志，报告选择保留意见及延后个人署名，限制放推导缺口、责任放操作留痕。

每条路线先做越界主张反馈，再按有效范围整理，实际提交后读取投影和评审意见，最后到签字桌确认。结束后阅读分支回顾；应只引用实际动作，不应推断未走分支。A/C 的快速验证时长不能充当首次游玩 30 分钟的测量。

## 部分草案保存恢复

新游戏中从随身日志打开报告，只选一个主张并放入已取得卡片，保留责任未选，执行 capture。正常关闭报告、Esc 菜单返回主菜单，再点击继续记录，重新从日志打开。比较前后 `displayedPlacements`、`selectedClaimText`、`selectedResponsibilityText`、版本和资源；必须恢复部分草案，不能自动补责任或提交。再实际选责任并检查可继续编辑。退出 Play Mode 后按保护批次恢复原存档。

## 证据与边界

每次实际非 snapshot 报告操作创建 `Evidence/ChapterTests/report-<UTC时间>/result.json`，记录开始/结束状态、每项输入、反馈文字、截图路径及通过/失败。结果失败时先保留现场与错误，不反复绕过目标。截图来自实际 Play Mode 游戏渲染；是否达到观感要求还需人工查看。

`CheckReportUiDriver.ps1` 仅调用本地真实 Unity C# 编译器和程序集，编译探针与当前运行时代码，不启动 Editor。`report-ui-offline.json` 的成功只证明离线 C# 编译通过。Domain、Workspace、portable path 测试同样不能代替点击、拖拽、接触动作、存读或最终 Windows build 的实测。

存档保护的独立文件系统回归已通过：有原存档、原来为空、受保护副本被修改后三种情形；校验原字节恢复、原来不存在文件的移除、测试产物保留、拒绝重复 Capture/Restore、篡改时在改写前拒绝。结果为 `Evidence/ChapterTests/save-protection-fixtures.json`。测试使用独立 Temp 子目录及当前 PowerShell 7，未接触真实存档，也不代替游戏内读档验证。
