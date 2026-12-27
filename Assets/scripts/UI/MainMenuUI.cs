using UnityEngine;

namespace SukiCrush
{
    public class MainMenuUI : MonoBehaviour
    {
        void Start()
        {
            UIKit.FitCamera(Camera.main);
            UIKit.Background();
            var c = UIKit.Canvas("Menu");

            for (int i = 0; i < 5; i++)
            {
                var hex = UIKit.Hex(c, -300 + i * 150, i % 2 == 0 ? 375 : 335, 160, Skin.Navy);
                UIKit.Image(hex.transform, 0, 0, 92, 92, Color.white, CandyView.Icon((CandyType)i));
            }

            UIKit.Panel(c, 0, 125, 1060, 250);
            UIKit.Title(c, "SukiCrush", 0, 152, 1000, 150, 128);
            UIKit.Label(c, "Match candy, kalahkan Raja Firngawi", 0, 52, 900, 44, 30, UIKit.Gold, bold: true);

            UIKit.Button(c, "MAIN", 0, -100, 440, 140, () => GameSession.Go(Scenes.Levels), Skin.White, 58, "Play");
            UIKit.VolumeSlider(c, 0, -260, 440);
#if !UNITY_WEBGL
            UIKit.Button(c, "Keluar", 0, -385, 280, 84, Application.Quit, Skin.Navy, 30, "Exit");
#endif
        }
    }
}
