using UnityEngine;

namespace SukiCrush
{
    public class LevelSelectUI : MonoBehaviour
    {
        RectTransform canvas;

        void Start()
        {
            UIKit.FitCamera(Camera.main);
            AudioManager.I.PlayBgm("bgm_menu");
            if (!SaveManager.ModeUnlocked(GameSession.Mode)) GameSession.Mode = GameMode.Easy;
            Build();
        }

        // Layar kecil, jadi cukup dibangun ulang tiap ada perubahan.
        void Build()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = UIKit.Canvas("Pilih Level");
            UIKit.Label(canvas, "Pilih Level", 0, 430, 800, 80, 56, bold: true);
            UIKit.Button(canvas, "Kembali", -680, 430, 180, 64, () => GameSession.Go(Scenes.Menu), UIKit.Secondary, 24);

            for (int i = 0; i < 3; i++)
            {
                var m = (GameMode)i;
                bool open = SaveManager.ModeUnlocked(m);
                UIKit.Button(canvas, open ? m.ToString() : m + " (terkunci)", -320 + i * 320, 320, 300, 76,
                    () => { GameSession.Mode = m; Build(); },
                    m == GameSession.Mode ? UIKit.Primary : UIKit.Secondary).interactable = open;
            }

            string[] info = { "Swap & match", "Kitab Rongawi", "Mutasi candy", "Special Bomb", "FINAL BOSS" };
            for (int l = 1; l <= GameBalance.LevelCount; l++)
            {
                int level = l;
                float x = -600 + (l - 1) * 300;
                bool open = SaveManager.LevelUnlocked(GameSession.Mode, l);
                var b = UIKit.Button(canvas, "", x, 130, 270, 230, () => StartLevel(level),
                    l == 5 ? new Color32(150, 40, 70, 255) : UIKit.Panel);
                b.interactable = open;
                var tint = new Color(1, 1, 1, open ? 1f : 0.35f);
                UIKit.Label(b.transform, l.ToString(), 0, 45, 200, 110, 92, tint, bold: true);
                UIKit.Label(b.transform, open ? info[l - 1] : "Terkunci", 0, -32, 250, 40, 24, tint);
                for (int s = 0; s < 3; s++)
                    UIKit.Image(b.transform, -46 + s * 46, -80, 40, 40,
                        s < SaveManager.Stars(GameSession.Mode, l) ? UIKit.Gold : new Color(0, 0, 0, 0.35f), UIKit.Star);
            }

            BuildKitab();

            UIKit.Button(canvas, SaveManager.Data.testUnlockAll ? "TESTING: buka semua ON" : "TESTING: buka semua OFF",
                -480, -440, 460, 64, () =>
                {
                    SaveManager.Data.testUnlockAll = !SaveManager.Data.testUnlockAll;
                    SaveManager.Save();
                    if (!SaveManager.ModeUnlocked(GameSession.Mode)) GameSession.Mode = GameMode.Easy;
                    Build();
                }, UIKit.Secondary, 24);
            UIKit.Button(canvas, "TESTING: reset progres", 480, -440, 460, 64, () =>
            {
                SaveManager.ResetAll();
                GameSession.Mode = GameMode.Easy;
                GameSession.KitabChoice = 0;
                Build();
            }, UIKit.Secondary, 24);
        }

        void BuildKitab()
        {
            if (GameSession.KitabChoice != 0 && KitabManager.GetEffect(GameSession.KitabChoice) == null) GameSession.KitabChoice = 0;
            UIKit.Label(canvas, "Kitab Rongawi: pilih 1 untuk dibawa", 0, -50, 1000, 50, 30, UIKit.Gold, bold: true);
            int[] ids = { 1, 2, 3, 4, 5, KitabManager.FullKitab };
            for (int i = 0; i < ids.Length; i++)
            {
                int id = ids[i];
                bool full = id == KitabManager.FullKitab;
                bool owned = full ? KitabManager.HasFull : KitabManager.Owned(id);
                string tier = owned ? " +" + (full ? KitabManager.FullTier : KitabManager.Tier(id)) : "";
                var b = UIKit.Button(canvas, "", -625 + i * 250, -190, 236, 190, () =>
                {
                    GameSession.KitabChoice = GameSession.KitabChoice == id ? 0 : id;
                    Build();
                }, GameSession.KitabChoice == id ? UIKit.Primary : UIKit.Panel);
                b.interactable = owned && id != 5;
                var tint = new Color(1, 1, 1, owned ? 1f : 0.35f);
                UIKit.Label(b.transform, (full ? "Kitab Lengkap" : "Chapter " + id) + tier, 0, 50, 220, 50, 25, tint, bold: true);
                UIKit.Label(b.transform, owned ? KitabManager.Describe(id) : full ? "Kumpulkan 5 chapter" : "Selesaikan level " + id,
                    0, -28, 210, 90, 20, tint);
            }
            UIKit.Label(canvas, KitabManager.HasFull ? "Kitab Lengkap aktif: revive sekali per stage" : "Easy level 1 belum punya slot kitab",
                0, -325, 1000, 40, 22, new Color(1, 1, 1, 0.7f));
        }

        void StartLevel(int level)
        {
            GameSession.Level = level;
            GameSession.Go(Scenes.Game);
        }
    }
}
