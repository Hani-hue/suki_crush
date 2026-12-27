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
        int flying;   // efek yang belum mengenai target; giliran menunggu sampai 0
        readonly Dictionary<CandyType, Vector3> sources = new();   // asal proyektil pada langkah ini
        const float Travel = 0.34f;

        public void SetBoard(BoardView b) => board = b;

        IEnumerator Start()
        {
            cam = Camera.main;
            UIKit.FitCamera(cam);
            UIKit.Background();
            Battle = new BattleModel(GameSession.Mode, GameSession.Level,
                KitabManager.GetEffect(GameSession.KitabChoice), KitabManager.GetRevive(), new System.Random());
            board.Init(Battle);
            hud = gameObject.AddComponent<BattleHUD>();
            hud.Init(Battle, UseKitab);
            _ = Vfx.I;   // siapkan efek sekarang supaya tidak tersendat di giliran pertama
            SpawnEnemies();
            RefreshUI();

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
            Vfx.I.Summon(BattleHUD.PanelCenter, Vfx.Gold, 1.3f);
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
                if (step.Exploded.Contains(SpecialType.Striped)) AudioManager.I.Play(Sfx.Striped);
                if (step.Exploded.Any(s => s != SpecialType.Striped)) AudioManager.I.Play(Sfx.Explode);
                if (step.Created.Count > 0) AudioManager.I.Play(Sfx.Special);
                if (chain > 1)
                {
                    hud.Message($"Combo x{chain}!");
                    Vfx.I.Combo(BattleHUD.MessagePoint, chain);
                }
                bool buffed = Battle.AttackBuff > 0f;
                BoardEffects(step);
                foreach (var ev in Battle.ApplyEffects(step)) Show(ev, buffed);
                yield return board.AnimateRemove(step);
                foreach (var c in step.Created)
                {
                    var born = board.View(c).Shown;
                    Vfx.I.SpecialBorn(board.WorldPos(c), Vfx.ColorOf(born.Type));
                    if (born.Mutation != MutationType.Normal) Vfx.I.MetalBurst(board.WorldPos(c), born.Mutation);
                }
                yield return board.AnimateFall(Battle.Board.Refill(Battle.Context(chain)));
                while (flying > 0) yield return null;
                RefreshUI();
                if (Battle.PayOwedMutations()) board.RefreshAll();
            }

            sources.Clear();
            foreach (var ev in Battle.EndTurn())
            {
                Show(ev);
                while (flying > 0) yield return null;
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

        // ---------- Efek ----------
        /// <summary>Jalankan aksi saat efeknya selesai terbang, dan tahan giliran sampai itu terjadi.</summary>
        void After(IEnumerator fx, System.Action done)
        {
            flying++;
            StartCoroutine(Run());
            IEnumerator Run()
            {
                yield return fx;
                done();
                RefreshUI();
                flying--;
            }
        }

        static IEnumerator Wait(float time) { yield return new WaitForSeconds(time); }

        IEnumerator ShakeCamera(float power)
        {
            var home = new Vector3(0, 0, -10);
            for (float t = 0; t < 0.25f; t += Time.deltaTime)
            {
                cam.transform.position = home + (Vector3)(Random.insideUnitCircle * (power * (1f - t / 0.25f)));
                yield return null;
            }
            cam.transform.position = home;
        }

        /// <summary>Efek pecah di papan, sekaligus mencatat titik asal proyektil tiap jenis candy.</summary>
        void BoardEffects(ResolveStep step)
        {
            sources.Clear();
            var count = new Dictionary<CandyType, int>();
            var cells = step.Removed.Select(c => (Vector2)board.WorldPos(c)).ToList();
            foreach (var c in step.Removed)
            {
                var candy = board.View(c).Shown;
                Vector2 pos = board.WorldPos(c);
                var color = candy.Trash ? Color.gray : Vfx.ColorOf(candy.Type);
                Vfx.I.Pop(pos, color, candy.Mutation);
                if (candy.Special == SpecialType.Striped)
                    Vfx.I.RowBlast(pos, board.WorldPos(new Cell(0, 0)).x - 0.6f, board.WorldPos(new Cell(BoardModel.N - 1, 0)).x + 0.6f, color);
                else if (candy.Special == SpecialType.Bomb) { Vfx.I.BombBlast(pos); StartCoroutine(ShakeCamera(0.15f)); }
                else if (candy.Special == SpecialType.ColorBomb) { Vfx.I.ColorBlast(pos, cells); StartCoroutine(ShakeCamera(0.12f)); }
                if (!candy.CanMatch) continue;
                count.TryGetValue(candy.Type, out int n);
                sources.TryGetValue(candy.Type, out var sum);
                count[candy.Type] = n + 1;
                sources[candy.Type] = sum + (Vector3)pos;
            }
            foreach (var pair in count) sources[pair.Key] /= pair.Value;
        }

        /// <summary>Bola cahaya dari candy ke panel pemain. Tanpa asal (misalnya efek kitab), langsung berlaku.</summary>
        void ToPlayer(CandyType type, Vector2 target, System.Action done)
        {
            After(sources.TryGetValue(type, out var from)
                ? Vfx.I.Projectile(from, target, Vfx.ColorOf(type), Vfx.Shot.Orb, Travel, 1f, 1.5f) : Wait(0f), done);
        }

        void Show(BattleEvent ev, bool buffed = false)
        {
            switch (ev.Type)
            {
                case BattleEventType.EnemyHit:
                {
                    var v = ViewOf(ev.Enemy);
                    Vector2 target = v.transform.position;
                    float scale = Mathf.Clamp(0.8f + ev.Amount / 150f, 0.9f, 1.6f) * (buffed ? 1.15f : 1f);
                    var hit = Vfx.ColorOf(CandyType.HalahNyocot);
                    foreach (var type in new[] { CandyType.HalahNyocot, CandyType.SahabatSelamanya })
                    {
                        if (Battle.SealedType == type || !sources.TryGetValue(type, out var from)) continue;
                        hit = Vfx.ColorOf(type);
                        bool crystal = type == CandyType.SahabatSelamanya;
                        After(Vfx.I.Projectile(from, target, hit, crystal ? Vfx.Shot.Crystal : Vfx.Shot.Comet,
                            Travel, scale, crystal ? -1.2f : 1.2f), () => { });
                    }
                    After(Wait(Travel), () =>
                    {
                        AudioManager.I.Play(Sfx.Hit);
                        hud.Float("-" + ev.Amount, target, UIKit.Gold);
                        Vfx.I.Impact(target, buffed ? Vfx.Gold : hit, scale);
                        StartCoroutine(v.Shake());
                    });
                    break;
                }
                case BattleEventType.EnemyDied:
                {
                    var v = ViewOf(ev.Enemy);
                    After(Wait(Travel + 0.08f), () =>
                    {
                        hud.Message(ev.Text);
                        AudioManager.I.Play(Sfx.Explode);
                        Vfx.I.EnemyDeath(v.transform.position, ev.Enemy.Kind != EnemyKind.Minion);
                        StartCoroutine(ShakeCamera(ev.Enemy.IsBoss ? 0.25f : 0.1f));
                        StartCoroutine(v.Die());
                    });
                    return;
                }
                case BattleEventType.EnemyAttack:
                {
                    var v = ViewOf(ev.Enemy);
                    bool heavy = ev.Enemy.IsBoss;
                    StartCoroutine(v.Lunge());
                    After(Vfx.I.Projectile(v.transform.position, BattleHUD.HpPoint, new Color32(255, 50, 70, 255), Vfx.Shot.Dark, 0.3f, heavy ? 1.5f : 1f, 0.6f), () =>
                    {
                        AudioManager.I.Play(ev.Blocked ? Sfx.Block : Sfx.EnemyAttack);
                        if (ev.Blocked) Vfx.I.Shield(BattleHUD.PanelCenter, BattleHUD.PanelSize, UIKit.Blue, true);
                        else
                        {
                            Vfx.I.PlayerHit(BattleHUD.HpPoint, heavy);
                            StartCoroutine(ShakeCamera(heavy ? 0.22f : 0.1f));
                        }
                        hud.Float("-" + ev.Amount, BattleHUD.PlayerPoint, UIKit.Primary);
                    });
                    break;
                }
                case BattleEventType.PlayerHeal:
                    ToPlayer(CandyType.Ambacong, BattleHUD.HpPoint, () =>
                    {
                        AudioManager.I.Play(Sfx.Heal);
                        Vfx.I.Heal(BattleHUD.HpPoint, 5.4f, UIKit.Green);
                        hud.Float("+" + ev.Amount, BattleHUD.PlayerPoint, UIKit.Green);
                    });
                    break;
                case BattleEventType.PlayerShield:
                    ToPlayer(CandyType.PakeNanya, BattleHUD.PanelCenter, () =>
                    {
                        AudioManager.I.Play(Sfx.Shield);
                        Vfx.I.Shield(BattleHUD.PanelCenter, BattleHUD.PanelSize, UIKit.Blue, false);
                        hud.Float("+" + ev.Amount + " shield", BattleHUD.PlayerPoint + Vector3.left * 2.2f, UIKit.Blue);
                    });
                    break;
                case BattleEventType.PlayerBuff:
                    ToPlayer(CandyType.MiawRusdi, BattleHUD.PanelCenter, () => Vfx.I.Buff(BattleHUD.PanelCenter, 6.5f, Vfx.Gold));
                    break;
                case BattleEventType.PlayerRevive:
                    AudioManager.I.Play(Sfx.Win);
                    Vfx.I.Summon(BattleHUD.PanelCenter, Vfx.Gold, 1.6f);
                    break;
                case BattleEventType.EnemySkill:
                    if (ev.Enemy.Variant == EliteVariant.Healer)
                    {
                        AudioManager.I.Play(Sfx.Heal);
                        foreach (var v in enemyViews.Where(v => v.Model.Alive)) Vfx.I.Heal(v.transform.position, 1.8f, UIKit.Green);
                    }
                    else
                    {
                        AudioManager.I.Play(Sfx.Shield);
                        Vfx.I.Shield(ViewOf(ev.Enemy).transform.position, Vector2.one * 3f, UIKit.Blue, false);
                    }
                    break;
                case BattleEventType.Summoned:
                {
                    // Minion baru memakai slot musuh yang sudah kalah.
                    int i = Battle.Enemies.IndexOf(ev.Enemy);
                    Destroy(enemyViews[i].gameObject);
                    enemyViews[i] = EnemyView.Create(ev.Enemy, hud.Canvas);
                    Vfx.I.Summon(enemyViews[i].transform.position, new Color32(190, 80, 255, 255), 1f);
                    break;
                }
                case BattleEventType.BoardChanged:
                case BattleEventType.Sealed:
                {
                    AudioManager.I.Play(Sfx.Invalid);
                    board.RefreshAll();
                    var purple = new Color32(190, 80, 255, 255);
                    foreach (var c in BoardModel.AllCells())
                    {
                        var candy = Battle.Board[c];
                        if (ev.Type == BattleEventType.Sealed) { if (!candy.Trash && candy.Type == Battle.SealedType) Vfx.I.SealCell(board.WorldPos(c), purple); }
                        else if (candy.Trash || candy.LockedTurns > 0) Vfx.I.CurseCell(ViewOf(ev.Enemy).transform.position, board.WorldPos(c), purple);
                    }
                    break;
                }
                case BattleEventType.Phase2:
                {
                    var v = ViewOf(ev.Enemy);
                    After(Wait(Travel + 0.15f), () =>
                    {
                        hud.Message(ev.Text);
                        AudioManager.I.Play(Sfx.Warning);
                        Vfx.I.Rage(v.transform.position);
                        StartCoroutine(ShakeCamera(0.25f));
                    });
                    return;
                }
            }
            hud.Message(ev.Text);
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
