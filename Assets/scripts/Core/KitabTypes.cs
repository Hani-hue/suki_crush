using System;
using System.Collections.Generic;

namespace SukiCrush
{
    /// <summary>Gabungan nilai buff yang sedang aktif selama beberapa giliran.</summary>
    public class KitabEffect
    {
        public string Name;
        public float DamageBonus;    // 0.5 = +50%
        public float HealPerTurn;    // 0.05 = 5% HP
        public float DefBonus;
        public float EnemyDebuff;    // ATK dan DEF musuh biasa
        public float BossDebuff;
        public int Turns;
    }

    /// <summary>Efek revive dari Kitab Lengkap.</summary>
    public class ReviveEffect
    {
        public float HpPercent;
        public KitabEffect Buff;
    }
}
