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
