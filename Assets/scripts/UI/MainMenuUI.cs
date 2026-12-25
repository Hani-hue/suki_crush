using UnityEngine;

namespace SukiCrush
{
    public class MainMenuUI : MonoBehaviour
    {
        void Start()
        {
            UIKit.FitCamera(Camera.main);
            var c = UIKit.Canvas("Menu");
            for (int i = 0; i < 5; i++)
            {
                var chip = UIKit.Image(c, -240 + i * 120, 360, 100, 100, CandyView.Colors[i]);
                UIKit.Label(chip.transform, (i + 1).ToString(), 0, 0, 100, 100, 60, bold: true);
            }
            UIKit.Label(c, "SukiCrush", 0, 210, 1200, 170, 130, bold: true);
            UIKit.Label(c, "Match candy, kalahkan Raja Firngawi", 0, 100, 1000, 50, 30, UIKit.Gold);
            UIKit.Button(c, "Main", 0, -30, 420, 110, () => GameSession.Go(Scenes.Levels), size: 46);
            UIKit.VolumeSlider(c, 0, -200, 420);
#if !UNITY_WEBGL
            UIKit.Button(c, "Keluar", 0, -310, 260, 70, Application.Quit, UIKit.Secondary);
#endif
            AudioManager.I.PlayBgm("bgm_menu");
        }
    }
}
