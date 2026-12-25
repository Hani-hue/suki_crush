using System;
using System.Collections.Generic;
using System.Linq;

namespace SukiCrush
{
    /// <summary>Efek satu jenis candy pada satu langkah cascade.</summary>
    public struct CandyEffect
    {
        public CandyType Type;
        public float Power;   // 1 = satu match normal
    }

    public class ResolveStep
    {
        public readonly List<Cell> Removed = new();
        public readonly List<Cell> Created = new();              // special yang lahir dari match
        public readonly List<SpecialType> Exploded = new();
        public readonly List<CandyEffect> Effects = new();
    }

    public struct FallMove { public Cell From, To; public bool IsNew; }

    /// <summary>Logika papan 7x7 tanpa ketergantungan ke Unity. (0,0) = kiri bawah.</summary>
    public class BoardModel
    {
        public const int N = GameBalance.BoardSize;

        readonly Candy[,] cells = new Candy[N, N];
        readonly Random rng;
        readonly bool bombEnabled;
        readonly float randomSpecialChance;
        readonly MutationRoller roller;

        public BoardModel(Random rng, MutationRoller roller, bool bombEnabled, float randomSpecialChance)
        {
            this.rng = rng;
            this.roller = roller;
            this.bombEnabled = bombEnabled;
            this.randomSpecialChance = randomSpecialChance;
            FillFresh();
        }

        public Candy this[Cell c] { get => cells[c.X, c.Y]; private set => cells[c.X, c.Y] = value; }
        public static bool Inside(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < N && c.Y < N;

        public static IEnumerable<Cell> AllCells()
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    yield return new Cell(x, y);
        }

        // ---------- Pengisian ----------
        CandyType RandomType() => (CandyType)rng.Next(GameBalance.CandyTypes);

        void FillFresh()
        {
            do
            {
                foreach (var c in AllCells()) this[c] = new Candy { Type = RandomType() };
                for (int guard = 0; guard < 500; guard++)
                {
                    var groups = FindGroups();
                    if (groups.Count == 0) break;
                    foreach (var g in groups) this[g.Cells[0]].Type = RandomType();
                }
            } while (FindGroups().Count > 0 || !FindMove(out _, out _));
        }

        // ---------- Swap ----------
        public bool CanDrag(Cell c) => Inside(c) && this[c] != null && this[c].LockedTurns == 0;

        public void Swap(Cell a, Cell b) => (this[a], this[b]) = (this[b], this[a]);

        /// <summary>True jika swap menghasilkan match atau memakai Color Bomb.</summary>
        public bool IsValidSwap(Cell a, Cell b)
        {
            if (!CanDrag(a) || !CanDrag(b) || !a.IsNeighbour(b)) return false;
            if (IsColorBomb(a) || IsColorBomb(b)) return true;
            Swap(a, b);
            bool ok = HasRunAt(a) || HasRunAt(b);
            Swap(a, b);
            return ok;
        }

        bool IsColorBomb(Cell c) => this[c].Special == SpecialType.ColorBomb;

        bool HasRunAt(Cell c) =>
            1 + Count(c, 1, 0) + Count(c, -1, 0) >= 3 || 1 + Count(c, 0, 1) + Count(c, 0, -1) >= 3;

        int Count(Cell c, int dx, int dy)
        {
            var o = this[c];
            if (o == null || !o.CanMatch) return 0;
            int n = 0;
            for (var p = new Cell(c.X + dx, c.Y + dy); Inside(p); p = new Cell(p.X + dx, p.Y + dy))
            {
                var q = this[p];
                if (q == null || !q.CanMatch || q.Type != o.Type) break;
                n++;
            }
            return n;
        }

        public List<(Cell a, Cell b)> AllMoves()
        {
            var list = new List<(Cell, Cell)>();
            foreach (var c in AllCells())
            {
                var r = new Cell(c.X + 1, c.Y);
                var u = new Cell(c.X, c.Y + 1);
                if (Inside(r) && IsValidSwap(c, r)) list.Add((c, r));
                if (Inside(u) && IsValidSwap(c, u)) list.Add((c, u));
            }
            return list;
        }

        public bool FindMove(out Cell a, out Cell b)
        {
            var moves = AllMoves();
            (a, b) = moves.Count > 0 ? moves[rng.Next(moves.Count)] : default;
            return moves.Count > 0;
        }

        // ---------- Pencarian match ----------
        class Group
        {
            public readonly List<Cell> Cells = new();
            public CandyType Type;
            public int LongestRun;
            public bool Horizontal, Vertical;
            public Cell Corner;
        }

        List<Group> FindGroups()
        {
            var h = new bool[N, N];
            var v = new bool[N, N];
            var len = new int[N, N];
            foreach (var c in AllCells())
            {
                var o = this[c];
                if (o == null || !o.CanMatch) continue;
                int hr = 1 + Count(c, 1, 0) + Count(c, -1, 0);
                int vr = 1 + Count(c, 0, 1) + Count(c, 0, -1);
                h[c.X, c.Y] = hr >= 3;
                v[c.X, c.Y] = vr >= 3;
                len[c.X, c.Y] = Math.Max(hr >= 3 ? hr : 0, vr >= 3 ? vr : 0);
            }

            // Dua sel satu grup hanya jika benar-benar satu garis, bukan sekadar bersebelahan.
            var seen = new HashSet<Cell>();
            var groups = new List<Group>();
            foreach (var start in AllCells())
            {
                if (len[start.X, start.Y] == 0 || !seen.Add(start)) continue;
                var g = new Group { Type = this[start].Type, Corner = start };
                var queue = new Queue<Cell>();
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue();
                    g.Cells.Add(c);
                    g.LongestRun = Math.Max(g.LongestRun, len[c.X, c.Y]);
                    if (h[c.X, c.Y]) { g.Horizontal = true; Visit(c, 1, 0, h); Visit(c, -1, 0, h); }
                    if (v[c.X, c.Y]) { g.Vertical = true; Visit(c, 0, 1, v); Visit(c, 0, -1, v); }
                    if (h[c.X, c.Y] && v[c.X, c.Y]) g.Corner = c;

                    void Visit(Cell from, int dx, int dy, bool[,] axis)
                    {
                        var p = new Cell(from.X + dx, from.Y + dy);
                        if (Inside(p) && axis[p.X, p.Y] && this[p].Type == g.Type && seen.Add(p)) queue.Enqueue(p);
                    }
                }
                groups.Add(g);
            }
            return groups;
        }

        SpecialType SpecialFor(Group g)
        {
            if (g.LongestRun >= 5) return SpecialType.ColorBomb;
            if (bombEnabled && g.Horizontal && g.Vertical) return SpecialType.Bomb;
            return g.LongestRun == 4 ? SpecialType.Striped : SpecialType.None;
        }

        /// <summary>Mutasi tertinggi dalam match; dua mutasi yang sama naik satu tingkat.</summary>
        public static MutationType CombineMutations(IEnumerable<MutationType> list)
        {
            var best = MutationType.Normal;
            foreach (var g in list.Where(m => m != MutationType.Normal).GroupBy(m => m))
            {
                var m = g.Count() >= 2 && g.Key < MutationType.Diamond ? g.Key + 1 : g.Key;
                if (m > best) best = m;
            }
            return best;
        }

        // ---------- Penyelesaian match ----------
        /// <summary>
        /// Selesaikan satu langkah. Isi swapA/swapB hanya pada langkah pertama setelah swap.
        /// Mengembalikan null jika papan sudah stabil. Panggil Refill() setelahnya.
        /// </summary>
        public ResolveStep Resolve(Cell? swapA = null, Cell? swapB = null)
        {
            var step = new ResolveStep();
            var groups = FindGroups();
            var power = new float[GameBalance.CandyTypes];
            var matched = new HashSet<Cell>();
            var removed = new HashSet<Cell>();
            var blasts = new Queue<(Cell pos, Candy source)>();
            var born = new List<(Cell pos, Candy candy)>();

            void Remove(Cell c, float sourceMult)
            {
                var o = this[c];
                if (o == null || !removed.Add(c)) return;
                if (!o.Trash && !matched.Contains(c) && o.Special != SpecialType.ColorBomb)
                    power[(int)o.Type] += GameBalance.BlastShare *
                        Math.Max(sourceMult, GameBalance.MutationMultiplier(o.Mutation));
                if (o.Special != SpecialType.None) blasts.Enqueue((c, o));
            }

            foreach (var g in groups)
                foreach (var c in g.Cells) matched.Add(c);

            // Color Bomb yang ditukar langsung aktif.
            if (swapA is Cell a && swapB is Cell b)
            {
                if (IsColorBomb(a) || IsColorBomb(b))
                {
                    var bomb = IsColorBomb(a) ? a : b;
                    var other = IsColorBomb(a) ? b : a;
                    var o = this[other];
                    var src = this[bomb];
                    float mult = GameBalance.MutationMultiplier(src.Mutation);
                    removed.Add(bomb);
                    step.Exploded.Add(SpecialType.ColorBomb);
                    if (o.Special == SpecialType.ColorBomb)
                    {
                        removed.Add(other);
                        foreach (var c in AllCells()) Remove(c, mult);
                    }
                    else if (o.Trash)
                        foreach (var c in AllCells().Where(c => this[c].Trash).ToList()) Remove(c, mult);
                    else
                        ClearType(o.Type, mult);
                }
            }

            foreach (var g in groups)
            {
                var mutation = CombineMutations(g.Cells.Select(c => this[c].Mutation));
                power[(int)g.Type] += GameBalance.MutationMultiplier(mutation);

                var special = SpecialFor(g);
                if (special != SpecialType.None)
                {
                    Cell pos = swapA is Cell sa && g.Cells.Contains(sa) ? sa
                             : swapB is Cell sb && g.Cells.Contains(sb) ? sb
                             : g.Horizontal && g.Vertical ? g.Corner
                             : g.Cells[g.Cells.Count / 2];
                    born.Add((pos, new Candy { Type = g.Type, Special = special, Mutation = mutation }));
                }
                foreach (var c in g.Cells) Remove(c, 1f);
            }

            // Candy sampah juga pecah oleh match di sebelahnya, supaya papan tidak penuh sampah.
            foreach (var t in AllCells())
                if (this[t] != null && this[t].Trash && matched.Any(t.IsNeighbour)) Remove(t, 1f);

            // Reaksi berantai antar special.
            while (blasts.Count > 0)
            {
                var (pos, source) = blasts.Dequeue();
                float mult = GameBalance.MutationMultiplier(source.Mutation);
                step.Exploded.Add(source.Special);
                switch (source.Special)
                {
                    case SpecialType.Striped:
                        for (int x = 0; x < N; x++) Remove(new Cell(x, pos.Y), mult);
                        break;
                    case SpecialType.Bomb:
                        for (int dx = -1; dx <= 1; dx++)
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                var p = new Cell(pos.X + dx, pos.Y + dy);
                                if (Inside(p)) Remove(p, mult);
                            }
                        break;
                    case SpecialType.ColorBomb:
                        ClearType(source.Type, mult);
                        break;
                }
            }

            void ClearType(CandyType t, float mult)
            {
                foreach (var c in AllCells())
                    if (this[c] != null && !this[c].Trash && this[c].Type == t) Remove(c, mult);
            }

            if (removed.Count == 0) return null;

            step.Removed.AddRange(removed);
            foreach (var c in removed) this[c] = null;
            foreach (var (pos, candy) in born)
            {
                candy.Mutation = ClampToBoardLimit(candy.Mutation);
                if (candy.Mutation == MutationType.Emas && !previewing) roller.NotifyGold();
                this[pos] = candy;
                step.Created.Add(pos);
            }
            for (int t = 0; t < power.Length; t++)
                if (power[t] > 0f) step.Effects.Add(new CandyEffect { Type = (CandyType)t, Power = power[t] });
            return step;
        }

        /// <summary>Hitung efek langsung sebuah swap tanpa mengubah papan (dipakai bot simulasi).</summary>
        public List<CandyEffect> Preview(Cell a, Cell b)
        {
            var backup = (Candy[,])cells.Clone();
            Swap(a, b);
            previewing = true;
            var step = Resolve(a, b);
            previewing = false;
            Array.Copy(backup, cells, cells.Length);
            return step?.Effects ?? new List<CandyEffect>();
        }

        bool previewing;

        public int MutatedCount => AllCells().Count(c => this[c] != null && this[c].Mutation != MutationType.Normal);
        public int DiamondCount => AllCells().Count(c => this[c] != null && this[c].Mutation == MutationType.Diamond);

        MutationType ClampToBoardLimit(MutationType m)
        {
            if (m == MutationType.Normal || MutatedCount >= GameBalance.MaxMutated) return MutationType.Normal;
            if (m == MutationType.Diamond && DiamondCount >= GameBalance.MaxDiamond) return MutationType.Emas;
            return m;
        }

        /// <summary>Jatuhkan candy lalu isi sel kosong. From.Y di luar papan berarti candy baru.</summary>
        public List<FallMove> Refill(BattleContext ctx)
        {
            var moves = new List<FallMove>();
            for (int x = 0; x < N; x++)
            {
                int write = 0;
                for (int y = 0; y < N; y++)
                {
                    if (cells[x, y] == null) continue;
                    if (y != write)
                    {
                        cells[x, write] = cells[x, y];
                        cells[x, y] = null;
                        moves.Add(new FallMove { From = new Cell(x, y), To = new Cell(x, write) });
                    }
                    write++;
                }
                for (int spawn = 0; write < N; write++, spawn++)
                {
                    ctx.MutatedOnBoard = MutatedCount;
                    ctx.DiamondOnBoard = DiamondCount;
                    var candy = new Candy { Type = RandomType(), Mutation = roller.Roll(ctx) };
                    if (rng.NextDouble() < randomSpecialChance) candy.Special = (SpecialType)rng.Next(1, 4);
                    cells[x, write] = candy;
                    moves.Add(new FallMove { From = new Cell(x, N + spawn), To = new Cell(x, write), IsNew = true });
                }
            }
            return moves;
        }

        /// <summary>Acak ulang papan yang buntu. True jika papan berubah.</summary>
        public bool ShuffleIfStuck()
        {
            if (FindMove(out _, out _)) return false;
            var all = AllCells().ToList();
            for (int attempt = 0; attempt < 200; attempt++)
            {
                for (int i = all.Count - 1; i > 0; i--) Swap(all[i], all[rng.Next(i + 1)]);
                if (FindGroups().Count == 0 && FindMove(out _, out _)) return true;
            }
            FillFresh(); // misalnya terlalu banyak candy sampah
            return true;
        }

        // ---------- Efek dari musuh ----------
        List<Cell> PickRandom(int count, Func<Candy, bool> filter)
        {
            var pool = AllCells().Where(c => this[c] != null && filter(this[c])).ToList();
            var picked = new List<Cell>();
            while (picked.Count < count && pool.Count > 0)
            {
                int i = rng.Next(pool.Count);
                picked.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return picked;
        }

        public void LockRandom(int count, int turns)
        {
            foreach (var c in PickRandom(count, o => o.LockedTurns == 0)) this[c].LockedTurns = turns;
        }

        public void CurseRandom(int count)
        {
            foreach (var c in PickRandom(count, o => !o.Trash && o.Special == SpecialType.None))
                this[c] = new Candy { Type = this[c].Type, Trash = true, LockedTurns = this[c].LockedTurns };
        }

        public void TickLocks()
        {
            foreach (var c in AllCells())
                if (this[c] != null && this[c].LockedTurns > 0) this[c].LockedTurns--;
        }

        /// <summary>
        /// Munculkan mutasi yang dijamin. Kalau papan sudah penuh mutasi, mutasi yang lebih rendah dinaikkan,
        /// jadi batas 4 mutasi / 1 Diamond tidak pernah dilanggar.
        /// </summary>
        public bool ForceMutation(MutationType m)
        {
            if (m == MutationType.Diamond && DiamondCount >= GameBalance.MaxDiamond) return false;
            bool full = MutatedCount >= GameBalance.MaxMutated;
            var pick = PickRandom(1, o => !o.Trash &&
                (full ? o.Mutation != MutationType.Normal && o.Mutation < m : o.Mutation == MutationType.Normal));
            if (pick.Count == 0) return false;
            this[pick[0]].Mutation = m;
            if (m == MutationType.Emas) roller.NotifyGold();
            return true;
        }
    }
}
