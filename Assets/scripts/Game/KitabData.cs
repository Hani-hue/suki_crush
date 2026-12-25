using UnityEngine;

namespace SukiCrush
{
    /// <summary>Nilai efek satu chapter Kitab Rongawi untuk tingkat +0, +1, +2.</summary>
    [CreateAssetMenu(menuName = "SukiCrush/Kitab Data")]
    public class KitabData : ScriptableObject
    {
        [Range(1, 5)] public int chapter = 1;
        public string title;
        public float[] damageBonus = new float[3];
        public float[] healPerTurn = new float[3];
        public float[] defBonus = new float[3];
        public float[] enemyDebuff = new float[3];
        public float[] bossDebuff = new float[3];
        public float[] reviveHp = new float[3];
        public int turns = 5;
    }
}
