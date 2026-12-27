using UnityEngine;

namespace SukiCrush
{
    public class LevelSelectUI : MonoBehaviour
    {
        RectTransform canvas;

        void Start()
        {
            UIKit.FitCamera(Camera.main);
            UIKit.Background();
            if (!SaveManager.ModeUnlocked(GameSession.Mode)) GameSession.Mode = GameMode.Easy;
            Build();
        }

        // Layar kecil, jadi cukup dibangun ulang tiap ada perubahan.
        void Build()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = UIKit.Canvas("Pilih Level");
            UIKit.Panel(canvas, 0, 430, 560, 104, thickness: 0.7f);
            UIKit.Title(canvas, "PILIH LEVEL", 0, 432, 540, 80, 50);
            UIKit.HexButton(canvas, "Home", -715, 420, 116, () => GameSession.Go(Scenes.Menu));

            for (int i = 0; i < 3; i++)
            {
                var m = (GameMode)i;
                bool open = SaveManager.ModeUnlocked(m);
                UIKit.Button(canvas, m.ToString(), -290 + i * 290, 316, 270, 78,
                    () => { GameSession.Mode = m; Build(); },
                    m == GameSession.Mode ? Skin.Gold : Skin.Navy, 30, open ? null : "Lock").interactable = open;
            }

            string[] info = { "Swap & match", "Kitab Rongawi", "Mutasi candy", "Special Bomb", "FINAL BOSS" };
            for (int l = 1; l < GameBalance.LevelCount; l++)   // jalur antar level
            {
                bool next = SaveManager.LevelUnlocked(GameSession.Mode, l + 1);
                UIKit.Image(canvas, -450 + (l - 1) * 300, 120, 90, 14, next ? UIKit.Blue : UIKit.PanelColor, UIKit.Kit("BarFill")).preserveAspect = false;
            }
            for (int l = 1; l <= GameBalance.LevelCount; l++)
            {
                int level = l;
                bool open = SaveManager.LevelUnlocked(GameSession.Mode, l);
                var hex = UIKit.HexButton(canvas, "Lock", -600 + (l - 1) * 300, 120, 290, () => StartLevel(level), l == 5 ? Skin.Red : Skin.Navy);
                hex.interactable = open;
                var lockIcon = hex.transform.GetChild(0).GetComponent<UnityEngine.UI.Image>();
                lockIcon.rectTransform.anchoredPosition = new Vector2(0, 34);
                lockIcon.rectTransform.sizeDelta = Vector2.one * 74;
                lockIcon.color = new Color(1, 1, 1, 0.55f);
                lockIcon.enabled = !open;
                if (open) UIKit.Title(hex.transform, l.ToString(), 0, 40, 200, 110, 92);
                UIKit.Label(hex.transform, info[l - 1], 0, -28, 178, 36, 23, new Color(1, 1, 1, open ? 1f : 0.55f), bold: true);
                for (int s = 0; s < 3; s++)
                    UIKit.Image(hex.transform, -42 + s * 42, s == 1 ? -80 : -70, 42, 42,
                        s < SaveManager.Stars(GameSession.Mode, l) ? UIKit.Gold : new Color(0.32f, 0.32f, 0.55f, 0.8f), UIKit.Star);
            }

            BuildKitab();

#if UNITY_EDITOR
            UIKit.Button(canvas, SaveManager.Data.testUnlockAll ? "TESTING: buka semua ON" : "TESTING: buka semua OFF",
                -250, -455, 440, 60, () =>
                {
                    SaveManager.Data.testUnlockAll = !SaveManager.Data.testUnlockAll;
                    SaveManager.Save();
                    if (!SaveManager.ModeUnlocked(GameSession.Mode)) GameSession.Mode = GameMode.Easy;
                    Build();
                }, Skin.Navy, 22);
            UIKit.Button(canvas, "TESTING: reset progres", 250, -455, 440, 60, () =>
            {
                SaveManager.ResetAll();
                GameSession.Mode = GameMode.Easy;
                GameSession.KitabChoice = 0;
                Build();
            }, Skin.Navy, 22);
#endif
        }

        void BuildKitab()
        {
            if (GameSession.KitabChoice != 0 && KitabManager.GetEffect(GameSession.KitabChoice) == null) GameSession.KitabChoice = 0;
            UIKit.Panel(canvas, 0, -235, 1560, 350, thickness: 0.8f);
            UIKit.Image(canvas, -330, -98, 70, 70, Color.white, UIKit.Kit("Kitab"));
            UIKit.Title(canvas, "Kitab Rongawi: pilih 1 untuk dibawa", 20, -98, 640, 50, 32, UIKit.Gold);
            int[] ids = { 1, 2, 3, 4, 5, KitabManager.FullKitab };
            for (int i = 0; i < ids.Length; i++)
            {
                int id = ids[i];
                bool full = id == KitabManager.FullKitab;
                bool owned = full ? KitabManager.HasFull : KitabManager.Owned(id);
                string tier = owned ? " +" + (full ? KitabManager.FullTier : KitabManager.Tier(id)) : "";
                bool chosen = GameSession.KitabChoice == id;
                var b = UIKit.Button(canvas, "", -625 + i * 250, -235, 238, 186, () =>
                {
                    GameSession.KitabChoice = GameSession.KitabChoice == id ? 0 : id;
                    Build();
                }, chosen ? Skin.Gold : Skin.Navy);
                var card = (UnityEngine.UI.Image)b.targetGraphic;   // kartu tinggi: pakai bingkai panel
                card.sprite = UIKit.Kit(chosen ? "PanelGold" : "PanelNavy");
                card.pixelsPerUnitMultiplier = 1.6f;
                b.interactable = owned && id != 5;
                var tint = UIKit.TextOn(chosen ? Skin.Gold : Skin.Navy);
                tint.a = owned ? 1f : 0.5f;
                UIKit.Label(b.transform, (full ? "Kitab Lengkap" : "Chapter " + id) + tier, 0, 50, 196, 50, 25, tint, bold: true);
                UIKit.Label(b.transform, owned ? KitabManager.Describe(id) : full ? "Kumpulkan 5 chapter" : "Selesaikan level " + id,
                    0, -28, 210, 90, 20, tint);
            }
            UIKit.Label(canvas, KitabManager.HasFull ? "Kitab Lengkap aktif: revive sekali per stage" : "Easy level 1 belum punya slot kitab",
                0, -362, 1000, 34, 22, new Color(1, 1, 1, 0.75f));
        }

        void StartLevel(int level)
        {
            GameSession.Level = level;
            GameSession.Go(Scenes.Game);
        }
    }
}
