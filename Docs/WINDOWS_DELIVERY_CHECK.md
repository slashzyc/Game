# Windows 交付检查记录与后续执行

审查日期：2026-12-02。此记录来自只读文件/源码检查，没有控制 Editor、窗口或键鼠，也没有启动游戏。生产 Assets 未修改。

## 实际状态

- Evidence/Chapter/B2/validation-summary.json 为完整 B 路线通过记录；它早于当前人物动画修订。
- A3 首步返回标题失败，外层 success=false / restored=true；不能计为 A 路线通过。A/A2 也不是完成记录。
- 尚无 C 目录或部分报告停止/重启恢复结果。
- 尚无 Builds/Windows/SecondPerson.exe 与 Evidence/Chapter/windows-build.json。
- 尚无 Evidence/NativeWindows 原生键鼠结果。
- 已有实际 GameView MP4 长10.17秒；不是要求的60–90秒演示。
- 当前项目存档仍为测试存档，SHA与 OriginalCheckpoint 的两个保护文件不同。最终由root在停止Play后恢复原文件；本次没有触动存档。

机器可读快照：Evidence/Chapter/delivery-readiness-20261202.json。当前缺包检查：Evidence/Chapter/windows-package-check.json，passed=false 是预期的未构建状态，不是运行失败。

## 打包修复

Tools/PackageWindows.py 原先只检查 EXE 非零。现在通过 Tools/VerifyWindowsBuild.py 同时检查：

- 实际 Unity BuildReport 为 Succeeded、totalErrors=0、场景为完整 ChapterOne、输出路径一致。
- Windows PE EXE、UnityPlayer.dll、Data/boot.config、场景数据与 Mono 或 IL2CPP 核心运行文件存在且非零。
- 把 BuildReport 哈希、构建时间、后端、核心文件哈希写入 package-manifest.json。

备份：D:\UNITY\Backups\delivery-audit-20261202\PackageWindows.py。
两份 Python 源码已语法检查通过；现有四份启动/快照/比较 PowerShell 已解析通过。完整构建尚未产生，所以没有宣称打包成功或启动通过。

## D 盘路径

- 完整构建入口是 SecondPerson.EditorTools.ChapterDelivery.BuildWindows()，只构建 Assets/SecondPerson/Scenes/ChapterOne.unity，BuildOptions.None，Windows64。
- Windows游戏自身存档和证据通过 PortablePaths 按 Application.dataPath 父目录保存，即 Builds/Windows/UserData/Saves 和 Builds/Windows/Evidence。
- Play-Chapter.ps1、原生验收启动器与打包启动器均显式把 TEMP/TMP 和 -logFile 指向 D 盘目录。
- 游戏音量和画质用 PlayerPrefs；Windows 上是当前用户注册表设置，不是工程在 C 盘创建的游戏数据文件。系统/驱动自身缓存不由这份游戏脚本控制，不应宣称进行了全系统无C写入监控。

## 构建后的执行顺序

1. 由root完成当前动画导入、场景审计、实际键盘/路线/接触与录制；固定最终源码和资产版本。
2. 停止Play，在实际Editor执行 ChapterDelivery.BuildWindows，查看 BuildReport及Console，不能仅看旧EXE。
3. 使用现有 Python 运行 Tools/VerifyWindowsBuild.py --write-evidence。它只做文件/报告核验，失败时不会创建可分发的占位包。
4. 运行 Tools/PackageWindows.py，复查 package-manifest 和许可证/玩法文件。必须完整保留 Windows 文件夹。
5. 原生桌面可访问时，按 Tools/Native/NATIVE_WINDOWS_ACCEPTANCE.md 启动真实Player，建议1920×1080；记录普通开场、WASD短按、Shift组合键、E/Tab/Esc、菜单阻断、检视鼠标操作、F12画面、保存/正常退出/重启续读。
6. 当前sky公开API只有短按，没有按住时长参数。原生短按证据和引擎跨帧连续按键证据分开报告。
7. 读取Player日志与真实60秒帧时间，记录分辨率/渲染比例/硬件/聚焦帧；Recorder固定帧率不能作性能结论。
8. 保存最终实际视频、六区和关键接触画面；复核 Docs/TEST_REPORT、CHAPTER_COMPLETION 与玩法链接。
9. 停止owned Play/Player；保护测试证据后恢复原用户存档并核对 OriginalCheckpoint/manifest.json。本任务不代替root执行该恢复。

文件核验仅证明已检查的文件与既有BuildReport一致，不能证明当前源码已被该构建包含，也不能替代程序启动、键鼠流程或视觉观感。