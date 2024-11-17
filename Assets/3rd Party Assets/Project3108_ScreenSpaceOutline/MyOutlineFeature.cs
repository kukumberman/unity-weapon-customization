using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class MyOutlineFeature : ScriptableRendererFeature
{
    [System.Serializable]
    private class Settings
    {
        public bool RenderSceneView;
        public LayerMask LayerToRender;
        public Material OverrideMaterial;
        public Material RenderMaterial;

        [Range(0, 5)]
        public int Downsample;

        [Header("Order")]
        public RenderPassEvent MaskOrder = RenderPassEvent.AfterRenderingOpaques;
        public RenderPassEvent OutlineOrder = RenderPassEvent.BeforeRenderingPostProcessing;
    }

    [SerializeField]
    private Settings _settings = new();

    private ScriptableRenderPass _pass0;
    private ScriptableRenderPass _pass1;

    private RTHandle _maskHandle;

    public override void Create()
    {
        string name = "_MaskTexture";
        _maskHandle = RTHandles.Alloc(name, name);

        _pass0 = new PassRenderMask(
            _settings.LayerToRender,
            _maskHandle,
            _settings.OverrideMaterial
        );
        _pass0.renderPassEvent = _settings.MaskOrder;

        _pass1 = new PassBlurredOutline(
            _maskHandle,
            _settings.RenderMaterial,
            _settings.Downsample
        );
        _pass1.renderPassEvent = _settings.OutlineOrder;
    }

    public override void AddRenderPasses(
        ScriptableRenderer renderer,
        ref RenderingData renderingData
    )
    {
        bool shouldRender = renderingData.cameraData.isSceneViewCamera
            ? _settings.RenderSceneView
            : true;

        if (!shouldRender)
        {
            return;
        }

        renderer.EnqueuePass(_pass0);
        renderer.EnqueuePass(_pass1);
    }
}

public sealed class PassRenderMask : ScriptableRenderPass
{
    private readonly RTHandle _output;
    private readonly Material _overrideMaterial;

    private readonly FilteringSettings _filteringSettings;
    private readonly List<ShaderTagId> _shaderTagIds = new List<ShaderTagId>();

    public PassRenderMask(int layerMask, RTHandle output, Material overrideMaterial)
    {
        _output = output;
        _overrideMaterial = overrideMaterial;

        _filteringSettings = new FilteringSettings(null, layerMask);

        _shaderTagIds.Add(new ShaderTagId("SRPDefaultUnlit"));
        _shaderTagIds.Add(new ShaderTagId("UniversalForward"));
        _shaderTagIds.Add(new ShaderTagId("UniversalForwardOnly"));
        _shaderTagIds.Add(new ShaderTagId("LightweightForward"));
    }

    public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
    {
        var descriptor = renderingData.cameraData.cameraTargetDescriptor;
        cmd.GetTemporaryRT(Shader.PropertyToID(_output.name), descriptor, FilterMode.Bilinear);

        ConfigureTarget(_output);
        ConfigureClear(ClearFlag.Color, Color.clear);
    }

    public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        var sortingCriteria = SortingCriteria.CommonOpaque;

        var drawingSettings = CreateDrawingSettings(
            _shaderTagIds,
            ref renderingData,
            sortingCriteria
        );
        drawingSettings.overrideMaterial = _overrideMaterial;
        drawingSettings.overrideMaterialPassIndex = 0;

        var cmd = CommandBufferPool.Get(nameof(PassRenderMask));

        var rendererListParams = new RendererListParams(
            renderingData.cullResults,
            drawingSettings,
            _filteringSettings
        );
        cmd.DrawRendererList(context.CreateRendererList(ref rendererListParams));

        context.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }
}

public sealed class PassBlurredOutline : ScriptableRenderPass
{
    private static int _downsampleId = Shader.PropertyToID("_Downsample");
    private static int _blurId = Shader.PropertyToID("_Blur");
    private static int _outlineId = Shader.PropertyToID("_Outline");
    private static int _compositeId = Shader.PropertyToID("_Composite");

    private RTHandle _maskHandle;
    private Material _material;
    private readonly int _downsample;

    public PassBlurredOutline(RTHandle mask, Material material, int downsample)
    {
        _maskHandle = mask;
        _material = material;
        _downsample = downsample;
    }

    public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
    {
        var descriptor = renderingData.cameraData.cameraTargetDescriptor;

        var downsampleDescriptor = descriptor;
        downsampleDescriptor.width = descriptor.width >> _downsample;
        downsampleDescriptor.height = descriptor.height >> _downsample;

        cmd.GetTemporaryRT(_blurId, descriptor, FilterMode.Bilinear);
        cmd.GetTemporaryRT(_downsampleId, downsampleDescriptor, FilterMode.Bilinear);
        cmd.GetTemporaryRT(_outlineId, descriptor, FilterMode.Bilinear);
        cmd.GetTemporaryRT(_compositeId, descriptor, FilterMode.Bilinear);
    }

    public override void OnCameraCleanup(CommandBuffer cmd)
    {
        cmd.ReleaseTemporaryRT(_blurId);
        cmd.ReleaseTemporaryRT(_downsampleId);
        cmd.ReleaseTemporaryRT(_outlineId);
        cmd.ReleaseTemporaryRT(_compositeId);
        cmd.ReleaseTemporaryRT(Shader.PropertyToID(_maskHandle.name));
    }

    public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        // Dima: this pass is executed for different cameras, allow only Camera.main

        var camera = renderingData.cameraData.camera;
        if (camera.cameraType != CameraType.Game)
        {
            return;
        }

        if (camera != Camera.main)
        {
            return;
        }

        var cmd = CommandBufferPool.Get(nameof(PassBlurredOutline));

        var colorBuffer = renderingData.cameraData.renderer.cameraColorTargetHandle;

        // downsample mask texture
        cmd.Blit(_maskHandle.nameID, _downsampleId);

        // blur downsampled texture and resize to fullscreen
        cmd.Blit(_downsampleId, _blurId, _material, 0);

        // subtract mask from blurred
        cmd.Blit(_blurId, _outlineId, _material, 1);

        // combine screen color and outline mask
        cmd.Blit(colorBuffer, _compositeId, _material, 2);

        // render to screen
        cmd.Blit(_compositeId, colorBuffer);

        context.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }
}
