using System.Linq;
using UnityEngine;

namespace SukiCrush
{
    /// <summary>Mengambil efek kitab sesuai tingkat yang tersimpan.</summary>
    public static class KitabManager
    {
        public const int FullKitab = 6;   // pilihan "Kitab Lengkap" di layar pilih kitab
        static KitabData[] all;

        static KitabData Get(int chapter)
        {
            all ??= Resources.LoadAll<KitabData>("Kitab");
            return all.First(k => k.chapter == chapter);
        }

        public static bool Owned(int chapter) => SaveManager.Data.kitab[chapter - 1].owned;
        public static int Tier(int chapter) => SaveManager.Data.kitab[chapter - 1].tier;
        public static bool HasFull => SaveManager.Data.kitab.All(k => k.owned);
        public static int FullTier => SaveManager.Data.kitab.Min(k => k.tier);

        public static KitabEffect GetEffect(int chapter)
        {
            if (chapter == FullKitab) return HasFull ? CombinedEffect() : null;
            // Chapter 5 hanya kunci Kitab Lengkap, tidak punya efek aktif.
            if (chapter < 1 || chapter > 4 || !Owned(chapter)) return null;
            return Read(Get(chapter), Tier(chapter));
        }

        static KitabEffect Read(KitabData d, int t) => new KitabEffect
        {
            Name = d.title + " +" + t,
            DamageBonus = d.damageBonus[t], HealPerTurn = d.healPerTurn[t], DefBonus = d.defBonus[t],
            EnemyDebuff = d.enemyDebuff[t], BossDebuff = d.bossDebuff[t], Turns = d.turns
        };

        static KitabEffect CombinedEffect()
        {
            int t = FullTier;
            return new KitabEffect
            {
                Name = "Kitab Lengkap +" + t,
                DamageBonus = Get(1).damageBonus[t], HealPerTurn = Get(2).healPerTurn[t], DefBonus = Get(3).defBonus[t],
                EnemyDebuff = Get(4).enemyDebuff[t], BossDebuff = Get(4).bossDebuff[t], Turns = 5
            };
        }

        public static ReviveEffect GetRevive() => !HasFull ? null : new ReviveEffect
        {
            HpPercent = Get(5).reviveHp[Tier(5)],
            // DEF dasar pemain 0, jadi "+100%" dibaca sebagai +100 DEF.
            Buff = new KitabEffect { Name = "Berkah Kitab Lengkap", DamageBonus = 1f, DefBonus = 100f, HealPerTurn = 0.2f, Turns = 5 + FullTier }
        };

        public static string Describe(int chapter)
        {
            if (chapter == 5) return $"Kunci Kitab Lengkap (revive {Get(5).reviveHp[Tier(5)] * 100:0}% HP)";
            var e = GetEffect(chapter);
            if (e == null) return "Belum dimiliki";
            return chapter switch
            {
                1 => $"Damage +{e.DamageBonus * 100:0}%",
                2 => $"Heal {e.HealPerTurn * 100:0}% HP/giliran",
                3 => $"DEF +{e.DefBonus:0}",
                4 => $"ATK & DEF musuh -{e.EnemyDebuff * 100:0}% (boss -{e.BossDebuff * 100:0}%)",
                _ => "Semua efek Chapter 1-4"
            };
        }
    }
}
