# 第一章视觉复核

> 2026-12-03 更新：下文保留较早阶段的实际记录；本轮 R01–R15 修改、最终 Windows 包和验收边界以 [REVIEW_FINAL_ACCEPTANCE.md](REVIEW_FINAL_ACCEPTANCE.md) 为准。旧记录中的“待验”或“未实现”不代表此后的最终状态。

状态：已目视B2办公室与走廊。办公室、控制室可作正式候选；控制室04实帧已证明HUD标签修复。走廊/实验室早期02/03仅保留问题记录，待补正式角度。六轴最终分数仍等待六区及忙碌UI帧。审查不启动 Editor、Blender，不修改 Assets，不干扰 env 的完整路线。

## 六轴评分

正式评分采用 1–5 分，3 分为本项目交付下限；只根据实际游戏帧。旧 B 图用于定位修复原因，离线 Blender 图不作为正式得分依据。

| 轴 | 分数 | 最终帧证据及待核对项目 |
|---|---|---|
| Palette discipline | 待评 | 木、纸、石地、冷金属与深色UI是否一致；窗景有无默认天空泄露 |
| Style uniformity | 待评 | 低清世界与原生UI分辨率区分是否稳定；人物、环境的材质尺度是否一致 |
| Lighting depth | 待评 | 窗光和顶灯有来源，面部和阴影面可读；实帧有落地投影 |
| Silhouette | 待评 | 实际探索距离下完整人体、服装和身份可辨；近墙镜头是否再穿入身体 |
| UI intentionality | 待评 | 标题/HUD/报告/选项排版、对比和字形；大字模式与边界 |
| Feedback visibility | 待评 | 拿取、安装、供电、签字、报告更新时有明确可见回应；最终需忙碌UI帧 |

评分定稿将逐行使用 `axis: <score>/5 — <evidence>`。合成封面、宣传角度或未实际运行的源配置不作替代。

## 序列化材质与资产检查

输入快照：ChapterOne.unity 与 ChapterOne.prefab；SHA256 和逐对象清单在 `Evidence/Chapter/Visual/serialized-visual-audit.json`。直接 Renderer 不含模型嵌套子资产，嵌套内容另从 27 个二进制 FBX 的 Material 名字及导入配方核对。

- 195 个直接 Renderer / 195 个材质槽：无空引用、无内建默认材质引用、无名为 Default-Material 的材质。
- 27 个 FBX 的材质名全部映射到 67 条项目材质配方；62 条 baseColor/normal 纹理引用均指向实际文件。
- 未发现 ParticleSystem，因此没有待审的粒子默认白色。Unity Library 内已导入子资产和运行时材质变化仍以实际引擎审计及帧为准。
- 主相机序列化 clearFlags=Skybox，场景保留内建天空盒引用；当前完整室内几何遮挡，尚无实际可见曝光证据。只在窗景/门缝检查发现泄露时建议修复；不贸然移除天空盒影响反射照明。
- 检视相机默认禁用，clearFlags=SolidColor，深色背景；不能把这项误算为主相机配置。
- 最终 URP 源资产已启用 AdditionalLightShadows/SoftShadows。配置本身不证明投影通过，正式分数需看 B2 实帧。运行时代码按保存画质选择 50% + Point 世界渲染，屏幕UI保持原生像素。

## TMP 与屏幕UI检查

独立只读复核见 `Evidence/Chapter/Visual/serialized-ui-audit.json`：56/56 个 TMP 使用项目中文 SecondPersonSansSC-SDF，源为 SecondPerson Sans SC Regular，Dynamic atlas；无 Liberation 引用，无 Text/New Text/Button 占位。字号20–40、10档；文本配色为 Muted18 / Paper33 / Accent3 / Ink2。

71 个 Image 中仅1个纯白 tint，明确用于保留 TitleShade.png 的深色渐变 RGB(7,14,19)、alpha250→0，属于有意设置。7个黑色 alpha .005 为报告滚动视口点击底图。未发现白灰默认面板。字符覆盖文件只证明生成时覆盖，动态文字仍需实际帧和控制台核查。

## 六区正式图

| 区域 | 正式图 | 状态 |
|---|---|---|
| 办公室 office | `Evidence/Chapter/B2/01-office.png` | 候选通过：全身全鞋入框、板字避开贴纸、实物投影、窗景无蓝天曝光 |
| 中央走廊 corridor | `B2/02-corridor.png`仅作问题证据 | HUD直接显示`<nobr>S-17</nobr>`，当前不可作为正式展示；侧面轮廓与几何清楚 |
| 实验室 laboratory | `Evidence/Chapter/B2/05-laboratory-installed.png` | 候选通过：装置与接口实体、助手身份差异、安装后状态和新目标可见，无早期HUD标签 |
| 控制室 control | `Evidence/Chapter/B2/04-control.png` | 候选通过：正面人物可辨、真实校准台/控制台、直通Lab门、HUD标签已消失；供电接触另查动作证据 |
| 档案室 archive | 待 B2 | 核对货架/报告工作台、取景遮挡、边界图文字 |
| 会议室 meeting | 待 B2 | 核对投影、三人身份、实际触纸签字与结果反馈 |

## 三张代表图

待选择：正常探索角度、人物近景、最繁忙的交互/报告UI。必须来自实际 screen 级游戏截图，并在图中确认 HUD/选项确实可见。文件将记录原路径、时间、帧用途与对应评分依据；不修图、不裁除关键界面来掩盖问题。

## 已实施修复与待验证项

已实施：人物纹理乘色恢复、窗光和真实投影开启、传感器实体与站位前移、15°主角腰脊 Reach（髋足不移位）、备用电源实体维护台、软木板中央限宽短句、世界屏幕/纸面文字限幅、相机近身遮挡处理与完整人体构图、HUD换行。

实测证据边界：旧 B 传感器调整后腕距0.140米成功拿取。最终新姿态下的拿取、插入、供电、签字须由 B2 正常路线重新验证。任何离线姿态图或结构审计均不替代这些真实接触结果。

最终 Windows 构建证明由 root 补充：成功退出、构建错误数0、实际非空可执行文件路径与大小。

## 画面资产清单

下表列出最终 Prefab 中真实 FBX 实例；隐藏/状态切换实例计入总数，不代表同时可见。材质列来自FBX源材料节点数。

| 资产 | 实例数 | 材质数 | 材质配方 |
|---|---:|---:|---|
| ArchiveShelf | 6 | 8 | 完整映射 |
| Assistant | 1 | 13 | 完整映射 |
| BookStack | 5 | 5 | 完整映射 |
| CalibrationStation | 1 | 9 | 完整映射 |
| ConferenceTable | 1 | 5 | 完整映射 |
| ControlConsole | 1 | 7 | 完整映射 |
| CorkBoard | 4 | 6 | 完整映射 |
| Director | 1 | 13 | 完整映射 |
| DoorLeaf | 6 | 5 | 完整映射 |
| LabApparatus | 1 | 12 | 完整映射 |
| LinZhiyuan | 1 | 14 | 完整映射 |
| OfficeChair | 7 | 5 | 完整映射 |
| OfficeDesk | 5 | 8 | 完整映射 |
| PendantLight | 15 | 3 | 完整映射 |
| PowerCabinet | 1 | 9 | 完整映射 |
| ProjectionScreen | 1 | 4 | 完整映射 |
| ReturnContainer | 1 | 5 | 完整映射 |
| Reviewer | 1 | 13 | 完整映射 |
| SampleCabinet | 1 | 7 | 完整映射 |
| SampleTray | 2 | 4 | 完整映射 |
| SensorS17 | 2 | 7 | 完整映射 |
| TaskLamp | 1 | 5 | 完整映射 |
| UtilityCart | 2 | 7 | 完整映射 |
| WaitingBench | 2 | 4 | 完整映射 |
| WallControlPanel | 3 | 6 | 完整映射 |
| WaterDispenser | 1 | 7 | 完整映射 |
| Workbench | 4 | 10 | 完整映射 |

## B2 已看帧的阶段记录

`B2/01-office.png`：配色4、风格4、照明3、轮廓4、UI4；静止探索帧不用于动作反馈评分。

`B2/02-corridor.png`：配色4、风格4、照明3、轮廓4、UI2（原样标签待修）；反馈未评。上述是每帧局部记录，不能替代最终六轴总表，也不使用旧失败截图证明修复完成。完整逐图记录、尺寸与SHA256见 `Evidence/Chapter/Visual/frame-reviews.json`。

`B2/03-laboratory.png`：配色4、风格4、照明3、轮廓3、UI2（早期标签）；不是最终展示角度。`B2/04-control.png`：配色4、风格4、照明3、轮廓4、UI4，实际证明标签修正；反馈仍未从静帧评分。

B2接触/状态补充：`B2/sensor-contact.json`记录新Reach最小腕距0.07531米、Sensor=Carried；`B2/calibration-result.json`记录已校准、剩5时段/4样本、RESIDUAL0.00。状态JSON支持玩法通过，但不单独替代反馈画面得分。

`B2/05-laboratory-installed.png`：选为实验室正式候选；配色4、风格4、照明3、轮廓4、UI4、反馈3。原架空位与接口传感器、下一目标形成可见状态反馈。

`B2/06-assistant-dialogue.png`：对白明确引用校准和操作记录，UI层级/选项完整，反馈4、UI4；前景主角较大，助手在后右，阅读遮罩压暗世界，人物构图仅3。可用作对白证据，人物代表图优先更清楚的后续帧。

`B2/07-power-on.png`：备用电源确有木维护台支撑；供电toast与目标变化明确，反馈4。维护简报仍略压浅色便签、HUD最后‘据’为孤行，分别记录为世界文字与文案小修债；此帧UI3。

B2实际拿取/安装/供电腕距分别0.07531米、0.0000078米、0.0000055米，均有正确状态提交；汇总见 `contact-evidence-summary.json`。签字尚待实际轨迹。

## 稳定步行数据检查

独立只读数值审查：`Evidence/Chapter/Visual/gait-low-foot-candidates-b2.json`，来源为真实InputSystem走廊长直线日志，不是离线动作渲染。排除首尾各0.75秒、未着地/转向/非1.4m/s稳定采样后，共516帧、8.5866秒，人物前进12.0207米。

候选植地段用足骨Y接近低位、垂向速度小、采样连续且持续≥0.18秒定义；没有用“水平速度小”反向筛选结论，也没有把低位摆动转换全部当成植地。左右各9段：每段水平最大偏离起点约1.8–5.8毫米，净位移低于2.6毫米，未观察到持续厘米级拖移。

仍存在往返小幅变化：候选段累计路径最高约5.5厘米，不能拿接近零的净位移宣称锁地。记录是足骨世界坐标，并非鞋底真实接触点；不能据此宣称foot-lock或替代视频目视验收。静帧六轴评分不把此数据当作完整运动通过。

## B2 后半程逐图记录

已实际查看08–14，原图与SHA256见frame-reviews.json。08实验结果、12评审响应、13有限签名结局、14回顾均UI4/反馈4：内容随实际操作更新，标题、正文、滚动区域和按钮清楚。12的底部未完整正文位于正常滚动视口内，不能误判为按钮裁切。14可作忙碌UI候选；更复杂报告工作台图若有则优先比较。

09档案图没有带进书架，门叶较抢画面，且板字压便签；10检视UI完整但不替代板字问题。11会议图只提供入口和幕布局部，不作为完整会议室正式图。12/13虽看得见人物，仍是阅读遮罩后的背景中景，不当作高质量人物近景。

待短修的世界字只涉及维护简报、边界图注、投影字色；走廊动态公告另按源风险先观察。精确方案及东北签字机位在Tools/Art/PENDING_MAINTENANCE_BOARD_PATCH.md。

B2签字实际最小腕距0.16673米，结果LimitedSignature、OutcomeEvents=1。已目视真实峰值图contact-20261201-210923-517.png：腰脊俯身和纸面可见，但右手被身体部分遮住，不能宣称笔尖/指尖接触目视已经通过。拟采用正常会议机位(8.2,1.85,8.7)、焦点(6.45,1.03,6.70)，待实际新峰值帧核对。

## 短修源已完成，待新帧

已按明确写窗口备份并修改Builder body，再生成EditorBuilder：维护/边界中央暖色，观察摘要/签字纸/投影/笔记四类浅底文字深黑，东北签字机位与焦点。notice和Readout保持原样，13实体点保留。源与生成文件一致，C#静态编译通过；尚不将源改动记成实帧修复通过。

已目视B2/15与16：近墙不再出现巨大的身体内部，退开后人物恢复完整；15观察摘要低对比是新增浅底字色修复依据。

已目视实际报告工作台02/03/04，材料列表、四槽、主张、责任说明和底部动作完整；02未提交、03检查通过、04已提交构成可见反馈。三张代表图中的忙碌UI优先选择 `Evidence/ChapterTests/report-20261201-210628-064/04-submitted-B.png`，替代原14单列回顾候选。

## 最终引擎材质与字体审计

已读取root实际生成的 `Evidence/Chapter/Visual/native-visual-audit-final.json`（21:25:25Z）：1425个Renderer、213个唯一材质，Default-Material为0、不支持Shader为0、缺失材质为0。56个TMP全部使用SecondPersonSansSC-SDF；唯一纯白UI为有意保留TitleShade彩色渐变的tint；ParticleSystem为0。该实际引擎检查补齐源文件无法直接验证的已导入子资产，未将源码推断当成运行事实。

Scene/Prefab已更新，新的只读序列化审计及输入SHA256写回serialized-visual-audit.json，旧快照保存为serialized-visual-audit-before-shortfix.json。综合证据索引见final-material-font-verification.json。现阶段只说明绑定检查通过，板字/投影/签字构图仍等A/C实际新帧。
