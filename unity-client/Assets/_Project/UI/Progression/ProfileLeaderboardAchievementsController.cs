using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;
using TheLastEvidence.Gameplay.Audio;
using TheLastEvidence.Gameplay.Camera;

namespace TheLastEvidence.UI.Progression
{
    /// <summary>
    /// Binds Player Profile (Level, XP, Coins), Global Leaderboard, Achievements,
    /// and Audio/Camera/Control Settings screens.
    /// </summary>
    public sealed class ProfileLeaderboardAchievementsController : MonoBehaviour
    {
        [Header("Configs & Scene Managers")]
        [SerializeField] private ProgressionConfigSO progressionConfig;
        [SerializeField] private MansionAudioManager audioManager;
        [SerializeField] private ThirdPersonCameraRig cameraRig;

        [Header("Profile UI")]
        [SerializeField] private TMP_Text usernameText;
        [SerializeField] private TMP_Text levelAndXpText;
        [SerializeField] private TMP_Text coinsAndStatsText;
        [SerializeField] private Image xpProgressFill;

        [Header("Leaderboard & Achievements UI")]
        [SerializeField] private TMP_Text leaderboardListText;
        [SerializeField] private TMP_Text achievementsListText;

        [Header("Settings UI")]
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider effectsVolumeSlider;
        [SerializeField] private Slider voiceVolumeSlider;
        [SerializeField] private Toggle proximityVoiceToggle;
        [SerializeField] private Slider cameraSensitivitySlider;
        [SerializeField] private Toggle invertYToggle;

        public event Action SettingsSaved;

        private void Awake()
        {
            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(_ => ApplyAudioAndSave());
            if (effectsVolumeSlider != null) effectsVolumeSlider.onValueChanged.AddListener(_ => ApplyAudioAndSave());
            if (voiceVolumeSlider != null) voiceVolumeSlider.onValueChanged.AddListener(_ => ApplyAudioAndSave());
            if (proximityVoiceToggle != null) proximityVoiceToggle.onValueChanged.AddListener(_ => ApplyAudioAndSave());
            if (cameraSensitivitySlider != null) cameraSensitivitySlider.onValueChanged.AddListener(ApplySensitivity);
            if (invertYToggle != null) invertYToggle.onValueChanged.AddListener(ApplyInvertY);
        }

        public void RenderProfile(PlayerProgressionSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            if (usernameText != null)
            {
                usernameText.text = snapshot.Username;
            }

            if (levelAndXpText != null)
            {
                levelAndXpText.text = $"Level {snapshot.Level} ({snapshot.Xp} XP)";
            }

            if (coinsAndStatsText != null)
            {
                coinsAndStatsText.text = $"Coins: {snapshot.Coins} | Score: {snapshot.TotalScore} | Wins: {snapshot.Wins}/{snapshot.MatchesPlayed}";
            }

            if (xpProgressFill != null && progressionConfig != null)
            {
                xpProgressFill.fillAmount = ProgressionMath.ComputeLevelProgressNormalized(snapshot, progressionConfig);
            }
        }

        public void RenderLeaderboard(IReadOnlyList<LeaderboardRow> rows)
        {
            if (leaderboardListText == null)
            {
                return;
            }

            if (rows == null || rows.Count == 0)
            {
                leaderboardListText.text = "No leaderboard entries available.";
                return;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < rows.Count; i++)
            {
                LeaderboardRow row = rows[i];
                sb.Append('#').Append(row.Rank)
                  .Append(' ').Append(row.DisplayName)
                  .Append(" — ").Append(row.TotalScore).Append(" pts (")
                  .Append(row.Wins).AppendLine(" wins)");
            }
            leaderboardListText.text = sb.ToString();
        }

        public void RenderAchievements(IReadOnlyList<AchievementProgressRow> rows)
        {
            if (achievementsListText == null)
            {
                return;
            }

            if (rows == null || rows.Count == 0)
            {
                achievementsListText.text = "No achievements configured.";
                return;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < rows.Count; i++)
            {
                AchievementProgressRow row = rows[i];
                sb.Append(row.Unlocked ? "[UNLOCKED] " : "[IN PROGRESS] ")
                  .Append(row.Title)
                  .Append(" (").Append(row.Progress).Append('/').Append(row.Target).Append(") — ")
                  .AppendLine(row.Description);
            }
            achievementsListText.text = sb.ToString();
        }

        public void SyncSettingsControlsFromManagers()
        {
            if (audioManager != null)
            {
                AudioVolumeSettings s = audioManager.Settings;
                if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(s.musicVolume);
                if (effectsVolumeSlider != null) effectsVolumeSlider.SetValueWithoutNotify(s.effectsVolume);
                if (voiceVolumeSlider != null) voiceVolumeSlider.SetValueWithoutNotify(s.voiceVolume);
                if (proximityVoiceToggle != null) proximityVoiceToggle.SetIsOnWithoutNotify(s.proximityVoiceEnabled);
            }
        }

        private void ApplyAudioAndSave()
        {
            if (audioManager == null)
            {
                return;
            }

            float music = musicVolumeSlider != null ? musicVolumeSlider.value : audioManager.Settings.musicVolume;
            float effects = effectsVolumeSlider != null ? effectsVolumeSlider.value : audioManager.Settings.effectsVolume;
            float voice = voiceVolumeSlider != null ? voiceVolumeSlider.value : audioManager.Settings.voiceVolume;
            bool prox = proximityVoiceToggle != null ? proximityVoiceToggle.isOn : audioManager.Settings.proximityVoiceEnabled;

            audioManager.UpdateVolumes(music, effects, voice, prox);
            SettingsSaved?.Invoke();
        }

        private void ApplySensitivity(float sensitivity)
        {
            if (cameraRig != null)
            {
                cameraRig.SetSensitivity(sensitivity);
            }
            SettingsSaved?.Invoke();
        }

        private void ApplyInvertY(bool invert)
        {
            if (cameraRig != null)
            {
                cameraRig.SetInvertY(invert);
            }
            SettingsSaved?.Invoke();
        }
    }
}
