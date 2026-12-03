# 连续 Game View 录像

工程已安装并实际编译 Unity Recorder 5.1.8，Editor 6000.3.29f1。完整章节场景为 ChapterOne；录制源为运行中的 Game View，包含屏幕 UI 和游戏声音。已生成文件与核验结论以 Evidence/Recordings 和 Docs/TEST_REPORT.md 为准。

## 操作

1. 使用正常新游戏进入探索，确认真实帧数推进，预走至演示起点。
2. 调用 SecondPerson.EditorTools.GameViewCapture.Start(90f) 开始实际连续录制。菜单也提供70秒和5秒烟测入口。
3. 在同一 Play 会话中进行穿门、检视旋转缩放、拿取或安装、人物交流和镜头恢复。外部输入工具只向已有 Input System 排队实际按键、指针事件，不写剧情状态或角色坐标。
4. 录制到配置时长自动停止。产物为 Evidence/Recordings/SecondPerson_GameView_<UTC>.mp4 及 JSON。
5. 使用下述脚本解码实际视频、检查时长、编码、尺寸、音轨并抽帧；检查帧内容与游戏声音，不能只看配置 JSON。

`python Tools\Recording\verify_movie.py <D盘实际MP4路径>`

核验工具与FFmpeg二进制位于 D:\UNITY\Tools\Media，来源、版本、许可和下载哈希保存在该目录。它们是开发核验工具，不随游戏运行包分发。

## 时间与性能

录制设为1920×1080、恒定30fps、H.264并含游戏音轨。恒定录像时间可能与墙钟时间不同，因此录像不能证明实时30/60fps。GameViewCapture侧车记录墙钟时长与Unity帧数；RuntimeEvidence主动排除录像固定时钟，性能需要另采样。

录制不拼接额外美化镜头，不用Blender预览、图片或模拟动画冒充玩法。视觉问题保留在失败尝试目录，正式片段须来自最终游戏状态。

## 官方依据

- https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.recorder.html
- https://docs.unity3d.com/Packages/com.unity.recorder@5.1/manual/RecorderMovie.html
- https://packages.unity.com/com.unity.recorder

官方 Recorder 5.1.8 包下载 SHA-1：f6fc668ad39d29e26eaf475367a74d7b1cff0a07。已检查实际包中的 RecorderController、RecorderControllerSettings、MovieRecorderSettings 与 CoreEncoderSettings 实现。

## 2026-12-02 动作片段核验

本地 UTC 文件 SecondPerson_GameView_20261203_030455_043.mp4 已实际解码：20.03秒、1920×1080、H.264与AAC双声道，decodeExitCode=0，无解码错误。录制配置20秒并正常完成，输入记录 locomotion-revised-20261203-030447-962.json 中新游戏/走廊导航、W/S、短按左右反向、Shift快走与回到Idle均完成，无失败，结束时Game聚焦、Explore。

该片段的连续动作观感仍待审核；固定30fps不表示实时性能，20秒片段也不代替60–90秒整章演示。原始视频和输入证据保留在本机Evidence目录，不随源码仓库上传。发布前所需数据见 Docs/RELEASE_PREPARATION.md。