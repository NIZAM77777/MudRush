using System;
using System.IO;
using UnityEngine;

namespace MudRider.Save
{
    /// <summary>
    /// Reads and writes the JSON save file atomically, keeping a backup copy. Other systems mutate
    /// <see cref="Data"/> and call <see cref="MarkDirty"/>; the file is flushed on demand, on pause and on quit.
    /// </summary>
    public class SaveManager
    {
        private const string FileName = "mudrider_save.json";
        private const string BackupName = "mudrider_save.bak";

        private bool _dirty;
        private float _lastAutoSaveTime;

        public SaveData Data { get; private set; }
        public bool IsDirty => _dirty;

        public event Action OnSaved;
        public event Action OnLoaded;

        public string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        private string BackupPath => Path.Combine(Application.persistentDataPath, BackupName);

        public void Load()
        {
            Data = TryRead(FilePath) ?? TryRead(BackupPath) ?? SaveMigration.CreateDefault();
            Data = SaveMigration.Migrate(Data);
            _dirty = false;
            OnLoaded?.Invoke();
        }

        private SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return null;
                }

                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return null;
                }

                var data = JsonUtility.FromJson<SaveData>(json);
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveManager] Could not read save at {path}: {e.Message}");
                return null;
            }
        }

        public void MarkDirty()
        {
            _dirty = true;
        }

        /// <summary>Saves if dirty and at least <paramref name="minInterval"/> seconds passed since the last autosave.</summary>
        public void AutoSave(float minInterval = 2f)
        {
            if (!_dirty)
            {
                return;
            }

            if (Time.unscaledTime - _lastAutoSaveTime < minInterval)
            {
                return;
            }

            Save();
        }

        public void Save()
        {
            if (Data == null)
            {
                return;
            }

            try
            {
                Data.version = SaveData.CurrentVersion;
                Data.lastSavedUtc = DateTime.UtcNow.ToString("o");
                string json = JsonUtility.ToJson(Data, true);

                string dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, json);

                if (File.Exists(FilePath))
                {
                    File.Copy(FilePath, BackupPath, true);
                    File.Delete(FilePath);
                }

                File.Move(temp, FilePath);
                _dirty = false;
                _lastAutoSaveTime = Time.unscaledTime;
                OnSaved?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Save failed: {e.Message}");
            }
        }

        /// <summary>Wipes progress. Used by the Settings screen's reset option.</summary>
        public void ResetAll()
        {
            var keepSettings = Data?.settings ?? new SettingsData();
            Data = SaveMigration.CreateDefault();
            Data.settings = keepSettings;
            _dirty = true;
            Save();
            OnLoaded?.Invoke();
        }
    }
}
