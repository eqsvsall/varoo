using UnityEngine;
using UnityEngine.UI;

namespace Frenix
{
    /// <summary>Pembantu kecil membangun uGUI lewat kode (tanpa scene/prefab yang harus dirawat manual).</summary>
    public static class UIKit
    {
        static Font font;
        static Sprite white;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite White
        {
            get
            {
                if (white == null)
                {
                    var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var px = new Color32[16];
                    for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                    t.SetPixels32(px); t.Apply();
                    white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                }
                return white;
            }
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static Image MakeImage(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
        {
            var r = Rect(name, parent, anchor, pivot, pos, size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : White;
            img.color = color;
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, TextAnchor align, Color color,
                                 Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 boxSize)
        {
            var r = Rect(name, parent, anchor, pivot, pos, boxSize);
            var t = r.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button MakeButton(string name, Transform parent, string text, int fontSize, Vector2 anchor, Vector2 pivot,
                                    Vector2 pos, Vector2 size, Color bg, Color fg, UnityEngine.Events.UnityAction onClick, out Text label)
        {
            var img = MakeImage(name, parent, anchor, pivot, pos, size, bg);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            b.colors = cb;
            b.onClick.AddListener(onClick);
            label = Label("Text", img.transform, text, fontSize, TextAnchor.MiddleCenter, fg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return b;
        }

        public static Sprite MakeWheelSprite(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            float[] spokes = { 180f, 0f, 270f }; // kiri, kanan, bawah (setir bentuk T)
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x - c) / c, dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color col = Color.clear;

                float rim = Band(r, 0.80f, 0.985f, 0.012f);
                if (rim > 0f)
                {
                    float grip = 0.11f + 0.05f * Mathf.Sin(Mathf.Atan2(dy, dx) * 40f);
                    float hi = Mathf.Clamp01((dy * 0.5f + 0.5f)) * 0.10f; // pantulan lembut dari atas
                    col = Over(col, new Color(grip + hi, grip + hi, grip + hi + 0.01f, rim));
                }

                float spoke = 0f;
                for (int s = 0; s < spokes.Length; s++)
                {
                    float th = spokes[s] * Mathf.Deg2Rad;
                    float along = dx * Mathf.Cos(th) + dy * Mathf.Sin(th);
                    float across = Mathf.Abs(-dx * Mathf.Sin(th) + dy * Mathf.Cos(th));
                    if (along > 0f && r < 0.84f) spoke = Mathf.Max(spoke, 1f - Smooth(0.065f, 0.085f, across));
                }
                if (spoke > 0f) col = Over(col, new Color(0.46f, 0.47f, 0.50f, spoke));

                float hub = 1f - Smooth(0.20f, 0.225f, r);
                if (hub > 0f) col = Over(col, new Color(0.10f, 0.10f, 0.11f, hub));
                float hubRing = Band(r, 0.215f, 0.245f, 0.008f);
                if (hubRing > 0f) col = Over(col, new Color(0.72f, 0.74f, 0.78f, hubRing));

                // penanda atas (pusat setir) kuning
                if (dy > 0.80f && dy < 0.985f && Mathf.Abs(dx) < 0.045f && r < 0.985f)
                    col = Over(col, new Color(1f, 0.78f, 0.15f, 1f));

                px[y * n + x] = (Color32)col;
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Band(float r, float a, float b, float soft)
        {
            return Smooth(a - soft, a, r) * (1f - Smooth(b, b + soft, r));
        }

        static Color Over(Color under, Color over)
        {
            float a = over.a + under.a * (1f - over.a);
            if (a <= 0f) return Color.clear;
            Vector3 rgb = (new Vector3(over.r, over.g, over.b) * over.a + new Vector3(under.r, under.g, under.b) * under.a * (1f - over.a)) / a;
            return new Color(rgb.x, rgb.y, rgb.z, a);
        }
    }
}
