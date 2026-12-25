using System;

namespace SukiCrush
{
    /// <summary>Kondisi pertarungan yang memengaruhi peluang mutasi.</summary>
    public struct BattleContext
    {
        public GameMode Mode;
        public bool MutationEnabled;
        public int Chain;             // chain cascade saat ini, mulai dari 1
        public float PlayerHpRatio;
        public int MutatedOnBoard;
        public int DiamondOnBoard;
    }

    /// <summary>Semua logika peluang mutasi ada di sini.</summary>
    public class MutationRoller
    {
        readonly Random rng;
        bool goldThisTurn;
        public int TurnsWithoutGold { get; private set; }

        public MutationRoller(Random rng) { this.rng = rng; }

        public static void GetChances(BattleContext c, out float perak, out float emas, out float diamond)
        {
            // Bonus combo menaikkan TOTAL peluang, dibagi sesuai proporsi peluang dasar
            // supaya Diamond tetap langka.
            float total = GameBalance.PerakChance + GameBalance.EmasChance + GameBalance.DiamondChance;
            float combo = GameBalance.ComboBonusPerChain * Math.Max(0, c.Chain - 1);
            float scale = (total + combo) / total;
            float mode = GameBalance.MutationModeMultiplier(c.Mode);
            float lowHp = c.PlayerHpRatio < GameBalance.LowHpThreshold ? GameBalance.LowHpEmasBonus : 0f;

            perak = GameBalance.PerakChance * scale * mode;
            emas = (GameBalance.EmasChance * scale + lowHp) * mode;
            diamond = GameBalance.DiamondChance * scale * mode;
        }

        public MutationType Roll(BattleContext c)
        {
            if (!c.MutationEnabled || c.MutatedOnBoard >= GameBalance.MaxMutated) return MutationType.Normal;
            if (TurnsWithoutGold >= GameBalance.PityTurns && !goldThisTurn)
            {
                NotifyGold();
                return MutationType.Emas;
            }

            GetChances(c, out float perak, out float emas, out float diamond);
            if (c.DiamondOnBoard >= GameBalance.MaxDiamond) diamond = 0f;

            double r = rng.NextDouble();
            if (r < diamond) return MutationType.Diamond;
            r -= diamond;
            if (r < emas) { NotifyGold(); return MutationType.Emas; }
            r -= emas;
            return r < perak ? MutationType.Perak : MutationType.Normal;
        }

        public void NotifyGold() => goldThisTurn = true;

        public void EndTurn()
        {
            TurnsWithoutGold = goldThisTurn ? 0 : TurnsWithoutGold + 1;
            goldThisTurn = false;
        }
    }
}
