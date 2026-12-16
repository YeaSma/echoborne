using System;
using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Öğreticideki tuş, fare ve ok çizimleri. Görsel dosyası yok: uzaklık fonksiyonuyla çizilir, kenarı yumuşaktır.
    public static class UiIcons
    {
        private static readonly Color Face = new Color(0.16f, 0.17f, 0.2f), Lip = new Color(0.08f, 0.085f, 0.1f), Line = new Color(0.94f, 0.92f, 0.86f, 0.5f);

        private static Sprite leftMouse, rightMouse, arrow;

        public static Sprite LeftMouse { get { return leftMouse != null ? leftMouse : leftMouse = DrawMouse(-1f); } }
        public static Sprite RightMouse { get { return rightMouse != null ? rightMouse : rightMouse = DrawMouse(1f); } }

        // ileri oku: kısa gövdeli, iri başlı
        public static Sprite Arrow
        {
            get
            {
                if (arrow != null)
                    return arrow;
                Vector2[] p =
                {
                    new Vector2(-42f, -13f), new Vector2(2f, -13f), new Vector2(2f, -34f), new Vector2(44f, 0f),
                    new Vector2(2f, 34f), new Vector2(2f, 13f), new Vector2(-42f, 13f),
                };
                return arrow = Draw(112, 88, (x, y) => new Color(1f, 1f, 1f, Cover(Polygon(p, x, y) - 3f)));
            }
        }

        // tuş: yüzü açık, altında kalınlığı görünür
        public static RectTransform Key(Transform parent, string label, Vector2 pos, Vector2 size, int fontSize)
        {
            RectTransform root = UiKit.Rect("Tus " + label, parent, Vector2.one * 0.5f, Vector2.one * 0.5f, pos, size);
            Layer(root, "Kalinlik", UiKit.Round, Lip, new Vector2(0f, -7f));
            Layer(root, "Yuz", UiKit.Round, Face, Vector2.zero);
            Layer(root, "Cerceve", UiKit.Ring, Line, Vector2.zero);
            UiKit.Label(UiKit.Fill("Yazi", root), label, UiKit.Body, fontSize, UiKit.Ink, TextAnchor.MiddleCenter);
            return root;
        }

        private static void Layer(RectTransform root, string name, Sprite sprite, Color color, Vector2 offset)
        {
            RectTransform r = UiKit.Fill(name, root);
            r.anchoredPosition = offset;
            UiKit.Image(r, sprite, color);
        }

        // side: yanan düğme (-1 sol, 1 sağ)
        private static Sprite DrawMouse(float side)
        {
            const float w = 52f, h = 80f, split = 14f, line = 4f;
            return Draw(124, 180, (x, y) =>
            {
                float body = RoundBox(x, y, w, h, 50f);
                float edge = Mathf.Abs(body + line * 0.5f) - line * 0.5f;
                float cut = Mathf.Max(body, Mathf.Min(Mathf.Abs(y - split), y > split ? Mathf.Abs(x) : 1000f) - line * 0.5f);
                float button = Mathf.Max(body + line, Mathf.Max(split + line * 0.5f - y, line * 0.5f - x * side));
                float wheel = RoundBox(x, y - 47f, 6.5f, 14f, 6.5f);
                Color c = Over(Clear(Face), Face, Cover(body));
                c = Over(c, UiKit.Spirit, Cover(button));
                c = Over(c, UiKit.Ink, Cover(Mathf.Min(edge, cut)));
                c = Over(c, Lip, Cover(wheel - 3f));
                return Over(c, UiKit.Ink, Cover(wheel));
            });
        }

        internal static Color Clear(Color c) { return new Color(c.r, c.g, c.b, 0f); }

        internal static Color Over(Color under, Color top, float cover)
        {
            float a = cover + under.a * (1f - cover);
            if (a <= 0f)
                return under;
            Color c = Color.Lerp(under, top, cover / a);
            c.a = a;
            return c;
        }

        internal static float Cover(float distance) { return Mathf.Clamp01(0.5f - distance); }

        internal static float RoundBox(float x, float y, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(x) - halfW + radius, qy = Mathf.Abs(y) - halfH + radius;
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        internal static float Polygon(Vector2[] p, float x, float y)
        {
            Vector2 at = new Vector2(x, y);
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                Vector2 e = p[j] - p[i], w = at - p[i];
                best = Mathf.Min(best, (w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude)).magnitude);
                if (p[i].y > y != p[j].y > y && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                    inside = !inside;
            }
            return inside ? -best : best;
        }

        // iki kat çözünürlükte çizer: büyük ekranda da keskin kalsın
        internal static Sprite Draw(int w, int h, Func<float, float, Color> paint)
        {
            const int k = 2;
            Texture2D t = new Texture2D(w * k, h * k, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < h * k; y++)
                for (int x = 0; x < w * k; x++)
                    t.SetPixel(x, y, paint((x + 0.5f) / k - w * 0.5f, (y + 0.5f) / k - h * 0.5f));
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w * k, h * k), Vector2.one * 0.5f, 100f * k);
        }
    }
}
