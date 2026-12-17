using System;
using UnityEngine;

namespace MudRider.Save
{
    /// <summary>
    /// Player preferences (audio, vibration, graphics quality, control layout). Stored in the save file.
    /// </summary>
    public class SettingsManager
    {
        private readonly SaveManager _save;

        public event Action OnSettingsChanged;

        public SettingsManager(SaveManager save)
        {
            _save = save;
        }

        public SettingsData Data => _save.Data.settings;

        public float MusicVolume
        {
            get => Data.musicVolume;
            set { Data.musicVolume = Mathf.Clamp01(value); Changed(); }
        }

        public float SfxVolume
        {
            get => Data.sfxVolume;
            set { Data.sfxVolume = Mathf.Clamp01(value); Changed(); }
        }

        public bool Vibration
        {
            get => Data.vibration;
            set { Data.vibration = value; Changed(); }
        }

        public int GraphicsQuality
        {
            get => Data.graphicsQuality;
            set
            {
                Data.graphicsQuality = Mathf.Clamp(value, 0, 2);
                Data.hasChosenQuality = true;
                ApplyQuality();
                Changed();
            }
        }

        public float ButtonOpacity
        {
            get => Data.buttonOpacity;
            set { Data.buttonOpacity = Mathf.Clamp(value, 0.2f, 1f); Changed(); }
        }

        public float ButtonSize
        {
            get => Data.buttonSize;
            set { Data.buttonSize = Mathf.Clamp(value, 0.7f, 1.4f); Changed(); }
        }

        private void Changed()
        {
            _save.MarkDirty();
            OnSettingsChanged?.Invoke();
        }

        public void ApplyAll()
        {
            if (!Data.hasChosenQuality)
            {
                Data.graphicsQuality = DetectDefaultQuality();
            }

            ApplyQuality();
            OnSettingsChanged?.Invoke();
        }

        private static int DetectDefaultQuality()
        {
            int memory = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;
            if (memory >= 6000 && cores >= 8) return 2;
            if (memory >= 3000) return 1;
            return 0;
        }

        private void ApplyQuality()
        {
            // Quality levels are created by the project setup tool: 0 Low, 1 Medium, 2 High.
            int count = QualitySettings.names.Length;
            if (count == 0)
            {
                return;
            }

            int target = Mathf.Clamp(Data.graphicsQuality, 0, count - 1);
            if (QualitySettings.GetQualityLevel() != target)
            {
                QualitySettings.SetQualityLevel(target, true);
            }

            Application.targetFrameRate = Data.graphicsQuality == 0 ? 30 : 60;
        }

        public void Vibrate()
        {
            if (!Data.vibration)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
