using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastEvidence.Gameplay.Audio
{
    [Serializable]
    public sealed class AudioVolumeSettings
    {
        [Range(0f, 1f)] public float musicVolume = 0.7f;
        [Range(0f, 1f)] public float effectsVolume = 0.85f;
        [Range(0f, 1f)] public float voiceVolume = 0.8f;
        public bool proximityVoiceEnabled = true;
    }

    [Serializable]
    public sealed class NamedAudioClip
    {
        public string cueId;
        public AudioClip clip;
    }

    /// <summary>
    /// Centralized mansion audio manager supporting Music, Effects, and Proximity Voice volumes,
    /// spatial SFX cues (footsteps, doors, evidence, CCTV, helicopter), and suspense layers.
    /// </summary>
    public sealed class MansionAudioManager : MonoBehaviour
    {
        private const string AudioPrefsKey = "TLE_AudioSettings_v1";

        [Header("Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource uiSfxSource;

        [Header("Clip Registry")]
        [SerializeField] private List<NamedAudioClip> clips = new List<NamedAudioClip>();

        public AudioVolumeSettings Settings { get; private set; } = new AudioVolumeSettings();

        public event Action<AudioVolumeSettings> VolumeSettingsChanged;

        private void Awake()
        {
            LoadSettings();
            ApplyVolumes();
        }

        public void UpdateVolumes(float music, float effects, float voice, bool proximityVoice)
        {
            Settings.musicVolume = Mathf.Clamp01(music);
            Settings.effectsVolume = Mathf.Clamp01(effects);
            Settings.voiceVolume = Mathf.Clamp01(voice);
            Settings.proximityVoiceEnabled = proximityVoice;

            ApplyVolumes();
            SaveSettings();
            VolumeSettingsChanged?.Invoke(Settings);
        }

        public void PlayCue2D(string cueId)
        {
            AudioClip clip = FindClip(cueId);
            if (clip != null && uiSfxSource != null)
            {
                uiSfxSource.PlayOneShot(clip, Settings.effectsVolume);
            }
        }

        public void PlayCueAtPosition(string cueId, Vector3 worldPos)
        {
            AudioClip clip = FindClip(cueId);
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, worldPos, Settings.effectsVolume);
            }
        }

        public void SetAmbientOrMusic(string cueId, bool isMusic)
        {
            AudioClip clip = FindClip(cueId);
            AudioSource target = isMusic ? musicSource : ambientSource;
            if (clip != null && target != null && target.clip != clip)
            {
                target.clip = clip;
                target.loop = true;
                target.Play();
            }
        }

        private AudioClip FindClip(string cueId)
        {
            if (string.IsNullOrEmpty(cueId)) return null;
            for (int i = 0; i < clips.Count; i++)
            {
                if (clips[i].cueId == cueId)
                {
                    return clips[i].clip;
                }
            }
            return null;
        }

        private void ApplyVolumes()
        {
            if (musicSource != null) musicSource.volume = Settings.musicVolume;
            if (ambientSource != null) ambientSource.volume = Settings.effectsVolume * 0.65f;
            if (uiSfxSource != null) uiSfxSource.volume = Settings.effectsVolume;
        }

        private void LoadSettings()
        {
            if (PlayerPrefs.HasKey(AudioPrefsKey))
            {
                AudioVolumeSettings loaded = JsonUtility.FromJson<AudioVolumeSettings>(PlayerPrefs.GetString(AudioPrefsKey));
                if (loaded != null)
                {
                    Settings = loaded;
                }
            }
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetString(AudioPrefsKey, JsonUtility.ToJson(Settings));
            PlayerPrefs.Save();
        }
    }
}
