# Unity 工具链与环境实查

检查日期：2026-11-30 至 2026-12-01（America/New_York）。此记录只证明明确列出的工具状态，不代替 Play Mode、Windows 构建或实机验收。

## 当前结论

- Unity **6000.3.29f1 (96d2fe17529c)** 已安装成功并迁移至：`D:\UNITY\Tools\UnityToolchain\6000.3.29f1\Editor\Unity.exe`。安装脚本退出码 **0**，Windows Mono 模块 `windowsstandalonesupport` 存在。
- 初次安装的 C 盘临时空间问题已通过仅设置安装子进程的 `TEMP` / `TMP` 到 D 盘解决；没有更改系统全局环境，也没有删除用户其他文件。
- Unity Hub **4.0.2.65535** 已为当前 Windows 用户成功安装；用户亲自完成登录与激活。实际 Editor 日志已成功解析并更新 Unity Personal entitlement。
- 迁移前已完成真实 Editor 编译、材质修复重导入、场景/Prefab 保存与绑定审计；12 个交互、2 个 Humanoid Avatar，审计 errors=[]。原始首次日志含已修复的材质导入次序异常，通过结果是 `Evidence/unity-reimport.log` 和 `editor-binding-audit.json`。迁移后新增 Recorder、portable 路径、PlayModeSmoke 与几何修复也已通过一次实际 D 盘 Editor 导入编译和审计（详见末尾）。
- 后文保留安装前检查与失败诊断历史，不应把其中早期“未安装”状态读作当前状态。

## 已有工作区

- 原根目录为 Godot 4.x 工程；`second_person/` 为 Ren'Py 第一章工程。
- 未发现既有 Unity 工程的 `ProjectVersion.txt`、`manifest.json` 或 `packages-lock.json`。
- 新 Unity 工程独立放置于 `SecondPersonUnity/`，不修改原 Godot 与 Ren'Py 工程。
- 安装前未在标准安装位置、常见 D 盘工具目录、程序卸载注册表或用户 Unity 配置位置发现 Unity Hub / Unity Editor。
- 安装前标准许可目录不存在；没有读取、申请或伪造任何 Unity 账号、序列号或许可。

## 硬件与系统（实际读取）

| 项目 | 结果 |
|---|---|
| 机型 | ASUS TUF Gaming F16 FX607JVR |
| CPU | Intel Core i9-14900HX，24 核 / 32 逻辑处理器 |
| 内存 | 16,779,841,536 字节，约 15.63 GiB |
| GPU | NVIDIA GeForce RTX 4060 Laptop GPU；另有 Intel UHD Graphics 与两项虚拟显示适配器 |
| NVIDIA 驱动 | 32.0.16.2114 |
| 系统 | Windows 11 家庭版中文版，10.0.26300，64 位 |
| 检查时 C 盘可用 | 约 8.36 GiB |
| 检查时 D 盘可用 | 约 62.7 GiB |

WMI 的 `AdapterRAM` 字段为 32 位值，不能用来认定 RTX 4060 的完整显存容量。本记录不据此宣称显存数值。尚未测量 Unity 帧率。

## 版本依据

采用 Unity **6000.3.29f1**，revision **96d2fe17529c**。官方发布页日期为 2026-11-19；官方支持页将 Unity 6.3 列为 LTS，并给出支持至 2027 年 12 月。

已写入 `ProjectSettings/ProjectVersion.txt` 和 `Packages/manifest.json`。清单中明确锁定：

| 包 | 版本 | 核查依据 |
|---|---|---|
| Universal Render Pipeline | 17.3.0 | Unity Graphics 官方源码 changelog：对应 6000.3 |
| Input System | 1.20.1 | Unity 6000.3 包版本页 |
| Cinemachine | 3.1.8 | Unity 6000.3 包版本页 |
| Timeline | 1.8.13 | Unity 6000.3 包版本页 |
| uGUI | 2.0.0 | 已核对安装后的 BuiltInPackages/package.json，并由 Package Manager 实际解析 |

没有手写 `packages-lock.json`。该文件已由匹配 Editor 的 Package Manager 在首次实际导入中生成；依赖解析成功本身仍不能代替脚本编译或 Play Mode。

## 安装下载

官方 Windows Editor 安装包：

`https://download.unity3d.com/download_unity/96d2fe17529c/Windows64EditorInstaller/UnitySetup64-6000.3.29f1.exe`

2026-11-30 实际 HEAD 返回 HTTP 200，Content-Length **4,205,154,408** 字节，支持字节范围下载。

官方 Windows IL2CPP 模块 HEAD 返回 **252,744,808** 字节。初次仅安装 Editor 自带的 Windows Mono 支持，不需要为第一轮 Windows 构建安装 IL2CPP。

下载位置：`D:\CodexTools\SecondPersonUnity\UnitySetup64-6000.3.29f1.exe`。

计划安装位置：`D:\CodexTools\SecondPersonUnity\6000.3.29f1`。不把数 GB 的 Editor 放到空间紧张的 C 盘。安装完成情况与实际启动日志在本文件后续追加。

## 激活限制

Unity 官方明确要求使用已激活许可。Unity Personal 需要用户登录 Unity Hub 激活；命令行序列号流程不适用于 Personal。没有可用许可时，安装 Editor 并不等于可进入 Play Mode。

本次不会代替用户创建账号、填写身份信息、申请 Pro 或绕过激活。若实际启动报告缺少许可，准确记录退出码与错误，并将 Unity 实机项标记为未验证。

## 其他工具

- `C:\Program Files\Blender Foundation\Blender 4.2` 只剩 Python `__pycache__` 残留，没有 `blender.exe`，不能视为可用 Blender。
- 系统 `dotnet --list-sdks` 返回空；有 .NET 6 / 8 runtime，但没有 SDK。
- Windows .NET Framework 的 `csc.exe` 存在。其编译检查不能代替 Unity 编译；Editor 安装后可进一步使用配套 Roslyn 与 Unity Managed 程序集进行独立编译检查。
- VRoid Studio 2.14.0 的可执行文件存在；不将其自带内容或用户未授权资产假定为可再分发资源。

## 官方参考

- [Unity 6000.3.29f1 发布与安装包](https://unity.com/releases/editor/whats-new/6000.3.29f1)
- [Unity 6 支持周期](https://unity.com/releases/unity-6/support)
- [Unity 6000.3 命令行安装](https://docs.unity3d.com/6000.3/Documentation/Manual/InstallingUnity.html)
- [Unity 6000.3 Editor 命令行参数](https://docs.unity3d.com/6000.3/Documentation/Manual/EditorCommandLineArguments.html)
- [Unity Hub 许可管理](https://docs.unity.com/en-us/hub/manage-license)
- [Input System 对应版本](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.inputsystem.html)
- [Cinemachine 对应版本](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.cinemachine.html)
- [Timeline 对应版本](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.timeline.html)
- [URP 官方 changelog](https://github.com/Unity-Technologies/Graphics/blob/master/Packages/com.unity.render-pipelines.universal/CHANGELOG.md)

## 下载验证结果

- 已完整下载 Editor 安装包，长度与官方 Content-Length 一致。
- Windows Authenticode 校验状态为 `Valid`（枚举值 0）。签名者：Unity Technologies SF。
- 本地 MD5：`3968A480713B12BC004F1BB6985FAAFE`。
- 官方 release API 的 `integrity`：`md5-OWikgHE7ErwATxu2mF+q/g==`，解码后的 MD5 与本地完全一致。
- 官方 Editor 安装占用估计：8,401,586,572 字节。
- 原始官方元数据保存在 `Reference/unity-release-6000.3.29f1.json`。
- 已按官方参数启动 `/S /D=D:\CodexTools\SecondPersonUnity\6000.3.29f1`，进程正在运行。最终结果将在下方补充。

## 安装尝试结果

两次官方 Windows 安装器调用都已结束：

| 尝试 | 参数 | 安装器退出码 | Editor 文件 |
|---|---|---:|---|
| 1 | `/S /D=D:\CodexTools\SecondPersonUnity\6000.3.29f1` | 2 | 不存在 |
| 2 | `/S /NCRC /D=D:\CodexTools\SecondPersonUnity\6000.3.29f1` | 2 | 不存在 |

第二次仅在完整官方 MD5 和 Authenticode 已通过后跳过重复 CRC 阶段；未更改安装包，也未更改系统安全策略。目标目录为空。两次参数的 `/D=` 均为最后参数，路径没有空格，没有将其括在引号中，符合官方安装文档。

当前执行 shell 的 Windows 管理员令牌检查为 `False`；这不等于已经证明退出码 2 的原因。安装器未输出可归因的错误文本。准确状态是：**安装器失败，具体原因未确认**。

随后取得官方 7-Zip 26.06，尝试只读列出安装包。7-Zip 只能识别其 PE 外壳，指定 NSIS 格式返回 `Cannot open the file as [Nsis] archive`。未因此伪造、修改、跳过 Unity 许可。

下一步可由用户以管理员身份交互运行已校验的安装器，查看具体错误或完成 Windows UAC 授权：

```powershell
Start-Process -Verb RunAs -FilePath 'D:\CodexTools\SecondPersonUnity\UnitySetup64-6000.3.29f1.exe' -ArgumentList '/D=D:\CodexTools\SecondPersonUnity\6000.3.29f1' -Wait
```

此命令保留交互安装界面用于诊断；不要据此认定 Unity 已安装。成功后还需要 Unity Hub 的有效许可激活。

截至本次记录：Editor 导入与编译、Game View 实操、Windows 构建、Windows 产物启动、实机 FPS 与录像，均尚未完成。Installer 的通过校验不能替代任何这些检查。

## 交互诊断补充：已观察到临时盘耗尽

在主代理启动的交互安装尝试（PID 22176）中，安装窗口显示 `Unpacking data`。同时实际读取到：

- 安装器累计读取约 4.09 GB，累计写入约 7.21 GB。
- D 盘可用空间保持约 63.15 GB，D 目标目录仍空。
- C 盘可用空间从约 7.37 GB 下降至 **0 字节**。

这证明安装器在正式写入指定 D 盘目标前，仍使用 C 盘临时空间解包。新出现 `C:\Users\slash\AppData\Local\Temp\nshA99A.tmp`；未关闭句柄时目录长度显示为 0，不能据此认为没有实际占用。

没有删除任何无法确认归属的临时文件。正常 shell 对该高权限安装器的 `Stop-Process` 返回 Windows 拒绝访问；这不是自动审批拒绝。下一次安装应仅对该安装器子进程指定 D 盘 `TEMP` / `TMP`，不修改系统全局环境。

此前两次静默退出码 2 与这次临时盘耗尽现象一致，但仍以实际交互观察和后续 D 临时目录重试结果作为诊断依据。

## D 临时目录安装、Hub 与实际导入

`Tools/InstallUnityDTemp.cmd` 仅在其进程树内设置：

```bat
set "TEMP=D:\CodexTools\SecondPersonUnity\Temp"
set "TMP=D:\CodexTools\SecondPersonUnity\Temp"
"D:\CodexTools\SecondPersonUnity\UnitySetup64-6000.3.29f1.exe" /S /D=D:\CodexTools\SecondPersonUnity\6000.3.29f1
```

用 Windows `RunAs` 启动此脚本后，实查临时解包文件出现在 D 盘，C 盘空间保持稳定。最终 `D:\CodexTools\SecondPersonUnity\install-dtemp-result.txt` 内容为 `0`，Editor 与 Windows Standalone Mono 模块存在。

Unity Hub 官方当前版本通过 `https://public-cdn.cloud.unity3d.com/hub/prod/latest.yml` 核实为 **4.0.2**（2026-11-24）。官方 MSIX：`https://public-cdn.cloud.unity3d.com/hub/prod/4.0.2/UnityHubSetup-4.0.2-x64.msix`，62,045,541 字节；Authenticode 为 Valid，Unity Technologies SF 签名。本地 SHA256：`547DC633C75792F8D11F9051047604E68F17D58F15BE2ACAFB41816CD9E6655F`。

已按[官方当前 Hub 安装文档](https://docs.unity.com/en-us/hub/install-hub-win-mac)用 `Add-AppxPackage` 安装。系统登记版本 `4.0.2.65535`；启动别名为 `C:\Users\slash\AppData\Local\Microsoft\WindowsApps\unityhub.exe`。没有自动登录、创建账号或填写身份信息。

用户确认亲自激活后，实际运行：

```powershell
& 'D:\CodexTools\SecondPersonUnity\6000.3.29f1\Editor\Unity.exe' -batchmode -nographics -quit -projectPath 'C:\Users\slash\OneDrive\文档\ChatGPT\游戏\SecondPersonUnity' -logFile 'C:\Users\slash\OneDrive\文档\ChatGPT\游戏\SecondPersonUnity\Evidence\unity-first-import.log'
```

日志确认引擎版本、Personal entitlement、Package Manager 依赖解析与 Bee 编译启动。`-nographics` 的本次导入不产生可作为实机画面验收的截图。

## Editor 实际导入与场景生成结果（2026-12-01）

1. 首轮 `unity-first-import.log`：进程退出码 0，实际编译生成 `Assembly-CSharp.dll` 与 `Assembly-CSharp-Editor.dll`，Package Manager 创建 lock。但 FBX 材质后处理存在 `URP/Lit` 在首次导入顺序中尚未就绪的异常，因此这一轮**不计为导入通过**。
2. 修复为显式加载 URP/Lit，并由 `SecondPerson.EditorTools.RepairFirstImport.Run` 同步重新导入纹理与 10 个 FBX。实际 Unity 调用日志 `Evidence/unity-reimport.log`，进程退出码 **0**。
3. 重导入日志未检索到 `error CS`、`InvalidOperationException`、`NullReferenceException`、`MissingReferenceException` 或 `Rig Error`。已创建并保存：
   - `Assets/SecondPerson/Scenes/Laboratory.unity`
   - `Assets/SecondPerson/Prefabs/LaboratorySlice.prefab`
   - 材质、动画控制器、URP 设置、相机、输入、界面和交互绑定。
4. 同一真实 Editor 流程重新打开保存的 Scene，并通过 `LaboratoryAudit` 序列化绑定检查。证据为 `Evidence/editor-binding-audit.json` 与 `Evidence/editor-scene-built.txt`。

**已通过范围：匹配 Unity Editor 的导入、C# 编译、实际 Scene/Prefab 保存及序列化绑定审计。**

上述调用均为 batchmode + nographics。它们不证明 Game View 操作、人物接触动画、镜头、美术质量、三条结局路线、Windows构建或性能达标；这些由后续实际运行验收单独记录。

曾为许可不可用的备选路径准备 `Tools/CheckEngineAdapters.ps1`（仅真实 Unity Managed + Roslyn 引用，不含 stubs），但本次已能做真实 Editor 编译，因此没有用该离线子集检查替代上述结果。

## D 盘迁移与 Recorder 接入（2026-12-01）

用户随后明确要求任务文件集中放在 D:\UNITY。主任务对工程 26,428 个文件完成 SHA-256 复制校验后移除 C 盘源目录；工程现位于 `D:\UNITY\SecondPersonUnity`。Unity 工具链迁移目标为 `D:\UNITY\Tools\UnityToolchain\6000.3.29f1\Editor\Unity.exe`，本条记录时工具文件仍在迁移，尚未从该新路径启动验证。上文 D:\CodexTools 路径均为安装历史。

`Open-Project.ps1` 已由主任务设置子进程 TEMP/TMP 到 D:\UNITY\Temp、UPM_CACHE_ROOT 到 D:\UNITY\Cache\upm、GI 缓存到 D:\UNITY\Cache\gi、Editor 日志到 D 盘 Evidence；未修改系统全局环境。D:\UNITY\6000.6.11f1 是用户已有的另一版本目录，本任务不改动它。

Recorder 5.1.8 已在 `Packages/manifest.json` 声明，并加入 Editor-only `GameViewCapture.cs`。官方 Unity 6000.3 发布包页明确列出此版本；下载包 SHA-1 `f6fc668ad39d29e26eaf475367a74d7b1cff0a07` 与官方 registry 元数据一致。API 已逐项核对官方源码，提供 5 秒短录与 70 秒连续 Game View MP4，目标 1920x1080、30 fps、含游戏音频。此刻尚未由 Package Manager 解析新增包、尚未完成该脚本的实际 Editor 编译或录制，不宣称已有实机 MP4。操作和证据范围说明见 `Tools/Recording/README.md`。

官方依据：
- https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.recorder.html
- https://docs.unity3d.com/Packages/com.unity.recorder@5.1/manual/RecorderMovie.html
- https://docs.unity3d.com/6000.3/Documentation/Manual/upm-config-cache.html
- https://docs.unity3d.com/6000.3/Documentation/Manual/EditorCommandLineArguments.html



## D 盘真实导入、Recorder 编译与几何修复通过（2026-12-01 05:37:54 UTC）

从 `D:\UNITY\Tools\UnityToolchain\6000.3.29f1\Editor\Unity.exe` 对 `D:\UNITY\SecondPersonUnity` 实际运行一次：

```text
-batchmode -nographics -quit
-projectPath D:\UNITY\SecondPersonUnity
-logFile D:\UNITY\SecondPersonUnity\Evidence\unity-d-recorder-import.log
-giCustomCacheLocation D:\UNITY\Cache\gi
-executeMethod SecondPerson.EditorTools.LaboratoryGeometryRepair.RunAndAudit
```

该进程的 TEMP/TMP 为 `D:\UNITY\Temp`，UPM_CACHE_ROOT 为 `D:\UNITY\Cache\upm`。主进程 PID 40432，正常退出码 **0**，日志明确 `Exiting batchmode successfully now!`。本次已实测内容：

- UPM 实际解析 Recorder **5.1.8** 和 openimageio binding **1.0.2**，并更新真实 `packages-lock.json`。
- 实际编译所有工程脚本，包含 portable 路径、报告工作台、GameViewCapture、PlayModeSmoke、LaboratoryGeometryRepair；编译日志 `Tundra build success`。产出 Assembly-CSharp.dll **95,232** 字节、Assembly-CSharp-Editor.dll **66,048** 字节、Unity.Recorder.Editor.dll **300,544** 字节。
- `Evidence/geometry-repair.json`：Prefab 9 处修改，场景继承修改后无需额外修改，二次应用幂等性检查通过。
- `Evidence/editor-binding-audit.json`：753 Renderers、12 Interactables、2 Humanoid Avatars、`errors=[]`。
- 本次日志未找到 error CS、Exception、NullReference、MissingReference 或 Rig Error。

这仍是 `-nographics` 导入编译和已保存场景审计；未以此宣称已经验证 Game View 画面、交互路线、实际帧率或 MP4。下一步由主任务交互启动 `Open-Project.ps1 -CheckOpening` 检查实际游戏画面，再进行 Recorder 短录与连续录制。

## Unity CLI / Pipeline UI verification — 2026-12-01

Official Unity CLI 1.1.0 is installed at D:\UNITY\Tools\UnityCLI\bin\unity.exe; use D:\UNITY\Tools\UnityCLI\unity-d.ps1 so CLI state, temporary files and caches remain on D. Authenticode was valid; SHA256 7c744f5e1e2304a403f9138a75ef4367998876d806472d718de06275249bceab matched the official release. --version and self-update --check were actually executed. com.unity.pipeline 1.0.1 was actually imported/compiled by Unity 6000.3.29f1 and connected to this project (Editor PID 62460); the declared package minimum is Unity 6000.0. Editor account directories were not redirected.

Actual UI verification and boundaries are recorded in Evidence/UI/ui-validation-summary.json. It includes 12 selected native captures at 1920x1080 / 1280x720, advancing player frames, zero measured layout issues, unchanged checkpoint SHA256, zero final Console errors, and the exact final stopped Editor state. This validates actual Unity-rendered UI and real button callbacks. CLI simulated keyboard events did not trigger the expected actions; that input check is explicitly unverified. Pause/Journal/Dialogue/Inspect pages used disclosed UI state setup and do not establish walking or hardware-input behavior. All helper source is outside Assets under Tools/UiValidation, compiled in memory by the official Pipeline; no verification component was added to the player build.
