# Windows 发布准备

源码仓库已可从 [slashzyc/Game](https://github.com/slashzyc/Game) 下载。首推为 main 分支提交 `247a293a87ffdc4b4d65905bcf79df6b09cb178a`，包含980个文件。后续动作、镜框和眼部修订以之后的源码提交及实机报告为准；源码已发布不代表 Windows 游戏发行包已经完成。

本页记录发布前准备，不表示创建了 GitHub Release 或上传了 Windows ZIP。当前主要实测结论仍见 [测试报告](TEST_REPORT.md)。

## 已确认的新增证据

2026-12-02（America/New_York）完成一段实际 Unity Game View 动作片段。本地文件以 UTC 命名：

- 视频：`Evidence/Recordings/SecondPerson_GameView_20261203_030455_043.mp4`。
- 输入：`Evidence/Recordings/Input/locomotion-revised-20261203-030447-962.json`。
- 解码：同名 `-verification/verification.json`。

实际解码时长20.03秒，1920×1080、H.264、AAC双声道，解码退出码0，无解码错误。录制器按20秒配置正常停止；墙钟21.2765秒，期间602个Unity帧。正常新游戏、走至走廊、W/S往返、短按左右反向、Shift快走和松键回到Idle均完成，输入驱动没有报告失败，结束状态为聚焦的Explore。

这是引擎 Input System 输入与实际录制的证据。20秒连续画面已审看，起步、反向和停步的动作观感已有改善；目前没有实现脚底锁定（foot locking），不能据此声称完全消除了滑步。恒定30fps是录像格式，不是实时性能结果，也不替代 Windows 原生键盘验证。20秒动作片段不代替整章要求的60–90秒演示。

镜框修复已合入工作区。执行实际视觉检查的主代理已确认四名人物的Unity眼部诊断近景通过，不再出现此前的白眼问题。最新胸牌、签字和投影仍需在桌面恢复后补查正常游戏画面。

Windows构建已完成：`Evidence/Chapter/windows-build.json` 记录Unity `6000.3.29f1`、ChapterOne场景、`Succeeded`、0错误、0警告，完成时间为 `2026-12-03T03:33:18.4744159Z`，构建总大小238,753,119 bytes。`PackageWindows.py` 已于03:33:35Z完成；`Evidence/Chapter/windows-package-check.json` 为 `passed=true`、`issues=[]`，`Builds/Windows/package-manifest.json` 记录核心文件哈希、启动器与五份许可。以上证明当前构建与包文件检查完成，Windows原生运行验收仍待执行。

## 等待最终实测的数据

| 项目 | 需要补齐的实际结果 |
| --- | --- |
| 动作观感 | 20秒连续画面已审看并确认改善；仍需最终正常玩法复核，尚无脚底锁定，不标作完全无滑步 |
| 人物近景 | 四人Unity眼部诊断近景已通过；补齐最终正常游戏距离下的人物与胸牌画面 |
| 三结果 | A95项与CFinish67项正常引擎输入段已完成；把A/B/C记录与最终资产版本对应归档 |
| 存读档 | CPrepare18项及CFinish恢复断言通过；补齐与实际场景重启记录的关联；Windows正常退出/重启续读 |
| 接触与六区 | 桌面恢复后检查最新胸牌、签字手指/纸面关系与投影正常画面，补齐负责人对话和六区最终截图 |
| Windows构建 | 当前Succeeded BuildReport、0错误/0警告与包结构核验已完成；最终源码/资产再变更时需重新构建并绑定最终提交 |
| 原生输入 | 独立程序WASD/Shift/E/Tab/Esc、菜单阻断、检视鼠标和保存记录 |
| 演示与声音 | 60–90秒连续实际玩法片段、解码/画面/音轨检查 |
| 性能 | 不启用Recorder固定时钟的实际帧时间、硬件、分辨率、渲染比例及聚焦情况 |
| 收尾 | 原用户检查点恢复SHA、最终测试报告与视觉评分、明确保留的问题 |

这些结果由执行实际测试的主代理补齐，发布准备工具不能替它们生成“通过”。

## 安全生成本地 Windows ZIP

所有输出继续位于 D 盘工程的 Builds 下。先使用 Unity 的 ChapterDelivery.BuildWindows 构建，再运行：

```powershell
python Tools/VerifyWindowsBuild.py --write-evidence
python Tools/PackageWindows.py
python Tools/PrepareWindowsRelease.py
python Tools/PrepareWindowsRelease.py --create
```

VerifyWindowsBuild 检查实际 BuildReport 和核心运行文件。PackageWindows 添加启动器、玩法与许可。PrepareWindowsRelease 默认只核验；只有显式 --create 且检查通过才创建带唯一时间戳的ZIP，不覆盖旧包，不启动游戏、不执行Git操作、不上传网站。

ZIP只纳入游戏运行目录（含 `SecondPerson_Data`、`MonoBleedingEdge` 与 `D3D12`）、核心程序、启动器、玩法、许可与包清单。UserData、Evidence、Temp、日志和调试符号不会加入。输出位于 `Builds/ReleaseArtifacts`，附带文件大小、SHA-256和ZIP CRC检查结果。若Windows构建尚不存在，脚本失败退出，不能生成占位发行包。

即使ZIP完整，也必须先确认上表中的实际验收结果，再决定对外发布内容和说明。包检查仅证明指定文件与构建记录一致，不证明所有功能或观感已经通过。

## 本次源文件与嵌图复核

新增眼镜修订涉及主角FBX、林致远/助手Blender源和 `Tools/Art/build_characters.py`。本次只读源码模式检查没有发现个人用户目录、通讯附件路径、密钥或外链嵌图。两份Blender源沿用资产代理已做的项目纹理哈希检查：林致远14张贴图已打包，助手13张贴图使用相对路径；本次没有再次展开二进制。

主角Blender候选文件为49,581,643 bytes，仍小于50MiB。它比首推审查时的最大文件大，因此首次仓库体积记录只代表当时的快照。源模型沿用已记录的MakeHuman/MPFB素材和项目生成内容，没有在此项修订中加入新的外部图片。许可清单继续保留，不新增统一项目授权。

录制工具说明中的个人Python安装路径已改为通用python调用。运动复核脚本只处理本机实际视频/输入文件，生成裁切联系表用于检查，原始MP4保持不变；这些检查图不能单独冒充未经裁切的最终游戏展示。

## 最新独立测试与路线段

2026-12-02实际重新运行现有三套独立测试：DomainTests 26例/328断言、ChapterFlowTests 13项、PortablePathsTests 18项，均0失败、进程退出码0。测试使用现有脚本与系统.NET Framework编译器，TEMP/TMP和所有生成输出在D盘。原始输出和当前源码SHA保存在本机Evidence/Regression本次目录；这不是Unity UI、物理存读档、人物动作或原生键盘的替代测试。

只读核对新增实际路线段：

- A3/A-20261203-031324-676/result.json：95项操作，DelegatedSignature，failure=null。
- C/CPrepare-20261203-031513-141/result.json：18项操作，部分报告保存，failure=null。
- C/CFinish-20261203-031651-204/result.json：67项操作，恢复内容断言通过并达成Reserved，failure=null。

上述结果为passed_engine_virtual_input_segment，仍需与root实际重启/最终版本和视觉证据关联，不标作Windows原生输入。

最终Editor用户存档恢复点已更新为Evidence/Chapter/ReopenedSession/20261203-024327，按该目录checkpoint-manifest.json恢复并核对SHA；2026-12-01 OriginalCheckpoint只保留历史，不覆盖新用户状态。
## 本次构建配置差异审查

只读比较当前工作区与HEAD，并核对项目实际URP包源码：

- `ProjectVersion.txt`、`Packages/manifest.json` 和 `Packages/packages-lock.json` 没有内容差异，Unity仍为6000.3.29f1，没有版本升级。
- `Assets/DefaultVolumeProfile.asset` 从空配置补齐19个组件、121个覆盖参数，符合URP构建前 `TryEnsureAllOverridesForDefaultProfile` 的行为。主要效果保持中性：Bloom、MotionBlur、FilmGrain、Vignette、ChromaticAberration强度0，DepthOfField与Tonemapping模式0；这是默认参数具体化，不是增加这些视觉效果。
- `LaboratoryURP.asset` 的33个变化字段全部是构建生成的 `m_Prefilter*`。renderScale=1、MSAA=4、HDR与深度/不透明纹理开关、主/附加阴影2048、阴影距离25与级联1均未改变。源码管线的renderScale=1不影响运行时低分辨率设置对克隆管线的调整。
- `UniversalRenderPipelineGlobalSettings.asset` 仅补入14个已有设置的运行时引用，资产版本仍为10；`ProjectSettings.asset` 仅具体化Standalone的静态合批1、动态合批0。上述四项序列化差异可随本次源码提交保留，不需要回退。
- `GraphicsSettings.asset`、`ShaderGraphSettings.asset` 与中文SDF字体在检查时均无内容差异；Git的换行警告不代表设置改变。对当时27个已修改文本文件的新增行进行常见个人Users路径和凭据模式扫描，匹配数为0。该检查不覆盖FBX/Blender二进制内容。

本次审查未修改任何Assets或ProjectSettings文件，未操作Editor、构建或Git提交。
