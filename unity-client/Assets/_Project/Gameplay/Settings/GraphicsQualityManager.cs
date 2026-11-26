using System;
using UnityEngine;
using UnityEngine.Rendering;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Gameplay.Settings
{
    /// <summary>
    /// Runtime URP Low / Medium / High quality preset switcher targeting 4 GB RAM Android hardware
    /// (Medium 30 FPS baseline default, optional 60 FPS High mode).
    /// </summary>
    public sealed class GraphicsQualityManager : MonoBehaviour
    {
        private const string QualityPrefsKey = "TLE_GraphicsTier_v1";

        [Header("Assigned URP Assets (Generated via AndroidUrpSetupUtility)")]
        [SerializeField] private RenderPipelineAsset lowPipelineAsset;
        [SerializeField] private RenderPipelineAsset mediumPipelineAsset;
        [SerializeField] private RenderPipelineAsset highPipelineAsset;

        [SerializeField] private AndroidGraphicsTier defaultTier = AndroidGraphicsTier.Medium;

        public AndroidGraphicsTier CurrentTier { get; private set; } = AndroidGraphicsTier.Medium;
        public GraphicsPresetSpec CurrentSpec { get; private set; } = GraphicsPresetSpec.ForTier(AndroidGraphicsTier.Medium);

        public event Action<GraphicsPresetSpec> QualityTierApplied;

        private void Awake()
        {
            AndroidGraphicsTier initial = LoadSavedTierOrDefault();
            ApplyTier(initial, persist: false);
        }

        public void ApplyTier(AndroidGraphicsTier tier, bool persist = true)
        {
            CurrentTier = tier;
            CurrentSpec = GraphicsPresetSpec.ForTier(tier);

            RenderPipelineAsset targetPipeline = tier switch
            {
                AndroidGraphicsTier.Low => lowPipelineAsset,
                AndroidGraphicsTier.High => highPipelineAsset,
                _ => mediumPipelineAsset
            };

            if (targetPipeline != null)
            {
                GraphicsSettings.defaultRenderPipeline = targetPipeline;
                QualitySettings.renderPipeline = targetPipeline;
            }

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = CurrentSpec.TargetFrameRate;

            if (persist)
            {
                PlayerPrefs.SetInt(QualityPrefsKey, (int)tier);
                PlayerPrefs.Save();
            }

            QualityTierApplied?.Invoke(CurrentSpec);
        }

        private AndroidGraphicsTier LoadSavedTierOrDefault()
        {
            if (PlayerPrefs.HasKey(QualityPrefsKey))
            {
                int raw = PlayerPrefs.GetInt(QualityPrefsKey, (int)defaultTier);
                if (Enum.IsDefined(typeof(AndroidGraphicsTier), raw))
                {
                    return (AndroidGraphicsTier)raw;
                }
            }
            return defaultTier;
        }
    }
}
