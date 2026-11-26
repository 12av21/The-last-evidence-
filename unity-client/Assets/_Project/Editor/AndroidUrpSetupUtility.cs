#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastEvidence.Editor
{
    /// <summary>
    /// Phase 0 bootstrap utility to generate and assign scalable Android URP pipeline assets
    /// (Low, Medium, High) and configure Android PlayerSettings (IL2CPP, ARM64, ASTC, API 26+).
    /// Run via menu: TheLastEvidence -> Phase 0 -> Configure Android URP & Project Settings.
    /// </summary>
    public static class AndroidUrpSetupUtility
    {
        private const string SettingsDir = "Assets/_Project/Settings/Rendering";
        private const string LowAssetPath = SettingsDir + "/URP_Android_Low.asset";
        private const string MediumAssetPath = SettingsDir + "/URP_Android_Medium.asset";
        private const string HighAssetPath = SettingsDir + "/URP_Android_High.asset";

        [MenuItem("TheLastEvidence/Phase 0/Configure Android URP & Project Settings")]
        public static void ConfigureAll()
        {
            EnsureDirectory(SettingsDir);

            var lowPipeline = CreateOrLoadPipeline(LowAssetPath, renderScale: 0.70f, msaa: 1, shadowDistance: 25f, shadowCascades: 1);
            var mediumPipeline = CreateOrLoadPipeline(MediumAssetPath, renderScale: 0.85f, msaa: 2, shadowDistance: 35f, shadowCascades: 2);
            var highPipeline = CreateOrLoadPipeline(HighAssetPath, renderScale: 1.0f, msaa: 4, shadowDistance: 55f, shadowCascades: 2);

            // Default to Medium (30 FPS stable baseline for 4 GB RAM devices)
            GraphicsSettings.defaultRenderPipeline = mediumPipeline;
            QualitySettings.renderPipeline = mediumPipeline;

            ConfigureAndroidPlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Phase 0] Android URP configured: Low ({lowPipeline.name}), Medium ({mediumPipeline.name}), High ({highPipeline.name}).");
        }

        private static UniversalRenderPipelineAsset CreateOrLoadPipeline(
            string assetPath,
            float renderScale,
            int msaa,
            float shadowDistance,
            int shadowCascades)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            var rendererPath = assetPath.Replace(".asset", "_Renderer.asset");
            AssetDatabase.CreateAsset(rendererData, rendererPath);

            var pipeline = UniversalRenderPipelineAsset.Create(rendererData);
            pipeline.renderScale = renderScale;
            pipeline.msaaSampleCount = msaa;
            pipeline.shadowDistance = shadowDistance;
            pipeline.shadowCascadeCount = shadowCascades;
            pipeline.supportsHDR = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.supportsCameraDepthTexture = true;

            AssetDatabase.CreateAsset(pipeline, assetPath);
            return pipeline;
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "TheLastEvidenceStudio";
            PlayerSettings.productName = "The Last Evidence";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.lastevidence.game");

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }
    }
}
#endif
