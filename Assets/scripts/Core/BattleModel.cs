using System;
using System.Collections.Generic;
using System.Linq;

namespace SukiCrush
{
    public class Enemy
    {
        public EnemyKind Kind;
        public EliteVariant Variant;
        public string Name, Sprite;
        public int MaxHp, Hp, Atk, Def, CountdownMax, Countdown, Shield;
        public int SkillTimer;
        public int Slot;
        public bool Phase2;
        public int SmashTimer = -1;   // -1 = tidak ada Pukulan Penghancur yang menunggu
        public int Summons;
        public bool Alive => Hp > 0;
        public bool IsBoss => Kind == EnemyKind.Boss;
    }

    public enum BattleEventType
    { EnemyHit, EnemyDied, EnemyAttack, EnemySkill, PlayerHeal, PlayerShield, PlayerBuff, PlayerRevive, BoardChanged, Sealed, Summoned, Phase2 }

    public struct BattleEvent
    {
        public BattleEventType Type;
        public bool Blocked;    // serangan musuh habis ditahan shield
        public Enemy Enemy;
        public int Amount;
        public string Text;
    }

    /// <summary>Aturan pertarungan. Tidak bergantung ke Unity; tampilan membaca event yang dihasilkan.</summary>
    public class BattleModel
    {
        public readonly GameMode Mode;
        public readonly int Level;
        public readonly BoardModel Board;
        public readonly MutationRoller Roller;
        public readonly List<Enemy> Enemies = new();

        public int Round { get; private set; }
        public int PlayerHp { get; private set; } = GameBalance.PlayerHp;
        public int PlayerMaxHp => GameBalance.PlayerHp;
        public int PlayerShield { get; private set; }
        public float AttackBuff { get; private set; }
        public KitabEffect ActiveKitab { get; private set; }
        public int KitabTurnsLeft { get; private set; }
        public KitabEffect EquippedKitab { get; private set; }   // null setelah dipakai
        public CandyType? SealedType { get; private set; }
        public int SealTurnsLeft { get; private set; }
        public Enemy Target { get; private set; }
        public int TurnCount { get; private set; }

        ReviveEffect revive;
        readonly Random rng;

        public BattleModel(GameMode mode, int level, KitabEffect equipped, ReviveEffect revive, Random rng)
        {
            Mode = mode;
            Level = level;
            this.rng = rng;
            this.revive = revive;
            EquippedKitab = GameBalance.KitabUnlocked(mode, level) ? equipped : null;
            Roller = new MutationRoller(rng);
            Board = new BoardModel(rng, Roller, GameBalance.BombUnlocked(mode, level), GameBalance.RandomSpecialChance(mode));
            StartRound(1);
        }

        public bool RoundCleared => Enemies.All(e => !e.Alive);
        public bool PlayerDead => PlayerHp <= 0;
        public bool StageCleared => RoundCleared && Round >= GameBalance.RoundCount;

        // ---------- Susunan musuh ----------
        public void NextRound()
        {
            Heal(PlayerMaxHp * GameBalance.RoundHeal);
            StartRound(Round + 1);
        }

        void StartRound(int round)
        {
            Round = round;
            Enemies.Clear();
            bool last = round == GameBalance.RoundCount;
            if (Level == GameBalance.LevelCount && last)
            {
                Enemies.Add(MakeElite(0));
                Enemies.Add(MakeBoss(1));
                Enemies.Add(MakeElite(2));
            }
            else
            {
                bool elite = last || Level == GameBalance.LevelCount;
                Enemies.Add(MakeMinion(0));
                Enemies.Add(elite ? MakeElite(1) : MakeMinion(1));
                Enemies.Add(MakeMinion(2));
            }
            Target = Enemies.FirstOrDefault(e => e.IsBoss) ?? Enemies[0];
            if (Enemies.Any(e => e.Kind == EnemyKind.Elite)) Target = Enemies.First(e => e.Kind != EnemyKind.Boss);
        }

        static readonly (string name, string sprite)[] MinionLooks =
            { ("Minion Akatsuki", "minion_akatsuki"), ("Minion Bandung", "minion_bandung"), ("Minion Sunda", "minion_sunda") };
        static readonly (string name, string sprite)[] EliteLooks =
            { ("Elite Ceria", "elite_ceria"), ("Elite Kejam", "elite_kejam") };

        Enemy MakeMinion(int slot) => Make(EnemyKind.Minion, MinionLooks[slot % 3], slot, 120, 0, 15, 3);

        Enemy MakeElite(int slot)
        {
            // Dua elite di round yang sama selalu berbeda gambar.
            var e = Make(EnemyKind.Elite, EliteLooks[slot == 0 ? 0 : slot == 2 ? 1 : rng.Next(2)], slot, 400, 25, 35, 3);
            // Varian juga dibuat berbeda: dua Healer sekaligus hampir tidak bisa dikalahkan.
            do e.Variant = (EliteVariant)rng.Next(1, 4);
            while (Enemies.Any(o => o.Variant == e.Variant));
            e.Name += $" ({e.Variant})";
            return e;
        }

        Enemy MakeBoss(int slot) => Make(EnemyKind.Boss, ("Raja Firngawi", "boss_raja_firngawi"), slot, GameBalance.BossHp(Mode), 40, 50, 2);

        Enemy Make(EnemyKind kind, (string name, string sprite) look, int slot, int hp, int def, int atk, int cd)
        {
            // Boss hanya ada di level 5 dan dokumen menyebut angka jadinya langsung (50 lalu 70 damage),
            // jadi kenaikan 15% per level tidak dikenakan ke boss.
            float scale = kind == EnemyKind.Boss ? 1f : 1f + 0.15f * (Level - 1);
            float eliteScale = kind == EnemyKind.Elite && Level == GameBalance.LevelCount
                ? GameBalance.Level5EliteScale(Mode, Round) : 1f;   // hanya HP dan ATK, DEF tetap
            int maxHp = Round_(hp * scale * eliteScale * GameBalance.ModeHp(Mode));
            int countdown = Math.Max(1, cd + GameBalance.ModeCountdown(Mode));
            return new Enemy
            {
                Kind = kind, Name = look.name, Sprite = look.sprite, Slot = slot,
                MaxHp = maxHp, Hp = maxHp,
                Def = Round_(def * scale) + GameBalance.ModeDef(Mode),
                Atk = Round_(atk * scale * eliteScale),
                CountdownMax = countdown, Countdown = countdown
            };
        }

        static int Round_(float v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        // ---------- Aksi pemain ----------
        public void SetTarget(Enemy e) { if (e != null && e.Alive) Target = e; }

        public bool UseKitab()
        {
            if (EquippedKitab == null || PlayerDead) return false;
            ActivateKitab(EquippedKitab);
            EquippedKitab = null;
            return true;
        }

        void ActivateKitab(KitabEffect k) { ActiveKitab = k; KitabTurnsLeft = k.Turns; }

        public BattleContext Context(int chain) => new BattleContext
        {
            Mode = Mode,
            MutationEnabled = GameBalance.MutationUnlocked(Mode, Level),
            Chain = chain,
            PlayerHpRatio = (float)PlayerHp / PlayerMaxHp
        };

        /// <summary>Jalankan efek candy dari satu langkah cascade. Buff dihitung dulu, lalu serangan.</summary>
        public List<BattleEvent> ApplyEffects(ResolveStep step)
        {
            var ev = new List<BattleEvent>();
            float Power(CandyType t) => SealedType == t ? 0f : step.Effects.Where(e => e.Type == t).Sum(e => e.Power);

            float buff = Power(CandyType.MiawRusdi);
            if (buff > 0)
            {
                AttackBuff += GameBalance.RusdiBuff * buff;
                ev.Add(new BattleEvent { Type = BattleEventType.PlayerBuff, Text = $"Serangan +{AttackBuff * 100:0}%" });
            }
            float shield = Power(CandyType.PakeNanya) * GameBalance.NanyaShield;
            if (shield > 0)
            {
                int s = Math.Max(1, Round_(shield));
                PlayerShield += s;
                ev.Add(new BattleEvent { Type = BattleEventType.PlayerShield, Amount = s });
            }
            float heal = Power(CandyType.Ambacong) * GameBalance.AmbacongHeal;
            if (heal > 0) ev.Add(new BattleEvent { Type = BattleEventType.PlayerHeal, Amount = Heal(heal) });

            float damage = Power(CandyType.HalahNyocot) * GameBalance.NyocotDamage
                         + Power(CandyType.SahabatSelamanya) * GameBalance.SahabatDamage;
            if (damage > 0 && !RoundCleared)
            {
                damage *= (1f + AttackBuff) * (1f + (ActiveKitab?.DamageBonus ?? 0f));
                AttackBuff = 0f;
                HitEnemy(damage, ev);
            }
            return ev;
        }

        void HitEnemy(float raw, List<BattleEvent> ev)
        {
            if (Target == null || !Target.Alive) RetargetToAlive();
            var e = Target;
            int dmg = Math.Max(1, Round_(GameBalance.Mitigate(raw, e.Def * (1f - Debuff(e)))));
            int absorbed = Math.Min(e.Shield, dmg);
            e.Shield -= absorbed;
            e.Hp = Math.Max(0, e.Hp - (dmg - absorbed));
            ev.Add(new BattleEvent { Type = BattleEventType.EnemyHit, Enemy = e, Amount = dmg });

            if (!e.Alive)
            {
                ev.Add(new BattleEvent { Type = BattleEventType.EnemyDied, Enemy = e, Text = $"{e.Name} kalah!" });
                if (e.Kind == EnemyKind.Elite) goldOwed++;
                RetargetToAlive();
            }
            else if (e.IsBoss && !e.Phase2 && e.Hp * 2 < e.MaxHp)
            {
                e.Phase2 = true;
                e.Atk = GameBalance.Phase2Atk;
                e.Def = GameBalance.Phase2Def + GameBalance.ModeDef(Mode);
                e.SkillTimer = 0;
                e.SmashTimer = GameBalance.SmashCountdown;
                diamondOwed = true;
                ev.Add(new BattleEvent { Type = BattleEventType.Phase2, Enemy = e, Text = "FASE 2! Pukulan Penghancur dalam 3 giliran, siapkan shield!" });
            }
        }

        // Candy jaminan dimunculkan setelah refill supaya tidak ada sel kosong.
        int goldOwed;
        bool diamondOwed;

        /// <summary>Munculkan Emas/Diamond jaminan. Panggil setelah Refill. True jika papan berubah.</summary>
        public bool PayOwedMutations()
        {
            bool enabled = GameBalance.MutationUnlocked(Mode, Level), changed = false;
            if (enabled)
            {
                for (; goldOwed > 0; goldOwed--) changed |= Board.ForceMutation(MutationType.Emas);
                if (diamondOwed) changed |= Board.ForceMutation(MutationType.Diamond);
            }
            goldOwed = 0;
            diamondOwed = false;
            return changed;
        }

        void RetargetToAlive()
        {
            var next = Enemies.FirstOrDefault(e => e.Alive);
            if (next != null) Target = next;
        }

        float Debuff(Enemy e) => ActiveKitab == null ? 0f : e.IsBoss ? ActiveKitab.BossDebuff : ActiveKitab.EnemyDebuff;

        int Heal(float amount)
        {
            int before = PlayerHp;
            PlayerHp = Math.Min(PlayerMaxHp, PlayerHp + Round_(amount));
            return PlayerHp - before;
        }

        // ---------- Giliran musuh ----------
        /// <summary>
        /// Akhir giliran pemain sampai semua musuh selesai beraksi. Setiap yield adalah satu aksi,
        /// jadi tampilan bisa memberi jeda dan simulasi bisa langsung menghabiskannya.
        /// </summary>
        public IEnumerable<BattleEvent> EndTurn()
        {
            TurnCount++;
            Roller.EndTurn();
            Board.TickLocks();
            if (SealTurnsLeft > 0 && --SealTurnsLeft == 0) SealedType = null;

            if (ActiveKitab != null && ActiveKitab.HealPerTurn > 0)
                yield return new BattleEvent { Type = BattleEventType.PlayerHeal, Amount = Heal(PlayerMaxHp * ActiveKitab.HealPerTurn) };

            if (!RoundCleared)
            {
                foreach (var e in Enemies.Where(e => e.Alive)) e.Countdown--;

                foreach (var e in Enemies.Where(e => e.Alive).ToList())
                {
                    if (e.SmashTimer > 0 && --e.SmashTimer == 0)
                    {
                        e.SmashTimer = -1;
                        foreach (var x in HitPlayer(e, GameBalance.SmashDamage, "Pukulan Penghancur!")) yield return x;
                        if (PlayerDead) yield break;
                    }
                    if (e.Countdown <= 0)
                    {
                        e.Countdown = e.CountdownMax;
                        foreach (var x in HitPlayer(e, e.Atk, null)) yield return x;
                        if (PlayerDead) yield break;
                        if (e.Variant == EliteVariant.Breaker)
                        {
                            Board.LockRandom(GameBalance.BreakerLocks, GameBalance.BreakerLockTurns);
                            yield return new BattleEvent { Type = BattleEventType.BoardChanged, Enemy = e, Text = "Breaker mengunci 2 candy!" };
                        }
                    }
                    foreach (var x in UseSkill(e)) yield return x;
                }
            }

            if (ActiveKitab != null && --KitabTurnsLeft <= 0) ActiveKitab = null;
        }

        IEnumerable<BattleEvent> HitPlayer(Enemy e, int atk, string text)
        {
            float def = ActiveKitab?.DefBonus ?? 0f;
            int dmg = Math.Max(1, Round_(GameBalance.Mitigate(atk * (1f - Debuff(e)), def)));
            int absorbed = Math.Min(PlayerShield, dmg);
            PlayerShield -= absorbed;
            PlayerHp = Math.Max(0, PlayerHp - (dmg - absorbed));
            yield return new BattleEvent { Type = BattleEventType.EnemyAttack, Enemy = e, Amount = dmg, Blocked = absorbed == dmg, Text = text };

            if (PlayerDead && revive != null)
            {
                PlayerHp = Round_(PlayerMaxHp * revive.HpPercent);
                // +1 karena sisa giliran ini ikut dihitung di akhir EndTurn.
                ActivateKitab(revive.Buff);
                KitabTurnsLeft++;
                revive = null;
                yield return new BattleEvent { Type = BattleEventType.PlayerRevive, Amount = PlayerHp, Text = "KITAB LENGKAP: bangkit kembali!" };
            }
        }

        IEnumerable<BattleEvent> UseSkill(Enemy e)
        {
            if (e.Kind == EnemyKind.Minion || e.Variant == EliteVariant.Breaker) yield break;
            e.SkillTimer++;

            if (e.Variant == EliteVariant.Tank && e.SkillTimer % GameBalance.TankEvery == 0)
            {
                // Diisi ulang, tidak ditumpuk, supaya pertarungan tidak buntu.
                e.Shield = Math.Max(e.Shield, GameBalance.TankShield);
                yield return new BattleEvent { Type = BattleEventType.EnemySkill, Enemy = e, Text = "Tank memasang shield 50" };
            }
            else if (e.Variant == EliteVariant.Healer && e.SkillTimer % GameBalance.HealerEvery == 0)
            {
                foreach (var a in Enemies.Where(a => a.Alive))
                    a.Hp = Math.Min(a.MaxHp, a.Hp + Round_(a.MaxHp * GameBalance.HealerPercent));
                yield return new BattleEvent { Type = BattleEventType.EnemySkill, Enemy = e, Text = "Healer memulihkan semua musuh" };
            }
            else if (e.IsBoss && !e.Phase2)
            {
                if (e.SkillTimer % GameBalance.CurseEvery == 0)
                {
                    Board.CurseRandom(GameBalance.CurseCount);
                    yield return new BattleEvent { Type = BattleEventType.BoardChanged, Enemy = e, Text = "Kutukan Candy! 4 candy jadi sampah" };
                }
                if (e.Summons < GameBalance.MaxSummons && Enemies.All(a => a == e || !a.Alive))
                {
                    e.Summons++;
                    int i = Enemies.FindIndex(a => !a.Alive);
                    var minion = MakeMinion(Enemies[i].Slot);
                    Enemies[i] = minion;
                    yield return new BattleEvent { Type = BattleEventType.Summoned, Enemy = minion, Text = "Raja memanggil bawahan!" };
                }
            }
            else if (e.IsBoss && e.SkillTimer % GameBalance.SealEvery == 0)
            {
                SealedType = (CandyType)rng.Next(GameBalance.CandyTypes);
                SealTurnsLeft = GameBalance.SealTurns;
                yield return new BattleEvent { Type = BattleEventType.Sealed, Enemy = e, Text = $"Segel Elemen: {GameBalance.CandyName(SealedType.Value)} tidak berefek!" };
            }
        }
    }
}
