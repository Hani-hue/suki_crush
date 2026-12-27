using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SukiCrush
{
    /// <summary>HP pemain, slot kitab, info round, pesan, dan pause.</summary>
    public class BattleHUD : MonoBehaviour
    {
        public RectTransform Canvas { get; private set; }
        BattleModel battle;
        Bar hp;
        Text shield, buff, seal, message, title, kitabInfo;
        Image sealIcon;
        Button kitabButton;
        GameObject overlay;
        Coroutine messageRoutine;

        public bool Blocked => overlay != null;

        public void Init(BattleModel model, Action onKitab)
        {
            battle = model;
            Canvas = UIKit.Canvas("HUD");
            UIKit.Panel(Canvas, -430, 440, 720, 84, thickness: 0.6f);
            title = UIKit.Title(Canvas, "", -430, 441, 690, 56, 32);
            UIKit.HexButton(Canvas, "Pause", 735, 433, 108, ShowPause);
            UIKit.Label(Canvas, "Tukar 2 candy berdekatan. Klik musuh untuk pilih target.", 290, 435, 700, 50, 23,
                new Color(1, 1, 1, 0.85f));

            message = UIKit.Title(Canvas, "", -430, -82, 720, 60, 28, UIKit.Gold);

            var p = UIKit.Panel(Canvas, -430, -305, 730, 354, thickness: 0.8f).transform;
            UIKit.Icon(p, "Heart", -318, 130, 46, UIKit.Primary);
            hp = new Bar(p, 30, 130, 620, 46, UIKit.Green, 26);
            UIKit.Icon(p, "Shield", -318, 78, 36, UIKit.Blue);
            shield = UIKit.Label(p, "", -250, 78, 80, 40, 24, align: TextAnchor.MiddleLeft, bold: true);
            UIKit.Icon(p, "Up", -190, 78, 34, UIKit.Gold);
            buff = UIKit.Label(p, "", -65, 78, 200, 40, 24, align: TextAnchor.MiddleLeft, bold: true);
            sealIcon = UIKit.Icon(p, "Lock", 72, 78, 34, UIKit.Primary);
            seal = UIKit.Label(p, "", 214, 78, 240, 40, 22, align: TextAnchor.MiddleLeft, bold: true);

            string[] roles = { "Serang 30", "Shield 25", "Heal 20", "Buff +25%", "Serang 50" };
            for (int i = 0; i < 5; i++)
            {
                float x = -272 + i * 136;
                var chip = UIKit.Image(p, x, 20, 66, 66, CandyView.Colors[i], UIKit.Kit("Tile"));
                var icon = CandyView.Icon((CandyType)i);
                if (icon != null) UIKit.Image(chip.transform, 0, 0, 52, 52, Color.white, icon);
                else UIKit.Label(chip.transform, (i + 1).ToString(), 0, 0, 60, 60, 28, bold: true);
                UIKit.Label(p, GameBalance.CandyName((CandyType)i) + "\n" + roles[i], x, -46, 134, 62, 17);
            }

            kitabButton = UIKit.Button(p, "Pakai Kitab", -195, -118, 270, 74, onKitab, Skin.Gold, 25);
            UIKit.Image(kitabButton.transform, -100, 0, 56, 56, Color.white, UIKit.Kit("Kitab"));
            ((RectTransform)kitabButton.transform.GetChild(0)).anchoredPosition = new Vector2(24, 0);
            kitabInfo = UIKit.Label(p, "", 145, -118, 370, 74, 21, align: TextAnchor.MiddleLeft);
            Refresh(false);
        }

        public void Refresh(bool canAct)
        {
            title.text = $"{battle.Mode}  Level {battle.Level}   Round {battle.Round}/{GameBalance.RoundCount}";
            hp.Set(battle.PlayerHp, battle.PlayerMaxHp);
            shield.text = battle.PlayerShield.ToString();
            buff.text = $"Serangan +{battle.AttackBuff * 100:0}%";
            sealIcon.enabled = battle.SealedType != null;
            seal.text = battle.SealedType is CandyType t ? $"{GameBalance.CandyName(t)} ({battle.SealTurnsLeft})" : "";

            kitabButton.interactable = canAct && battle.EquippedKitab != null;
            kitabInfo.text = battle.ActiveKitab != null ? $"AKTIF: {battle.ActiveKitab.Name}\nSisa {battle.KitabTurnsLeft} giliran"
                : battle.EquippedKitab != null ? $"{battle.EquippedKitab.Name}\nSekali per stage"
                : !GameBalance.KitabUnlocked(battle.Mode, battle.Level) ? "Slot kitab terbuka di level 2"
                : "Tidak ada kitab";
        }

        public void Message(string text, float time = 1.8f)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(Run());
            IEnumerator Run()
            {
                message.text = text;
                yield return new WaitForSeconds(time);
                message.text = "";
            }
        }

        public void Float(string text, Vector3 world, Color color)
        {
            StartCoroutine(Run());
            IEnumerator Run()
            {
                var l = UIKit.Label(Canvas, text, world.x * 100, world.y * 100, 300, 60, 42, color, bold: true);
                l.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);
                for (float t = 0; t < 0.8f; t += Time.deltaTime)
                {
                    l.rectTransform.anchoredPosition += Vector2.up * (90 * Time.deltaTime);
                    l.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(2f - t / 0.4f));
                    yield return null;
                }
                Destroy(l.gameObject);
            }
        }

        // Titik efek dalam unit dunia, mengikuti posisi panel di Init.
        public static readonly Vector3 PlayerPoint = new Vector3(-4.3f, -1.5f, 0);
        public static readonly Vector2 PanelCenter = new Vector2(-4.3f, -3.05f), PanelSize = new Vector2(7.6f, 3.9f);
        public static readonly Vector2 HpPoint = new Vector2(-4f, -1.75f), MessagePoint = new Vector2(-4.3f, -0.78f);

        void CloseOverlay()
        {
            Time.timeScale = 1f;
            Destroy(overlay);
            overlay = null;
        }

        void ShowPause()
        {
            if (Blocked) return;
            Time.timeScale = 0f;
            AudioManager.I.Play(Sfx.Pause);
            var o = UIKit.Overlay(Canvas);
            overlay = o.gameObject;
            UIKit.Panel(o, 0, -10, 600, 620);
            UIKit.Panel(o, 0, 290, 420, 112, thickness: 0.8f);
            UIKit.Title(o, "PAUSE", 0, 292, 400, 80, 54);
            UIKit.HexButton(o, "Close", 290, 280, 96, CloseOverlay);
            UIKit.VolumeSlider(o, 34, 165, 360);
            UIKit.Button(o, "Lanjut", 0, 45, 420, 96, CloseOverlay, Skin.Gold, 34, "Play");
            UIKit.Button(o, "Ulangi level", 0, -75, 420, 96, () => GameSession.Go(Scenes.Game), Skin.White, 34, "Retry");
            UIKit.Button(o, "Pilih level", 0, -195, 420, 96, () => GameSession.Go(Scenes.Levels), Skin.White, 34, "List");
        }

        public void ShowTutorial(int level)
        {
            string text = level switch
            {
                1 => "Geser candy ke sebelahnya, atau klik dua candy yang berdekatan. Samakan 3 candy untuk memicu efeknya.\n\n" +
                     "Halah Nyocot dan Sahabat Selamanya menyerang, Pake Nanya memberi shield, Ambacong memulihkan HP, Miaw Rusdi memperkuat serangan berikutnya.\n\n" +
                     "Angka di pojok musuh adalah sisa giliran sebelum dia menyerang. Match 4 membuat Striped, match 5 membuat Color Bomb.",
                2 => "Slot Kitab Rongawi terbuka! Tekan \"Pakai Kitab\" di waktu yang tepat. Hanya bisa dipakai sekali per stage dan tidak memakan giliran.",
                3 => "Mutasi candy aktif! Bingkai perak x1.5, emas x2, diamond x3. Dua mutasi yang sama dalam satu match naik satu tingkat.",
                4 => "Special Bomb aktif! Match berbentuk L atau T membuat Bomb yang meledakkan area 3x3.",
                _ => "FINAL BOSS menunggu di round 3. Candy sampah (X) pecah lewat ledakan atau match di sebelahnya. Di fase 2 dia menyiapkan Pukulan Penghancur 150 damage. Kumpulkan shield dari Pake Nanya!"
            };
            var o = UIKit.Overlay(Canvas);
            overlay = o.gameObject;
            UIKit.Panel(o, 0, 0, 940, 560);
            UIKit.Panel(o, 0, 262, 400, 110, thickness: 0.8f);
            UIKit.Title(o, "LEVEL " + level, 0, 264, 380, 80, 50, UIKit.Gold);
            UIKit.Label(o, text, 0, 25, 780, 260, 27);
            UIKit.Button(o, "MULAI", 0, -265, 340, 110, CloseOverlay, Skin.White, 42, "Play");
        }

        public IEnumerator Banner(string text, Color color)
        {
            var o = UIKit.Overlay(Canvas, 0.45f);
            UIKit.Panel(o, 0, 0, 1100, 230);
            UIKit.Title(o, text, 0, 4, 1050, 160, 92, color);
            yield return new WaitForSeconds(1.3f);
            Destroy(o.gameObject);
        }
    }
}
