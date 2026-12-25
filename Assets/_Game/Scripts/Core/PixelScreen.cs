using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace DarkFantasy
{
    // 세계를 세로 360픽셀(16:9에서 640×360)로 그린 뒤 창 크기로 또렷하게 확대한다.
    // 카메라의 화면 좌표는 창 크기 그대로라서 마우스 조준과 화면 UI는 영향을 받지 않는다.
    public static class PixelScreen
    {
        public const int Height=360;
        // 캐릭터와 몬스터 원화의 1픽셀이 화면의 1픽셀이 되는 밀도.
        public const float PixelsPerUnit=52;
        // 카메라 Size. 16:9에서 보이는 범위는 약 12.3×6.9 유닛이다.
        public const float Lens=Height/(2*PixelsPerUnit);

        static UniversalRenderPipelineAsset scaled;
        static float original;
        static SharpPass sharp;

        // 창 높이에 곱해 정확히 360줄이 되는 배율. URP가 소수점 아래를 버리므로 조금 더한다.
        public static float Scale(int windowHeight) => windowHeight<=Height ? 1 : (Height+.01f)/windowHeight;

        public static float Snap(float value) => Mathf.Round(value*PixelsPerUnit)/PixelsPerUnit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Install()
        {
            RenderPipelineManager.beginContextRendering-=Begin;
            RenderPipelineManager.beginCameraRendering-=Sharpen;
            RenderPipelineManager.endContextRendering-=End;
            RenderPipelineManager.beginContextRendering+=Begin;
            RenderPipelineManager.beginCameraRendering+=Sharpen;
            RenderPipelineManager.endContextRendering+=End;
        }

        static bool Applies(Camera camera) => camera.cameraType==CameraType.Game && !camera.targetTexture;

        // 설정 에셋에 값이 남지 않도록 그리는 동안에만 배율을 바꾼다.
        static void Begin(ScriptableRenderContext context,List<Camera> cameras)
        {
            Restore();
            if(!Application.isPlaying || GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset asset) return;
            foreach(var camera in cameras)
            {
                if(!Applies(camera)) continue;
                scaled=asset;
                original=asset.renderScale;
                asset.renderScale=Scale(camera.pixelHeight);
                return;
            }
        }

        static void Sharpen(ScriptableRenderContext context,Camera camera)
        {
            if(scaled && Applies(camera))
                camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(sharp??=new SharpPass());
        }

        static void End(ScriptableRenderContext context,List<Camera> cameras) => Restore();

        static void Restore()
        {
            if(scaled) scaled.renderScale=original;
            scaled=null;
        }

        // URP의 마지막 확대는 원본 텍스처의 필터를 따른다. 기본값은 번지는 필터라서 점 필터 텍스처로 옮겨 준다.
        sealed class SharpPass : ScriptableRenderPass
        {
            public SharpPass() => renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing;

            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
            {
                var resources=frame.Get<UniversalResourceData>();
                if(resources.isActiveTargetBackBuffer) return;
                var desc=graph.GetTextureDesc(resources.activeColorTexture);
                desc.name="PixelScreen";
                desc.filterMode=FilterMode.Point;
                desc.clearBuffer=false;
                var target=graph.CreateTexture(desc);
                graph.AddBlitPass(resources.activeColorTexture,target,Vector2.one,Vector2.zero,
                    filterMode:RenderGraphUtils.BlitFilterMode.ClampNearest,passName:"PixelScreen");
                resources.cameraColor=target;
            }
        }
    }
}
