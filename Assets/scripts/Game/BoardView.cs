using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SukiCrush
{
    /// <summary>Menampilkan BoardModel dan menganimasikan swap, pecah, dan jatuh dengan coroutine + Lerp.</summary>
    public class BoardView : MonoBehaviour
    {
        [SerializeField] CandyView candyPrefab;
        public const float CellSize = 1.16f;
        const int N = BoardModel.N;

        readonly CandyView[,] views = new CandyView[N, N];
        BattleModel battle;
        BoardModel Board => battle.Board;

        public void SetPrefab(CandyView p) => candyPrefab = p;

        public void Init(BattleModel model)
        {
            battle = model;
            float size = N * CellSize + 0.42f;   // termasuk tebal bingkai
            var back = MakeSprite("Latar", "PanelNavy", Vector3.zero, -2);
            back.drawMode = SpriteDrawMode.Sliced;
            back.size = Vector2.one * size;
            foreach (var c in BoardModel.AllCells())
            {
                var slot = MakeSprite("Slot", "Flat", LocalPos(c), -1);
                slot.color = new Color(0.07f, 0.06f, 0.2f, 0.55f);
                slot.transform.localScale = Vector3.one * (CellSize * 0.95f / slot.sprite.bounds.size.x);
                views[c.X, c.Y] = Spawn(c, LocalPos(c));
            }
        }

        SpriteRenderer MakeSprite(string n, string kit, Vector3 pos, int order)
        {
            var sr = new GameObject(n).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.transform.localPosition = pos;
            sr.sprite = UIKit.Kit(kit);
            sr.sortingOrder = order;
            return sr;
        }

        static Vector3 LocalPos(Cell c) =>
            new Vector3((c.X - (N - 1) / 2f) * CellSize, (c.Y - (N - 1) / 2f) * CellSize, 0);

        public Vector3 WorldPos(Cell c) => transform.TransformPoint(LocalPos(c));
        public CandyView View(Cell c) => views[c.X, c.Y];

        CandyView Spawn(Cell c, Vector3 pos)
        {
            var v = Instantiate(candyPrefab, transform);
            v.transform.localPosition = pos;
            v.SetHint(false);
            v.Cell = c;
            v.Show(Board[c], battle.SealedType == Board[c].Type);
            return v;
        }

        public void RefreshAll()
        {
            foreach (var c in BoardModel.AllCells())
            {
                var v = View(c);
                v.Cell = c;
                v.Show(Board[c], battle.SealedType == Board[c].Type);
            }
        }

        IEnumerator All(List<IEnumerator> anims)
        {
            var running = new List<Coroutine>();
            foreach (var a in anims) running.Add(StartCoroutine(a));
            foreach (var r in running) yield return r;
        }

        /// <summary>Animasi tukar dua candy dan tukar juga referensi view-nya.</summary>
        public IEnumerator AnimateSwap(Cell a, Cell b)
        {
            var va = View(a);
            var vb = View(b);
            yield return All(new List<IEnumerator> { va.MoveTo(LocalPos(b), 0.16f), vb.MoveTo(LocalPos(a), 0.16f) });
            views[a.X, a.Y] = vb; vb.Cell = a;
            views[b.X, b.Y] = va; va.Cell = b;
        }

        public IEnumerator AnimateRemove(ResolveStep step)
        {
            var anims = new List<IEnumerator>();
            foreach (var c in step.Removed) anims.Add(View(c).ScaleTo(1f, 0f, 0.18f));
            yield return All(anims);
            foreach (var c in step.Removed)
            {
                Destroy(View(c).gameObject);
                views[c.X, c.Y] = null;
            }
            anims.Clear();
            foreach (var c in step.Created)
            {
                views[c.X, c.Y] = Spawn(c, LocalPos(c));
                anims.Add(views[c.X, c.Y].ScaleTo(1.5f, 1f, 0.15f));
            }
            yield return All(anims);
        }

        public IEnumerator AnimateFall(List<FallMove> moves)
        {
            var anims = new List<IEnumerator>();
            foreach (var m in moves)   // urut dari bawah ke atas per kolom
            {
                CandyView v;
                if (m.IsNew) v = Spawn(m.To, LocalPos(m.From));
                else { v = View(m.From); views[m.From.X, m.From.Y] = null; }
                views[m.To.X, m.To.Y] = v;
                v.Cell = m.To;
                anims.Add(v.MoveTo(LocalPos(m.To), 0.1f + 0.05f * (m.From.Y - m.To.Y)));
            }
            yield return All(anims);
        }
    }
}
