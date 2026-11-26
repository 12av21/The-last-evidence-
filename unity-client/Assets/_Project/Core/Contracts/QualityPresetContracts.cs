using System;

namespace TheLastEvidence.Core.Contracts
{
    public enum AndroidGraphicsTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    [Serializable]
    public struct GraphicsPresetSpec
    {
        public AndroidGraphicsTier Tier;
        public float RenderScale;
        public int MsaaSamples;
        public float ShadowDistanceMeters;
        public int ShadowCascades;
        public int TargetFrameRate;

        public static GraphicsPresetSpec ForTier(AndroidGraphicsTier tier)
        {
            return tier switch
            {
                AndroidGraphicsTier.Low => new GraphicsPresetSpec
                {
                    Tier = AndroidGraphicsTier.Low,
                    RenderScale = 0.70f,
                    MsaaSamples = 1,
                    ShadowDistanceMeters = 25f,
                    ShadowCascades = 1,
                    TargetFrameRate = 30
                },
                AndroidGraphicsTier.High => new GraphicsPresetSpec
                {
                    Tier = AndroidGraphicsTier.High,
                    RenderScale = 1.00f,
                    MsaaSamples = 4,
                    ShadowDistanceMeters = 55f,
                    ShadowCascades = 2,
                    TargetFrameRate = 60
                },
                _ => new GraphicsPresetSpec
                {
                    Tier = AndroidGraphicsTier.Medium,
                    RenderScale = 0.85f,
                    MsaaSamples = 2,
                    ShadowDistanceMeters = 35f,
                    ShadowCascades = 2,
                    TargetFrameRate = 30
                }
            };
        }
    }
}
