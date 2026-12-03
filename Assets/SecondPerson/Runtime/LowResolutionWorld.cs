using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SecondPerson.UnityRuntime
{
    // Downsample only the 3D target; overlay UI keeps native pixels.
    [DisallowMultipleComponent]
    public sealed class LowResolutionWorld : MonoBehaviour
    {
        public int Mode { get; private set; } = 1;
        public float CurrentRenderScale { get { return runtimePipeline ? runtimePipeline.renderScale : 1; } }
        public float CurrentShadowDistance { get { return runtimePipeline ? runtimePipeline.shadowDistance : 0; } }
        public bool ShadowsEnabled { get { return GamePreferences.ShadowsEnabled; } }
        public bool MainLightShadowSupport { get { return runtimePipeline && runtimePipeline.supportsMainLightShadows; } }
        public bool AdditionalLightShadowSupport { get { return runtimePipeline && runtimePipeline.supportsAdditionalLightShadows; } }
        RenderPipelineAsset previousQualityPipeline;
        UnityEngine.ShadowQuality previousShadowQuality;
        UniversalRenderPipelineAsset runtimePipeline;
        float authoredShadowDistance;
        static LowResolutionWorld active;

        void Awake()
        {
            if (active && active != this) { enabled = false; return; }
            active = this;
            var source = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!source) { enabled = false; return; }
            previousQualityPipeline = QualitySettings.renderPipeline;
            previousShadowQuality = QualitySettings.shadows;
            authoredShadowDistance = source.shadowDistance;
            runtimePipeline = Instantiate(source);
            runtimePipeline.name = source.name + " · 运行画质";
            runtimePipeline.hideFlags = HideFlags.DontSave;
            Mode = GamePreferences.WorldDetail;
            Configure();
            QualitySettings.renderPipeline = runtimePipeline;
        }
        public static string QualityName(int mode) { return mode == 0 ? "细腻" : mode == 2 ? "原生" : "低清写实"; }
        public static string QualityScale(int mode) { return mode == 0 ? "75%" : mode == 2 ? "100%" : "50%"; }
        public static string QualityDescription(int mode)
        {
            return mode == 1 ? "50% 世界分辨率 · 保留清晰颗粒，像素感最明显。" : mode == 0 ? "75% 世界分辨率 · 平滑缩放，兼顾清晰度与负载。" : "100% 世界分辨率 · 人物和细节最清楚，渲染负载较高。";
        }
        public void SetQuality(int mode)
        {
            Mode = Mathf.Clamp(mode, 0, 2);
            Configure();
            GamePreferences.SetWorldDetail(Mode);
        }
        public void SetShadows(bool enabled)
        {
            try { GamePreferences.SetShadows(enabled); }
            finally { ApplyShadows(); }
        }
        void Configure()
        {
            if (!runtimePipeline) return;
            runtimePipeline.renderScale = Mode == 1 ? .5f : Mode == 0 ? .75f : 1;
            runtimePipeline.upscalingFilter = Mode == 1 ? UpscalingFilterSelection.Point : UpscalingFilterSelection.Linear;
            runtimePipeline.msaaSampleCount = Mode == 1 ? 1 : 4;
            ApplyShadows();
        }
        void ApplyShadows()
        {
            if (!runtimePipeline) return;
            // URP 17.3 uses maxShadowDistance > 0 for both main and additional shadow passes.
            // Keep authored support/quality and shader variants; only toggle the runtime distance.
            runtimePipeline.shadowDistance = GamePreferences.ShadowsEnabled ? authoredShadowDistance : 0;
            QualitySettings.shadows = GamePreferences.ShadowsEnabled ? UnityEngine.ShadowQuality.All : UnityEngine.ShadowQuality.Disable;
        }
        void OnDestroy()
        {
            if (active != this) return;
            if (runtimePipeline && QualitySettings.renderPipeline == runtimePipeline)
                QualitySettings.renderPipeline = previousQualityPipeline;
            if (runtimePipeline) QualitySettings.shadows = previousShadowQuality;
            if (runtimePipeline) Destroy(runtimePipeline);
            active = null;
        }
    }
}