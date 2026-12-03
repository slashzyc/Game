# 第一章实机验收

匹配 Unity 6000.3.29f1；完整入口为 Assets/SecondPerson/Scenes/ChapterOne.unity。已保存 Scene/Prefab 的生成入口是 ChapterWorldBuilder.Build，显式重建入口是 Rebuild。测试结论以 TEST_REPORT.md 与各原始证据为准。

## 导入与场景

先记录 Console cursor，等待 Package Manager 和脚本编译完成，再执行 ChapterDelivery.AuditScene。核对六区、24 个基础热点、3 NPC、四个人形 Avatar、摄像机、报告 UI 和各控制器引用。ChapterSpatialAudit 检查站位地面、碰撞和接触点视线；这不证明实际手臂能够触及。

## 游戏输入与交互

从主菜单开始新记录，以实际跨帧键鼠事件操作。测试 WASD、Shift、鼠标、E、Tab、Esc；暂停、阅读、检查、报告和对话不得穿透移动。检视必须支持真实拖动旋转、滚轮缩放与重置。

通过移动穿过六区和实验室—控制室内门；记录脚底、停止、反向制动、碰墙、墙角和近距镜头。拿取、安装、备用电源和签字使用角色手臂对真实物体的接触；失败不得提交领域事件。检查传感器原位移除、接口出现、仪表供电、样本柜打开、警报确认与章末文件变化。

保存原用户检查点并核对 SHA-256，测试中使用临时新周目。完成后归档测试存档并恢复原字节。存档文件在 UserData/Saves，原存档保护目录在 Evidence/Chapter/OriginalCheckpoint；不放入会被 Unity 清理的 Temp。

## 三种结果

SPOILER_ROUTES.md 记录 A 委托式署名、B 有限范围签名、C 保留意见的正常路线。每条都从新游戏开始，以正常输入调查、实验、整理报告、提交并确认结束；不得直接改写模型、输入阶段、结局或坐标来证明可达。

额外检查报告证据点击与拖拽、具体缺口反馈、真实内容投影、修改后重新提交、部分草案保存/重启恢复。保留已失败的尝试，与后续修正后的通过记录区分。

## Windows 运行包

退出 Play 后使用 ChapterDelivery.BuildWindows，读取 Evidence/Chapter/windows-build.json 的真实 BuildReport 结果。运行 D:\UNITY\游玩第二人称.cmd 或工程 Play-Chapter.ps1。独立构建的启动和原生 Windows 键鼠测试须单独记录；Unity Input System 队列事件不能宣称是 Windows 原生按键测试。

## 画面、录像与性能

六区各保留实际 Game View 截图，另含人物、设备和接触近景。录像由 GameViewCapture 直接录制 60–90 秒不剪断玩法，包含穿门、检视、拿取或安装、人物交流与镜头恢复。Tools/Recording/verify_movie.py 解码实际文件、核对视频流与声音并抽取帧供检查。

Recorder 的固定 30fps 时间轴不构成实时性能证明。RuntimeEvidence 在排除菜单、暂停、预热与固定录像时钟后采样真实帧时间，分别标明 Editor 和 Windows Player。记录分辨率、画质、硬件、平均帧率、P99 帧时间与聚焦状态；未测量的 1080p 60fps 和首次体验 30 分钟不得称为达标。
