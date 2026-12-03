# 办公室与会议投影画面复核：Windows r4

最终画面复核日期：2026-12-03。候选发布包：`Builds/ReviewRelease/review-20261203-r4`；实际读取的 Assembly-CSharp.dll SHA-256 为 `0342A0D7BD5ACF1351DC70E0F5E2C4A99B3B79C6007E7BD800E0F9F47E7B7B29`。

本次逐张查看了 r4 办公室六档图、A/B/C 三路线投影十二张图、四名人物的正常探索/对话画面及 A/B 签字峰值。办公室两行短标识和三路线七行投影在所列档位、正常可达机位可读；目标标记能够关联手稿，材质重复已收敛。原始 Editor 比较和 r1/r3 失败边界保留在后文，不作为本包通过依据。

画面来自同一 Windows 包的实际合成帧。路线通过引擎虚拟键鼠事件，按普通探索、UI 设置及交互流程到达；没有为截图隐藏 HUD、直接改角色位置或使用诊断相机。投影采用玩家正常走到侧方并用鼠标转镜的位置，不代表任意角度都能同时读完全文。原生实体键盘、连续动作、性能与音频以 [最终验收汇总](D:/UNITY/SecondPersonUnity/Docs/REVIEW_FINAL_ACCEPTANCE.md) 的相应证据为准。

## r4 已验范围

| 范围 | 视觉判断 | 具体边界 |
| --- | --- | --- |
| 办公室 720p/1080p × 50%/75%/100% | 通过所列六张正常机位图 | “第三步 / 待复核”可读，主要板字不被台灯或便签遮挡；纸面及菱形可定位，提示为“E 查看手写推导” |
| 办公室材质与局部照明 | 通过所列正常静帧 | 木桌波纹和地板细纹不再抢过纸面；暖台灯形成任务区域，纸面没有大片过曝，人物/桌脚可与背景分离 |
| A/B/C 七行投影 720p/1080p × 50%/原生 | 通过全部十二张图 | 七行均可读；HUD与玩家肩部不遮字；没有删除支持、限制、责任或全文入口 |
| 四名人物正常机位 | 静态已验 | 林致远可见暗瞳孔、镜架和胸牌；沈衡/陈岚/许遥对话面对玩家，脸未被肩膀挡住。沈衡暗侧较暗但鼻口轮廓仍可读；静帧不验证附件连续运动 |
| A/B 最终签字峰值 | 接触位置已验 | 手/指位于纸面范围内、身体前倾、未见手穿桌。精细持笔与笔尖不可清楚分辨，不以本图声称精细书写动作通过 |
| 其他房间整体美术评分、全门牌距离矩阵、声音 | 本文未作结论 | 本文不把办公室六图推广成六区全部画面通过；独立材料见最终验收汇总 |

r3 只缩短七行摘要时，字符尺寸仍为 0.01459，720p/50% 的责任行未通过。r4 投影专用粗体与 0.75 行距重新拟合到原 2.56×1.42 m 屏幕后，实际 characterSize 为 0.01857，增加约 27.3%；普通鼠标侧转从 25°改为30°，给肩部留出空间。[迁移实数记录](D:/UNITY/SecondPersonUnity/Evidence/ReviewVisual/20261203-095637-836-AllRooms/visual-migration.json)。该数值变化与下面实图一起支持本次判断。

## r4 办公室六档截图

| 输出 | 50% 低清 | 75% 清晰低清 | 100% 原生 |
| --- | --- | --- | --- |
| 1280×720 | [低清](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-quality/20261203-100742-802-Quality/office-1280x720-50.png) | [75%](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-quality/20261203-100742-802-Quality/office-1280x720-75.png) | [原生](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-quality/20261203-100742-802-Quality/office-1280x720-100.png) |
| 1920×1080 | [低清](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-quality/20261203-100742-802-Quality/office-1920x1080-50.png) | [75%](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-quality/20261203-100742-802-Quality/office-1920x1080-75.png) | [原生](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-quality/20261203-100742-802-Quality/office-1920x1080-100.png) |

## r4 投影十二张截图

| 路线与实图内容 | 720p 低清 | 720p 原生 | 1080p 低清 | 1080p 原生 |
| --- | --- | --- | --- | --- |
| A：第10版，支持2/限制2；已验证范围可靠、系统推导、实证核查与委托披露 | [A 720/50](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-a/20261203-101026-735-A/0025-A-projection-1280-low.png) | [A 720/100](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-a/20261203-101026-735-A/0052-A-projection-1280-native.png) | [A 1080/50](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-a/20261203-101026-735-A/0080-A-projection-1920-low.png) | [A 1080/100](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-a/20261203-101026-735-A/0109-A-projection-1920-native.png) |
| B：第10版，支持1/限制3；校准后重复实验、责任仅限本轮范围 | [B 720/50](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-b/20261203-101230-218-B/0025-B-projection-1280-low.png) | [B 720/100](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-b/20261203-101230-218-B/0052-B-projection-1280-native.png) | [B 1080/50](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-b/20261203-101230-218-B/0080-B-projection-1920-low.png) | [B 1080/100](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-b/20261203-101230-218-B/0109-B-projection-1920-native.png) |
| C：第6版，支持0/限制1；明确保留意见、延后个人署名、保存原始材料 | [C 720/50](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-c/20261203-101544-900-CFinish/0025-C-projection-1280-low.png) | [C 720/100](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-c/20261203-101544-900-CFinish/0052-C-projection-1280-native.png) | [C 1080/50](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-c/20261203-101544-900-CFinish/0080-C-projection-1920-low.png) | [C 1080/100](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-c/20261203-101544-900-CFinish/0109-C-projection-1920-native.png) |

低清仍保留像素颗粒，但七行的具体字词和数字可以直接辨认，不需要靠知道脚本文字来猜。完整论证保留在清晰的报告/评审 UI；摘要只承担版本、主张、支持、限制、责任与入口提示。

## r4 人物与纸面接触图片

| 画面 | 本机证据 |
| --- | --- |
| 沈衡与林致远面对面对话 | [正常主任对话](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-a/20261203-101026-735-A/019-director-dialogue.png) |
| 许遥对话脸部与肩部避让 | [正常评审对话](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-a/20261203-101026-735-A/126-actual-report-review.png) |
| 陈岚对话、面部与胸牌 | [正常助手对话](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-b/20261203-101230-218-B/022-assistant-normal-dialogue.png) |
| 林致远正面、暗瞳孔/镜架/胸牌 | [正常探索正面](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-a/20261203-101026-735-A/0109-A-projection-1920-native.png) |
| A 委托式署名纸面接触 | [A 峰值帧](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-a/20261203-101026-735-A/ContactFrames/contact-20261203-101220-652.png) |
| B 有限范围签名纸面接触 | [B 峰值帧](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r4/Evidence/Acceptance/acceptance-r4-final-b/20261203-101230-218-B/ContactFrames/contact-20261203-101526-930.png) |

以下为保留的早期过程记录；其中的“待验”和三行板字指当时版本，当前状态以以上 r4 实图为准。

## 历史：Editor 办公室正常机位画面对比

复核日期：2026-12-03。工程：`D:/UNITY/SecondPersonUnity`。本文只记录已打开查看的办公室画面，不给其他五区或完整章节评分。

本组证据来自 **Unity Editor 的正常游戏视图**。采集使用键盘行走和鼠标观察；为比较同一输出尺寸下的画质，采集脚本直接切换了渲染档位，并在结束后恢复。它不属于最终 Windows 包的通关、原生键盘或性能验收。

## 图片与比较条件

以下链接指向本机原始 PNG；没有用超近诊断相机替代正常阅读位置。

| 阶段 | 本机证据 | 观察用途 |
| --- | --- | --- |
| 修改前 Baseline | [1080p 原生](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/Baseline/office-100.png) · [1080p 低清](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/Baseline/office-50.png) · [采集记录](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/Baseline/baseline.json) | 旧板字、木纹重复、任务桌遮挡与旧提示文案 |
| OfficeOnly 中间稿 | [1080p 原生](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/OfficeOnly/office-100.png) · [采集记录](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/OfficeOnly/baseline.json) | 板卡和局部照明已经改变，但木纹仍抢眼，不能将这一稿作为材质完成依据 |
| 窄肩位中间稿 | [0.55m 肩移、重置视角](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/AllRooms/office-reset20.png) | 手稿几乎全被右肩遮住，目标菱形落在玩家背部；该机位未通过任务呈现要求 |
| 宽肩位比较稿 | [1.0m 肩移、1080p 原生、12°比较角](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/AllRooms-wide/office-100.png) · [采集记录](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/AllRooms-wide/baseline.json) | 与原生基线比较材质、板卡、任务物件和标记关联 |
| 宽肩位默认取景 | [正常 R 重置后的 20°画面](D:/UNITY/SecondPersonUnity/Evidence/ReviewCompletion/20261203-080246/AllRooms-wide/office-reset20.png) | 确认玩家可以主动恢复到手稿可辨认的正常机位 |

前三组 `office-100.png` 的输出均为 1920×1080，比较角为 yaw 0°、pitch 12°。Baseline 玩家位置约为 `(6.695, 0.025, 0.360)`，后两组为 `(6.700, 0.020, 0.480)`。镜头跟随高度、距离和肩位也是本轮调整内容，因此这些是同一区域的正常取景比较，不宣称相机矩阵和人物位置完全相同。Baseline 已读过手稿，任务提示与后续新开记录不同；任务状态差异不用于判断画面改进。

## 已观察到的变化

**任务物件与标记。** 0.55m 肩位的默认图中，手稿只剩纸角，菱形压在玩家背上。1.0m 肩移加上随肩位横移的观察中心后，20°默认图能看见大部分手稿，标记落在纸面左上区域。12°原生比较图仍有角色遮住纸张左缘，但主要纸面可辨。底部文案为“E 查看手写推导”，能与实际物件对应。这两个宽肩位静帧的办公室任务取景已达到可用要求。

**世界文字。** 原来的四行长说明改成中央纸卡上的“第三步 / 为何成立？ / 先核查，再署名”。已看的宽肩位图中，三行信息可辨认，主要文字不被台灯遮挡，也没有挤到四角便签上。手稿表面的装饰笔迹无需在远景逐字读出；清晰检视全文和门牌阅读仍需要相应运行证据。

**材质与灯光。** Baseline 的木桌波纹与地面细纹很显眼。OfficeOnly 直接复用较平静的木纹后，地面仍出现连续条纹，说明仅换贴图还不够。后续宽肩位图中，桌面和地面的纹理对比已收敛，暖台灯形成任务区域，纸面保持纹理，没有明显大片过曝。人物外轮廓、桌脚与地面的分离更清楚。此处是画面观察，不是照度、脚底接触或性能测量。

当前木材实现使用 URP 的低对比细节层：主 `_BaseMap` 为空，以 `_BaseColor` 固定材质底色；现有 `SP_Wood_BaseColor` 用作 `_DetailAlbedoMap`，地板强度 0.18、家具 0.26，去掉方向不匹配的旧木纹法线。保留低清画风，不以噪声堆满表面。

## 历史：Editor 阶段最小验收状态

| 范围 | 状态 | 已有依据 / 尚需补齐 |
| --- | --- | --- |
| 办公室当前站位的任务可见性与标记关联 | 已验，限所列 Editor 静帧 | 1.0m 肩移图中纸面和菱形可定位；20°可通过 R 主动恢复 |
| 办公室板卡短句与装饰物避让 | 已验，限所列 Editor 静帧 | 三行可辨认，主文字未被台灯/便签压住 |
| 办公室木纹抢眼、局部照明层次 | 已验，限画面对比 | 宽肩位图中重复纹理收敛、任务纸面与人物分离改善 |
| 720p、三档画质、大字 UI 和门牌 | 待验 | 不用本组 1080p 办公室静帧替代完整组合 |
| 门边/墙角避障、UI 返回、走动时点标稳定 | 待验 | 静帧不能证明动态稳定性 |
| 四名人物眼睛、眼镜、胸牌、走路与脚底接触 | 待验 | 当前画面主要是玩家背面和负责人站立侧面，不能验证附件运动 |
| 其余五区、会议投影、接触签字与三结局 | 待验 | 本文没有评阅相应最终 Windows 画面或完整路线 |
| 最终 Windows 包帧时间、内存、声音 | 待验 | 图片不提供性能或现场听测结论 |

工程当前镜头参数是 `shoulderOffset=1.0`、`defaultPitch=20`、`pivotHeight=1.42`、`distance=3.05`。R 为显式重置操作；菜单返回保留玩家选定视角。对这些行为的完整验证应与最终 Windows 包的实际运行记录一起交付。
## Windows r1 补充：720p 世界文字未通过

后续实际打开查看了 [Windows r1 的 1280×720 / 50% 默认取景](D:/UNITY/SecondPersonUnity/Builds/ReviewRelease/review-20261203-r1/Evidence/Acceptance/acceptance-r1-office/20261203-090205-188-Office/005-office-explicit-reset-default-20.png)。手稿和目标标记仍可对应，但板卡的三行中文已无法可靠辨认。因此，前述 Editor 1080p 静帧结论不能延伸为低分辨率文字通过。

已将迁移源代码改成两行更大短标识：办公室“第三步 / 待复核”、维护板“维护记录 / S-17”、档案板“范围边界 / 待核对”。零点、修正量、温区范围和完整解释继续保留在各自检视 UI。此修订需要重新执行迁移、构建并取得新的 Windows 720p / 50% 画面后才能验收；当时尚未把它标为通过；最终 r4 的新图与判断见本文开头。