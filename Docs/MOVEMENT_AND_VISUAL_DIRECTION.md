# 步行与低清写实的实现依据

## 步行参照

Obuchi、Kawai、Murakawa（2020）在 8429 名日本成年人日常步行数据中报告平均速度 1.30 m/s、步长 65.55 cm；这是特定样本人群的均值，不是所有人的固定步态。原始研究摘要：[Reference value on daily living walking parameters among Japanese adults](https://pubmed.ncbi.nlm.nih.gov/32378318/)，DOI 10.1111/ggi.13931。

游戏沿用约 0.65 m 的动画步距与普通步行速度量级。快走需要同时匹配动画频率；不能只把角色平移速度乘大、留下原地滑动的脚。最终实际参数和速度曲线以本轮 Evidence/Locomotion 的运行记录为准。

实现采用 Unity CharacterController：输入先形成期望速度，按加减速过渡；反向时先制动再转身；碰撞后由实际位移回馈动画速度和脚步计数。接地、坡面、台阶、重力和跌落恢复独立处理。加速度、转向平滑和贴地辅助是为当前场景调出的控制参数，不是从该研究提取的人体测量数据，也没有把角色控制器称为全身肌肉骨骼仿真。

步声只累计接地后的实际水平位移；顶墙停住时不继续踏步。NPC 使用同样的加减速与实际速度动画，并在玩家接近或路被占用时让行、重新选择巡查点。

## 视觉方向

空间、设备和人体保持真实比例，近未来感来自研究机构的用途与材料。冷灰墙面、低饱和设备光、木桌、纸张、暖色桌灯形成有来源的对照。文件夹、线缆、通风口、清洁设备和窗边细节使空间具有使用痕迹。

默认低清写实只将三维渲染降至输出尺寸的 50%，采用 Point 上采样；1920×1080 输出时三维内部约为 960×540。界面 Canvas 保持原生分辨率。另有 75% 的细腻档与 100% 原生档。实现克隆运行管线，不在游玩时改写项目原 URP 资产。

依据实际安装的 URP 17.3 API 与 Unity 6000.3 文档：

- [URP Asset / Render Scale](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/universalrp-asset.html)
- [UpscalingFilterSelection](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/api/UnityEngine.Rendering.Universal.UpscalingFilterSelection.html)
- [QualitySettings.renderPipeline](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/QualitySettings-renderPipeline.html)

这份文件说明设计依据；操作、碰撞、画面和性能是否通过，以实际运行的独立记录为准。
