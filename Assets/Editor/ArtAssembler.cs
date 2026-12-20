using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Presentation side of the generated project: render pipeline, colour space and post-processing.
/// Called by SceneBuilder. Never touches gameplay objects.
/// </summary>
public static class ArtAssembler
{
    const string Dir = "Assets/Art/Rendering";
    const string PipelinePath = Dir + "/URP.asset";
    const string RendererPath = Dir + "/URP_Renderer.asset";
    const string VolumePath = Dir + "/GameVolume.asset";

    public const string OpaqueShader = "Universal Render Pipeline/Simple Lit";
    public const string EffectShader = "Universal Render Pipeline/Particles/Unlit";

    /// <summary>Makes URP and Linear colour space the project settings. Safe to run repeatedly.</summary>
    public static void EnsurePipeline()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();

        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            renderer.renderingMode = RenderingMode.Forward;
            AssetDatabase.CreateAsset(renderer, RendererPath);
        }

        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }
        Configure(pipeline);

        GraphicsSettings.defaultRenderPipeline = pipeline;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // Keeps post-processing shader variants we never use out of the WebGL build.
        if (GraphicsSettings.TryGetRenderPipelineSettings(out URPShaderStrippingSetting stripping))
            stripping.stripUnusedPostProcessingVariants = true;
    }

    // Several of these have no public setter, so they are written through the serialized fields.
    static void Configure(UniversalRenderPipelineAsset pipeline)
    {
        var so = new SerializedObject(pipeline);
        so.FindProperty("m_SupportsHDR").boolValue = true;
        so.FindProperty("m_MSAA").intValue = 1;
        so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
        so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
        so.FindProperty("m_ShadowDistance").floatValue = 60f;
        so.FindProperty("m_ShadowCascadeCount").intValue = 1;
        so.FindProperty("m_SoftShadowsSupported").boolValue = true;
        so.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.Disabled;
        so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipeline);
    }

    /// <summary>Adds the single global volume (neutral grading) and enables it on the camera.</summary>
    public static void AddPostProcessing(Camera camera)
    {
        var data = camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        var volume = new GameObject("Post Processing").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = Profile();
    }

    static VolumeProfile Profile()
    {
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        if (profile != null) return profile;

        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, VolumePath);
        Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
        Add<ColorAdjustments>(profile);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    static T Add<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T component = profile.Add<T>();
        component.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }
}
