# 第一章界面设计与验证

本次范围是材料研究室代表场景的界面改进。完整第一章、三条结局、Windows 构建及演示视频仍需后续完成。

## 视觉方向

冷灰研究室中的安静阅读界面：深墨蓝面板、暖白纸色正文、淡青主操作和少量暖金焦点标记。延续故事的克制气氛，用留白、稳定的对齐和清楚的按钮层级提高可读性。

- 主菜单：大标题、章节标记和两行引导文案；继续游戏为优先操作；不显示游戏内资源 HUD。
- 探索：左上角三个数值与当前目标；下方独立交互键提示；探索反馈位于交互提示上方，模态页反馈放在顶部；进入新页面会清除遗留提示，避免遮住返回操作。
- 对话：下方横向面板，有选择时左文右选项，仅剩结束操作时正文展开。阅读与检视：右侧纵向面板，左侧展示实际模型。
- 文字与选项分别滚动，返回操作固定在面板底部；鼠标滚轮、滚动条拖动和键盘焦点都有对应行为。
- 普通正文 28、按钮 26、标题 40，主菜单标题 104（1920×1080 参考坐标）；大字模式为正文和操作文字增加 4，按钮最小高度由 64 增加到 72。
- 中文使用项目原字体生成的 TextMeshPro SDF 字体；预填 721 个字符，missing 为空。保留动态补字。
- 按钮有主次、悬停、选中、按下和禁用状态，采用 0.12 秒颜色过渡；使用项目已有确认音效。
- 仪表文字贴合实际屏幕尺寸，使用深度测试；手稿文字收进纸面安全边距。承载文字的面板不透明，避免世界文字透入。检视按纸页/立体物件选择初始角度，并有仅照亮预览层的柔光。

## 调色与对比度

| 用途 | 色值 |
|---|---|
| 最深背景 | #0D171F |
| 面板 | #17252E |
| 次级操作 | #243640 |
| 主文字 | #F2EEE5 |
| 次级文字 | #B3C1C5 |
| 主操作 | #B9D9D2 |
| 焦点标记 | #D9BB8D |

不透明色对的 WCAG 相对亮度计算：主文字/面板 13.53:1，次级文字/面板 8.47:1，主文字/次级操作 10.82:1，深文字/主操作 12.00:1。这是调色值检查，不是整个游戏的无障碍认证。

## 技能和文档

采用 Unity Technologies 官方 skills 仓库，固定提交 3e285ba9f31edd296d1da992d5d7cf1aa2f3ab7b：create-ui、craft-game-floors、unity-cli。实体位于 D:\UNITY\Skills，Codex 技能目录仅注册目录联接。来源、SKILL.md 校验值和许可证位置见 D:\UNITY\Skills\installation.json。Unity CLI 1.1.0 位于 D:\UNITY\Tools\UnityCLI，Pipeline 为 1.0.1。

本轮读取了三个 SKILL.md，以及 create-ui 的 ugui-skill.md、ui-visual-design.md、ugui-scrollview-setup.md，craft-game-floors 的 game-shell.md、visual-scorecard.md，unity-cli 的 integration-advanced.md、playmode-verification-loop.md。环境安装另读 global-flags-env.md、diagnostics-maintenance.md、config-hub.md、editors-install.md。

实现以项目实际 Unity 6000.3.29f1、uGUI 2.0.0、TextMeshPro 包内文档与 API 为依据：UICanvas、CanvasScaler、UIAutoLayout、UIFitContentSize、ScrollRect、TextMeshPro/index，及 PlayModeWindow.SetCustomRenderingResolution/GetRenderingResolution。没有升级 Unity Editor。

## 回退和验证

修改前副本：D:\UNITY\SecondPersonUnity\Temp\restore\ui-before-20261201。更新器 LaboratoryUiRefresh.Run 只替换现有 UI、重绑检视引用和调整世界文字，不重建游戏场景或覆盖检查点。

首轮接入修正了字体资源导入的时序、重置按钮的持久化绑定、滚动条射线检测、键盘选项自动滚动和反馈层级。

实机截图和报告保存至 Evidence/UI。汇总入口为 ui-validation-summary.json。三轮评审依次修复首屏裁切、大字框高与设置首屏容量、世界文字透入面板、手稿朝向和检视照明。

第二轮完整界面回调检查覆盖真实 1920×1080 与 1280×720 Game View；两者均测量了 PlayModeWindow 与 Screen 的原生尺寸，而不是仅缩放输出图片。Play Mode 帧数推进已验证。32 张中间截图的 TMP/按钮尺寸检测没有告警。随后对最终视觉修改做定点回归，完整结果和图片清单见汇总 JSON。

验证了已有检查点继续、设置字号切换与返回、暂停/日志页面回调、既有长对话、传感器/校准台/手稿预览、真实重置按钮及正文从顶到底滚动。检视产生的临时内存证据可进入真实日志；正文高度 1152.71、视口 487.2，滚动后位置为 0。原始和修正版手稿文字均小于 0.252×0.36m 安全区，离纸面 1mm。检查点文件 SHA-256 前后相同。

范围限制：暂停、日志、对话与检视使用了明确标记的界面状态设置，随后调用原有按钮；不作为走路找到物品或完整剧情流程通过的证据。Pipeline simulate_key 未触发新 Input System 的 Escape/DownArrow 行为，键盘实机操作本轮未验证，也未将工具模拟失败认定为游戏输入故障。未新增 Windows 构建或视频。

独立第二轮 UI 目视评价（仅标题/设置）：

配色: 4/5 — 墨蓝、暖白和雾青统一，文字对比明确。
设计一致性: 4/5 — 标题、设置操作与固定返回一致，标准/大字均无裁切。
可见反馈: 4/5 — 焦点标记、操作提示与当前字号状态清楚；后续截图也记录了真实读档反馈。

这是本次界面范围的评价，不是整章美术或完成度评分。

最终收尾：ui-validation-summary.json 收录 12 张最终图，原生 Game View / Screen / PNG 尺寸一致，截图前真实帧数推进，12/12 布局检查零告警；Unity 控制台零错误、compilationFailed=false。通知区域与返回及操作按钮没有重叠，进入新页面清除旧通知。场景已保存，Editor 停止 Play，恢复标准字号和默认后台设置。所有成果继续存放在 D 盘。

最终主菜单：Evidence/UI/20261201-142652/final-title-1920x1080.png。
最终检视：Evidence/UI/20261201-142652/final-inspect-handwritten_derivation-state-setup-1920x1080.png。
通知位置回归：Evidence/UI/20261201-143035/final-modal-toast-position-1920x1080.png（明确标记的临时 UI 验证消息，退出 Play 后不保留）。