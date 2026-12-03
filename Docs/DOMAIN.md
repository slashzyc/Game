# 第一章状态与论证系统

本文件说明已实现的引擎无关 C# 领域层。它支持第一章的实验、证据、资源、报告与三种结果规则；这些规则通过独立 .NET 测试，不代表六个区域已制作完毕，也不代表三条路线已在 Unity 实机走通。实机范围以工程总验收记录为准。

## 文件与依赖

- `Assets/SecondPerson/Runtime/Domain/ChapterData.cs`：可序列化周目状态、枚举与传输类型。
- `Assets/SecondPerson/Runtime/Domain/ChapterCatalog.cs`：8 张证据卡、24 个热点 ID、责任说明与简体中文文案。
- `Assets/SecondPerson/Runtime/Domain/ChapterModel.cs`：统一事务入口、规则、结果校验、会议投影、人物回忆与分支回顾。

以上文件只依赖 `System`、`System.Collections.Generic` 与 `System.Text`，没有 Unity 或网络依赖。所有持久状态都是 `[Serializable]` 类型中的公开字段；集合使用 `List<T>`，不使用 Unity JsonUtility 不支持的 `Dictionary`。内部存档检查临时使用 `HashSet`，该集合不会序列化。

## Unity 适配接口

```csharp
var chapter = new SecondPerson.ChapterModel();
chapter.RecordOpening();
var read = chapter.Inspect("calibration_station");
var take = chapter.TakeSensor();
var calibrate = chapter.Calibrate(AiMode.Explain, -2);
var install = chapter.InstallSensor();
var power = chapter.EnablePower();
var run = chapter.RunExperiment(TestRange.Core, SamplingPlan.Repeated,
    AiMode.Explain, "confirmed-experiment-1");
```

所有行动返回 `ActionResult`，包含 `Success`、`Changed`、`Message`；实验另有 `Experiment`。只有 `Changed` 为真时才驱动物件搬移、一次性音效和资源反馈。失败时应显示具体消息，世界中的物件不应先被移走。已成功的事务重放返回 `Success=true, Changed=false`。

物理距离、视线、接触动画、输入状态、镜头和 Unity 存档文件读写由适配层负责。领域层不把一次远程方法调用当作可触及物件的证明。

| 方法 | 用途 |
| --- | --- |
| `RecordOpening()` / `CompleteOpening()` | 同一开场结算；正常结束与跳过均可调用，仍只记录一次 |
| `Inspect(hotspotId)` | 阅读指定对象；免费，重复不重复发证据 |
| `TakeSensor()` | 从架上取下 S-17，不由观察自动触发 |
| `Calibrate(mode, -2)` | 明确确认 −0.02 修正，消耗 1 时段 |
| `DiscloseError()` | 明确披露偏差；不消除偏差 |
| `InstallSensor()` | 已校准或已披露误差后安装 |
| `EnablePower()` | 接入电源，供画面同步灯与仪表 |
| `RunExperiment(range, sampling, mode, requestId)` | 显示费用后提交；稳定事务 ID 防重复扣费 |
| `ReviewOperation("calibration", 1)` | 复核校正方向；正确完成后消耗 1 时段并记录该项掌握 |
| `ReviewOperation("experiment", 1)` | 复核采样与覆盖范围的区别，同样消耗 1 时段 |
| `CorrectMinusSign(sign=-1)` | 先观察手稿，再明确修正自己的负号；不声称理解完整理论 |
| `CreditAssistant()` | 明确记录助手贡献 |
| `PreserveRawLogs()` | 先读原始日志，再明确设为不可覆盖 |
| `SetReport(claim,responsibility,placements)` | 复制 UI 草案并生成新版本；不扣资源 |
| `ValidateReport()` | 返回具体缺口，不结算报告 |
| `SubmitReport()` | 校验通过后将当前版本送入投影；返回 `ReportValidation` |
| `Finish(outcome)` | 必须与当前已提交有效报告一致；只结算一次 |
| `BuildProjection()` | 从玩家实际草案生成投影文字 |
| `NarrativeFor("assistant"/"director"/"reviewer")` | 引用此前实际行动与草案的对白 |
| `BranchReview()` | 仅包含当前周目已经提交的行为，不显示虚构比例 |

`ChapterCatalog.ModeGuidance(mode)` 提供四档差异化提示。提示与独立模式不代答；委托与解释模式给出修正方向，但仍须确认。`answer=1` 的复核题应分别呈现“用负修正抵消正偏差”及“重复采样降低不确定性，不扩展温区”的选项。调用者不能在玩家未作选择时自动提交复核。

无障碍设置应保存于独立偏好数据，不传入结局判断。自动执行接触动作与点击替代拖拽不能改写 `AiMode` 或掌握记录。

## 状态与可见变化

`GameState` 包含版本、检查点、安全房间/位置/朝向、6 个初始研究时段、4 份初始样本、传感器位置、校准与电源、误差披露、手稿修正、原始日志保存、助手贡献、证据来源、任务、人物关系事实、实验、草案及已提交事件。

传感器位置使用 `SensorPosition.Rack / Carried / Installed`，保证同一物件只有一个位置。物理世界应按状态重建，不把层级里是否有某个模型当作唯一依据。其他适合绑定的状态有 `Calibrated`、`PowerOn`、`SampleTrayOpened`、`AlarmAcknowledged`、`MinusSignCorrected`、`RawLogsPreserved`。这些字段支持六类以上的前后变化，但是否已接入实际资产必须另做实机检查。

当前周目没有持久图鉴。创建新的 `ChapterModel()` 清空本轮事件、证据、关系、实验与结果。后续图鉴若需要跨周目保留，必须使用独立文件，不注入本轮已发生事实。

## 实验模型

这是明确标注的游戏内教学模型，使用整数和确定性计算，不模拟真实量子材料。配置、校准状态相同时，读数、范围、不确定性和费用相同；协作档位不改变科学结果、费用或结局资格。

| 配置 | 时段 | 样本 | 次数 | 覆盖 |
| --- | ---: | ---: | ---: | --- |
| 核心温区 + 单次 | 1 | 1 | 1 | 292—302 K |
| 核心温区 + 重复 | 2 | 2 | 3 | 292—302 K |
| 扩展温区 + 单次 | 2 | 1 | 1 | 286—308 K |
| 扩展温区 + 重复 | 3 | 2 | 3 | 286—308 K |

校准后的核心读数为 93.40%，扩展读数为 86.10%；未校准时保留 +2.00 百分点系统偏差。重复测量的不确定范围分别为 ±1.10 与 ±2.90 百分点，单次额外增加 1.40 百分点。更宽覆盖与更少不确定性有明确资源成本。

只有校准后的重复采样支持新增的有限范围主张。未校准结果可保存和披露；它不能靠文字说明变成已经消除的误差。若草案引用包含旧偏差的“本轮追加验证”卡，限制区还必须放入误差说明。校准后的新数据不会抹去旧实验。

`requestId` 必须在一次明确确认后保持稳定；动画、回调、双击和读档重放使用同一 ID。真正再次运行时才分配新 ID。相同 ID 携带不同配置会被拒绝。不要每帧或每次重试自动生成新的 ID。

## 证据与报告

证据 ID：`observed_fit`、`independent_replication`、`derivation_gap`、`calibration_record`、`sensor_error`、`boundary_limit`、`operation_trace`、`local_trial`。

`EvidencePlacement` 为 `EvidenceId` 与 `ReportSlot`；一张卡只放一个槽位，一个槽位可以有多卡。拖拽与点击应共用同一次 `SetReport` 提交。主张由 `ClaimScope` 明确选择，主张槽也可放入辅助卡；必需证据按支持、限制与责任槽检查，不能只因持有卡片就算已在报告中披露。

责任 ID：`verified_delegation`、`limited_verification`、`reserve`、`complete_theory`。最后一种与第一章实际证据不符，会给出具体拒绝理由。报告修改会使旧提交失效；重新确认报告后才能签字。

两种可签署论证分别对应既有实证与独立来源、以及本轮追加的有限范围验证。保留意见需要具体推导缺口、操作来源和被保存的原始材料入口。具体路线见独立剧透文档。

## 存档边界

使用 `JsonUtility.ToJson(chapter.State, true)` 可生成公开字段结构；恢复后构造 `new ChapterModel(restoredState)`。适配层还应使用同目录临时文件写入后替换、保留前一检查点，并在读档时清理输入与摄像机状态，再校验物理安全位置。

构造器检查 schema、资源范围、列表、枚举、坐标有限性、证据 ID、重复事件、报告布局、物件与事件对应、实验计算与配置对应、结果与已提交报告对应。遇到不支持版本或不一致数据抛出 `ArgumentException`，调用者应保留原文件并显示可读错误，不覆盖原存档。

这不是对恶意修改存档的安全认证，也不替代 Unity `JsonUtility` 与真实文件读写测试。目前完成的是 .NET `JavaScriptSerializer` 的同字段 JSON 往返测试。

## 已执行测试

执行：`Tools/DomainTests/run-tests.ps1`。使用本机 .NET Framework C# 编译器 `v4.0.30319/csc.exe`，无额外 SDK 下载。

结果：**26 个测试用例、328 条断言通过，0 失败**。完整输出在 `Tools/DomainTests/latest-results.txt`。

覆盖 24 个免费幂等调查、8 张唯一证据、四档协作下三条逻辑路线、两维实验效果与可复现性、重复事务与存档重放、资源耗尽、错误符号、委托后复核、超出证据的报告、旧偏差披露、草案版本、NPC 对零版／未提交／当前提交／提交后修改四类报告的准确表述、JSON 往返、新周目清理、坏存档拒绝、开场与章末幂等。

这些结果不构成 Unity 导入、Play Mode、场景可达性、动画接触、视线、相机、中文显示、真实存读档或 Windows 构建通过的证据。
