using System.Collections;
using UnityEngine;

namespace SukiCrush
{
    /// <summary>Tampilan satu candy. Sementara kotak berangka; ganti sprite di sini saat aset member siap.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CandyView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer frame;      // bingkai warna mutasi / seleksi
        [SerializeField] TextMesh number;
        [SerializeField] TextMesh specialTag;
        [SerializeField] TextMesh mutationTag;

        public static readonly Color[] Colors =
        {
            new Color32(226, 64, 72, 255), new Color32(52, 128, 226, 255), new Color32(46, 164, 88, 255),
            new Color32(232, 140, 30, 255), new Color32(160, 78, 206, 255)
        };

        static readonly Sprite[] icons = new Sprite[Colors.Length];
        public static Sprite Icon(CandyType t) => icons[(int)t] != null ? icons[(int)t]
            : icons[(int)t] = Resources.Load<Sprite>("Candies/" + t);

        public Cell Cell;
        const float BaseScale = 1.06f;
        bool selected, hinted;
        Color frameColor;

        public void Setup(SpriteRenderer b, SpriteRenderer f, TextMesh n, TextMesh s, TextMesh m)
        { body = b; frame = f; number = n; specialTag = s; mutationTag = m; }

        void Awake()
        {
            foreach (var t in new[] { number, specialTag, mutationTag })
            {
                t.font = UIKit.Font;
                var r = t.GetComponent<MeshRenderer>();
                r.sharedMaterial = UIKit.Font.material;
                r.sortingOrder = 3;
            }
        }

        public void Show(Candy c, bool isSealed)
        {
            var col = Colors[(int)c.Type];
            number.text = ((int)c.Type + 1).ToString();
            specialTag.text = c.Special switch
            {
                SpecialType.Striped => "<<=>>",
                SpecialType.Bomb => "BOMB",
                SpecialType.ColorBomb => "COLOR",
                _ => ""
            };
            if (c.Special == SpecialType.ColorBomb) { number.text = "ALL"; col = new Color32(24, 20, 32, 255); }
            if (c.Trash) { number.text = "X"; col = new Color32(96, 92, 88, 255); }
            if (c.LockedTurns > 0) specialTag.text = "KUNCI " + c.LockedTurns;
            if (isSealed && !c.Trash) { col = Color.Lerp(col, Color.gray, 0.7f); specialTag.text = "SEGEL"; }

            body.color = col;
            number.characterSize = number.text.Length > 1 ? 0.055f : 0.095f;
            mutationTag.text = c.Mutation == MutationType.Normal ? "" : "x" + GameBalance.MutationMultiplier(c.Mutation).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            frameColor = c.LockedTurns > 0 ? Color.black : c.Mutation switch
            {
                MutationType.Perak => new Color32(205, 212, 222, 255),
                MutationType.Emas => new Color32(255, 205, 40, 255),
                MutationType.Diamond => new Color32(90, 240, 255, 255),
                _ => Color.clear
            };
            UpdateFrame();
        }

        public void SetSelected(bool on) { selected = on; UpdateFrame(); }
        public void SetHint(bool on) { hinted = on; if (!on) transform.localScale = Vector3.one * BaseScale; }
        void UpdateFrame() => frame.color = selected ? Color.white : frameColor;

        void LateUpdate()
        {
            // Candy baru baru terlihat setelah masuk ke area papan.
            bool visible = transform.localPosition.y < BoardModel.N * BoardView.CellSize / 2f;
            if (visible != body.enabled)
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
            if (hinted) transform.localScale = Vector3.one * (BaseScale * (1f + 0.08f * Mathf.Sin(Time.time * 8f)));
        }

        public IEnumerator MoveTo(Vector3 target, float time)
        {
            var from = transform.localPosition;
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                transform.localPosition = Vector3.Lerp(from, target, Mathf.SmoothStep(0, 1, t / time));
                yield return null;
            }
            transform.localPosition = target;
        }

        public IEnumerator ScaleTo(float from, float to, float time)
        {
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                transform.localScale = Vector3.one * (BaseScale * Mathf.Lerp(from, to, t / time));
                yield return null;
            }
            transform.localScale = Vector3.one * (BaseScale * to);
        }
    }
}
