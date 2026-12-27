using System;
using System.IO;
using UnityEngine;

namespace SukiCrush
{
    [Serializable]
    public class KitabSave { public int chapter; public bool owned; public int tier; }

    [Serializable]
    public class SaveData
    {
        public int[] stars = new int[3 * GameBalance.LevelCount];  // index = mode * 5 + (level - 1), 0 = belum selesai
        public KitabSave[] kitab = new KitabSave[GameBalance.LevelCount];
        public bool testUnlockAll;
    }

    /// <summary>Progres di file JSON. Volume disimpan terpisah di PlayerPrefs (AudioManager).</summary>
    public static class SaveManager
    {
        static SaveData data;
        static string FilePath => Path.Combine(Application.persistentDataPath, "sukicrush_save.json");
        public static SaveData Data => data ??= Load();

        static SaveData Load()
        {
            SaveData d = null;
            try { if (File.Exists(FilePath)) d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)); }
            catch (Exception e) { Debug.LogWarning("Save rusak, mulai dari awal: " + e.Message); }
            var fresh = new SaveData();
            d ??= fresh;
            if (d.stars == null || d.stars.Length != fresh.stars.Length) d.stars = fresh.stars;
            if (d.kitab == null || d.kitab.Length != fresh.kitab.Length) d.kitab = fresh.kitab;
            for (int i = 0; i < d.kitab.Length; i++) d.kitab[i] ??= new KitabSave { chapter = i + 1 };
            return d;
        }

        public static void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning("Gagal menyimpan: " + e.Message); }
        }

        /// <summary>Tombol TESTING hanya ada di Editor; build mengabaikan nilainya walau tersimpan di file save.</summary>
#if UNITY_EDITOR
        static bool TestUnlockAll => Data.testUnlockAll;
#else
        static bool TestUnlockAll => false;
#endif

        public static void ResetAll() { data = null; if (File.Exists(FilePath)) File.Delete(FilePath); }

        static int Index(GameMode m, int level) => (int)m * GameBalance.LevelCount + level - 1;
        public static int Stars(GameMode m, int level) => Data.stars[Index(m, level)];

        public static bool ModeUnlocked(GameMode m)
        {
            if (m == GameMode.Easy || TestUnlockAll) return true;
            for (int l = 1; l <= GameBalance.LevelCount; l++)
                if (Stars(m - 1, l) == 0) return false;
            return true;
        }

        public static bool LevelUnlocked(GameMode m, int level) =>
            TestUnlockAll || ModeUnlocked(m) && (level == 1 || Stars(m, level - 1) > 0);

        /// <summary>Catat kemenangan. True jika kitab baru didapat atau naik tingkat.</summary>
        public static bool CompleteLevel(GameMode m, int level, int stars)
        {
            int i = Index(m, level);
            Data.stars[i] = Mathf.Max(Data.stars[i], stars);
            var k = Data.kitab[level - 1];
            bool upgraded = !k.owned || k.tier < (int)m;
            k.owned = true;
            k.tier = Mathf.Max(k.tier, (int)m);
            Save();
            return upgraded;
        }
    }
}
