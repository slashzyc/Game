# R10 检查点恢复与隔离测试

本目录测试生产 `CheckpointStore`、领域状态与报告工作区验证代码。全部文件操作仅作用于新建的 `D:\UNITY\...\Evidence\R10` 样本目录；不读取或改写真实检查点，不以文件测试代替正常游戏输入验收。

## 集成入口

`LabSession.Load` 读取语句替换为：

```csharp
Checkpoint checkpoint = ReadCheckpointOrOfferRecovery();
if (checkpoint == null) return;
```

在 `LabSession.Update` 的 `Model == null` 返回后、普通 Esc/Tab 与工作台逻辑前加入：

```csharp
if (HandleCheckpointRecoveryInput()) return;
```

正常主档仍直接加载。主档无效时，恢复页显示已校验备份的时间、章节、房间、剩余资源与工作区卡数；只有“从备份恢复”会执行写入。Esc 与“保留现状，返回”回到原来的标题或暂停入口，不进入尚未载入的游戏。确认期间任一源文件发生变化，恢复会拒绝覆盖并重新显示可读取的状态。

`CheckpointStore.Exists` 同时考虑主档和 `.backup`，因此仅剩备份仍能进入正常“继续/读取检查点”入口。恢复原样复制备份 JSON 字节，`.backup` 不变。存在的无效主档通过原子替换另存到同一存档目录的 `Recovery` 唯一文件；缺失主档则从备份建立主档。读取或验证失败不会生成空档或开始新游戏。

## 同一程序的隔离存档

启动参数 `-save-profile R15_a` 将存档放到当前程序的 `UserData/Saves/Profiles/R15_a`。省略参数时仍使用原来的 `UserData/Saves`。名称限定为 1–64 个 ASCII 字母、数字、下划线或连字符，并拒绝 Windows 保留名称；缺值、重复、等号写法和非法字符均报错，不能悄悄回落到真实存档。

只读接口：`CheckpointStore.ActiveProfile`（默认空字符串）、`CheckpointStore.DirectoryPath`。纯路径函数：`CheckpointStore.ResolveSaveDirectory(dataPath, arguments)`。任意外部文件路径不作为启动参数接受；带路径的 API 仅供隔离测试/工具使用。

## 已完成的独立测试

运行：

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\CheckpointRecoveryTests\run-tests.ps1'
```

2026-12-03 运行结果：11 场景、68 断言、0 失败。

证据：`D:\UNITY\SecondPersonUnity\Evidence\R10\standalone-20261203-083831-628\summary.json`。

覆盖有效主档、主损备好、双损坏、旧版 v1、仅剩备份、确认后主档或备份变化、版本/场景/工作区/事件不一致、文件被占用、有效主档配损坏备份、双缺失及 profile 隔离。核对原始损坏字节留存、备份字节不变、重复恢复拒绝、未完成报告卡片/选择/提交版本保持一致。

独立运行使用 `UnitySerializationAdapter.cs` 将 JsonUtility 替换为 .NET JSON 适配器；真实文件替换和生产校验逻辑执行，但不因此宣称 Unity 序列化或 UI 已通过。

## Unity 中验证相同测试

由持有当前 Editor 的主代理在编译完成后执行，使用从未存在过的输出目录：

```powershell
& 'D:\UNITY\Tools\UnityCLI\unity-d.ps1' command script run `
  --project-path 'D:\UNITY\SecondPersonUnity' --format json --result-only -- `
  --file 'Tools/CheckpointRecoveryTests/CheckpointRecoveryTests.cs' `
  --entry 'CheckpointRecoveryTests.Run' `
  --args '["D:/UNITY/SecondPersonUnity/Evidence/R10/unity-new-run"]'
```

此调用使用真实 Unity JsonUtility 与当前编译的生产类，仍只处理隔离样本。恢复确认页、大字布局、Esc 返回及独立程序启动 profile 的实机操作，另由主代理执行并记录。