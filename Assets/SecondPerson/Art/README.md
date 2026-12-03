# 第一章三维资源与六区场景

当前完整章节资源为27个FBX：23个真实道具网格和4个Humanoid（林致远、陈岚、负责人沈衡、评审许遥），外置贴图与67条材质记录。15件新增家具含办公桌椅、会议桌、档案架、双屏控制台、饮水机、软木板、投影幕、清洁推车、实体门、墙面控制板、书册、样本托盘、等候椅及吊灯。正文下方早期实验室表格保留为子集说明。

完整场景生成入口是 `SecondPerson.EditorTools.ChapterWorldBuilder.Build`，保存 `Scenes/ChapterOne.unity` 与 `Prefabs/ChapterOne.prefab`。已有场景不会被Build覆盖；Rebuild先备份。六区通过中央走廊相连，实验室和控制室另有直接维护门形成环路，24基础热点+3NPC+实验室物理门共28交互。所有地面y=0连续，门净宽约1.4m。

模型/贴图完整性与根单位由 `Source/FBXReadbackAudit.json` 校验；这份检查使用Blender导入器，不能替代实际Unity验证。`ChapterTurnAudit.json`记录四人1.2秒交替短步和未修改Walk关键帧；World heading由运行时控制，仍需实机观察转向接触。`ChapterAssetHashes.json`包含模型、贴图和可编辑源文件的SHA256。新负责人和评审离线图明确标注“BLENDER ASSET PREVIEW - NOT UNITY GAMEPLAY”。实际Unity结果以工程Evidence/Chapter目录和主代理审计为准。

2026-12-01 实际接触修复：主角 Reach 增加 15° 腰脊前倾，髋部/双脚不下沉；`ReachPoseAudit.json` 校验其余六段源动作及导出后FBX动作逐帧哈希未变化，另外26个FBX未变。传感器实体托座移至桌前缘，已实测旧站姿腕距0.140米；最终新动画的拿取、插入、供电与签字结果仍以实际Unity回归为准。备用电源放在有实体桌面的维护台上，站位仍为地面。

完整生成配方：原lab生成器→freeze_character_macros→generate_chapter_textures→build_chapter_assets→build_chapter_characters→refine_reviewer_fringe→rebake_chapter_turn→finalize_chapter_meshes→merge_chapter_materials→rebake_main_reach→audit_fbx→finalize_chapter_delivery。所有输出均在D盘工程内。旧 `LaboratoryAssembly.blend` 仍只是原代表场景离线装配，并非六区Unity场景。


下列实验室接口表说明整章复用的 8 件实验室道具及林致远、陈岚两个基础人物。新增六区资产与沈衡、许遥见上方完整清单。实际Unity导入、玩法与Windows构建记录由工程Evidence目录分别提供。

模型位于 `Models/`，真实可编辑 Blender 源在工程的 `Tools/Art/BlenderSource/`，避免 Unity 对 `.blend` 自动调用未注册的 Blender。`LaboratoryAssembly.blend` 是依据 Editor 搭建器布局装配的实验室和相邻走廊，可重新打开编辑，**不是 Unity Scene**。

## 资产与接口

| 模型 | 用途与结构 | 已命名可操作节点 |
|---|---|---|
| LabApparatus | 空心仪器腔、法兰、螺钉、玻璃观察窗、铜线圈、泵、散热片、工作台、插座和控制屏 | SensorSocket |
| SensorS17 | 独立金属传感器、光学端、接头、橡胶握持环、编号标牌；未预装进设备 | HandGrip、Connector |
| CalibrationStation | 参考输入接口、校准表、独立托架、仪表与信号线 | SensorCradle |
| Workbench | 倒角木桌、金属支撑、抽屉、电脑、逐键键盘、纸张、铅笔与杯子 | 各部件独立网格 |
| TaskLamp | 双臂工作灯、转轴、底座、灯罩与软线 | 各部件独立网格 |
| PowerCabinet | 独立备用电源、服务面板、紧固件、断路手柄、灯、散热格栅和电缆 | BreakerPivot |
| SampleCabinet | 有厚度的柜体、隔板、托盘、样本瓶、玻璃和独立门框 | DoorLeft、DoorRight |
| ReturnContainer | 有厚度的回收容器、标签、开口和独立盖板 | ReturnLid、LidHinge |
| LinZhiyuan | 亚洲面部底模、眼球/眉毛/睫毛、短发、夹克/衬衫/长裤、鞋、眼镜、工牌 | 64 骨 mixamo_unity 骨架 |
| Assistant | 独立亚洲面部参数、眼球/眉毛/睫毛、马尾、蓝衬衫/长裤、鞋和工牌 | 64 骨 mixamo_unity 骨架 |

建模单位为米，Blender 坐标 Z 向上、道具正面朝 -Y，FBX 使用 `-Z forward / Y up` 导出。8件静态道具的导入根已规范为单位缩放与零旋转，避免米制场景摆放覆盖导出换算。平层模型采用 FBX_SCALE_ALL 与空间烘焙；3件有可动子层级的模型采用保持世界矩阵的根坐标转换，避免 Blender 对嵌套 Empty 的空间烘焙错误。Unity 中的朝向、Avatar 自动识别与缩放仍应通过实际导入核对，不能由 Blender 读回代替。

工作桌顶面约 0.7975m。传感器应放在约 0.800m，不能使用 0.87m。校准台 `SensorCradle` 高 1.000m。实验设备 `SensorSocket` 高 1.140m。传感器底部为原点，高约 0.202m，握持点高 0.100m。搭建器优先查找命名节点，避免依赖手写坐标。

## 人物与动画

主角身体目标身高 1.75m，助手 1.66m；头发会略增整体包围盒。每人含 `Idle`、`Walk`、`Inspect`、`Reach`、`Terminal`、`Turn`、`Gesture` 七个动画，属于本项目程序编排并烘焙的关键帧，不是动作捕捉。FBX 动作名可能带角色前缀，应按末尾动作名匹配。

右手骨为 `mixamorig:RightHand`。Walk 为原地循环，28/30 秒一循环，按 1.4m/s 标定；快速走可同步提高位移和播放速率。步幅检查发现的伸腿浮高已通过下沉骨盆修复，并重新导出。Reach 末帧恢复 Idle；实际物件拿取、安装和桌面接触仍需 Unity 的接触对齐与操作测试。

生成器的宏形变已冻结进网格，避免 FBX 携带冗余宏参数动画。人物仍是可编辑网格、UV、材质和骨骼，参数留在 `build_characters.py`。面部表演能力有限，不适合长时间极近特写。

## 材质

`Source/UnityMaterials.json` 使用 JsonUtility 可读取的 `materials` 数组，包含名称、RGBA、金属度、粗糙度、基色贴图、法线贴图和 Alpha Clip。粗糙度转换为 URP Smoothness 时使用 `1 - roughness`。

仅头发、眉毛和睫毛使用裁剪透明；皮肤、眼球和服装默认不裁剪。玻璃使用独立透明材质，不能把人物皮肤当作玻璃。某些道具导出的材质名带 `.001` 后缀，找不到精确记录时可去掉末尾数字后缀匹配 `SP_*` 参数。

真实皮肤、头发、服装和鞋贴图来自 MakeHuman CC0 系统资产。木纹和细微粗糙度图是确定性程序生成的原创纹理。Blender 的辅助噪声节点不会等价传入 Unity；交付使用外置图和显式材质参数。

## 来源与复现

- Blender：4.5.17 LTS，[官方版本目录](https://download.blender.org/release/Blender4.5/)。
- MPFB：官方源码报告版本 2.0.18，[官方仓库](https://github.com/makehumancommunity/mpfb2)。工具代码与输出资产许可分别处理；项目未把 MPFB 代码嵌入游戏运行时。
- 人物底模与系统资产：[官方 CC0 系统资产清单](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html)。实际使用条目和作者见 `ASSET_LICENSES.csv`，原始 CC0 声明及校验和见 `Licenses/`。
- 道具几何、人物身份配件和动画：本项目编写的 Blender 脚本生成，无下载模型来源。

运行 `Tools/Art/RunArtBuild.ps1` 可使用`D:\UNITY\Tools` 中已解压的 Blender、MPFB 和 MakeHuman 系统素材重建。`-AuditOnly` 只读回模型和生成离线检查图。下载压缩包因系统盘空间不足已清理；解压工具和素材保留，压缩包大小与 SHA256 保存在 `Licenses/download_integrity.json`。

## 检查范围

`Source/FBXReadbackAudit.json` 记录 Blender 读回 FBX 的网格、UV、骨骼、动画和锚点；`CharacterOfflineAudit.json` 记录真实评估姿态的身高和鞋底位置；`AssemblyAudit.json` 记录房间离线机位。它们均不代表 Unity 编译、Avatar、碰撞、相机操作、帧率或游戏路线验证。

`Previews/Offline_*.png` 全部来自 Blender Cycles；图内有明确的离线标记。没有把概念图或修图冒充游戏画面，也没有交付实机视频。只有实验室与相邻走廊装配，另外四区及其两名主要 NPC 未制作。


