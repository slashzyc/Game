> 2026-12-01 16:23 写窗口执行状态：维护板、边界板、四类浅底深字色、东北签字机位已在body+EditorBuilder实施并静态编译通过。动态走廊notice衬板方案未实施，等实际近图。以下保留评审依据；新Scene/Prefab与实帧验证由root统一执行。

# 待短修窗口：控制室维护简报

状态：仅精确修改说明，未修改 Assets/Builder，也未操作 Editor。证据为真实 `Evidence/Chapter/B2/07-power-on.png`：四角浅色便签内缘仍与长行文字相交。

## 源配方

文件：`Tools/Art/ChapterWorldBuilder.body.cs`，Control() 的 `WorldText("维护简报",...)`（当前121行）。只替换此调用：

```csharp
// 当前
WorldText("维护简报","本轮设备记录\nS-17 / 零点 +0.02\n校准修正 −0.02\n操作与委托分别留痕",new Vector3(-5.07f,1.73f,-3.39f),Vector3.forward,.86f,.56f,Ink);
// 建议
WorldText("维护简报","本轮设备记录\nS-17 / 零点 +0.02\n校准修正 −0.02\n操作与委托留痕",new Vector3(-5.13f,1.73f,-3.39f),Vector3.forward,.74f,.56f,new Color(.82f,.80f,.68f));
```

软木板中心world X=-5.5；文字朝+Z时本地右向-X，因此UpperLeft原点应是中心+.37=-5.13，限宽.74正好居中。Y/Z、朝向和字体不变。末行缩短，改为与办公室已实际通过相同的暖浅色，在暗软木板中央提高对比。第一章其他三处软木板不批量更改；另需逐图核对档案板。

待获写窗口后先备份，再改源body并执行 `Tools/Art/write_chapter_builder.py` 同步生成的 `Assets/SecondPerson/Editor/ChapterWorldBuilder.cs`。不要直接只改生成文件。

## 已保存场景的最小同步

不用Rebuild覆盖已测状态。仅精确定位最终ChapterOne根下唯一TextMesh.name="维护简报"，检查确实只有1个后：

```csharp
t.transform.position = new Vector3(-5.13f, 1.73f, -3.39f);
t.text = "本轮设备记录\nS-17 / 零点 +0.02\n校准修正 −0.02\n操作与委托留痕";
t.color = new Color(.82f,.80f,.68f);
t.fontSize = 96;
t.characterSize = .05f;
t.font.RequestCharactersInTexture(t.text,t.fontSize,FontStyle.Normal);
var b = t.GetComponent<MeshRenderer>().localBounds.size;
t.characterSize *= Mathf.Min(1f, Mathf.Min(.74f/Mathf.Max(.0001f,b.x),.56f/Mathf.Max(.0001f,b.y)));
```

保留font/material、Depth Test、父层级/开关和交互。按root既有Scene+Prefab保存方法同时持久化；运行时测试状态不写回。修改后在与07相同正常机位重新实际截图，确认左右字符均在深软木板中央列，没有跨便签。此说明不执行任何上述修改。

另一个UI短句由root独立负责：`选择范围和采样，或先整理证据`，避免原目标末尾“据”落成单字行。

## 档案室边界图注：第二个实际同类问题

证据：`B2/09-archive.png` 与 `B2/10-boundary-inspect.png`；文字确实跨过浅色便签。只改WorldText，保留原CorkBoard和13个`边界观测点`实体。

源body当前129行：

```csharp
// 当前
WorldText("边界图注","已有观测覆盖\n292—302 K\n\n空白格 = 尚未充分测试",new Vector3(-6.4f,1.85f,-3.83f),Vector3.back,1.2f,.62f,Ink);
// 建议：4行而非原空行+长末行，给下方实体点留出垂直间隔
WorldText("边界图注","已有观测覆盖\n292—302 K\n空白格：\n尚未充分测试",new Vector3(-6.17f,1.85f,-3.83f),Vector3.back,.74f,.48f,new Color(.82f,.80f,.68f));
```

板中心X=-5.8，朝-Z使文字本地右向+X，起点中心-.37=-6.17；占用X[-6.17,-5.43]中央列。文字最下界不低于1.37，13个实体点中心Y约1.175–1.265，避免文字再压观测点。现有TextMesh唯一名“边界图注”，局部同步沿用上方维护简报代码，但用本节position/text/width/height。不得改动热点`boundary_plot`、站位、观察内容和13点数量/位置。

## 其余两块板的只读核对

- 办公室：`个人问题索引`已用中央.74m四行，B2/01-office实帧未压便签，保持。
- 走廊公告板有两种TextMesh，不应混同：`visual.recordDisplay`（归档计数）有真实深色0.85×0.39m面板，`LaboratoryWorldUiPolish.Apply`按该面板80%宽/69%高，以999条计数最坏文本Fit，源检查未发现溢出。
- `chapter.noticeText`（今日会议公告）另在下半部，当前起点(1.27,1.48,-4.55)、宽1.3/高.35，CorkBoard中心(1.34,.91,-5.2)。按真实PinnedMemo位置推导，它横跨下方两张浅便签。**这项为源几何风险，尚无公告近图实证**，下个窗口先用正常机位观察。
- 动态内容来源`ChapterFlow.Apply`：开场和三结局全文经Wrap(...,22)换行；只更新text，不自动重新Fit。现Builder拟合sample最长行少于22个宽汉字，不能证明动态结局也不溢出。

若正常机位证实公告正文也与便签重叠，推荐以下最小调整，保留全文、Wrap22、TextMesh引用与剧情含义：

```csharp
// 放在原chapter.noticeText创建前；使用现成dark材质和Box倒角面板
var noticeBacking=Box("公告正文衬板",new Vector3(1.291f,1.305f,-5.2f),new Vector3(1.36f,.48f,.015f),dark,false);
noticeBacking.transform.rotation=Quaternion.Euler(0,-90,0);
// 原noticeText位置/宽高不变，color改Readout；sample改为22宽汉字×4行的保守拟合
string noticeSample=string.Join("\n",Enumerable.Repeat(new string('核',22),4));
chapter.noticeText=WorldText("今日会议公告","今日会议：量子相干材料项目。\n核查范围与委托关系分别留痕。",new Vector3(1.27f,1.48f,-4.55f),Vector3.left,1.3f,.35f,Readout,noticeSample);
```

下衬板上界1.545，原计数面板下界1.565，保留2cm间隔；下衬板正面X约1.2835，文字X1.27在其前13.5mm。正文区域Z[-5.85,-4.55]完整落在衬板Z[-5.88,-4.52]。此法只让长公告有连续深底，不把22字动态段落强塞进.74m窄列。

既有Scene+Prefab同步时：找唯一`chapter.noticeText`，保留原文字先暂用sample测量1.3×.35，然后恢复当前text；最后更新font纹理绑定，并核对开场及三结局Wrap22最长内容的实际bounds。不要只以默认初始两行的bounds作为通过。单独shader/材质实例或由root既有Font.textureRebuilt机制负责动态图集更新，需实际帧验证，不在本说明中擅改运行时。

## 会议投影：只改字色

实证：B2/11-meeting、12-reviewer-response、13-ending-start中浅灰幕布上的报告字过淡。保留所有实际动态报告内容、24行最坏样本Fit和热点，仅在body第146行的`WorldText("真实报告投影",...)`把color参数`Ink`改为`new Color(.008f,.012f,.014f)`。既有场景同步只改`chapter.projectionText.color`，不改字号、材料、位置或正文。它与已通过的纸面笔记深色相同；正常阅读的完整报告继续由原UI提供。

## 正常签字机位：东北侧能看右臂和纸

现签字主角约(6.82,0,6.65)朝西，右臂位于北侧。当前会议机位(8.2,1.85,4.6)在南侧，因此峰值真实截图右手被身体挡住，不能用它证明指尖触纸。

只替换body第149行两个anchor：

```csharp
chapter.meetingCamera=WorldPoint("会议机位",new Vector3(8.2f,1.85f,8.7f));
chapter.meetingLookAt=WorldPoint("会议焦点",new Vector3(6.45f,1.03f,6.70f));
```

保持FOV52、UseShot流程、接触阈值、主角/桌/纸/椅子、meetingExit不变。既有Scene+Prefab同名anchor仅同步position即可。

以52°垂直FOV、16:9、真实B2峰值骨点做投影预测：主角脚/头在画面高度12%/77%；右肩在(48%,61%)、右腕(50%,47%)；纸面约X47–57%/Y44%；北椅背顶部约(70%,12%)，低于手纸且偏右。此方向的手→相机射线经过躯干X时，Z已离身体中心约.4m，不再从南侧穿过躯干去看右手。相机距北墙2.1m、东墙1.5m，评审位于相机后方，不在手纸视线内。

保留旧桌中心lookAt会把人物推到画面左侧、脚只余3.6%边距，因此应同时更新lookAt。该静算仅是构图预测；短修后必须用正常签字UseShot再取真实峰值帧，核对右手/纸是否确实可见。不把腕距小于.2m自动等同于写字笔已被握持或笔尖已画出真实笔迹。
