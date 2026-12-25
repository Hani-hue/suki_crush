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
        Text status, message, title, kitabInfo;
        Button kitabButton;
        GameObject overlay;
        Coroutine messageRoutine;

        public bool Blocked => overlay != null;

        public void Init(BattleModel model, Action onKitab)
        {
            battle = model;
            Canvas = UIKit.Canvas("HUD");
            title = UIKit.Label(Canvas, "", -430, 440, 700, 50, 32, bold: true);
            UIKit.Button(Canvas, "Pause", 710, 435, 150, 60, ShowPause, UIKit.Secondary, 24);
            UIKit.Label(Canvas, "Tukar 2 candy berdekatan. Klik musuh untuk pilih target.", 270, 435, 660, 50, 21,
                new Color(1, 1, 1, 0.7f));

            message = UIKit.Label(Canvas, "", -430, -78, 720, 60, 26, UIKit.Gold, bold: true);

            var p = UIKit.Image(Canvas, -430, -305, 720, 350, UIKit.Panel).transform;
            UIKit.Label(p, "HP KAMU", -235, 135, 200, 36, 24, align: TextAnchor.MiddleLeft, bold: true);
            hp = new Bar(p, 65, 135, 540, 42, UIKit.Green, 24);
            status = UIKit.Label(p, "", 0, 82, 670, 40, 22, align: TextAnchor.MiddleLeft);

            string[] roles = { "Serang 30", "Shield 25", "Heal 20", "Buff +25%", "Serang 50" };
            for (int i = 0; i < 5; i++)
            {
                float x = -272 + i * 136;
                var chip = UIKit.Image(p, x, 20, 48, 48, CandyView.Colors[i]);
                UIKit.Label(chip.transform, (i + 1).ToString(), 0, 0, 48, 48, 28, bold: true);
                UIKit.Label(p, GameBalance.CandyName((CandyType)i) + "\n" + roles[i], x, -38, 134, 62, 17);
            }

            kitabButton = UIKit.Button(p, "Pakai Kitab", -215, -125, 240, 66, onKitab, UIKit.Primary, 24);
            kitabInfo = UIKit.Label(p, "", 130, -125, 410, 70, 20, align: TextAnchor.MiddleLeft);
            Refresh(false);
        }

        public void Refresh(bool canAct)
        {
            title.text = $"{battle.Mode}  Level {battle.Level}   Round {battle.Round}/{GameBalance.RoundCount}";
            hp.Set(battle.PlayerHp, battle.PlayerMaxHp);
            string s = $"Shield: {battle.PlayerShield}     Buff serangan: +{battle.AttackBuff * 100:0}%";
            if (battle.SealedType is CandyType t) s += $"     Segel: {(int)t + 1} ({battle.SealTurnsLeft})";
            status.text = s;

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

        public static readonly Vector3 PlayerPoint = new Vector3(-4.3f, -1.5f, 0);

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
            var o = UIKit.Overlay(Canvas);
            overlay = o.gameObject;
            UIKit.Image(o, 0, 0, 520, 560, UIKit.Panel);
            UIKit.Label(o, "PAUSE", 0, 210, 400, 70, 48, bold: true);
            UIKit.VolumeSlider(o, 0, 90, 380);
            UIKit.Button(o, "Lanjut", 0, 0, 360, 76, CloseOverlay);
            UIKit.Button(o, "Ulangi level", 0, -95, 360, 76, () => GameSession.Go(Scenes.Game), UIKit.Secondary);
            UIKit.Button(o, "Pilih level", 0, -190, 360, 76, () => GameSession.Go(Scenes.Levels), UIKit.Secondary);
        }

        public void ShowTutorial(int level)
        {
            string text = level switch
            {
                1 => "Geser candy ke sebelahnya, atau klik dua candy yang berdekatan. Samakan 3 angka untuk memicu efeknya.\n\n" +
                     "1 dan 5 menyerang, 2 memberi shield, 3 memulihkan HP, 4 memperkuat serangan berikutnya.\n\n" +
                     "Angka di pojok musuh adalah sisa giliran sebelum dia menyerang. Match 4 membuat Striped, match 5 membuat Color Bomb.",
                2 => "Slot Kitab Rongawi terbuka! Tekan \"Pakai Kitab\" di waktu yang tepat. Hanya bisa dipakai sekali per stage dan tidak memakan giliran.",
                3 => "Mutasi candy aktif! Bingkai perak x1.5, emas x2, diamond x3. Dua mutasi yang sama dalam satu match naik satu tingkat.",
                4 => "Special Bomb aktif! Match berbentuk L atau T membuat Bomb yang meledakkan area 3x3.",
                _ => "FINAL BOSS menunggu di round 3. Candy sampah (X) pecah lewat ledakan atau match di sebelahnya. Di fase 2 dia menyiapkan Pukulan Penghancur 150 damage. Kumpulkan shield dari candy 2!"
            };
            var o = UIKit.Overlay(Canvas);
            overlay = o.gameObject;
            UIKit.Image(o, 0, 0, 900, 540, UIKit.Panel);
            UIKit.Label(o, "Level " + level, 0, 200, 800, 70, 44, UIKit.Gold, bold: true);
            UIKit.Label(o, text, 0, 25, 780, 260, 27);
            UIKit.Button(o, "Mulai", 0, -190, 300, 80, CloseOverlay);
        }

        public IEnumerator Banner(string text, Color color)
        {
            var o = UIKit.Overlay(Canvas, 0.45f);
            UIKit.Label(o, text, 0, 0, 1500, 160, 92, color, bold: true);
            yield return new WaitForSeconds(1.3f);
            Destroy(o.gameObject);
        }
    }
}
