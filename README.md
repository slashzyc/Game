# 《第二人称》第一章《签字》

简体中文、离线的三维科幻叙事冒险。第三人称探索，具体任务切换第一人称操作。2041 年，林致远需要区分验证结果、理解理论与承担署名责任。第一章在研究机构的六个相连区域展开，包含主角与三名 NPC、实验和证据系统、报告工作台、三种章节结果、检查点与分支回顾。

这是完整第一章的 **Unity 源工程**。当前改版加入科幻 HUD、沿门口和走廊更新的任务导航、13 步顺序行动、第一人称仪器操作及独立奔跑动画。任务设计见 [顺序行动说明](Docs/SCIFI_ACTION_DESIGN.md)，界面方向见 [科幻界面说明](Docs/SCIFI_UI_DIRECTION.md)。本轮结果见 [科幻行动版验收](Docs/SCIFI_FINAL_ACCEPTANCE.md)；[上一版验收](Docs/REVIEW_FINAL_ACCEPTANCE.md) 保留为历史证据。

源码可从 [GitHub · slashzyc/Game](https://github.com/slashzyc/Game) 下载。无需 Unity 的玩家使用完整 Windows 试玩包；二进制、私人进度与原始测试素材不放入 Git 源码。

## 克隆后打开

1. 使用 **Unity 6000.3.29f1**，与 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) 一致。构建 Windows 时安装对应 Windows Build Support；不要自动升级 Editor 或包版本。
2. 克隆仓库。例如在 Windows 上继续使用 D 盘：
   ```powershell
   git clone https://github.com/slashzyc/Game.git D:\UNITY\Game
   ```
   仓库当前不使用 Git LFS，无额外 LFS 下载步骤。
3. 在 Unity Hub 选择“添加现有项目”，选中克隆后的根目录，即同时包含 `Assets`、`Packages` 和 `ProjectSettings` 的目录。
4. 等待首次导入及 Package Manager 解析完成。首次配置需要下载已固定版本的 Unity 包；游戏本身不依赖联网、实时大模型、付费 API 或账号。
5. 在 Project 面板打开 **`Assets/SecondPerson/Scenes/ChapterOne.unity`**，点击 Play。也可用菜单“第二人称 → 完整第一章 → 打开或创建六区场景”打开已保存的场景。

无需先运行 Blender 或重新生成场景。早期 `Laboratory.unity` 是代表场景，完整首章从 `ChapterOne.unity` 开始。

## 操作与画面

WASD 移动，左右 Shift 奔跑，鼠标环顾，E 互动，Tab 日志与证据，Esc 返回或暂停，R 或鼠标中键重置探索视角。具体任务中用鼠标拖动部件、A/D 调整刻度、保持 E 采样或锁紧；Esc 取消未完成操作。菜单支持方向键、Enter 和鼠标。物件检视支持左键旋转与滚轮缩放，报告支持点击和拖拽。详见 [如何游玩](Docs/如何游玩.txt)；[路线说明](Docs/SPOILER_ROUTES.md) 含剧透。

场景采用现实比例的近未来研究机构，六区统一陶瓷墙板、工业设备外壳、冷白照明、青蓝状态反馈与琥珀任务提示。新玩家默认采用 75% 清晰档，另保留 50% 点采样的低清写实与 100% 原生档；界面始终保持输出分辨率。已有玩家的明确画质选择会保留。设置分为画面、显示、视角、声音和阅读动作，支持灵敏度、Y 轴反转、窗口/无边框、数字音量及阴影持久保存。步行速度 1.4 米/秒，奔跑 3.2 米/秒。移动包含渐进起步、制动、转身、接地与台阶处理，步行与独立奔跑动画按实际速度混合，脚步随步幅变化。设计依据与实现范围见 [移动与视觉方向](Docs/MOVEMENT_AND_VISUAL_DIRECTION.md)。

[新版实际游戏画面与操作示例](Docs/Media/ScifiR8/README.md) 包含六区探索、第一人称任务、报告、署名和设置。所有画面来自同一 r8 Windows 包。[移动实机预览](Docs/Media/ScifiR8/scifi-movement-final.mp4) 按记录时标播放约 10 Hz 采样画面，无音轨，不用于判断原生帧率。 [上一版画面与移动预览](Docs/Media/ReviewR4/README.md) 作为历史对照保留。

## 仓库内容

| 路径 | 内容 |
| --- | --- |
| `Assets/SecondPerson` | 完整 Scene、Prefab、FBX、纹理、声音、字体、输入与 C# 代码 |
| `Packages`、`ProjectSettings` | 固定包版本、Unity 项目和渲染设置 |
| `Tools/Art/BlenderSource` | 可编辑 Blender 源文件 |
| `Tools/Art` | 建模、导出、材质和离线审计脚本 |
| `Tools/DomainTests`、`Tools/ChapterFlowTests`、`Tools/MissionTests`、`Tools/PortablePathsTests` | 独立逻辑、报告工作区、顺序任务与保存路径测试 |
| `Tools/Chapter`、`Tools/Locomotion`、`Tools/Recording`、`Tools/Native` | 实机路线、移动、录像和原生输入验证工具 |
| `Assets/SecondPerson/Acceptance`、`Tools/Review` | 隔离存档的 Windows 引擎输入验收、三路线、真实进程重启、画质与移动证据；普通启动不启用 |
| `Docs` | 玩法、改编说明、资产来源、视觉与验证记录 |

原作 PDF、用户粘贴的原始要求、本地私存、原始实测录像/截图（Docs/Media 中的公开摘选除外）、Editor 缓存、安装器和 Windows 构建包不随仓库提交。文档中的 `Reference`、`Evidence`、`UserData` 和 `D:\UNITY\Backups` 是本机保留目录；克隆后缺少这些目录属于正常情况。需要复测时，由相应工具生成自己的结果。

更多环境、构建、脚本路径与上传范围说明见 [仓库指南](Docs/REPOSITORY_GUIDE.md)。

## 原有 D 盘工作区

本机工程仍在 `D:\UNITY\SecondPersonUnity`。双击 `D:\UNITY\打开第二人称.cmd` 编辑工程；完成 Windows 构建后，用 `D:\UNITY\游玩第二人称.cmd` 或工程根目录的 `Play-Chapter.ps1 -Windowed` 启动游戏。两个外层 CMD 属于本机入口，不是克隆仓库的必需文件。本机入口通过 `Builds/active-player.json` 选取已核验的独立版本目录；旧版本目录继续保留，该本机选择文件不随 Git 提交。

工程内 `Open-Project.ps1` 默认使用本机 D 盘的 Unity 安装。其他安装位置可传入 `-EditorPath` 指向 Unity.exe；首次打开也可直接使用 Unity Hub。项目启动器把临时文件、日志和包缓存放在工程所在 D 盘工作区，游戏检查点在工程或 EXE 旁的 `UserData/Saves`。已有用户存档的保护与恢复只在本机执行，不上传私存。

`ChapterWorldBuilder.Build` 打开现有场景；显式 `Rebuild` 会备份后重建，日常游玩不需要执行。

## 资产与验证说明

来源见 [资产说明](Docs/ASSETS.md)、[逐项资产清单](Assets/SecondPerson/Art/ASSET_LICENSES.csv) 和 [许可原文](Assets/SecondPerson/Art/Licenses)。中文字体的 OFL 文件位于 [字体目录](Assets/SecondPerson/Common/Fonts/OFL-NotoSansSC.txt)。本仓库没有新增统一项目许可证，第三方素材保留各自的来源与许可记录。

Blender 预览不作为游戏截图，独立逻辑测试不作为正常流程通关，固定 30fps 录像不作为实时性能测量。整章验收仍以实际 Unity Game View 与 Windows 构建结果为准。
