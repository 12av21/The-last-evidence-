#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheLastEvidence.Editor
{
    /// <summary>
    /// Phase 12 Android ARM64 IL2CPP release builder for Google Play App Bundle (.aab) and verification APK.
    /// Reads keystore credentials exclusively from environment variables (never hardcoded).
    /// </summary>
    public static class AndroidReleaseBuildUtility
    {
        private const string OutputDir = "Builds/Android";

        [MenuItem("TheLastEvidence/Phase 12/Build Signed Release AAB (Google Play)")]
        public static void BuildSignedReleaseAab()
        {
            BuildAndroid(isAppBundle: true, developmentBuild: false);
        }

        [MenuItem("TheLastEvidence/Phase 12/Build Verification APK (ARM64 IL2CPP)")]
        public static void BuildVerificationApk()
        {
            BuildAndroid(isAppBundle: false, developmentBuild: false);
        }

        private static void BuildAndroid(bool isAppBundle, bool developmentBuild)
        {
            ApplyReleasePlayerSettings();
            ConfigureSigningFromEnvironment();

            if (!Directory.Exists(OutputDir))
            {
                Directory.CreateDirectory(OutputDir);
            }

            string extension = isAppBundle ? "aab" : "apk";
            string outputPath = Path.Combine(OutputDir, $"TheLastEvidence-v{PlayerSettings.bundleVersion}.{extension}");

            EditorUserBuildSettings.buildAppBundle = isAppBundle;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;

            string[] scenes = CollectEnabledScenes();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = developmentBuild ? BuildOptions.Development : BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Android build failed with status: {report.summary.result}");
            }

            Debug.Log($"[Phase 12] Android build succeeded: {outputPath} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        private static void ApplyReleasePlayerSettings()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.aistudio.lastevidence.kxmpzq");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        }

        private static void ConfigureSigningFromEnvironment()
        {
            string keystorePath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            string keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
            string keyAliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");

            if (string.IsNullOrEmpty(keystorePath) || string.IsNullOrEmpty(keystorePass) ||
                string.IsNullOrEmpty(keyAlias) || string.IsNullOrEmpty(keyAliasPass))
            {
                throw new InvalidOperationException(
                    "Release signing credentials missing. Set ANDROID_KEYSTORE_PATH, ANDROID_KEYSTORE_PASS, ANDROID_KEYALIAS_NAME, and ANDROID_KEYALIAS_PASS.");
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = keyAlias;
            PlayerSettings.Android.keyaliasPass = keyAliasPass;
        }

        private static string[] CollectEnabledScenes()
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    list.Add(scene.path);
                }
            }
            return list.ToArray();
        }
    }
}
#endif
