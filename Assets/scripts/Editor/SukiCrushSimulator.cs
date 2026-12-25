using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SukiCrush.EditorTools
{
    /// <summary>
    /// Memainkan game tanpa tampilan untuk mengecek aturan dan balancing.
    /// Bot melihat hasil langsung tiap swap lalu memilih yang paling berguna (tidak menghitung cascade).
    /// </summary>
    public static class SukiCrushSimulator
    {
        const int Games = 100, TurnLimit = 400;

        [MenuItem("SukiCrush/Tes Aturan")]
        public static void Check()
        {
            void That(bool ok, string what) { if (!ok) throw new Exception("GAGAL: " + what); }

            That(Mathf.Approximately(GameBalance.Mitigate(100, 100), 50), "rumus damage");
            That(GameBalance.Stars(211, 300) == 3 && GameBalance.Stars(210, 300) == 2 && GameBalance.Stars(120, 300) == 1, "bintang");
            var P = MutationType.Perak; var E = MutationType.Emas; var D = MutationType.Diamond;
            That(BoardModel.CombineMutations(new[] { P, P }) == E, "Perak+Perak");
            That(BoardModel.CombineMutations(new[] { E, E }) == D, "Emas+Emas");
            That(BoardModel.CombineMutations(new[] { P, E }) == E, "Perak+Emas");

            var roller = new MutationRoller(new System.Random(1));
            var off = new BattleContext { PlayerHpRatio = 1, Chain = 1 };
            for (int i = 0; i < GameBalance.PityTurns; i++) roller.EndTurn();
            var on = off; on.MutationEnabled = true;
            var full = on; full.MutatedOnBoard = 4;
            That(roller.Roll(off) == MutationType.Normal && roller.Roll(full) == MutationType.Normal, "mutasi mati / papan penuh");
            That(roller.Roll(on) == E, "pity Emas");

            var b1 = new BattleModel(GameMode.Easy, 1, null, null, new System.Random(1));
            That(b1.Enemies.Count == 3 && b1.Enemies.All(e => e.MaxHp == 120 && e.Atk == 15 && e.Def == 0 && e.Countdown == 3), "stat minion L1");
            var h5 = new BattleModel(GameMode.Hard, 5, null, null, new System.Random(1));
            h5.NextRound(); h5.NextRound();
            var boss = h5.Enemies.Single(e => e.IsBoss);
            That(boss.MaxHp == 2000 && boss.Def == 80 && boss.CountdownMax == 1, "stat boss Hard");

            var e5 = new BattleModel(GameMode.Easy, 5, null, null, new System.Random(1));
            That(e5.Enemies.Single(e => e.Kind == EnemyKind.Elite).MaxHp == 640, "elite Easy 5 round 1 tetap");
            e5.NextRound(); e5.NextRound();
            That(e5.Enemies.Single(e => e.IsBoss).MaxHp == 900, "HP boss Easy");
            That(e5.Enemies.Where(e => e.Kind == EnemyKind.Elite).All(e => e.MaxHp == 192 && e.Atk == 17), "elite round boss Easy");

            That(h5.Enemies.Where(e => e.Kind == EnemyKind.Elite).All(e => e.MaxHp == 320 && e.Atk == 11), "elite round boss Hard");
            var m5 = new BattleModel(GameMode.Mid, 5, null, null, new System.Random(1));
            That(m5.Enemies.Single(e => e.Kind == EnemyKind.Elite).MaxHp == 576, "elite Mid 5 round 1");
            m5.NextRound(); m5.NextRound();
            That(m5.Enemies.Single(e => e.IsBoss).MaxHp == 2250, "HP boss Mid");
            That(m5.Enemies.Where(e => e.Kind == EnemyKind.Elite).All(e => e.MaxHp == 768 && e.Atk == 45), "elite round boss Mid");

            // Sampah di sebelah match pecah di semua mode, yang lain tetap utuh.
            foreach (var mode in new[] { GameMode.Easy, GameMode.Mid, GameMode.Hard })
            {
                var t = new BattleModel(mode, 5, null, null, new System.Random(3)).Board;
                t.CurseRandom(12);
                var (p, q) = t.AllMoves().First(m => !t[m.a].Trash && !t[m.b].Trash
                    && t[m.a].Special == SpecialType.None && t[m.b].Special == SpecialType.None);
                t.Swap(p, q);
                var trash = BoardModel.AllCells().Where(c => t[c].Trash).ToList();
                var step = t.Resolve(p, q);
                var match = step.Removed.Except(trash).ToList();
                int expected = trash.Count(c => match.Any(c.IsNeighbour));
                That(step.Removed.Intersect(trash).Count() == expected, "sampah sebelah match " + mode);
                That(expected > 0, "kasus uji sampah harus punya tetangga");
            }

            // Papan selalu sah selama ribuan giliran acak di semua mode.
            var rng = new System.Random(7);
            int turns = 0;
            for (int g = 0; g < 60; g++)
            {
                var b = new BattleModel((GameMode)(g % 3), 1 + g % 5, null, null, new System.Random(g));
                while (!b.PlayerDead && !b.StageCleared && b.TurnCount < 150)
                {
                    var moves = b.Board.AllMoves();
                    var (x, y) = moves[rng.Next(moves.Count)];
                    Turn(b, x, y);
                    turns++;
                    That(BoardModel.AllCells().All(c => b.Board[c] != null), "tidak ada sel kosong");
                    That(b.Board.MutatedCount <= 4 && b.Board.DiamondCount <= 1, "batas mutasi");
                    That(b.Board.AllMoves().Count > 0, "selalu ada langkah");
                }
            }
            Debug.Log($"SukiCrush: semua tes aturan lolos ({turns} giliran acak)");
        }

        static void Turn(BattleModel b, Cell x, Cell y)
        {
            b.Board.Swap(x, y);
            int chain = 0;
            for (var s = b.Board.Resolve(x, y); s != null; s = b.Board.Resolve())
            {
                b.ApplyEffects(s);
                b.Board.Refill(b.Context(++chain));
                b.PayOwedMutations();
            }
            foreach (var _ in b.EndTurn()) { }
            if (!b.PlayerDead && !b.StageCleared && b.RoundCleared) b.NextRound();
            b.Board.ShuffleIfStuck();
        }

        [MenuItem("SukiCrush/Simulasi Balance (lihat Console)")]
        public static void Simulate()
        {
            var sb = new StringBuilder("SIMULASI BALANCE, " + Games + " game per baris\n");
            sb.AppendLine("Mode  Lv  Kitab            Menang  Buntu  Giliran  HP sisa  Round 3");
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
                for (int level = 1; level <= 5; level++)
                {
                    // Kitab yang wajar sudah dimiliki pada titik itu.
                    int t = (int)mode;
                    KitabEffect kitab = null;
                    ReviveEffect revive = null;
                    if (mode == GameMode.Easy)
                    {
                        if (level >= 2) kitab = new KitabEffect { Name = "Chapter 1 +0", DamageBonus = 0.5f, Turns = 5 };
                    }
                    else
                    {
                        t--;   // tingkat terendah masih dari mode sebelumnya
                        kitab = new KitabEffect
                        {
                            Name = "Lengkap +" + t, Turns = 5, DamageBonus = new[] { .5f, .75f }[t], HealPerTurn = new[] { .05f, .07f }[t],
                            DefBonus = new[] { 50, 75 }[t], EnemyDebuff = new[] { .5f, .6f }[t], BossDebuff = new[] { .25f, .3f }[t]
                        };
                        revive = new ReviveEffect
                        {
                            HpPercent = new[] { .5f, .6f }[t],
                            Buff = new KitabEffect { Name = "Revive", DamageBonus = 1, DefBonus = 100, HealPerTurn = .2f, Turns = 5 + t }
                        };
                    }

                    int wins = 0, stuck = 0, r3 = 0;
                    long turns = 0, hp = 0;
                    for (int g = 0; g < Games; g++)
                    {
                        var b = new BattleModel(mode, level, kitab, revive, new System.Random(g * 31 + level));
                        while (!b.PlayerDead && !b.StageCleared && b.TurnCount < TurnLimit)
                        {
                            if (b.Round == 3) b.UseKitab();
                            Best(b, out var x, out var y);
                            Turn(b, x, y);
                        }
                        if (b.StageCleared) { wins++; hp += b.PlayerHp; }
                        else if (!b.PlayerDead) stuck++;
                        if (b.Round == 3) r3++;
                        turns += b.TurnCount;
                    }
                    sb.AppendLine($"{mode,-5} {level,2}  {kitab?.Name ?? "-",-15} {100f * wins / Games,5:0}%  {100f * stuck / Games,4:0}%  {(float)turns / Games,7:0.0}  {(wins > 0 ? (float)hp / wins : 0),7:0}  {100f * r3 / Games,6:0}%");
                }
            Debug.Log(sb.ToString());
        }

        static void Best(BattleModel b, out Cell bx, out Cell by)
        {
            // Fokus ke musuh berbahaya yang paling cepat mati; boss terakhir.
            b.SetTarget(b.Enemies.Where(e => e.Alive).OrderBy(e => e.IsBoss).ThenBy(e => (float)(e.Hp + e.Shield) / e.Atk).FirstOrDefault());
            float hpLost = 1f - (float)b.PlayerHp / b.PlayerMaxHp;
            float bestScore = -1;
            bx = by = default;
            foreach (var (x, y) in b.Board.AllMoves())
            {
                float score = 0;
                foreach (var e in b.Board.Preview(x, y))
                {
                    if (b.SealedType == e.Type) continue;
                    score += e.Power * (e.Type switch
                    {
                        CandyType.HalahNyocot => 30f * (1 + b.AttackBuff),
                        CandyType.SahabatSelamanya => 50f * (1 + b.AttackBuff),
                        CandyType.PakeNanya => 26f,
                        CandyType.Ambacong => hpLost > 0.07f ? 20f + 25f * hpLost : 0f,
                        _ => 15f
                    });
                }
                if (score > bestScore) { bestScore = score; bx = x; by = y; }
            }
        }

        public static void CheckAndSimulate() { Check(); Simulate(); }
        public static void Batch() { SukiCrushSetup.Run(); Check(); Simulate(); }
    }
}
