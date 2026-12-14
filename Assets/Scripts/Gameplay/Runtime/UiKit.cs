using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Oyun içi yazı ve kutuların ortak parçaları. Her şey koddan kurulur: sahnede canvas, projede görsel dosyası yoktur.
    // Ölçüler 1920x1080'e göredir, ekrana oranlanır.
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.94f, 0.92f, 0.86f);        // kemik beyazı yazı
        public static readonly Color Dim = new Color(0.94f, 0.92f, 0.86f, 0.62f);
        public static readonly Color Panel = new Color(0.035f, 0.04f, 0.05f, 0.88f);
        public static readonly Color Spirit = new Color(0.62f, 0.86f, 1f);        // ruh kolunun rengi
        public static readonly Color Gold = new Color(0.86f, 0.7f, 0.42f);

        private static Font title, body;
        private static Sprite round, ring, disc, soft;

        public static Font Title { get { return title != null ? title : title = Os("Palatino Linotype", "Book Antiqua", "Georgia"); } }
        public static Font Body { get { return body != null ? body : body = Os("Segoe UI", "Verdana", "Arial"); } }

        private static Font Os(params string[] names) { return Font.CreateDynamicFontFromOSFont(names, 32); }

        public static Canvas Canvas(string name, Transform parent, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            CanvasScaler s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.matchWidthOrHeight = 1f;
            return c;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static RectTransform Fill(string name, Transform parent)
        {
            RectTransform r = Rect(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            r.anchorMax = Vector2.one;
            return r;
        }

        public static Image Image(RectTransform r, Sprite sprite, Color color)
        {
            Image i = r.gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = color;
            i.raycastTarget = false;
            if (sprite != null && sprite.border.sqrMagnitude > 0f)
                i.type = UnityEngine.UI.Image.Type.Sliced;
            return i;
        }

        public static Text Label(RectTransform r, string text, Font font, int size, Color color, TextAnchor align)
        {
            Text t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        // ---------------- çizilen şekiller ----------------

        public static Sprite Round { get { return round != null ? round : round = Shape(64, 18f, 0f, true); } }
        public static Sprite Ring { get { return ring != null ? ring : ring = Shape(64, 18f, 2.5f, true); } }
        public static Sprite Disc { get { return disc != null ? disc : disc = Shape(128, 64f, 0f, false); } }

        // kenara doğru sönen yuvarlak: ışık
        public static Sprite Soft
        {
            get
            {
                if (soft != null)
                    return soft;
                const int n = 128;
                Texture2D t = Blank(n);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2(x - n * 0.5f + 0.5f, y - n * 0.5f + 0.5f).magnitude / (n * 0.5f);
                        float a = Mathf.Clamp01(1f - d);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                    }
                t.Apply();
                return soft = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * 0.5f);
            }
        }

        private static Texture2D Blank(int n)
        {
            return new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        }

        // köşesi yuvarlak kare; line > 0 ise yalnız çerçevesi
        private static Sprite Shape(int n, float radius, float line, bool sliced)
        {
            Texture2D t = Blank(n);
            float h = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - h) - (h - radius), qy = Mathf.Abs(y + 0.5f - h) - (h - radius);
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float a = Mathf.Clamp01(-d);
                    if (line > 0f)
                        a = Mathf.Min(a, Mathf.Clamp01(d + line + 0.5f));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            float b = sliced ? radius + 2f : 0f;
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        // hızlı başlayıp yumuşak duran eğri; arayüz girişleri bununla
        public static float EaseOut(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t * t;
        }
    }
}
