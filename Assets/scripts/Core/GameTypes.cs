namespace SukiCrush
{
    /// <summary>5 jenis candy. Nama enum = nama gambar di Resources/Candies.</summary>
    public enum CandyType { HalahNyocot, PakeNanya, Ambacong, MiawRusdi, SahabatSelamanya }
    public enum SpecialType { None, Striped, Bomb, ColorBomb }
    public enum MutationType { Normal, Perak, Emas, Diamond }
    public enum GameMode { Easy, Mid, Hard }
    public enum EnemyKind { Minion, Elite, Boss }
    public enum EliteVariant { None, Tank, Healer, Breaker }

    public readonly struct Cell : System.IEquatable<Cell>
    {
        public readonly int X, Y;
        public Cell(int x, int y) { X = x; Y = y; }
        public bool IsNeighbour(Cell o) => System.Math.Abs(X - o.X) + System.Math.Abs(Y - o.Y) == 1;
        public bool Equals(Cell o) => X == o.X && Y == o.Y;
        public override bool Equals(object o) => o is Cell c && Equals(c);
        public override int GetHashCode() => X * 31 + Y;
        public override string ToString() => $"({X},{Y})";
    }

    public class Candy
    {
        public CandyType Type;
        public SpecialType Special;
        public MutationType Mutation;
        public bool Trash;       // hasil Kutukan Candy: tidak bisa match, hancur lewat ledakan atau match di sebelahnya
        public int LockedTurns;  // hasil Breaker: tidak bisa digeser

        /// <summary>Color Bomb dan candy sampah tidak ikut match biasa.</summary>
        public bool CanMatch => !Trash && Special != SpecialType.ColorBomb;
    }
}
