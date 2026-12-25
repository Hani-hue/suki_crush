using System.Collections;
using UnityEngine;

namespace SukiCrush
{
    public class ResultUI : MonoBehaviour
    {
        IEnumerator Start()
        {
            UIKit.FitCamera(Camera.main);
            var c = UIKit.Canvas("Hasil");
            bool won = GameSession.Won;
            UIKit.Label(c, won ? "STAGE CLEAR!" : "KALAH", 0, 330, 1200, 130, 96, won ? UIKit.Gold : UIKit.Primary, bold: true);
            UIKit.Label(c, $"{GameSession.Mode}  Level {GameSession.Level}   Sisa HP {GameSession.HpLeft}/{GameBalance.PlayerHp}",
                0, 220, 1000, 50, 32);
            if (GameSession.KitabUpgraded)
                UIKit.Label(c, $"Dapat Kitab Rongawi Chapter {GameSession.Level} +{(int)GameSession.Mode}!", 0, -70, 1000, 50, 32, UIKit.Green, bold: true);

            if (won && GameSession.Level < GameBalance.LevelCount)
                UIKit.Button(c, "Level berikutnya", 0, -170, 420, 86, () => { GameSession.Level++; GameSession.Go(Scenes.Game); });
            else
                UIKit.Button(c, "Main lagi", 0, -170, 420, 86, () => GameSession.Go(Scenes.Game));
            UIKit.Button(c, "Pilih level", 0, -280, 420, 86, () => GameSession.Go(Scenes.Levels), UIKit.Secondary);

            for (int i = 0; i < 3; i++)
                UIKit.Image(c, -170 + i * 170, 80, 150, 150, new Color(0, 0, 0, 0.35f), UIKit.Star);
            for (int i = 0; i < GameSession.Stars; i++)
            {
                yield return new WaitForSeconds(0.4f);
                UIKit.Image(c, -170 + i * 170, 80, 150, 150, UIKit.Gold, UIKit.Star);
                AudioManager.I.Play(Sfx.Star, 1f + 0.2f * i);
            }
        }
    }
}
