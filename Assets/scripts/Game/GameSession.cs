using UnityEngine.SceneManagement;

namespace SukiCrush
{
    /// <summary>Data yang dibawa antar scene.</summary>
    public static class GameSession
    {
        public static GameMode Mode = GameMode.Easy;
        public static int Level = 1;
        public static int KitabChoice;      // 0 = tanpa kitab, 1-4 = chapter, 6 = Kitab Lengkap

        public static bool Won;
        public static int Stars;
        public static int HpLeft;
        public static bool KitabUpgraded;

        public static void Go(string scene)
        {
            UnityEngine.Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
    }

    public static class Scenes
    {
        public const string Menu = "MainMenu", Levels = "PilihLevel", Game = "Gameplay", Result = "Hasil";
    }
}
