# 资产与许可

## 三维资产

完整第一章使用 27 个实际 FBX：23 项环境、家具和设备资产，加上林致远、陈岚、沈衡与许遥四个人形角色。六个区域在 ChapterOne.unity 中连续相连。可编辑 Blender 源文件与生成脚本位于 Tools/Art；导出结果在 Assets/SecondPerson/Art/Models。

设备、家具、建筑细节与程序动画为本项目原创。人物采用 MakeHuman/MPFB 的 CC0 基础网格、皮肤、服装、头发与眼睛，再加入身份配件、骨骼动画和 Unity Humanoid 接触控制。逐项来源和许可原文见 Assets/SecondPerson/Art/ASSET_LICENSES.csv 与 Licenses。MPFB 工具代码的 GPL 与生成内容的 CC0 许可分别记录。

导出资产的 UV、材质槽、骨骼及动画回读记录位于 Art/Source。主角 Reach 姿态加入 15° 脊柱前倾，髋部与脚底不平移；ReachExportComparison.json 记录了其他动画和模型的哈希一致性。资产审计不替代实际游戏中的接触、滑步和相机验证。

所有 Blender 离线预览均明确标注；实际游戏截图只保存到 Evidence 的对应实机测试目录。

## 字体

复用已有 Noto Sans SC 可变字体，Tools/prepare_font.py 固定为 400 字重并重命名为 SecondPerson Sans SC。OFL 原文与版权信息保存在 Common/Fonts/OFL-NotoSansSC.txt。Evidence/Chapter/font-source-coverage.json 检查了当前源代码中文字符覆盖；实际排版以 Game View 截图为准。

## 声音

Common/Audio 的房间底噪、脚步、纸张、设备、门与界面反馈由项目脚本原创合成。Tools/generate_chapter_audio.py 增加软地面、木地面、通风与终端确认声音；对应许可与生成参数见 Art/Licenses/OriginalChapterAudio.md。没有外部音频录音或付费服务依赖。无角色配音。

## 工程与工具

主要人物和家具为导入网格；ArchitecturalMesh 负责有厚度、倒角的墙地顶等建筑部件。ChapterWorldBuilder.Build 打开已保存完整场景，不覆盖人工修改；显式 Rebuild 会先保存场景与 Prefab 备份再重建。

Unity、Blender、素材、技能、构建、录像和临时输出均位于 D:\UNITY。官方 Unity 技能来源与固定版本见 D:\UNITY\Skills\installation.json。媒体核验使用独立放在 D:\UNITY\Tools\Media 的 imageio-ffmpeg 工具，其来源与许可记录在该目录，未将该工具打包进游戏。

## 本轮人物修订（2026-12-02）

主角一侧镜圈原有Head顶点权重但缺少Armature modifier，现已补齐；重新导入后场景和Prefab统一人物图层。四人眼球的透明角膜外层原被当作不透明材质，现根据原RGBA贴图启用Alpha Clip，虹膜与瞳孔在Unity诊断近景中可见。诊断相机图仅用于定位材质，不冒充正常玩家截图。

胸牌四部件整体贴近夹克并顺应衣面倾角；源模型中心间距由约44毫米降至约4–8毫米。七套动画经FBX回读核对保持不变。最终主角FBX SHA-256为`FCCFCB75D793FC0883E899C5C41D8A356A93F9B12A51A72AFE6487CF4D736D55`，可编辑Blender源SHA-256为`50FB39E13F6F56BB902F5F8045ABD917B7AED79A3AE285AFFE84003F3549B986`。正常游玩中的最新胸牌观感仍须按测试报告的待验项目复核。

主角Blender源打包14张已许可贴图，助手源的13张贴图使用项目内相对路径；两者不再依赖临时动作目录。人物生成器和材质配方同步修复。`Tools/Locomotion`中的只读眼部、镜架和诊断近景工具不编入玩家游戏。
## 科幻行动改版（2026-12-04）

新增动画专用 FBX `Assets/SecondPerson/Art/Animations/Run/LinZhiyuan.fbx`。`Tools/Art/build_run_animation.py` 从现有角色源骨架生成独立 0.6 秒原地奔跑循环，包含屈肘、反向摆臂、膝部回收和身体前倾；导出文件附带现有 CC0 来源的 `LinZhiyuan_Body` 蒙皮网格，作为骨架绑定姿态参考；实际游戏只使用其中的 Run 动画片段，场景角色网格及旧接触动画保持原资产。仅导出骨架时缺少 BindPose，曾使 Unity Humanoid 重定向后的位移异常；保留绑定参考后需经完整循环与独立包画面验收。

六区服务墙板、设备外壳、导轨与照明构件由 `ChapterScifiArtPass.cs` 原创生成。第一人称任务的仪器、开关、连接件和纸面图形由 `FirstPersonTask.Art.cs` 绘制。界面参考作品的官方展示仅用于层级与氛围研究；没有提取《底特律：变人》或《半条命》的商业素材。
