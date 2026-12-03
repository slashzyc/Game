# 仓库指南

本仓库保存《第二人称》第一章《签字》的 Unity 源工程、已导出游戏资产、可编辑美术源和开发验证工具。仓库公开状态与游戏验收状态分别记录；本轮验收以 [REVIEW_FINAL_ACCEPTANCE.md](REVIEW_FINAL_ACCEPTANCE.md) 为准，TEST_REPORT.md 内较早结果保留为历史记录。

## 环境与首次运行

项目固定为 Unity 6000.3.29f1。核心包版本由 `Packages/manifest.json` 和 `packages-lock.json` 一起保存：

| 包 | 版本 |
| --- | --- |
| Universal RP | 17.3.0 |
| Input System | 1.20.1 |
| Cinemachine | 3.1.8 |
| Timeline | 1.8.13 |
| uGUI | 2.0.0 |
| Recorder（Editor 录制） | 5.1.8 |
| Pipeline（Editor 工具连接） | 1.0.1 |

使用 Unity Hub 打开克隆后的项目根目录，等待依赖解析与导入，双击 `Assets/SecondPerson/Scenes/ChapterOne.unity` 后 Play。工程已保存完整场景与 Prefab，不要求手工连接组件，也不要求安装 Blender 才能游玩。

首次导入需要 Unity 包依赖可用，完成后核心游戏为离线单机。Unity Editor 的安装和许可由使用者自行配置。不要将个人许可证、账号令牌或工具凭据放进仓库。

## 文件、材质与可编辑资产

`Assets`、`Packages` 和 `ProjectSettings` 必须一起保留。Unity 的 `.meta` 文件携带资产 GUID，也必须随对应资产保留；不要只下载 C# 文件或只复制 Scene。

游戏使用已导出的 FBX 和纹理。Blender 源位于 `Tools/Art/BlenderSource`，包括人物、家具设备和实验室组合源；它们位于 Assets 之外，Unity 不会要求本机调用 Blender 来导入这些源文件。导出与材质说明在 `Assets/SecondPerson/Art/Source`。

Unity 材质导入脚本以仓库内 `Assets/SecondPerson/Art/Textures` 为基准加载贴图。此次上传前核对了 7 份材质 JSON 的纹理字段，共 200 个引用、46 个不同纹理文件；没有绝对路径引用或缺失文件。这是文件依赖检查，视觉效果仍需实际导入和渲染确认。

可编辑源与历史离线审计保留在工程中；部分美术生成脚本仍含原 D 盘工具链路径。它们用于原工作环境的重建与审计，不是首次打开的前置步骤。需要重新生成时，先检查脚本路径、备份已有资产，再按对应脚本调整 Blender/Python/素材库位置，避免覆盖经过修订的场景或动作。

## 本机目录与排除项

原工作区保持在 `D:\UNITY\SecondPersonUnity`，工具和恢复点位于同一 `D:\UNITY` 工作区。仓库不提交以下内容：

- `Library`、`Temp`、`Obj`、`Logs`、`UserSettings` 等可重建缓存和个人偏好。
- `Reference` 中的原作 PDF、原始任务文本及本地参考资料。
- `UserData` 中的玩家检查点，及原用户存档保护副本。
- `Evidence` 中的原始截图、录像、临时探针程序集、日志和失败尝试。
- `Builds` 中的 Windows 独立运行包。
- 历史修复备份、测试 bin/obj、安装器和账号凭据。

[原作与改编说明](SOURCE_AND_ADAPTATION.md) 记录剧情依据及新增机制，原作 PDF 本身不在仓库。文档中提到的本机证据路径用于说明实际记录位置，远程克隆不包含这些私有目录，也不能据文档路径推断完整验收已通过。

当前普通 Git 管理全部提交文件，没有使用 Git LFS。上传前候选集约 374 MiB，最大单文件 `Tools/Art/BlenderSource/LaboratoryAssembly.blend` 为 35,437,285 bytes；没有达到 50 MiB 的单文件。文件数量和总大小会随之后的文档与资产调整变化。

## 启动与保存

本机入口是 `D:\UNITY\打开第二人称.cmd` 和 `D:\UNITY\游玩第二人称.cmd`。Play-Chapter优先读取本机 `Builds/active-player.json` 并核验程序集；没有该文件时使用 `Builds/Windows`。它们位于仓库之外；远程读者直接使用 Unity Hub 和工程内脚本即可。

`Open-Project.ps1` 根据自身位置找到工程，默认 Editor 为：
`D:\UNITY\Tools\UnityToolchain\6000.3.29f1\Editor\Unity.exe`。
可用 `-EditorPath` 指定另一处相同版本的 Unity.exe。该脚本把子进程临时目录、UPM 缓存、GI 缓存和日志指向工程所在工作区。

Editor 检查点在工程根目录 `UserData/Saves`。Windows 玩家检查点在 EXE 旁的 `UserData/Saves`，与 Editor 数据分开。不要将个人检查点加入 Git；测试前先保护自己的存档。画质、阴影、视角、显示、声音与阅读设置独立保存在 UserData/Settings/preferences.json；首次迁移读取已有 PlayerPrefs 偏好，之后设置不随检查点读写。

## 构建 Windows

需要 Unity 6000.3.29f1 对应的 Windows Build Support。停止 Play 后，使用菜单“第二人称 → 第一章 → 构建 Windows 完整章节”，对应入口：

`SecondPerson.EditorTools.ChapterDelivery.BuildWindows()`

该入口构建完整 ChapterOne，输出 `Builds/Windows/SecondPerson.exe`，将实际 BuildReport 摘要写入本机 `Evidence/Chapter/windows-build.json`。构建完成后，原 D 盘环境可使用：

```powershell
python Tools/VerifyWindowsBuild.py --write-evidence
python Tools/PackageWindows.py
```

核验和打包工具当前要求项目处于 `D:\UNITY` 内；其他目录使用者需要先调整该本机路径约束。核验检查 BuildReport、场景和核心运行文件；打包复制玩法、许可和启动器，不替代启动测试。交付时保留整个 Windows 目录，不能仅复制 EXE。仓库不内含已验收的 Windows 二进制包。

本轮经过隔离验收的候选包使用 `Tools/Review/BuildReviewRelease.cs` 构建，`RunAcceptanceSuite.ps1` 在同一 DLL 上依次执行 13 个阶段。`PublishVerifiedBuild.ps1` 校验结果、保留本机 UserData、备份旧 Windows 目录并生成不含私人进度的分享包；`-PackageOnly` 可在旧窗口仍运行时生成独立版本目录和ZIP，不接触旧包。不能把旧构建报告套用到新发布包。

## 测试工具

- `Tools/DomainTests/run-tests.ps1`：领域规则。
- `Tools/ChapterFlowTests/run-tests.ps1`：报告工作区序列化。
- `Tools/PortablePathsTests/run-tests.ps1`：Editor/Player 保存路径。
- `Tools/CheckEngineAdapters.ps1`、`CheckEditorSources.ps1`：使用实际 Unity/包程序集进行离线编译检查；需要先导入工程，并按安装位置传入 UnityRoot。
- `Tools/Chapter`、`Tools/Locomotion`：正常输入路线、报告、接触与移动验证工具。
- `Tools/Recording`：实际 Game View 录制与媒体解码核验。
- `Tools/Native`：独立 Windows 程序启动、保存快照和原生操作方案。

前三项需要 Windows .NET Framework 的 C# 编译器。测试输出在本机生成，不作为源码。Editor 自动输入需要正在运行且可接收输入的 Game View；普通 Windows 原生按键检查另行执行。输入计划中的 `prepared_not_executed` 表示准备状态，不能作为路线通过结果。部分操作脚本使用原 D 盘绝对路径，运行前须核对当前工程与工具位置。

## 来源与许可

逐项来源在 [ASSET_LICENSES.csv](../Assets/SecondPerson/Art/ASSET_LICENSES.csv)。MakeHuman/MPFB 人物基础素材的 CC0 记录、素材作者信息和原创音频说明在 [Art/Licenses](../Assets/SecondPerson/Art/Licenses)。中文字体 OFL 原文在 [Common/Fonts](../Assets/SecondPerson/Common/Fonts/OFL-NotoSansSC.txt)，TextMesh Pro 附带字体也保留自身许可。

此次仓库整理没有添加 MIT、Apache 或其他统一项目授权。第三方工具软件与素材的许可分别保留，不将工具代码许可自动套用到整个游戏。

上传前对 Tools 下 99 份候选文本扫描了常见 GitHub/OpenAI/AWS 凭据格式、私钥头、含凭据 URL 与明文敏感赋值模式，命中 0；只记录路径与数量，没有输出凭据值。候选集中未发现 EXE、DLL、PDB、ZIP、7z、MP4、PDF 或响应文件 RSP。此项是有限模式检查，并非对所有形式敏感信息的保证。
