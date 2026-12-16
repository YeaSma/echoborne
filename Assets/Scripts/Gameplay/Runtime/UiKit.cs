using System.Collections.Generic;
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
            if (align == TextAnchor.MiddleLeft || align == TextAnchor.MiddleCenter || align == TextAnchor.MiddleRight)
            {
                for (int s = 0; s < 4; s++)
                    CapShift(font, (FontStyle)s);   // kurulumda ölç: yeniden çizim sırasında font dokusu büyümesin
                r.gameObject.AddComponent<MiddleText>();
            }
            return t;
        }

        // Legacy Text, Middle* hizada fontun satır kutusunu ortalar, harfleri değil. OS'tan gelen Segoe UI'da bu kutu harflerin
        // çok altına iner: rakam ve büyük harfler boyun ~%25'i kadar aşağı kayar (Palatino'da ~%2,5). Bu, "0H" bandının (rakam
        // ve büyük harf yüksekliği) merkezini kutunun merkezine getiren yukarı kaymayı, font boyunun oranı olarak verir.
        // Font ve biçem başına bir kez ölçülür; MiddleText uygular.
        private static readonly Dictionary<Font, float[]> capShift = new Dictionary<Font, float[]>();

        public static float CapShift(Font font, FontStyle style)
        {
            if (font == null)
                return 0f;
            float[] k;
            if (!capShift.TryGetValue(font, out k))
                capShift[font] = k = new[] { float.NaN, float.NaN, float.NaN, float.NaN };
            int i = Mathf.Clamp((int)style, 0, 3);
            if (!float.IsNaN(k[i]))
                return k[i];
            const int size = 100;
            TextGenerationSettings g = new TextGenerationSettings
            {
                font = font, fontSize = size, fontStyle = style, textAnchor = TextAnchor.MiddleCenter,
                generationExtents = new Vector2(1000f, 400f), pivot = new Vector2(0.5f, 0.5f), scaleFactor = 1f,
                color = Color.white, lineSpacing = 1f, richText = false, generateOutOfBounds = true,
                horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow
            };
            TextGenerator gen = new TextGenerator();
            gen.Populate("0H", g);
            IList<UIVertex> v = gen.verts;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int q = 0; q + 3 < v.Count; q += 4)
            {
                float a = Mathf.Min(v[q].position.y, v[q + 2].position.y), b = Mathf.Max(v[q].position.y, v[q + 2].position.y);
                if (b - a < 1f)
                    continue;   // boş dörtgen
                lo = Mathf.Min(lo, a);
                hi = Mathf.Max(hi, b);
            }
            return k[i] = lo < hi ? -(lo + hi) * 0.5f / size : 0f;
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

        // ---------------- tema: dövme demir ve pirinç (Emre, 2026-12-15: "hud oyun temasına uygun değil") ----------------
        // Düz yarı saydam kutu yerine: koyu, hafif dokulu levha; dövme demir bant, içinde ince pirinç çizgi, köşede levha ve perçin.
        // HUD, dükkân, hediye kartı aynı parçaları kullanır. Ölçüler 1080p referansında; çizim iki kat çözünürlükte (720p'de de keskin).

        public static readonly Color Iron = new Color(0.22f, 0.205f, 0.19f);
        public static readonly Color IronDark = new Color(0.06f, 0.055f, 0.05f);
        public static readonly Color Brass = new Color(0.8f, 0.62f, 0.36f);
        public static readonly Color BrassDark = new Color(0.36f, 0.25f, 0.13f);
        public static readonly Color Ember = new Color(1f, 0.55f, 0.16f);        // kor ve ocak ışığı
        public static readonly Color Engraved = new Color(0.17f, 0.1f, 0.05f);    // pirinç levhaya kazınmış yazı

        private static Sprite frame, plate, plaque, slab, rim;
        private static readonly System.Collections.Generic.Dictionary<int, Texture2D> faded = new System.Collections.Generic.Dictionary<int, Texture2D>();

        // çerçeve: kenarı 24 birim, içi boş (levha ayrı döşenir). Image.pixelsPerUnitMultiplier = 1/ölçek ile incelir.
        public static Sprite Frame
        {
            get
            {
                if (frame != null)
                    return frame;
                const float n = 64f;
                return frame = Paint(64, 64, 24f, false, (x, y) =>
                {
                    float fx = Mathf.Min(x, n - x), fy = Mathf.Min(y, n - y), e = Inset(fx, fy, 5f);
                    Color c = UiIcons.Clear(IronDark);
                    // dövme demir bant: dış kenarı ışık alır, içe doğru koyulaşır (ilk sürüm koyu zeminde kayboluyordu)
                    c = UiIcons.Over(c, Color.Lerp(Iron * 2f, Iron * 0.95f, Mathf.Clamp01(e / 9f)), Band(e, 0f, 9.5f));
                    c = UiIcons.Over(c, IronDark, Band(e, 0f, 1.2f));
                    c = UiIcons.Over(c, new Color(1f, 0.92f, 0.8f), 0.22f * Band(e, 1.7f, 2.7f));
                    c = UiIcons.Over(c, IronDark, Band(e, 8.3f, 9.8f));
                    c = UiIcons.Over(c, Color.Lerp(Brass * 1.15f, Brass * 0.8f, Mathf.Clamp01((e - 9.8f) / 3f)), Band(e, 9.8f, 12.8f));
                    c = UiIcons.Over(c, Color.black, 0.5f * Band(e, 12.8f, 15.5f));          // pirincin içe düşen gölgesi
                    // köşe levhası: pirinç kenarlı demir, ortasında perçin
                    float p = UiIcons.RoundBox(fx - 11f, fy - 11f, 11f, 11f, 3f);
                    c = UiIcons.Over(c, IronDark, UiIcons.Cover(p));
                    c = UiIcons.Over(c, Brass * 0.85f, UiIcons.Cover(p + 1.3f));
                    c = UiIcons.Over(c, Color.Lerp(Iron * 1.9f, Iron * 1.1f, Mathf.Clamp01((fy - 2f) / 18f)), UiIcons.Cover(p + 2.6f));
                    return Rivet(c, fx - 11f, fy - 11f, 4.6f);
                });
            }
        }

        // levha zemini: koyu, hafif dövülmüş doku; Image.Type.Tiled ile döşenir, gerilmez
        public static Sprite Plate
        {
            get
            {
                if (plate != null)
                    return plate;
                const int n = 128;
                Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
                System.Random r = new System.Random(7);
                float[,] a = Lattice(r, 8), b = Lattice(r, 32);
                Color base_ = new Color(0.075f, 0.068f, 0.062f);
                Color32[] px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float v = Sample(a, 8, x / (float)n, y / (float)n) * 0.7f + Sample(b, 32, x / (float)n, y / (float)n) * 0.3f;
                        Color c = base_ * (0.82f + 0.36f * v);
                        c.a = 1f;
                        px[y * n + x] = c;
                    }
                t.SetPixels32(px);
                t.Apply();
                return plate = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
            }
        }

        // pirinç levha: başlık ve "al" düğmesi; köşelerde perçin
        public static Sprite Plaque
        {
            get
            {
                if (plaque != null)
                    return plaque;
                const float n = 64f;
                return plaque = Paint(64, 64, 20f, false, (x, y) =>
                {
                    float fx = Mathf.Min(x, n - x), fy = Mathf.Min(y, n - y), e = Inset(fx, fy, 6f);
                    Color c = UiIcons.Over(UiIcons.Clear(BrassDark), BrassDark, UiIcons.Cover(-e));
                    Color face = Color.Lerp(Brass * 0.72f, Brass * 1.12f, y / n);
                    face.a = 1f;
                    c = UiIcons.Over(c, face, UiIcons.Cover(1.6f - e));
                    c = UiIcons.Over(c, new Color(1f, 0.92f, 0.72f, 0.45f), Band(e, 2.2f, 3.2f) * (y > n * 0.5f ? 1f : 0.25f));
                    return Rivet(c, fx - 7.5f, fy - 7.5f, 2.6f);
                });
            }
        }

        // demir levha: sayaç, tuş rozeti, kor yetmeyen düğme, simge kuyusu; kenarında ince pirinç
        public static Sprite Slab
        {
            get
            {
                if (slab != null)
                    return slab;
                const float n = 48f;
                return slab = Paint(48, 48, 14f, false, (x, y) =>
                {
                    float fx = Mathf.Min(x, n - x), fy = Mathf.Min(y, n - y), e = Inset(fx, fy, 6f);
                    Color c = UiIcons.Over(UiIcons.Clear(IronDark), IronDark, UiIcons.Cover(-e));
                    c = UiIcons.Over(c, Brass * 0.85f, Band(e, 1f, 2.8f));
                    Color face = Color.Lerp(IronDark * 1.4f, Iron * 0.9f, y / n);
                    face.a = 1f;
                    return UiIcons.Over(c, face, UiIcons.Cover(3.6f - e));
                });
            }
        }

        // daire çerçevesi: beceri, atılma ve iksir yuvaları; içi boş
        public static Sprite RimRing
        {
            get
            {
                if (rim != null)
                    return rim;
                return rim = Paint(96, 96, 0f, false, (x, y) =>
                {
                    float r = new Vector2(x - 48f, y - 48f).magnitude, e = 48f - r;
                    Color c = UiIcons.Clear(IronDark);
                    c = UiIcons.Over(c, Color.Lerp(Iron * 1.35f, Iron * 0.7f, Mathf.Clamp01(e / 6.5f)), Band(e, 0.2f, 6.5f));
                    c = UiIcons.Over(c, IronDark, Band(e, 0.2f, 1.2f));
                    c = UiIcons.Over(c, IronDark, Band(e, 6f, 7.4f));
                    return UiIcons.Over(c, Brass, Band(e, 7.4f, 10.4f));
                });
            }
        }

        // dövme demir çerçeveli, dokulu levha. scale çerçeveyi inceltir (1 = kart, 0,66 = HUD); alpha levhanın saydamlığı.
        public static Image Framed(RectTransform r, float scale, float alpha)
        {
            RectTransform bed = Fill("Levha", r);
            float inset = 3f * scale;
            bed.offsetMin = new Vector2(inset, inset);
            bed.offsetMax = new Vector2(-inset, -inset);
            Image p = Image(bed, Plate, new Color(1f, 1f, 1f, alpha));
            p.type = UnityEngine.UI.Image.Type.Tiled;
            Image f = Image(Fill("Cerceve", r), Frame, Color.white);
            f.pixelsPerUnitMultiplier = 1f / scale;
            return p;
        }

        // pirinç ya da demir levha; scale köşeleri küçültür
        public static Image Sheet(RectTransform r, Sprite sprite, float scale, Color tint)
        {
            Image i = Image(r, sprite, tint);
            i.pixelsPerUnitMultiplier = 1f / scale;
            return i;
        }

        // açık ve koyu zeminde okunsun: koyu kontur
        public static void Outline(Text t, float alpha = 0.85f)
        {
            UnityEngine.UI.Outline o = t.gameObject.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = new Color(0f, 0f, 0f, alpha);
            o.effectDistance = new Vector2(1.2f, -1.2f);
        }

        // pirince kazınmış yazı: koyu, altında ışık
        public static void Engrave(Text t)
        {
            t.color = Engraved;
            UnityEngine.UI.Shadow s = t.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            s.effectColor = new Color(1f, 0.93f, 0.75f, 0.45f);
            s.effectDistance = new Vector2(0f, -1.5f);
        }

        // Görselin sağ ve alt kenarı karta doğru yumuşakça söner (ilk ve son yüzde). Görsel değişince oran ve sönme kendiliğinden:
        // dosya okunabilir değilse olduğu gibi döner. Kaynak başına bir kez hesaplanır.
        public static Texture2D Faded(Texture2D src, float right, float bottom)
        {
            if (src == null || !src.isReadable)
                return src;
            Texture2D t;
            if (faded.TryGetValue(src.GetInstanceID(), out t) && t != null)
                return t;
            int w = src.width, h = src.height;
            Color32[] px = src.GetPixels32();
            for (int y = 0; y < h; y++)
            {
                float fy = Smooth(y / (h * bottom));
                for (int x = 0; x < w; x++)
                {
                    float f = fy * Smooth((w - 1 - x) / (w * right));
                    Color32 c = px[y * w + x];
                    c.a = (byte)(c.a * f);
                    px[y * w + x] = c;
                }
            }
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply(false, true);
            faded[src.GetInstanceID()] = t;
            return t;
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // e: dış kenardan içeri derinlik (köşe yuvarlak); fx, fy en yakın kenara uzaklık
        private static float Inset(float fx, float fy, float radius)
        {
            if (fx < radius && fy < radius)
                return radius - new Vector2(radius - fx, radius - fy).magnitude;
            return Mathf.Min(fx, fy);
        }

        // e, a ile b arasındaysa 1 (yumuşak kenarlı)
        private static float Band(float e, float a, float b) { return UiIcons.Cover(a - e) * UiIcons.Cover(e - b); }

        private static Color Rivet(Color c, float dx, float dy, float radius)
        {
            float d = new Vector2(dx, dy).magnitude - radius;
            c = UiIcons.Over(c, IronDark, UiIcons.Cover(d));
            c = UiIcons.Over(c, Color.Lerp(Brass * 1.2f, BrassDark, Mathf.Clamp01((d + radius) / radius)), UiIcons.Cover(d + 0.9f));
            return UiIcons.Over(c, new Color(1f, 0.95f, 0.8f, 0.7f), UiIcons.Cover(new Vector2(dx, dy).magnitude - radius * 0.3f));
        }

        // iki kat çözünürlükte çizer; border > 0 ise 9-dilim (birim cinsinden)
        private static Sprite Paint(int w, int h, float border, bool repeat, System.Func<float, float, Color> paint)
        {
            const int k = 2;
            Texture2D t = new Texture2D(w * k, h * k, TextureFormat.RGBA32, false)
            {
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            Color32[] px = new Color32[w * k * h * k];
            for (int y = 0; y < h * k; y++)
                for (int x = 0; x < w * k; x++)
                    px[y * w * k + x] = paint((x + 0.5f) / k, (y + 0.5f) / k);
            t.SetPixels32(px);
            t.Apply();
            float b = border * k;
            return Sprite.Create(t, new Rect(0, 0, w * k, h * k), Vector2.one * 0.5f, 100f * k, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        // döşenebilen değer gürültüsü: kafes kenarda sarar
        private static float[,] Lattice(System.Random r, int n)
        {
            float[,] g = new float[n, n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    g[x, y] = (float)r.NextDouble();
            return g;
        }

        private static float Sample(float[,] g, int n, float u, float v)
        {
            float x = u * n, y = v * n;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float tx = Smooth(x - x0), ty = Smooth(y - y0);
            int x1 = (x0 + 1) % n, y1 = (y0 + 1) % n;
            x0 %= n;
            y0 %= n;
            return Mathf.Lerp(Mathf.Lerp(g[x0, y0], g[x1, y0], tx), Mathf.Lerp(g[x0, y1], g[x1, y1], tx), ty);
        }
    }
}
