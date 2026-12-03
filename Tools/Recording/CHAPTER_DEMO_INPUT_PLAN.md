# 90 秒连续玩法录像输入计划

状态：外部脚本已实现并通过离线编译；尚未实际录制。A/C 正常路线实测优先。编译结果不表示视频已生成或通过。

外部脚本 `ChapterDemoInput.cs` 使用反射查找已经由 Pipeline 装载的 `ChapterInputDriver.Run(string,string)`，只转发真实 Input System 输入；Recorder 仅调用现有 `SecondPerson.EditorTools.GameViewCapture.Start(90f)` / `Stop()`。不写 Model、Phase、角色坐标或 Cinematic，不调用玩法回调或 onClick。

录制前从正常新游戏走完开场，按已实际通过的 B2 路径到走廊门外：办公室 `(4.4,0)` → 中走廊 `(0,0)` → `(0,7.2)`。先确认 Explore、S-17 在架、无结局、真实帧推进。原用户存档由 root 的 OriginalCheckpoint 保护，录像后由 root 恢复。

录像动作顺序：

1. 开始 90 秒 Recorder。真实鼠标逐步转向西；WASD 穿实验室门到 `(-2.3,7.2)` → `(-5.7,7.2)` → 传感器站 `(-7.6,8.3)`。
2. 真实鼠标面对 sensor_rack，读取当前 available 后按 E。断言出现传感器标题和可见“取出 S-17”。
3. 从 inspection.image 的实际屏幕矩形确定拖动区域。跨帧 MouseState 拖拽旋转；滚轮缩放。只读比较 pivot 旋转与预览摄像机距离，不能直接调用 ResetView/Show。点击实际“重置视角”。
4. 点击“取出 S-17”，等待正常 Contact 动作；断言 sensor_taken 恰好一次、架上状态改变且 Explore 恢复。失败立即停录像并保留错误/当前状态，不绕过。
5. 经桌前通道 `(-6.1,6.7)` → 陈岚站 `(-4.56,6.7)`，面对实际NPC再 E；对话停留可读时长，点击“谈谈第三步推导”及“结束交流”。
6. 只读确认 Explore、非 cinematic、玩家镜头已恢复。正常走 `(-2.3,7.2)` → `(0,7.2)`；鼠标平滑转向走廊，以正常操作完成镜头恢复展示。
7. 到 Recorder 配置的 90 秒录像时间自动结束。不可将恒定 30fps 的录像时钟误当墙钟性能；保留开始/结束帧、游戏时钟和墙钟。

每个步骤记录实际起止 frame/time、操作参数、输入驱动 outcome、姿态/状态只读快照与必要断言。导航 outcome 必须 arrived，任何 blocked/timeout/phase_changed 均显式失败。摄像机改向只通过鼠标输入。公开报告不把该短片当作整个章节通关记录。

实现时须区分正常停止和异常停止：Recorder 自己写出 configured_interval_completed 后成功；异常触发 Stop 并写独立失败JSON。对已有录制实例不得启动新录制或停止别人的录制。完成后由 root 运行 verify_movie.py 解码检查90秒、分辨率、音轨并逐段看实际动作。

## 已实现入口

在 root 获得 Editor 独占、正常预走到上述起点后，先运行当前 ChapterInputDriver 的 snapshot。再通过 Pipeline script run 加载 `Tools/Recording/ChapterDemoInput.cs`，entry 为 `ChapterDemoInput.Run`，参数数组为 `[90]`。脚本自行 Start(90)，不要提前手动开始另一次 Recorder。CLI 的执行超时需容纳实际编码墙钟（例如外层420秒/脚本400秒）；等待时继续向用户提供进度。

输入证据写到 `Evidence/Recordings/Input/chapter-demo-<UTC>.json`，包含每一步frame/time、实际输入结果、开始/结束快照和明确失败原因。脚本完成状态是 `completed_inputs_movie_requires_decode_and_visual_review`，仍须后续解码与肉眼检查。唯一录制控制使用GameViewCapture；读取其controller/outputBase仅确定自己的录制是否结束及产物路径，不改其字段。离线编译日志：`Evidence/Recordings/chapter-demo-input-offline.log`，仅有现有Newtonsoft netstandard版本兼容提示。
