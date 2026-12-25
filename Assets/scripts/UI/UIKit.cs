using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SukiCrush
{
    /// <summary>
    /// Pembuat UI sederhana. Resolusi acuan 1600x1000 dan kamera setinggi 10 unit,
    /// jadi 100 px UI = 1 unit dunia dan posisi UI selalu pas dengan sprite.
    /// </summary>
    public static class UIKit
    {
        public static readonly Color Back = new Color32(34, 27, 54, 255);
        public static readonly Color Panel = new Color32(54, 44, 84, 255);
        public static readonly Color Primary = new Color32(232, 62, 92, 255);
        public static readonly Color Secondary = new Color32(92, 78, 140, 255);
        public static readonly Color Gold = new Color32(255, 200, 60, 255);
        public static readonly Color Green = new Color32(80, 200, 120, 255);
        public static readonly Color Blue = new Color32(90, 170, 255, 255);

        static Font font;
        static Sprite box, star;
        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static Sprite Box => box != null ? box : box = Resources.Load<Sprite>("UI/kotak");
        public static Sprite Star => star != null ? star : star = Resources.Load<Sprite>("UI/bintang");

        public static void FitCamera(Camera cam)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5f * Mathf.Max(1f, 1.6f / cam.aspect);
            cam.backgroundColor = Back;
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
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button Button(Transform parent, string text, float x, float y, float w, float h, Action onClick,
            Color? color = null, int size = 28)
        {
            var img = Image(parent, x, y, w, h, color ?? Primary);
            img.name = "Button " + text;
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.6f);
            b.colors = colors;
            b.onClick.AddListener(() => { AudioManager.I.Play(Sfx.Click); onClick(); });
            Label(img.transform, text, 0, 0, w - 16, h - 8, size, bold: true);
            return b;
        }

        public static Slider VolumeSlider(Transform parent, float x, float y, float w)
        {
            Label(parent, "Volume", x, y + 38, w, 30, 24);
            var back = Image(parent, x, y, w, 26, Secondary);
            back.raycastTarget = true;
            var slider = back.gameObject.AddComponent<Slider>();
            var area = Rect(back.transform, "Area", 0, 0, w - 30, 26);
            var handle = Image(area, 0, 0, 34, 40, Color.white);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(34, 14);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(AudioManager.I.Volume);
            slider.onValueChanged.AddListener(v => AudioManager.I.Volume = v);
            return slider;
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
            width = w - 6;
            Root = UIKit.Image(parent, x, y, w, h, new Color(0, 0, 0, 0.6f));
            var img = UIKit.Image(Root.transform, 0, 0, width, h - 6, color);
            fill = img.rectTransform;
            fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0, 0.5f);
            fill.anchoredPosition = new Vector2(3, 0);
            Text = UIKit.Label(Root.transform, "", 0, 0, w, h, fontSize, bold: true);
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
