using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SecondPerson.UnityRuntime
{
    // Only the 3D render target is downsampled. Overlay UI retains native pixels.
    [DisallowMultipleComponent]
    public sealed class LowResolutionWorld : MonoBehaviour
    {
        public int Mode { get; private set; } = 1;
        public float CurrentRenderScale { get { return runtimePipeline ? runtimePipeline.renderScale : 1; } }
        RenderPipelineAsset previousQualityPipeline;
        UniversalRenderPipelineAsset runtimePipeline;
        static LowResolutionWorld active;

        void Awake()
        {
            if(active && active!=this) { enabled=false; return; }
            active=this;
            var source=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(!source) { enabled=false; return; }
            previousQualityPipeline=QualitySettings.renderPipeline;
            runtimePipeline=Instantiate(source);
            runtimePipeline.name=source.name+" · 运行画质";
            runtimePipeline.hideFlags=HideFlags.DontSave;
            Mode=Mathf.Clamp(PlayerPrefs.GetInt("graphics.worldDetail",1),0,2);
            Configure();
            QualitySettings.renderPipeline=runtimePipeline;
        }
        public static string QualityName(int mode)
        { return mode==0?"细腻":mode==2?"原生":"低清写实"; }
        public void SetQuality(int mode)
        {
            Mode=Mathf.Clamp(mode,0,2);
            PlayerPrefs.SetInt("graphics.worldDetail",Mode);
            Configure();
        }
        void Configure()
        {
            if(!runtimePipeline) return;
            runtimePipeline.renderScale=Mode==1?.5f:Mode==0?.75f:1;
            runtimePipeline.upscalingFilter=Mode==1?UpscalingFilterSelection.Point:UpscalingFilterSelection.Linear;
            runtimePipeline.msaaSampleCount=Mode==1?1:4;
        }
        void OnDestroy()
        {
            if(active!=this) return;
            if(runtimePipeline && QualitySettings.renderPipeline==runtimePipeline)
                QualitySettings.renderPipeline=previousQualityPipeline;
            if(runtimePipeline) Destroy(runtimePipeline);
            active=null;
        }
    }
}
