using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SecondPerson.UnityRuntime
{
    public sealed partial class LabSession
    {
        enum SettingsPage { Home, Picture, Display, Look, Audio, Accessibility }
        SettingsPage settingsPage;
        int settingsRevision;

        void SettingsV2()
        {
            if (Phase != InputPhase.Settings)
            {
                settingsReturnPhase = Phase;
                settingsPage = SettingsPage.Home;
            }
            inspection.Close();
            SetPhase(InputPhase.Settings);
            RenderSettingsPage();
        }
        void OpenSettingsPage(SettingsPage page) { settingsPage = page; RenderSettingsPage(); }
        void RenderSettingsPage()
        {
            ++settingsRevision;
            LowResolutionWorld quality = outputCamera ? outputCamera.GetComponent<LowResolutionWorld>() : null;
            switch (settingsPage)
            {
                case SettingsPage.Picture:
                    view.Present("操作与设置 / 画面", "选择画面的质感", "低清写实 50%：颗粒明显，保留低清风格。\n细腻 75%：平滑缩放，兼顾清晰度与负载。\n原生 100%：细节最清楚，渲染负载较高。\n\n屏幕文字保持清晰，纸面全文可进入检视阅读。");
                    foreach (int detail in new[] { 1, 0, 2 })
                    {
                        int chosen = detail;
                        bool selected = GamePreferences.WorldDetail == chosen;
                        view.Option((selected ? "当前 · " : "") + LowResolutionWorld.QualityName(chosen) + "  " + LowResolutionWorld.QualityScale(chosen),
                            () => ChangeSetting(() => { if (quality) quality.SetQuality(chosen); else GamePreferences.SetWorldDetail(chosen); }, true), style: selected ? ChoiceStyle.Primary : ChoiceStyle.Secondary);
                    }
                    view.Option("动态阴影：" + (GamePreferences.ShadowsEnabled ? "开启" : "关闭"), () => ChangeSetting(() => { if (quality) quality.SetShadows(!GamePreferences.ShadowsEnabled); else GamePreferences.SetShadows(!GamePreferences.ShadowsEnabled); }, true));
                    break;
                case SettingsPage.Display:
                    view.Present("操作与设置 / 显示", "窗口与分辨率", "当前显示：" + Screen.width + " × " + Screen.height + " · " + DisplayModeName() + "\n\n窗口模式可选择大小。无边框全屏使用桌面分辨率。画面与文字设置不影响剧情进度。");
                    view.Option("窗口 · 1280 × 720", () => ChangeDisplay(false, 1280, 720), style: Screen.fullScreenMode == FullScreenMode.Windowed && Screen.width == 1280 && Screen.height == 720 ? ChoiceStyle.Primary : ChoiceStyle.Secondary);
                    view.Option("窗口 · 1920 × 1080", () => ChangeDisplay(false, 1920, 1080), style: Screen.fullScreenMode == FullScreenMode.Windowed && Screen.width == 1920 && Screen.height == 1080 ? ChoiceStyle.Primary : ChoiceStyle.Secondary);
                    view.Option("无边框全屏 · 桌面分辨率", () => ChangeDisplay(true, GamePreferences.WindowWidth, GamePreferences.WindowHeight), style: Screen.fullScreenMode == FullScreenMode.FullScreenWindow ? ChoiceStyle.Primary : ChoiceStyle.Secondary);
                    break;
                case SettingsPage.Look:
                    view.Present("操作与设置 / 视角", "找到顺手的视角", "WASD 移动 · 左右 Shift 奔跑\nE 查看或交互 · Tab 日志\n任务中：鼠标拖动 / A、D 调整 / 保持 E\nR 或鼠标中键：重置视角\n\n灵敏度即时应用。默认 1.00 倍，调低可放慢视角移动。");
                    SettingsSlider("鼠标灵敏度", .25f, 3, GamePreferences.LookSensitivity, false, value => value.ToString("0.00") + " 倍", value => GamePreferences.SetLookSensitivity(Mathf.Round(value * 100) / 100));
                    view.Option("Y 轴反转：" + (GamePreferences.InvertLookY ? "开启" : "关闭"), () => ChangeSetting(() => GamePreferences.SetInvertLookY(!GamePreferences.InvertLookY), true));
                    view.Option("恢复默认视角操作", () => ChangeSetting(GamePreferences.ResetLookControls, true));
                    if (settingsReturnPhase == InputPhase.Pause)
                        view.Option("回到场景试用", () => { Resume(); view.Notify("移动鼠标试用视角。Esc → 操作与设置可继续调整。"); });
                    break;
                case SettingsPage.Audio:
                    view.Present("操作与设置 / 声音", "保留必要的声音", "总音量控制全部声音。环境音单独控制房间设备和环境底声；脚步、物件与菜单反馈跟随总音量。\n\n可拖动滑杆，也可选中后按左右方向键调整。");
                    SettingsSlider("总音量", 0, 100, GamePreferences.MasterVolume * 100, true, value => Mathf.RoundToInt(value) + "%", value => sound.SetVolume(value / 100, sound.AmbienceVolume));
                    SettingsSlider("环境音", 0, 100, GamePreferences.AmbienceVolume * 100, true, value => Mathf.RoundToInt(value) + "%", value => sound.SetVolume(sound.MasterVolume, value / 100));
                    break;
                case SettingsPage.Accessibility:
                    view.Present("操作与设置 / 阅读与动作", "按照自己的节奏", "阅读与思考不限时。\n\n大号文字便于阅读；自动完成接触动作缩短操作演出。两项设置都不改变证据、责任或结局资格。");
                    view.Option("文字：" + (largeText ? "大号" : "标准"), () => ChangeSetting(() => {
                        largeText = !largeText;
                        try { GamePreferences.SetLargeText(largeText); }
                        finally { view.SetLargeText(largeText); if (chapter && chapter.workbench) chapter.workbench.SetLargeText(largeText); }
                    }, true));
                    view.Option("接触动作：" + (automaticContact ? "自动完成" : "完整动作"), () => ChangeSetting(() => { automaticContact = !automaticContact; GamePreferences.SetAutomaticContact(automaticContact); }, true));
                    break;
                default:
                    view.Present("操作与设置", "按照自己的节奏", "WASD 移动 · 鼠标视角 · E 交互\nTab 日志 · Esc 暂停或返回\nR 或鼠标中键重置视角\n\n设置自动保存，与剧情检查点分开。");
                    view.Option("画面质感 · " + LowResolutionWorld.QualityName(GamePreferences.WorldDetail), () => OpenSettingsPage(SettingsPage.Picture));
                    view.Option("窗口与显示", () => OpenSettingsPage(SettingsPage.Display));
                    view.Option("视角与操作", () => OpenSettingsPage(SettingsPage.Look));
                    view.Option("声音", () => OpenSettingsPage(SettingsPage.Audio));
                    view.Option("阅读与动作", () => OpenSettingsPage(SettingsPage.Accessibility));
                    break;
            }
            view.Option(settingsPage == SettingsPage.Home ? "返回" : "返回设置", BackFromSettingsV2, style: ChoiceStyle.Back);
            StartCoroutine(FinishSettingsNavigation(settingsRevision));
        }
        const string SettingsSaveWarning = "设置暂未保存，请检查游戏文件夹是否可写。";
        bool ChangeSetting(Action change, bool redraw)
        {
            try { change(); if (redraw) RenderSettingsPage(); return true; }
            catch (Exception e)
            {
                // Runtime changes remain available; show the current value and a clear unsaved notice.
                RenderSettingsPage(); view.Notify(SettingsSaveWarning);
                Debug.LogWarning("Preference save failed: " + e.GetType().Name); return false;
            }
        }
        static string DisplayModeName()
        {
            switch (Screen.fullScreenMode)
            {
                case FullScreenMode.Windowed: return "窗口";
                case FullScreenMode.FullScreenWindow: return "无边框全屏";
                case FullScreenMode.ExclusiveFullScreen: return "独占全屏";
                default: return "最大化窗口";
            }
        }
        void ChangeDisplay(bool borderless, int width, int height)
        {
            bool saved = ChangeSetting(() => GamePreferences.SetDisplay(borderless, width, height), false);
            StartCoroutine(RefreshDisplayAfterResize(!saved));
        }
        IEnumerator RefreshDisplayAfterResize(bool unsaved)
        {
            yield return null; yield return null;
            if (Phase == InputPhase.Settings && settingsPage == SettingsPage.Display)
            {
                RenderSettingsPage();
                if (unsaved) view.Notify(SettingsSaveWarning);
            }
        }
        void BackFromSettingsV2()
        {
            if (settingsPage != SettingsPage.Home) { OpenSettingsPage(SettingsPage.Home); return; }
            if (settingsReturnPhase == InputPhase.Pause) Pause(); else StartMenu();
        }
        IEnumerator FinishSettingsNavigation(int revision)
        {
            yield return null;
            if (Phase != InputPhase.Settings || revision != settingsRevision) yield break;
            Canvas.ForceUpdateCanvases();
            var controls = view.choices.GetComponentsInChildren<Selectable>().Concat(view.footerChoices.GetComponentsInChildren<Selectable>())
                .Where(control => control.isActiveAndEnabled && control.IsInteractable()).ToArray();
            for (int i = 0; i < controls.Length; i++)
            {
                var navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = controls[(i + controls.Length - 1) % controls.Length], selectOnDown = controls[(i + 1) % controls.Length] };
                controls[i].navigation = navigation;
            }
            if (controls.Length > 0 && EventSystem.current) EventSystem.current.SetSelectedGameObject(controls[0].gameObject);
        }
        void SettingsSlider(string title, float minimum, float maximum, float current, bool whole, Func<float, string> format, Action<float> changed)
        {
            var row = SettingsRect("设置 · " + title, view.choices);
            var layout = row.gameObject.AddComponent<LayoutElement>(); layout.minHeight = layout.preferredHeight = largeText ? 128 : 116; layout.flexibleHeight = 0;
            var background = row.gameObject.AddComponent<UnityEngine.UI.Image>(); background.color = UiPalette.Raised; background.raycastTarget = false;
            var templateImage = view.buttonTemplate.targetGraphic as UnityEngine.UI.Image;
            if (templateImage) { background.sprite = templateImage.sprite; background.type = UnityEngine.UI.Image.Type.Sliced; }
            var caption = SettingsLabel("名称", row, title, UiPalette.Paper);
            caption.rectTransform.anchorMin = new Vector2(0, 1); caption.rectTransform.anchorMax = new Vector2(.64f, 1);
            caption.rectTransform.offsetMin = new Vector2(20, largeText ? -60 : -52); caption.rectTransform.offsetMax = new Vector2(0, -10);
            var valueLabel = SettingsLabel("数值", row, format(current), UiPalette.Accent); valueLabel.alignment = TextAlignmentOptions.MidlineRight;
            valueLabel.rectTransform.anchorMin = new Vector2(.64f, 1); valueLabel.rectTransform.anchorMax = new Vector2(1, 1);
            valueLabel.rectTransform.offsetMin = new Vector2(0, largeText ? -60 : -52); valueLabel.rectTransform.offsetMax = new Vector2(-20, -10);
            var track = SettingsRect("滑杆", row); track.anchorMin = Vector2.zero; track.anchorMax = new Vector2(1, 0); track.offsetMin = new Vector2(18, 12); track.offsetMax = new Vector2(-18, 58);
            var hitArea = track.gameObject.AddComponent<UnityEngine.UI.Image>(); hitArea.color = Color.clear;
            var rail = SettingsRect("轨道", track); rail.anchorMin = new Vector2(0, .5f); rail.anchorMax = new Vector2(1, .5f); rail.offsetMin = new Vector2(12, -4); rail.offsetMax = new Vector2(-12, 4);
            rail.gameObject.AddComponent<UnityEngine.UI.Image>().color = UiPalette.Ink;
            var fillArea = SettingsRect("填充区域", track); fillArea.anchorMin = new Vector2(0, .5f); fillArea.anchorMax = new Vector2(1, .5f); fillArea.offsetMin = new Vector2(12, -4); fillArea.offsetMax = new Vector2(-12, 4);
            var fill = SettingsRect("填充", fillArea); fill.gameObject.AddComponent<UnityEngine.UI.Image>().color = UiPalette.Accent;
            var handleArea = SettingsRect("手柄区域", track); handleArea.offsetMin = new Vector2(12, 0); handleArea.offsetMax = new Vector2(-12, 0);
            var handle = SettingsRect("手柄", handleArea); handle.anchorMin = handle.anchorMax = new Vector2(.5f, .5f); handle.sizeDelta = new Vector2(24, 30);
            var handleImage = handle.gameObject.AddComponent<UnityEngine.UI.Image>(); handleImage.color = UiPalette.Paper;
            var slider = track.gameObject.AddComponent<Slider>(); slider.minValue = minimum; slider.maxValue = maximum; slider.wholeNumbers = whole;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handleImage; slider.SetValueWithoutNotify(current);
            var colors = slider.colors; colors.highlightedColor = UiPalette.Accent; colors.selectedColor = UiPalette.Accent; colors.pressedColor = UiPalette.Warm; colors.fadeDuration = .12f; slider.colors = colors;
            var focus = track.gameObject.AddComponent<SettingsSliderFocus>(); focus.row = row; focus.background = background;
            slider.onValueChanged.AddListener(value => { valueLabel.text = format(value); ChangeSetting(() => changed(value), false); });
        }
        TMP_Text SettingsLabel(string name, Transform parent, string text, Color color)
        {
            var rect = SettingsRect(name, parent); var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = view.body.font; label.fontSharedMaterial = view.body.fontSharedMaterial; label.fontSize = largeText ? 32 : 28;
            label.text = text; label.color = color; label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap; label.raycastTarget = false;
            return label;
        }
        static RectTransform SettingsRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        public sealed class SettingsSliderFocus : MonoBehaviour, ISelectHandler, IDeselectHandler
        {
            public RectTransform row;
            public UnityEngine.UI.Image background;
            public void OnSelect(BaseEventData data)
            {
                background.color = Color.Lerp(UiPalette.Raised, UiPalette.Accent, .12f);
                var scroll = GetComponentInParent<ScrollRect>();
                if (!scroll || !scroll.content || !scroll.viewport) return;
                Canvas.ForceUpdateCanvases();
                float total = scroll.content.rect.height - scroll.viewport.rect.height;
                if (total <= 0) return;
                var corners = new Vector3[4]; row.GetWorldCorners(corners);
                float top = -scroll.content.InverseTransformPoint(corners[1]).y, bottom = -scroll.content.InverseTransformPoint(corners[0]).y;
                float current = (1 - scroll.verticalNormalizedPosition) * total;
                if (top < current) scroll.verticalNormalizedPosition = Mathf.Clamp01(1 - top / total);
                else if (bottom > current + scroll.viewport.rect.height) scroll.verticalNormalizedPosition = Mathf.Clamp01(1 - (bottom - scroll.viewport.rect.height) / total);
            }
            public void OnDeselect(BaseEventData data) { if (background) background.color = UiPalette.Raised; }
        }
    }
}