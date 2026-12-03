# 第一章整合与验收进度

本轮目标：完成六区、三 NPC、24 基础热点、实验/报告/三结果、可靠输入和 Windows 交付；所有工作继续在 D:\UNITY。当前完成情况以前一轮 ui-validation-summary 为起点，不能继承为整章通过。

## 用户新增方向

真实比例的研究机构，保留普通设备、积累的纸张、磨损和生活痕迹；用低分辨率世界渲染与有限贴图分辨率表达现实空间，UI 维持清晰。角色移动参考人的起步、制动、转向、步频与接地，不宣称完整人体生物力学模拟。

颜色沿用深墨蓝 #17252E、墙面冷灰、低饱和青 #B9D9D2、暖纸 #F2EEE5 和木色；照明源来自窗、顶灯、桌灯与设备。禁止用浓雾、强 Bloom、死黑掩饰资产。

## 工作分工

- 章节：LabSession/ChapterFlow、24 热点与 NPC 回忆、报告工作台、结局、存档兼容。
- 场景：六个连通区域、家具与叙事细节、材质照明、三 NPC 身份差异与实际 Scene/Prefab。
- 移动与输入：跨帧真实 Input System 事件、起停/转身/碰撞/脚步和相机空间检查。
- 整合：低分辨率渲染、实际路线、Windows 构建/启动、连续录像、性能与最终审计。

## 待完成的硬验证

- [ ] 新一轮 Editor 编译/导入与引用审计
- [ ] 键盘 WASD/Shift/E/Tab/Esc 与菜单不穿透
- [ ] 观察、拿取、安装、设备操作、人物交流五类空间交互
- [ ] 六个区域正常移动可达与实机截图
- [ ] 报告点击与拖拽、实际内容投影、保存重启恢复
- [ ] 三种结果从新游戏正常输入路线可达（无状态注入）
- [ ] 玩家构建成功、独立启动与操作
- [ ] 60–90 秒连续实机片段
- [ ] 真实帧时间及硬件记录
- [ ] 最终视觉评分与已知问题

## 参考与回退

匹配 Unity 6000.3.29f1 / URP17.3 / Input1.20.1，不升级 Editor。URP 自带 renderScale 与 Point 上采样已核对实际包源码和官方6000.3文档；运行时克隆管线资产，不污染项目原管线。默认低清为50%三维渲染比例，界面仍是原生屏幕尺寸；细腻75%，原生100%。

文档：https://docs.unity3d.com/6000.3/Documentation/Manual/urp/universalrp-asset.html ，https://docs.unity3d.com/6000.3/Documentation/ScriptReference/QualitySettings-renderPipeline.html ，https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/api/UnityEngine.Rendering.Universal.UpscalingFilterSelection.html 。

本轮使用已安装的 craft-game-floors/create-ui/unity-cli；已读 art-direction.md、scene-lighting.md、game-audio.md 和此前视觉评分/真实Play验证指南。用户指定写实人形，沿用真实FBX而不是技能示例的原始几何人偶；离线单机，不启用技能中不适用的在线身份/服务流程。

稳定恢复点：D:\UNITY\Backups\chapter-integration-20261201，保存进入整章实机验收前的 Assets、Packages、ProjectSettings、Docs 与启动脚本。Unity 在重开时会清理 project/Temp，早期临时恢复副本已失效，后续备份均移至工程之外。玩家原存档独立保存在 Evidence/Chapter/OriginalCheckpoint，SHA256 已核对。

