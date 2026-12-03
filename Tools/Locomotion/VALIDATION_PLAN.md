# 移动实现与输入验收准备

截至本文件生成，移动/相机/助手代码已经落盘，真实 Unity 6000.3.29f1 与包程序集离线编译通过。新移动和 ChapterOne 尚未由本探针实际验收。当前 Editor 由 root 独占，本轮只读源码和写离线证据。

## 参数核对

PlayerMotor 为步行 1.4 m/s、快走 1.8 m/s、重力 9.81 m/s²；新 ChapterWorldBuilder 显式写 1.4/1.8，Walk 最高混合节点倍率为 1.8/1.4。助手重力同为 9.81。完整值和源码 SHA-256 在 `Evidence/Locomotion/locomotion-readiness.json`。

加速 3.8、减速 5.6 m/s²、转身平滑 0.12 s 和最大 420°/s 是可调手感参数，不是人体测量结果。groundStickSpeed 2.5 m/s 是控制器贴地辅助，与重力分开。0.6533 m 步长配实际位移发步音；理论普通/快走步频约 128.6/165.3 步每分钟。实际加减速、转身、帧时间和碰撞会改变该值，必须量测。

动画 Speed 使用碰撞后的真实水平速度；逆向先减速、转身后起步；阻墙时停止步音。相机以近裁剪面计算球体探测半径，向内即时避障、向外平滑恢复，插值后再次检测门角。当前没有脚锁 IK，也不声称完整生物力学模拟。

## 已执行的输入检查

`keyboard-frame-probe.json` 证明旧 Laboratory 的按帧 InputSystem.QueueStateEvent，经正常 InputAction 和 LabSession.Update/UI 模块处理：Escape、Tab、W、Shift+S、E、DownArrow 和 Enter 有相应结果。Continue 回调仅作准备，不计为输入证据。前后 checkpoint SHA-256 相同。

Pipeline 1.0.1 的 RuntimeInputCommand.cs 在 `press` 内同次排入 down/up 并立即 InputSystem.Update；控制实验中它未被后续 LabSession.WasPressedThisFrame 接收，跨正常帧压/松则成功。这不是用户键盘损坏的证据。第一次探索替换 InputSettings 实例导致旧临时对象销毁及一次 Editor 生命周期断言；最终工具只临时修改并恢复属性，不替换实例。root 已重开 Editor。

## 新场景最短验收顺序

1. root 交接唯一 Editor 后，保存 console cursor、Play/autoTick/run-background 初值、当前 scene 和 checkpoint SHA。先 snapshot 载入最新 ChapterInputDriver；确认场景是 ChapterOne、序列化速度 1.4/1.8、重力 9.81，正常帧推进。
2. 用真实按钮坐标进入授权测试存档/新游戏。每次 hold 输入采集真实帧位置、速度、动画、双脚和 Footstep；先 W/A/S/D，再 Shift，保持 60 帧后放键 24 帧，核对起速/停车/反向曲线。不得 Tick、Teleport、改 Phase 或 Model 代替路线。
3. 按门中心逐段 navigate-point；贴墙斜走并观察速度、脚步和相机近裁剪。地图连续地面没有台阶，不把一般走路称作台阶已验证；需要时另用临时隔离测试台，记录尺寸和清理。
4. 通过 Escape、Tab、E、真实鼠标打开暂停/日志/检视/报告；在每个状态按 W 采样，确认不移动。真实 mouse-delta/scroll 检查相机与检视，报告用 Tools/Chapter/ReportUiDriver 的拖拽和点击。
5. 全章三路线只用设备输入、菜单和世界合法交互；Root 掌握路线/存档授权。输入工具读取坐标用于导航，但不得直接完成模型状态。
6. finally 松开所有设备，恢复输入属性/auto-refresh/背景与 tick 设置，停止本代理开始的 Play，检查新增 console errors，记录最终存档 hash。已有用户存档先备份至 D:\UNITY\Backups，禁止再放项目 Temp。

## Windows 独立程序原生输入备用方案

现有 Windows computer-use skill 使用 @oai/sky 支持的原生窗口输入。先从 list_windows 的真实返回选定新构建的 Player，取得当前 get_window_state；成功后才逐个 press_key/click/scroll 并重新观察。不要复用旧句柄。按键名称如 Return、Escape、w、Shift_L+w。此 API 的 PressKeyInput 仅提供 key/window，没有公开持续按住时长或独立 key-down/up 参数，因此不能把短键 chord 当作持续行走性能测试；持续行走需支持明确压松的现有工具或用户正常键盘参与。

当前 GetCursorPos E_ACCESSDENIED 尚未排除，另一次 get_window_state 超时未发送任何输入。Microsoft 文档规定 GetCursorPos 需要窗口站 WINSTA_READATTRIBUTES，且输入桌面须为当前桌面；仅凭错误不能确定是锁屏、会话还是权限。SendInput 受 UIPI 约束，仅可向同等或较低完整性进程注入。应恢复用户正常已登录桌面、同一会话中的普通 Player/自动化工具后重试。不要通过切换安全桌面、提权、修改安全策略或自制 helper 绕过。

Unity CLI 的 simulate_key 是 InputSystem 合成设备事件，不是 Windows SendInput。Pipeline runtime-setup.md 明确开发/发行构建开关独立且会携带本地命令服务器。不得为取得“原生”证据启用 release Pipeline；也不能把 Development Player 内 Pipeline 注入称作 OS 键盘实测。

若 Windows 桌面仍不能观察/输入，保留正常独立构建供用户操作；原生键盘验收标 pending，已完成的引擎事件测试单独报告。构建成功或静态截图均不能补足这个证据。

参考：
- https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getcursorpos
- https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput
- 本地 `D:\UNITY\Skills\unity-cli\SKILL.md`、`references/playmode-verification-loop.md`。
- `D:\UNITY\Tools\UnityCLI\Reference\pipeline-1.0.1\package\Documentation~\runtime-setup.md` 与 `Runtime\Commands\RuntimeInputCommand.cs`。
- Windows skill 的 `SKILL.md`、`docs/api.md`、`docs/guidance.md`、`docs/confirmations.md`。
