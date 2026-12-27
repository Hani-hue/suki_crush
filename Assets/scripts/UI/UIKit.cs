using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SukiCrush
{
    /// <summary>Varian warna tombol, panel, dan heksagon di Resources/UI/Kit.</summary>
    public enum Skin { White, Navy, Gold, Red }

    /// <summary>
    /// Pembuat UI sederhana. Resolusi acuan 1600x1000 dan kamera setinggi 10 unit,
    /// jadi 100 px UI = 1 unit dunia dan posisi UI selalu pas dengan sprite.
    /// </summary>
    public static class UIKit
    {
        public static readonly Color Back = new Color32(23, 20, 58, 255);
        public static readonly Color PanelColor = new Color32(45, 44, 107, 255);
        public static readonly Color Primary = new Color32(232, 62, 92, 255);
        public static readonly Color Ink = new Color32(30, 27, 75, 255);
        public static readonly Color Gold = new Color32(255, 200, 60, 255);
        public static readonly Color Green = new Color32(80, 200, 120, 255);
        public static readonly Color Blue = new Color32(124, 203, 255, 255);

        static Font font, bodyFont;
        static Sprite box;
        static readonly Dictionary<string, Sprite> kit = new();

        /// <summary>Font judul, tombol, dan angka: Resources/UI/Font (Bungee, lisensi OFL).</summary>
        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.Load<Font>("UI/Font");
                if (font == null) font = BodyFont;
                return font;
            }
        }

        /// <summary>Font kalimat panjang, supaya tetap nyaman dibaca.</summary>
        public static Font BodyFont => bodyFont != null ? bodyFont : bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Sprite Kit(string name)
        {
            if (!kit.TryGetValue(name, out var s) || s == null) kit[name] = s = Resources.Load<Sprite>("UI/Kit/" + name);
            return s;
        }

        /// <summary>Warna teks yang terbaca di atas skin ini.</summary>
        public static Color TextOn(Skin skin) => skin == Skin.White || skin == Skin.Gold ? Ink : Color.white;
        public static Sprite Box => box != null ? box : box = Resources.Load<Sprite>("UI/kotak");
        public static Sprite Star => Kit("Star");

        public static void FitCamera(Camera cam)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5f * Mathf.Max(1f, 1.6f / cam.aspect);
            cam.backgroundColor = Back;
        }

        /// <summary>Latar heksagon yang menutupi seluruh kamera, sedikit dilebihkan untuk getaran kamera.</summary>
        public static void Background()
        {
            var cam = Camera.main;
            var sr = new GameObject("Latar").AddComponent<SpriteRenderer>();
            sr.sprite = Kit("Background");
            sr.sortingOrder = -20;
            var size = sr.sprite.bounds.size;
            float h = cam.orthographicSize * 2f;
            sr.transform.localScale = Vector3.one * (Mathf.Max(h / size.y, h * cam.aspect / size.x) * 1.06f);
        }

        public static RectTransform Canvas(string name)
        {
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1600, 1000);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return (RectTransform)go.transform;
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        public static Image Image(Transform parent, float x, float y, float w, float h, Color color, Sprite sprite = null)
        {
            var img = Rect(parent, "Image", x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : Box;
            if (sprite == null) { img.type = UnityEngine.UI.Image.Type.Sliced; img.pixelsPerUnitMultiplier = 2f; }
            else img.preserveAspect = true;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Lapisan gelap seluruh layar yang memblokir klik di belakangnya.</summary>
        public static RectTransform Overlay(Transform parent, float alpha = 0.75f)
        {
            var rt = Rect(parent, "Overlay", 0, 0, 0, 0);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, alpha);
            return rt;
        }

        public static Text Label(Transform parent, string text, float x, float y, float w, float h, int size,
            Color? color = null, TextAnchor align = TextAnchor.MiddleCenter, bool bold = false)
        {
            var t = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            t.font = bold ? Font : BodyFont;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Normal;   // Bungee sudah tebal
            t.alignment = align;
            t.color = color ?? Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (bold)
            {
                // Bungee lebar: kecilkan otomatis bila tidak muat.
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 10;
                t.resizeTextMaxSize = size;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                t.rectTransform.sizeDelta = new Vector2(w, Mathf.Max(h, size * 1.35f));
            }
            return t;
        }

        static Image Sliced(Transform parent, string sprite, float x, float y, float w, float h, float multiplier)
        {
            var img = Image(parent, x, y, w, h, Color.white, Kit(sprite));
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = multiplier;
            return img;
        }

        /// <summary>Panel segi delapan. thickness mengecilkan bingkai dan sudut untuk panel kecil.</summary>
        public static Image Panel(Transform parent, float x, float y, float w, float h, Skin skin = Skin.Navy, float thickness = 1f)
            => Sliced(parent, "Panel" + skin, x, y, w, h, 1f / thickness);

        public static Image Hex(Transform parent, float x, float y, float height, Skin skin)
            => Image(parent, x, y, height * 256f / 296f, height, Color.white, Kit("Hex" + skin));

        public static Image Icon(Transform parent, string icon, float x, float y, float size, Color color)
            => Image(parent, x, y, size, size, color, Kit("Icon" + icon));

        /// <summary>Teks judul tebal dengan garis tepi gelap.</summary>
        public static Text Title(Transform parent, string text, float x, float y, float w, float h, int size, Color? color = null)
        {
            var t = Label(parent, text, x, y, w, h, size, color, bold: true);
            float d = Mathf.Max(2f, size / 26f);
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(d, d);
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = Ink;
            s.effectDistance = new Vector2(0, -d * 2.2f);
            return t;
        }

        static Button Clickable(Image img, Action onClick)
        {
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.85f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.65f, 0.75f);
            b.colors = colors;
            b.onClick.AddListener(() => { AudioManager.I.Play(Sfx.Click); onClick(); });
            img.gameObject.AddComponent<PressScale>();
            return b;
        }

        public static Button Button(Transform parent, string text, float x, float y, float w, float h, Action onClick,
            Skin skin = Skin.White, int size = 28, string icon = null)
        {
            // Sprite tombol setinggi 128 px, jadi bingkainya selalu sebanding dengan tinggi tombol.
            var img = Sliced(parent, "Button" + skin, x, y, w, h, 128f / h);
            img.name = "Button " + text;
            var ink = TextOn(skin);
            float left = 0f;
            if (icon != null)
            {
                left = h * 0.5f;
                Icon(img.transform, icon, -w / 2f + h * 0.62f, 0, h * 0.42f, ink);
            }
            Label(img.transform, text, left / 2f, 0, w - h * 0.4f - left, h - 8, size, ink, bold: true);
            return Clickable(img, onClick);
        }

        /// <summary>Tombol heksagon berisi ikon, dengan keterangan opsional di bawahnya.</summary>
        public static Button HexButton(Transform parent, string icon, float x, float y, float height, Action onClick,
            Skin skin = Skin.White, string caption = null)
        {
            var img = Hex(parent, x, y, height, skin);
            img.name = "Button " + icon;
            Icon(img.transform, icon, 0, 0, height * 0.4f, TextOn(skin));
            if (caption != null) Title(img.transform, caption, 0, -height * 0.5f - 22, 260, 36, 26);
            return Clickable(img, onClick);
        }

        public static Slider VolumeSlider(Transform parent, float x, float y, float w)
        {
            Icon(parent, "Volume", x - w / 2f - 44, y, 52, Color.white);
            var back = Sliced(parent, "BarFrame", x, y, w, 40, 48f / 40f);
            back.raycastTarget = true;
            var slider = back.gameObject.AddComponent<Slider>();
            var fillArea = Rect(back.transform, "Isi", 0, 0, w - 14, 26);
            var fill = Sliced(fillArea, "BarFill", 0, 0, 0, 0, 48f / 26f);
            fill.color = Blue;
            fill.rectTransform.sizeDelta = Vector2.zero;
            slider.fillRect = fill.rectTransform;
            var area = Rect(back.transform, "Area", 0, 0, w - 44, 40);
            var handle = Hex(area, 0, 0, 66, Skin.White);
            handle.preserveAspect = false;
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(57, 26);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(AudioManager.I.Volume);
            slider.onValueChanged.AddListener(v => AudioManager.I.Volume = v);
            return slider;
        }
    }

    /// <summary>Tombol sedikit membesar saat disorot dan mengecil saat ditekan. Tetap jalan saat game di-pause.</summary>
    public class PressScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        Selectable button;
        bool over, down;

        void Awake() => button = GetComponent<Selectable>();
        public void OnPointerEnter(PointerEventData e) => over = true;
        public void OnPointerExit(PointerEventData e) => over = down = false;
        public void OnPointerDown(PointerEventData e) => down = true;
        public void OnPointerUp(PointerEventData e) => down = false;

        void Update()
        {
            float target = !button.interactable ? 1f : down ? 0.94f : over ? 1.05f : 1f;
            float s = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 1.2f);
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    /// <summary>Bar isi sederhana untuk HP.</summary>
    public class Bar
    {
        readonly RectTransform fill;
        readonly float width;
        public readonly Image Root;
        public readonly Text Text;

        public Bar(Transform parent, float x, float y, float w, float h, Color color, int fontSize)
        {
            // Tebal bingkai BarFrame 6 dari 48 px.
            float edge = h / 8f;
            width = w - edge * 2f;
            Root = UIKit.Image(parent, x, y, w, h, Color.white, UIKit.Kit("BarFrame"));
            Root.type = Image.Type.Sliced;
            Root.pixelsPerUnitMultiplier = 48f / h;
            var img = UIKit.Image(Root.transform, 0, 0, width, h - edge * 2f, color, UIKit.Kit("BarFill"));
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 48f / (h - edge * 2f);
            fill = img.rectTransform;
            fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0, 0.5f);
            fill.anchoredPosition = new Vector2(edge, 0);
            Text = UIKit.Label(Root.transform, "", 0, 0, w, h, fontSize, bold: true);
            Text.gameObject.AddComponent<Outline>().effectColor = UIKit.Ink;
        }

        public void Set(int value, int max)
        {
            float r = max > 0 ? Mathf.Clamp01((float)value / max) : 0;
            fill.gameObject.SetActive(r > 0);
            fill.sizeDelta = new Vector2(width * r, fill.sizeDelta.y);
            Text.text = $"{value}/{max}";
        }
    }
}
