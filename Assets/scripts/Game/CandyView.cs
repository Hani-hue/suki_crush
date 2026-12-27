using System.Collections;
using UnityEngine;

namespace SukiCrush
{
    /// <summary>Tampilan satu candy. Gambar dari Resources/Candies/(nama enum); kalau tidak ada, tampil kotak berangka.</summary>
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

        SpriteRenderer icon, metal, specialBack, mutationBack;   // dibuat saat Awake, tidak disimpan di prefab
        static readonly Color TagBack = new Color(0, 0, 0, 0.72f);
        const float IconSize = 0.76f;

        public Cell Cell;
        public Candy Shown { get; private set; }   // candy terakhir yang ditampilkan, dibaca efek saat pecah
        float glint;
        const float BaseScale = 1.06f;
        bool selected, hinted;
        Color frameColor;

        public void Setup(SpriteRenderer b, SpriteRenderer f, TextMesh n, TextMesh s, TextMesh m)
        { body = b; frame = f; number = n; specialTag = s; mutationTag = m; }

        SpriteRenderer Layer(string n, Vector3 pos, int order)
        {
            var sr = new GameObject(n).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.transform.localPosition = pos;
            sr.sortingOrder = order;
            return sr;
        }

        SpriteRenderer TagLayer(string n, TextMesh tag, float width)
        {
            var sr = Layer(n, tag.transform.localPosition, 3);
            sr.sprite = UIKit.Box;
            sr.transform.localScale = new Vector3(width, 0.22f, 1);
            return sr;
        }

        void Awake()
        {
            body.sprite = UIKit.Kit("Tile");
            body.transform.localScale = Vector3.one * (0.94f / body.sprite.bounds.size.x);
            frame.sprite = UIKit.Kit("Flat");
            frame.transform.localScale = Vector3.one * (1.06f / frame.sprite.bounds.size.x);
            icon = Layer("Icon", Vector3.zero, 2);
            metal = Layer("Metal", Vector3.zero, 2);
            metal.transform.localScale = Vector3.one * (1.09f / 2.56f);   // gambar bingkai 256 px
            glint = Random.Range(0.3f, 2.5f);
            specialBack = TagLayer("SpecialBack", specialTag, 0.88f);
            mutationBack = TagLayer("MutationBack", mutationTag, 0.5f);
            foreach (var t in new[] { number, specialTag, mutationTag })
            {
                t.font = UIKit.Font;
                t.fontStyle = FontStyle.Normal;
                t.characterSize = 0.023f;
                var r = t.GetComponent<MeshRenderer>();
                r.sharedMaterial = UIKit.Font.material;
                r.sortingOrder = 4;
            }
        }

        public void Show(Candy c, bool isSealed)
        {
            Shown = c;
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

            var sprite = c.Trash || c.Special == SpecialType.ColorBomb ? null : Icon(c.Type);
            icon.sprite = sprite;
            if (sprite != null)
            {
                number.text = "";
                var size = sprite.bounds.size;
                icon.transform.localScale = Vector3.one * (IconSize / Mathf.Max(size.x, size.y));
                icon.color = isSealed ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white;
            }

            body.color = col;
            number.characterSize = number.text.Length > 1 ? 0.045f : 0.085f;
            mutationTag.text = c.Mutation == MutationType.Normal ? "" : "x" + GameBalance.MutationMultiplier(c.Mutation).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            specialBack.color = specialTag.text == "" ? Color.clear : TagBack;
            mutationBack.color = mutationTag.text == "" ? Color.clear : TagBack;
            metal.sprite = c.Mutation == MutationType.Normal ? null : Resources.Load<Sprite>("VFX/Bingkai" + c.Mutation);
            frameColor = c.LockedTurns > 0 ? Color.black : Color.clear;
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
            if (visible && Shown != null && Shown.Mutation != MutationType.Normal && (glint -= Time.deltaTime) < 0f)
            {
                glint = Random.Range(0.8f, 3.2f) / (int)Shown.Mutation;   // Diamond paling sering berkilau
                Vfx.I.Glint(transform.position, Shown.Mutation);
            }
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
