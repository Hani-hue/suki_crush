using System.Collections;
using UnityEngine;

namespace SukiCrush
{
    public class ResultUI : MonoBehaviour
    {
        IEnumerator Start()
        {
            UIKit.FitCamera(Camera.main);
            UIKit.Background();
            var c = UIKit.Canvas("Hasil");
            bool won = GameSession.Won;
            UIKit.Image(c, 0, 45, 776, 896, Color.white, UIKit.Kit("HexPanel"));
            UIKit.Panel(c, 0, 268, 900, 150, won ? Skin.Navy : Skin.Red);
            UIKit.Title(c, won ? "STAGE CLEAR!" : "KALAH", 0, 270, 860, 120, 86, won ? UIKit.Gold : Color.white);
            UIKit.Label(c, $"{GameSession.Mode}  Level {GameSession.Level}", 0, 170, 560, 40, 32, UIKit.Blue, bold: true);

            UIKit.Icon(c, "Heart", -190, -40, 46, UIKit.Primary);
            new Bar(c, 30, -40, 370, 42, UIKit.Green, 24).Set(GameSession.HpLeft, GameBalance.PlayerHp);
            if (GameSession.KitabUpgraded)
            {
                AudioManager.I.Play(Sfx.Reward);
                UIKit.Image(c, -205, -138, 96, 96, Color.white, UIKit.Kit("Kitab"));
                UIKit.Label(c, $"Dapat Kitab Rongawi\nChapter {GameSession.Level} +{(int)GameSession.Mode}!", 45, -138, 400, 80, 30, UIKit.Gold, bold: true);
            }

            bool next = won && GameSession.Level < GameBalance.LevelCount;
            UIKit.HexButton(c, "Retry", next ? -230 : -120, -315, 170, () => GameSession.Go(Scenes.Game), next ? Skin.White : Skin.Gold, "Main lagi");
            UIKit.HexButton(c, "List", next ? 0 : 120, next ? -365 : -315, 170, () => GameSession.Go(Scenes.Levels), Skin.White, "Pilih level");
            if (next)
                UIKit.HexButton(c, "Next", 230, -315, 170, () => { GameSession.Level++; GameSession.Go(Scenes.Game); }, Skin.Gold, "Berikutnya");

            if (won) Vfx.I.Celebrate();
            for (int i = 0; i < 3; i++)
                UIKit.Image(c, -170 + i * 170, 72, 140, 140, new Color(0.3f, 0.3f, 0.55f, 0.8f), UIKit.Star);
            for (int i = 0; i < GameSession.Stars; i++)
            {
                yield return new WaitForSeconds(0.4f);
                var medal = i == 0 ? Vfx.Bronze : i == 1 ? Vfx.Silver : Vfx.Gold;
                UIKit.Image(c, -170 + i * 170, 72, 140, 140, medal, UIKit.Star);
                Vfx.I.StarBurst(new Vector2(-1.7f + i * 1.7f, 0.72f), medal, i);
                AudioManager.I.Play(Sfx.Star, 1f + 0.2f * i);
            }
        }
    }
}
