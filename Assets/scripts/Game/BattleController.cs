using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SukiCrush
{
    /// <summary>Menghubungkan input, model pertarungan, dan tampilan di scene Gameplay.</summary>
    public class BattleController : MonoBehaviour
    {
        [SerializeField] BoardView board;
        [SerializeField] float hintDelay = 7f;

        public BattleModel Battle { get; private set; }
        public bool Busy { get; private set; } = true;
        public BoardView Board => board;

        BattleHUD hud;
        Camera cam;
        readonly List<EnemyView> enemyViews = new();
        CandyView selected, pressed;
        Vector2 pressPos;
        float idle;
        Cell? hintA, hintB;

        public void SetBoard(BoardView b) => board = b;

        IEnumerator Start()
        {
            cam = Camera.main;
            UIKit.FitCamera(cam);
            Battle = new BattleModel(GameSession.Mode, GameSession.Level,
                KitabManager.GetEffect(GameSession.KitabChoice), KitabManager.GetRevive(), new System.Random());
            board.Init(Battle);
            hud = gameObject.AddComponent<BattleHUD>();
            hud.Init(Battle, UseKitab);
            SpawnEnemies();
            RefreshUI();
            AudioManager.I.PlayBgm("bgm_gameplay");

            yield return hud.Banner("ROUND 1", Color.white);
            if (GameSession.Mode == GameMode.Easy && SaveManager.Stars(GameMode.Easy, GameSession.Level) == 0)
                hud.ShowTutorial(GameSession.Level);
            Busy = false;
            RefreshUI();
        }

        void SpawnEnemies()
        {
            foreach (var v in enemyViews) Destroy(v.gameObject);
            enemyViews.Clear();
            foreach (var e in Battle.Enemies) enemyViews.Add(EnemyView.Create(e, hud.Canvas));
        }

        void RefreshUI()
        {
            hud.Refresh(!Busy);
            foreach (var v in enemyViews) v.Refresh(v.Model == Battle.Target);
        }

        EnemyView ViewOf(Enemy e) => enemyViews.Find(v => v.Model == e);

        // ---------- Input ----------
        void Update()
        {
            UIKit.FitCamera(cam);
            if (Busy || hud.Blocked || Time.timeScale == 0f) { pressed = null; return; }

            idle += Time.deltaTime;
            if (idle > hintDelay && hintA == null) ShowHint();

            var pointer = Pointer.current;
            if (pointer == null) return;
            var screen = pointer.position.ReadValue();
            Vector2 world = cam.ScreenToWorldPoint(screen);

            if (pointer.press.wasPressedThisFrame) Press(world);
            else if (pressed != null && pointer.press.isPressed) Drag(world);
            else pressed = null;
        }

        void Press(Vector2 world)
        {
            ClearHint();
            Physics2D.SyncTransforms();
            var hit = Physics2D.OverlapPoint(world);
            if (hit == null) { Select(null); return; }

            if (hit.TryGetComponent<EnemyView>(out var enemy))
            {
                Battle.SetTarget(enemy.Model);
                AudioManager.I.Play(Sfx.Click);
                RefreshUI();
                return;
            }
            if (!hit.TryGetComponent<CandyView>(out var candy)) return;
            AudioManager.I.Play(Sfx.Click);
            if (selected != null && selected != candy && selected.Cell.IsNeighbour(candy.Cell))
            {
                TrySwap(selected.Cell, candy.Cell);
                return;
            }
            Select(selected == candy ? null : candy);
            pressed = candy;
            pressPos = world;
        }

        void Drag(Vector2 world)
        {
            var d = world - pressPos;
            if (d.magnitude < BoardView.CellSize * 0.45f) return;
            var c = pressed.Cell;
            var to = Mathf.Abs(d.x) > Mathf.Abs(d.y)
                ? new Cell(c.X + (int)Mathf.Sign(d.x), c.Y)
                : new Cell(c.X, c.Y + (int)Mathf.Sign(d.y));
            pressed = null;
            if (BoardModel.Inside(to)) TrySwap(c, to);
        }

        void Select(CandyView v)
        {
            if (selected != null) selected.SetSelected(false);
            selected = v;
            if (v != null) v.SetSelected(true);
        }

        void ShowHint()
        {
            if (!Battle.Board.FindMove(out var a, out var b)) return;
            hintA = a; hintB = b;
            board.View(a).SetHint(true);
            board.View(b).SetHint(true);
            AudioManager.I.Play(Sfx.Hint);
        }

        void ClearHint()
        {
            idle = 0;
            if (hintA is Cell a) board.View(a).SetHint(false);
            if (hintB is Cell b) board.View(b).SetHint(false);
            hintA = hintB = null;
        }

        void UseKitab()
        {
            if (Busy || hud.Blocked || !Battle.UseKitab()) return;
            AudioManager.I.Play(Sfx.Special);
            hud.Message(Battle.ActiveKitab.Name + " aktif!");
            RefreshUI();
        }

        public void TrySwap(Cell a, Cell b)
        {
            if (Busy) return;
            ClearHint();
            Select(null);
            pressed = null;
            StartCoroutine(PlayTurn(a, b));
        }

        // ---------- Alur giliran ----------
        IEnumerator PlayTurn(Cell a, Cell b)
        {
            Busy = true;
            RefreshUI();
            if (!Battle.Board.CanDrag(a) || !Battle.Board.CanDrag(b))
            {
                AudioManager.I.Play(Sfx.Invalid);
                hud.Message("Candy terkunci!");
                Finish();
                yield break;
            }

            bool valid = Battle.Board.IsValidSwap(a, b);
            AudioManager.I.Play(Sfx.Swap);
            yield return board.AnimateSwap(a, b);
            if (!valid)
            {
                AudioManager.I.Play(Sfx.Invalid);
                yield return board.AnimateSwap(a, b);
                Finish();
                yield break;
            }

            Battle.Board.Swap(a, b);
            int chain = 0;
            for (var step = Battle.Board.Resolve(a, b); step != null; step = Battle.Board.Resolve())
            {
                chain++;
                AudioManager.I.Play(Sfx.Match, 1f + 0.12f * (chain - 1));
                if (step.Exploded.Count > 0) AudioManager.I.Play(Sfx.Explode);
                if (step.Created.Count > 0) AudioManager.I.Play(Sfx.Special);
                if (chain > 1) hud.Message($"Combo x{chain}!");
                foreach (var ev in Battle.ApplyEffects(step)) Show(ev);
                RefreshUI();
                yield return board.AnimateRemove(step);
                yield return board.AnimateFall(Battle.Board.Refill(Battle.Context(chain)));
                if (Battle.PayOwedMutations()) board.RefreshAll();
            }

            foreach (var ev in Battle.EndTurn())
            {
                Show(ev);
                RefreshUI();
                yield return new WaitForSeconds(0.45f);
            }

            if (Battle.PlayerDead) { yield return EndStage(false); yield break; }
            if (Battle.StageCleared) { yield return EndStage(true); yield break; }
            if (Battle.RoundCleared)
            {
                yield return new WaitForSeconds(0.4f);
                Battle.NextRound();
                SpawnEnemies();
                RefreshUI();
                bool boss = Battle.Enemies.Any(e => e.IsBoss);
                yield return hud.Banner(boss ? "FINAL BOSS!" : "ROUND " + Battle.Round, boss ? UIKit.Primary : Color.white);
            }

            if (Battle.Board.ShuffleIfStuck()) hud.Message("Tidak ada langkah, papan diacak!");
            board.RefreshAll();
            Finish();
        }

        void Finish()
        {
            Busy = false;
            idle = 0;
            RefreshUI();
        }

        void Show(BattleEvent ev)
        {
            hud.Message(ev.Text);
            switch (ev.Type)
            {
                case BattleEventType.EnemyHit:
                {
                    var v = ViewOf(ev.Enemy);
                    AudioManager.I.Play(Sfx.Hit);
                    hud.Float("-" + ev.Amount, v.transform.position, UIKit.Gold);
                    StartCoroutine(v.Shake());
                    break;
                }
                case BattleEventType.EnemyDied:
                    AudioManager.I.Play(Sfx.Explode);
                    StartCoroutine(ViewOf(ev.Enemy).Die());
                    break;
                case BattleEventType.EnemyAttack:
                    AudioManager.I.Play(Sfx.Hit, 0.7f);
                    StartCoroutine(ViewOf(ev.Enemy).Lunge());
                    hud.Float("-" + ev.Amount, BattleHUD.PlayerPoint, UIKit.Primary);
                    break;
                case BattleEventType.PlayerHeal:
                    AudioManager.I.Play(Sfx.Heal);
                    hud.Float("+" + ev.Amount, BattleHUD.PlayerPoint, UIKit.Green);
                    break;
                case BattleEventType.PlayerShield:
                    AudioManager.I.Play(Sfx.Shield);
                    hud.Float("+" + ev.Amount + " shield", BattleHUD.PlayerPoint + Vector3.left * 2.2f, UIKit.Blue);
                    break;
                case BattleEventType.PlayerRevive:
                    AudioManager.I.Play(Sfx.Win);
                    break;
                case BattleEventType.Summoned:
                {
                    // Minion baru memakai slot musuh yang sudah kalah.
                    int i = Battle.Enemies.IndexOf(ev.Enemy);
                    Destroy(enemyViews[i].gameObject);
                    enemyViews[i] = EnemyView.Create(ev.Enemy, hud.Canvas);
                    break;
                }
                case BattleEventType.BoardChanged:
                case BattleEventType.Sealed:
                case BattleEventType.Phase2:
                    AudioManager.I.Play(Sfx.Invalid);
                    if (ev.Type != BattleEventType.Phase2) board.RefreshAll();
                    break;
            }
        }

        IEnumerator EndStage(bool won)
        {
            AudioManager.I.StopBgm();
            AudioManager.I.Play(won ? Sfx.Win : Sfx.Lose);
            GameSession.Won = won;
            GameSession.HpLeft = Battle.PlayerHp;
            GameSession.Stars = won ? GameBalance.Stars(Battle.PlayerHp, Battle.PlayerMaxHp) : 0;
            GameSession.KitabUpgraded = won && SaveManager.CompleteLevel(Battle.Mode, Battle.Level, GameSession.Stars);
            yield return hud.Banner(won ? "STAGE CLEAR!" : "KALAH...", won ? UIKit.Gold : UIKit.Primary);
            GameSession.Go(Scenes.Result);
        }
    }
}
