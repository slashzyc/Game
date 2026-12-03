# R11 转身支撑审查与最小修订

依据为本轮 `Evidence/Recordings/SecondPerson_GameView_20261203_082225_480.mp4`。6.5–10 秒逐帧抽取位于 `Evidence/ReviewCompletion/20261203-080246/MotionBefore/turn-30fps/strip-*`；每格为相邻的 30 fps 游戏帧人物裁切，原影片保留完整机位。短 A/D 转身可见躯干与两鞋一起围绕中心旋转，腿部缺少稳定支撑。裁切只辅助观察，最终需同正常机位再录。

源码对应：PlayerMotor 连续旋转 visual；TurnFootIsDown 只决定换向/退出时机，不锁足。当前导入 Turn 为 18 帧 / .6 秒、Walk 为 28 帧 / .933 秒。控制器 Base Layer 的 IK Pass 已启用，Turn 和 Locomotion 的内置 Feet IK 未启用；ContactAnimation 只写右手和注视。`ChapterTurnAudit.json` 的 1.2 秒属于旧源审计，不能当当前导入证据。

新增 `TurnFootSupport` 仅在现有 Turn 动画中施加左右足 IK，不修改 CharacterController、移动根、髋部、手或脊柱。站稳后从实际鞋 SkinnedMeshRenderer 的 BakeMesh 找低 8 mm 的顶点带，校准其相对动画足 IK 目标的偏移；不把 HumanBodyBones 足踝当鞋底。按实际 Animator 时钟及转向镜像交换支撑，接地时保留世界足底点，0.07 秒接入、0.08 秒释放。鞋仍抬起时等待自然落脚，误差过大则释放，防止腿部被拉长。输入速度、制动、碰撞与普通 Walk 保留。

`PlayerMotor.Awake` 由根代理添加组件并 Bind；未改场景、Prefab、动画文件或签字动作。自校准值可从 Calibrated、LeftSoleLocal、RightSoleLocal 和左右权重读取。当前仅实际 Unity DLL 离线编译通过；实机支撑效果、鞋底偏移与正常流程尚待根代理复测，不能写成已通过。

只读 `MotionContactTrace.Run(seconds)` 需站稳时开始（0.1–40 秒），期间可由另一路正常输入运行脚本。它记录固定初始鞋底顶点带、当帧最低网格点、地面射线、IK 偏移和权重。最低顶点会随脚掌滚动切换，不能只用数值证明视觉无滑动。15 Hz 采样包含 BakeMesh 的额外 CPU 开销，不用于性能测量。

复测重点：短 A/D、90/180 度转身、松键、原地向前启动、倒向制动与重新迈步；正常慢走/快走、顶墙/过门应保持原行为。观察鞋底抬落、旋转支撑、膝腿自然性和回到 Walk 后释放。进入检视/对话/签字后足部权重归零；暂停恢复不能遗留旧世界锁点。若 Calibrated=false 或接地时未激活，应查真实网格/地面数值和导入姿态，不能简单放宽接触条件。

官方 Unity 6000.3 资料：[OnAnimatorIK](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/monobehaviour/onanimatorik) 明确 Human Avatar、IK Pass、Animator 同物件和脚目标范围；[leftFeetBottomHeight](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/animator/leftfeetbottomheight) 是 Avatar 足底估计，本实现另外测量实际鞋网格以避免误把足踝作鞋底。
## 校准复测修正

首轮08:40:58诊断失败：导入鞋renderer有约100倍尺度，BakeMesh默认false后再TransformPoint重复应用尺度，鞋顶被错误计算到21米，低8mm带仅2顶点，校准因此拒绝。该 motion-mesh-20261203-084058-498.json 是失败诊断，不是有效鞋底距离证据。已明确改用BakeMesh(mesh,true)补偿renderer尺度，再TransformPoint；阈值未改变。辅助工具对约40个顶点另算 bone.localToWorld × bindpose 权重蒙皮，残差超过1mm会拒绝记录，等待新实机校验。

## 第二轮与视觉基准

08:44:36新网格采样已通过CPU残差约9.58e-7m，真实鞋高约0.212m、静态最低点离地约20.8mm；这解释了原18mm支撑接入条件未触发。随后仅在PlayerMotor加入可配置visualGroundOffset=-0.025，Awake对子visual一次校正，不改碰撞/存档root、不改接触阈值。08:50:15正常影片连续转身帧未见新腿部反折或停止后拉腿，改善较克制；不能记为精细足底锁定。support-turn.json记录普通S输入中左右支撑权重平滑升到1、换脚并在结束归0。最终Windows还需同包核对。

组合诊断在PlayerLoop中读取不可读源mesh受到Unity限制，08:50:07的失败记录不影响实际移动片但不算网格采样通过。现辅助工具提供同步Ready()缓存，Run仅用缓存或isReadable源数组作CPU校验；若没有缓存则明确cpuCheckStatus=not-repeated、residual=null，只采BakeMesh，避免假称重复校验。未修改生产导入可读性。
