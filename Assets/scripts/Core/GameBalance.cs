using System;

namespace SukiCrush
{
    /// <summary>Semua angka balancing dari dokumen planning. Ubah di sini untuk tuning.</summary>
    public static class GameBalance
    {
        public const int BoardSize = 7;
        public const int CandyTypes = 5;
        public const int LevelCount = 5;
        public const int RoundCount = 3;

        // Pemain
        public const int PlayerHp = 300;
        public const float RoundHeal = 0.20f;

        // Efek candy per match
        public const float NyocotDamage = 30f;
        public const float NanyaShield = 25f;
        public const float AmbacongHeal = 20f;
        public const float RusdiBuff = 0.25f;
        public const float SahabatDamage = 50f;
        /// <summary>Candy yang hancur karena ledakan (bukan match) bernilai 1/3 match.</summary>
        public const float BlastShare = 1f / 3f;

        // Mutasi (persen dalam 0..1)
        public const float PerakChance = 0.08f;
        public const float EmasChance = 0.03f;
        public const float DiamondChance = 0.005f;
        public const float ComboBonusPerChain = 0.03f;
        public const float LowHpThreshold = 0.30f;
        public const float LowHpEmasBonus = 0.05f;
        public const int PityTurns = 15;
        public const int MaxMutated = 4;
        public const int MaxDiamond = 1;

        // Skill elite
        public const int TankEvery = 2, TankShield = 50;
        public const int HealerEvery = 3;
        public const float HealerPercent = 0.15f;
        public const int BreakerLocks = 2, BreakerLockTurns = 2;

        // Final boss
        public const int CurseEvery = 4, CurseCount = 4;
        public const int MaxSummons = 2;
        public const int Phase2Atk = 70, Phase2Def = 20;
        public const int SealEvery = 3, SealTurns = 2;
        public const int SmashCountdown = 3, SmashDamage = 150;

        // Penyesuaian level 5 per mode (berbeda dari dokumen planning, hasil simulasi balance).
        // Skala elite berlaku untuk HP dan ATK. HP boss sebelum dikali pengali mode.
        public static float Level5EliteScale(GameMode m, int round) => round == RoundCount
            ? m switch { GameMode.Mid => 0.8f, GameMode.Hard => 0.2f, _ => 0.3f }
            : m switch { GameMode.Mid => 0.6f, GameMode.Hard => 0.4f, _ => 1f };

        public static int BossHp(GameMode m) => m switch
        { GameMode.Mid => 1500, GameMode.Hard => 800, _ => 900 };

        public static float MutationMultiplier(MutationType m) => m switch
        {
            MutationType.Perak => 1.5f,
            MutationType.Emas => 2f,
            MutationType.Diamond => 3f,
            _ => 1f
        };

        public static float MutationModeMultiplier(GameMode m) => m switch
        { GameMode.Mid => 1.25f, GameMode.Hard => 1.5f, _ => 1f };

        public static float RandomSpecialChance(GameMode m) => m switch
        { GameMode.Mid => 0.02f, GameMode.Hard => 0.03f, _ => 0f };

        public static float ModeHp(GameMode m) => m switch
        { GameMode.Mid => 1.5f, GameMode.Hard => 2.5f, _ => 1f };

        public static int ModeDef(GameMode m) => m switch
        { GameMode.Mid => 20, GameMode.Hard => 40, _ => 0 };

        public static int ModeCountdown(GameMode m) => m == GameMode.Hard ? -1 : 0;

        // Easy membuka mekanik bertahap; Mid dan Hard aktif semua sejak level 1.
        public static bool KitabUnlocked(GameMode m, int level) => m != GameMode.Easy || level >= 2;
        public static bool MutationUnlocked(GameMode m, int level) => m != GameMode.Easy || level >= 3;
        public static bool BombUnlocked(GameMode m, int level) => m != GameMode.Easy || level >= 4;

        public static float Mitigate(float damage, float def) => damage * 100f / (100f + Math.Max(0f, def));

        public static int Stars(int hp, int maxHp)
        {
            float r = (float)hp / maxHp;
            return r > 0.7f ? 3 : r > 0.4f ? 2 : 1;
        }

        public static string CandyName(CandyType t) => t switch
        {
            CandyType.HalahNyocot => "Halah Nyocot",
            CandyType.PakeNanya => "Pake Nanya",
            CandyType.Ambacong => "Ambacong",
            CandyType.MiawRusdi => "Miaw Rusdi",
            _ => "Sahabat Selamanya"
        };
    }
}
