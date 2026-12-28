using System;
using System.IO;
using UnityEngine;

namespace Faultline.Save
{
    [Serializable]
    public class FaultlineSaveData
    {
        public int highScore;
        public float bestTimeSeconds;
        public int totalRuns;
        public int victories;
        public float musicVolume = 0.7f;
        public float sfxVolume = 0.85f;
        public int qualityLevel = 1; // 0 = Low 30FPS, 1 = Med 60FPS, 2 = High 60FPS
        public bool touchControlsEnabled = true;
    }

    /// <summary>
    /// Lightweight JSON local persistence stored in Application.persistentDataPath.
    /// </summary>
    public static class SaveSystem
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "faultline_save.json");
        private static FaultlineSaveData _cached;

        public static FaultlineSaveData Load()
        {
            if (_cached != null) return _cached;

            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    _cached = JsonUtility.FromJson<FaultlineSaveData>(json) ?? new FaultlineSaveData();
                }
                else
                {
                    _cached = new FaultlineSaveData();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAULTLINE Save] Failed to load save: {ex.Message}");
                _cached = new FaultlineSaveData();
            }

            return _cached;
        }

        public static void Save(FaultlineSaveData data)
        {
            _cached = data;
            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(FilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAULTLINE Save] Failed to write save: {ex.Message}");
            }
        }

        public static void RecordRun(int score, float elapsedSeconds, bool victory)
        {
            var data = Load();
            data.totalRuns++;
            if (score > data.highScore)
            {
                data.highScore = score;
            }
            if (victory)
            {
                data.victories++;
                if (data.bestTimeSeconds <= 0f || elapsedSeconds < data.bestTimeSeconds)
                {
                    data.bestTimeSeconds = elapsedSeconds;
                }
            }
            Save(data);
        }
    }
}
