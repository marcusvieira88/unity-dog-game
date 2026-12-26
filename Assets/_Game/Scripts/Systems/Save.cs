using System;
using System.Collections.Generic;
using System.IO;
using PawfectPark.Data;
using UnityEngine;

namespace PawfectPark.Systems
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int saveVersion = CurrentVersion;
        public long points;
        public List<int> unlocked = new List<int>();
        public List<int> yard = new List<int>();
        public List<int> affectionXp = new List<int>();
        public bool soundOn = true;
        public int unlocksSinceInterstitial;
        /// <summary>Most recent reward grant ids, used to ignore duplicate deliveries.</summary>
        public List<string> grantedRewardIds = new List<string>();
        /// <summary>Missions finished at least once (MissionId names, so reordering the enum is safe).</summary>
        public List<string> missionsDone = new List<string>();

        /// <summary>Fills gaps so older or partial saves keep working.</summary>
        public void Normalize(int breedCount)
        {
            unlocked ??= new List<int>();
            yard ??= new List<int>();
            affectionXp ??= new List<int>();
            grantedRewardIds ??= new List<string>();
            missionsDone ??= new List<string>();
            while (affectionXp.Count < breedCount) affectionXp.Add(0);
            if (!unlocked.Contains(0)) unlocked.Insert(0, 0);
            yard.RemoveAll(i => i < 0 || i >= breedCount || !unlocked.Contains(i));
            if (yard.Count == 0) yard.Add(0);
            if (points < 0) points = 0;
            saveVersion = CurrentVersion;
        }
    }

    /// <summary>JSON save file in persistentDataPath, written atomically.</summary>
    public sealed class SaveService
    {
        readonly string path;

        public SaveService(string path) { this.path = path; }

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "pawfect-park-save.json");

        public SaveData Load()
        {
            SaveData data = null;
            try
            {
                if (File.Exists(path)) data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Could not read save, starting fresh: {e.Message}");
            }
            data ??= new SaveData();
            data.Normalize(BreedCatalog.Count);
            return data;
        }

        public void Save(SaveData data)
        {
            try
            {
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Could not write save: {e.Message}");
            }
        }

        public void Delete()
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
