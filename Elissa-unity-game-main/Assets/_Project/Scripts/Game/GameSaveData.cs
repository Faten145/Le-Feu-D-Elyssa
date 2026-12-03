using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tunisie.Game
{
    public enum GameLanguage
    {
        Francais = 0,
        Arabic = 1
    }

    public enum RegionState
    {
        Locked = 0,
        Lit = 1,
        Completed = 2
    }

    public enum ChapterId
    {
        PrologueCarthage = 0,
        Kairouan = 4,
        Tunis = 5,
        Andalous = 6,
        Tozeur = 7,
        ByrsaFinale = 99
    }

    [Serializable]
    public sealed class GameSaveData
    {
        public int language = (int)GameLanguage.Francais;
        public float audioVolume = 0.8f;

        public bool prologueCompleted;
        public bool kairouanCompleted;
        public bool tunisCompleted;
        public bool andalousCompleted;
        public bool tozeurCompleted;
        public bool byrsaCompleted;

        public List<int> notebookReadIds = new List<int>();
        public List<int> noHintChapters = new List<int>();
        public List<int> allCluesChapters = new List<int>();
    }

    /// <summary>
    /// Sauvegarde automatique JSON (Application.persistentDataPath/feu_elyssa_save.json).
    /// Gère l'état des régions, les objets-souvenirs, les fiches lues et les succès légers.
    /// </summary>
    public static class SaveManager
    {
        private const string FileName = "feu_elyssa_save.json";
        private static GameSaveData data;

        public static GameSaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    data = JsonUtility.FromJson<GameSaveData>(json);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Erreur de chargement JSON : " + e.Message);
            }

            if (data == null) data = new GameSaveData();
            data.notebookReadIds ??= new List<int>();
            data.noHintChapters ??= new List<int>();
            data.allCluesChapters ??= new List<int>();
        }

        public static void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Erreur d'écriture JSON : " + e.Message);
            }
        }

        public static void ResetAll()
        {
            GameLanguage lang = (GameLanguage)Data.language;
            float vol = Data.audioVolume;
            data = new GameSaveData { language = (int)lang, audioVolume = vol };
            Save();
        }

        public static RegionState GetRegionState(ChapterId id)
        {
            GameSaveData d = Data;
            switch (id)
            {
                case ChapterId.PrologueCarthage:
                    return d.prologueCompleted ? RegionState.Completed : RegionState.Lit;
                case ChapterId.Kairouan:
                    return d.kairouanCompleted ? RegionState.Completed : (d.prologueCompleted ? RegionState.Lit : RegionState.Locked);
                case ChapterId.Tunis:
                    return d.tunisCompleted ? RegionState.Completed : (d.prologueCompleted ? RegionState.Lit : RegionState.Locked);
                case ChapterId.Andalous:
                    return d.andalousCompleted ? RegionState.Completed : (d.prologueCompleted ? RegionState.Lit : RegionState.Locked);
                case ChapterId.Tozeur:
                    return d.tozeurCompleted ? RegionState.Completed : (d.prologueCompleted ? RegionState.Lit : RegionState.Locked);
                case ChapterId.ByrsaFinale:
                    if (d.byrsaCompleted) return RegionState.Completed;
                    return AreAllMainRegionsCompleted() ? RegionState.Lit : RegionState.Locked;
                default:
                    return RegionState.Locked;
            }
        }

        public static bool AreAllMainRegionsCompleted()
        {
            GameSaveData d = Data;
            return d.kairouanCompleted && d.tunisCompleted && d.andalousCompleted && d.tozeurCompleted;
        }

        public static void MarkPrologueCompleted()
        {
            Data.prologueCompleted = true;
            Save();
        }

        public static void MarkChapterCompleted(ChapterId id, bool usedHint, bool foundAllClues)
        {
            GameSaveData d = Data;
            switch (id)
            {
                case ChapterId.PrologueCarthage: d.prologueCompleted = true; break;
                case ChapterId.Kairouan: d.kairouanCompleted = true; break;
                case ChapterId.Tunis: d.tunisCompleted = true; break;
                case ChapterId.Andalous: d.andalousCompleted = true; break;
                case ChapterId.Tozeur: d.tozeurCompleted = true; break;
                case ChapterId.ByrsaFinale: d.byrsaCompleted = true; break;
            }
            int raw = (int)id;
            if (!usedHint && !d.noHintChapters.Contains(raw)) d.noHintChapters.Add(raw);
            if (foundAllClues && !d.allCluesChapters.Contains(raw)) d.allCluesChapters.Add(raw);
            Save();
        }

        public static void MarkNotebookRead(int id)
        {
            if (!Data.notebookReadIds.Contains(id))
            {
                Data.notebookReadIds.Add(id);
                Save();
            }
        }

        public static int GetLightPercentage()
        {
            GameSaveData d = Data;
            int score = 0;
            if (d.prologueCompleted) score += 20;
            if (d.kairouanCompleted) score += 18;
            if (d.tunisCompleted) score += 18;
            if (d.andalousCompleted) score += 18;
            if (d.tozeurCompleted) score += 18;
            if (d.byrsaCompleted) score += 8;
            return Mathf.Clamp(score, 0, 100);
        }

        public static bool HasSouvenir(ChapterId id)
        {
            return GetRegionState(id) == RegionState.Completed;
        }
    }
}
