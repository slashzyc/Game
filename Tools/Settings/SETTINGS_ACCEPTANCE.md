# R02 / R08 / R09 设置验收

本轮继续使用 Unity 6000.3.29f1、URP 17.3 和既有 uGUI。低清风格及 1=50%、0=75%、2=100% 的原有映射保持不变，默认仍为低清写实，等待同机位画面与实测帧时间再决定是否调整。

## 实现

- GamePreferences：UserData/Settings/preferences.json 与剧情 UserData/Saves 分开。旧 PlayerPrefs 中的世界画质、音量、大字、接触模式在首次读取时迁移到内存；首次改变设置才写入新文件。每次写入使用 pending → 原子替换，并保留 backup。旧设置不会被清空。
- 命令行 `-settings-profile R09-check` 使用 UserData/Settings/Profiles/R09-check.json，初始值不读取任何真实旧 PlayerPrefs。空、重复、等号/双横线形式、Windows 保留设备名或非法 profile 名会拒绝启动设置加载，不能悄悄回落到真实配置。实际 ParseProfile 已通过 28 项检查，见 Evidence/settings-profile-tests.json；该检查未打开设置或存档文件。
- 画质为三个直接选项并有用途说明。3D 目标缩放与屏幕 UI 分离。
- 阴影偏好独立保存；运行时 URP 克隆的 shadowDistance 在 0 与原始距离间切换。URP 17.3 的主光和附光阴影均由 maxShadowDistance > 0 门控。保持原先支持标志和灯光设置，避免更换画质覆盖阴影偏好。
- 声音与灵敏度使用有数值的滑杆；支持键盘上下选择、左右调整，选择移出滚动窗口时自动滚入视野。视角 Y 反转和默认复位独立保存。
- 显示提供 720p、1080p 窗口与桌面分辨率无边框；显式启动分辨率参数优先于保存值，以便隔离测试。普通启动器不应每次强制分辨率。
- 设置采用画面、显示、视角、声音、阅读小页；沿用现有滚动窗口和固定底部返回，避免一张长列表反复跳回顶部。

## 根代理集成

只修改 LabSession.cs 对应位置：

1. Awake 的 automaticContact / largeText 从 GamePreferences.AutomaticContact / LargeText 读取。
2. Awake 调用 GamePreferences.ApplySavedDisplay()；不需要新增保存回调，改变设置时已保存。
3. 原 Settings() 委托 SettingsV2()，原 BackFromSettings() 委托 BackFromSettingsV2()。
4. OrbitCamera.Look 使用原 sensitivity × GamePreferences.LookSensitivity，并按 InvertLookY 反转垂直输入。R / 中键重置由根代理实现。

## 实机验收顺序

使用新的最终 Windows 测试副本并加 `-settings-profile R09-check`，不要修改正式配置或真实检查点。

1. 进入设置，以标准字/大字各检查 1280×720 与 1920×1080。五个小页都能滚动、选中滑杆、直接选画质，返回始终可见。
2. 同一办公室机位分别选择 50%、75%、100%。记录真实帧时间；固定录像帧率不算性能。比较脸部/镜框/木桌边缘/世界短标识，屏幕 UI 不降低分辨率。
3. 阴影关闭后观察真实鞋底/桌脚阴影，再依次切三档画质，关闭状态和实际效果应不变；重新开启应恢复主光及台灯等附光阴影。运行值只作为辅助，不能替代画面。
4. 设置灵敏度 0.70、Y 反转开启、音量 37%、环境音 24%、大字、自动接触、阴影关闭。可从暂停中的视角页“回到场景试用”检查实际鼠标响应，不改变剧情。
5. 在结束前与真正退出/重启 EXE 后分别使用 SettingsRuntimeSnapshot（独立验收 harness 中）捕获设置；同一 profile / 同一程序目录，两个 PID 必须不同。运行 Assert-SettingsRoundTrip.ps1 校验偏好及运行值。它明确拒绝 Editor 或同进程替代重启证明。
6. 加载剧情检查点，再核对偏好不变。阴影重新开启后再做一次跨进程往返。
7. 退出测试后确认正式 UserData/Settings 和正式 UserData/Saves 校验值不变。测试档保留为证据，不覆盖真实进度。

SettingsRuntimeSnapshot 是只读状态/布局工具；通过 Editor CLI 执行得到的结果必须标为 Editor，不能冒充独立程序验收。暂无本文件所列实机通过结论，由根代理在最终包执行后写入。

参考：create-ui 的 uGUI/UI视觉/ScrollView 指南；项目安装包 UGUI 的 ScrollRect、Slider、AutoLayout、LayoutElement、CanvasScaler 文档；URP 17.3 UniversalRenderPipelineAsset.shadowDistance 与 UniversalRenderPipeline.InitializeShadowData 的实际源码。