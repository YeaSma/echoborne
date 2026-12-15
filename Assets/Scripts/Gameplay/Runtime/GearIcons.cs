using System.Collections.Generic;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oyuncu arayüzünün ve dükkânın simgeleri: kılıç, yay, dönen kesik, delici ok, atılma, iksir şişesi, kor.
    // UiIcons gibi uzaklık fonksiyonuyla çizilir; beyazdır, Image.color ile boyanır (şişe ve kor kendi rengindedir).
    public static class GearIcons
    {
        // dükkân rafındaki şişelerin renkleri (DungeonKit.PotionShelf): kırmızı Öfke, mavi Rüzgâr, yeşil Taş Deri
        public static readonly Color[] PotionColors =
        {
            new Color(0.9f, 0.08f, 0.06f), new Color(0.12f, 0.45f, 1f), new Color(0.15f, 0.75f, 0.25f),
        };
        public static readonly string[] PotionNames = { "Öfke", "Rüzgâr", "Taş Deri" };
        public static readonly Color Ember = new Color(1f, 0.55f, 0.16f);

        private static Sprite sword, bow, spin, pierce, dash, ember, ring, disc, space;
        private static readonly Dictionary<int, Sprite> bottles = new Dictionary<int, Sprite>();

        public static Color Potion(Potion p) { return PotionColors[(int)p]; }

        // çapraz duran kılıç: uç sağ üstte
        public static Sprite Sword
        {
            get
            {
                if (sword != null)
                    return sword;
                Vector2 tip = new Vector2(30f, 30f), guard = new Vector2(-14f, -14f), dir = (tip - guard).normalized, side = new Vector2(-dir.y, dir.x);
                Vector2[] blade = { guard + side * 5.5f, tip - dir * 9f + side * 5.5f, tip, tip - dir * 9f - side * 5.5f, guard - side * 5.5f };
                return sword = UiIcons.Draw(80, 80, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float d = UiIcons.Polygon(blade, x, y);
                    d = Mathf.Min(d, Segment(p, guard + side * 13f, guard - side * 13f) - 3.6f);         // kabza siperi
                    d = Mathf.Min(d, Segment(p, guard, guard - dir * 15f) - 3.4f);                       // sap
                    d = Mathf.Min(d, (p - (guard - dir * 19f)).magnitude - 5f);                         // topuz
                    return White(d);
                });
            }
        }

        // yay: sola bakan kavis, sağda kiriş, ortada ok
        public static Sprite Bow
        {
            get
            {
                if (bow != null)
                    return bow;
                return bow = UiIcons.Draw(80, 80, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y), c = new Vector2(18f, 0f);
                    float arc = Mathf.Abs((p - c).magnitude - 34f) - 3.8f;
                    if (x > c.x - 6f) arc = 1000f;                                                     // yalnız sol yarı
                    float tips = Mathf.Min((p - new Vector2(8f, 32f)).magnitude, (p - new Vector2(8f, -32f)).magnitude) - 4f;
                    float str = Segment(p, new Vector2(8f, 31f), new Vector2(8f, -31f)) - 1.4f;
                    float shaft = Segment(p, new Vector2(-24f, 0f), new Vector2(24f, 0f)) - 2f;
                    Vector2[] head = { new Vector2(-34f, 0f), new Vector2(-22f, 7f), new Vector2(-22f, -7f) };
                    float d = Mathf.Min(Mathf.Min(arc, tips), Mathf.Min(str, Mathf.Min(shaft, UiIcons.Polygon(head, x, y))));
                    return White(d);
                });
            }
        }

        // dönen kesik: kendi çevresinde dönen yay ve ucunda ok başı
        public static Sprite Spin
        {
            get
            {
                if (spin != null)
                    return spin;
                return spin = UiIcons.Draw(80, 80, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float a = Mathf.Atan2(y, x) * Mathf.Rad2Deg;                                       // -180..180
                    float along = Mathf.Repeat(a - 100f, 360f);                                        // kavis 100°'den başlar
                    float w = Mathf.Lerp(1.5f, 5.5f, along / 290f);                                    // kuyruktan başa kalınlaşır
                    float arc = along < 290f ? Mathf.Abs(p.magnitude - 25f) - w : 1000f;
                    Vector2 end = Rot(new Vector2(25f, 0f), 100f + 290f);
                    Vector2 tangent = Rot(new Vector2(0f, 1f), 100f + 290f);
                    Vector2 n = end.normalized;
                    Vector2[] head = { end + tangent * 14f, end + n * 11f - tangent * 2f, end - n * 11f - tangent * 2f };
                    float d = Mathf.Min(arc, UiIcons.Polygon(head, x, y));
                    d = Mathf.Min(d, p.magnitude - 4.5f);                                              // ortadaki oyuncu
                    return White(d);
                });
            }
        }

        // delici ok: uzun gövde, iri baş, arkada iz çizgileri
        public static Sprite Pierce
        {
            get
            {
                if (pierce != null)
                    return pierce;
                Vector2[] head = { new Vector2(36f, 0f), new Vector2(14f, 13f), new Vector2(19f, 0f), new Vector2(14f, -13f) };
                return pierce = UiIcons.Draw(80, 80, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float d = Mathf.Min(UiIcons.Polygon(head, x, y), Segment(p, new Vector2(-26f, 0f), new Vector2(18f, 0f)) - 2.6f);
                    d = Mathf.Min(d, Segment(p, new Vector2(-34f, 9f), new Vector2(-24f, 2f)) - 2.2f);   // tüyler
                    d = Mathf.Min(d, Segment(p, new Vector2(-34f, -9f), new Vector2(-24f, -2f)) - 2.2f);
                    d = Mathf.Min(d, Segment(p, new Vector2(-6f, 14f), new Vector2(6f, 14f)) - 1.6f);     // delip geçtiği iz
                    d = Mathf.Min(d, Segment(p, new Vector2(-6f, -14f), new Vector2(6f, -14f)) - 1.6f);
                    return White(d);
                });
            }
        }

        // atılma: çift köşeli ok ve arkasında hız çizgileri
        public static Sprite Dash
        {
            get
            {
                if (dash != null)
                    return dash;
                return dash = UiIcons.Draw(80, 80, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float d = 1000f;
                    foreach (float ox in new[] { 2f, 20f })
                        d = Mathf.Min(d, Mathf.Min(Segment(p, new Vector2(ox - 10f, 16f), new Vector2(ox + 6f, 0f)),
                            Segment(p, new Vector2(ox - 10f, -16f), new Vector2(ox + 6f, 0f))) - 4.2f);
                    d = Mathf.Min(d, Segment(p, new Vector2(-34f, 8f), new Vector2(-16f, 8f)) - 2f);
                    d = Mathf.Min(d, Segment(p, new Vector2(-30f, -8f), new Vector2(-16f, -8f)) - 2f);
                    d = Mathf.Min(d, Segment(p, new Vector2(-38f, 0f), new Vector2(-18f, 0f)) - 2f);
                    return White(d);
                });
            }
        }

        // yuvarlak gövdeli şişe: sıvı kendi renginde, cam kenarı, mantar tıpa ve parıltı
        public static Sprite Bottle(Potion p)
        {
            Sprite s;
            if (bottles.TryGetValue((int)p, out s) && s != null)
                return s;
            Color liquid = Potion(p), glass = new Color(0.86f, 0.92f, 0.95f), cork = new Color(0.55f, 0.38f, 0.22f);
            Color deep = Color.Lerp(liquid, Color.black, 0.35f), bright = Color.Lerp(liquid, Color.white, 0.35f);
            s = UiIcons.Draw(80, 96, (x, y) =>
            {
                Vector2 q = new Vector2(x, y), c = new Vector2(0f, -14f);
                float body = (q - c).magnitude - 28f;
                float neck = UiIcons.RoundBox(x, y - 22f, 9f, 14f, 3f);
                float flask = Mathf.Min(body, neck);
                float lip = UiIcons.RoundBox(x, y - 35f, 12f, 3.5f, 3f);
                float corkD = UiIcons.RoundBox(x, y - 42f, 8f, 6f, 2.5f);
                float inside = Mathf.Max(body + 4f, y - (-14f + 10f + Mathf.Sin(x * 0.25f) * 1.5f));   // sıvı gövdenin üst kısmına dek
                Color col = UiIcons.Over(UiIcons.Clear(glass), new Color(glass.r, glass.g, glass.b, 0.22f), Cover(flask));
                col = UiIcons.Over(col, Color.Lerp(deep, bright, Mathf.Clamp01((y + 40f) / 52f)), Cover(inside));
                col = UiIcons.Over(col, new Color(glass.r, glass.g, glass.b, 0.9f), Cover(Mathf.Abs(flask + 1.6f) - 1.6f));   // cam kenarı
                col = UiIcons.Over(col, glass, Cover(lip));
                col = UiIcons.Over(col, cork, Cover(corkD));
                float shine = UiIcons.RoundBox(x + 13f, y + 6f, 3f, 8f, 3f);
                return UiIcons.Over(col, new Color(1f, 1f, 1f, 0.75f), Cover(shine));
            });
            bottles[(int)p] = s;
            return s;
        }

        // kor taşı: yamuk, içi yanan elmas
        public static Sprite EmberStone
        {
            get
            {
                if (ember != null)
                    return ember;
                Vector2[] outer = { new Vector2(0f, 30f), new Vector2(22f, 6f), new Vector2(14f, -26f), new Vector2(-14f, -24f), new Vector2(-24f, 4f) };
                Vector2[] core = { new Vector2(0f, 18f), new Vector2(11f, 4f), new Vector2(6f, -14f), new Vector2(-8f, -12f), new Vector2(-12f, 3f) };
                Color crust = new Color(0.22f, 0.1f, 0.05f), hot = new Color(1f, 0.82f, 0.4f);
                return ember = UiIcons.Draw(64, 64, (x, y) =>
                {
                    float o = UiIcons.Polygon(outer, x, y), c = UiIcons.Polygon(core, x, y);
                    Color col = UiIcons.Over(UiIcons.Clear(crust), Ember, Cover(o));
                    col = UiIcons.Over(col, crust, Cover(Mathf.Abs(o + 2f) - 2f) * 0.8f);
                    return UiIcons.Over(col, hot, Cover(c) * Mathf.Clamp01(0.6f + 0.4f * (-c / 8f)));
                });
            }
        }

        // boşluk tuşu işareti (␣): HUD rozetinde "Boşluk" yazısı daireden taşıyordu
        public static Sprite SpaceBar
        {
            get
            {
                if (space != null)
                    return space;
                return space = UiIcons.Draw(48, 24, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float d = Segment(p, new Vector2(-16f, -5f), new Vector2(16f, -5f));
                    d = Mathf.Min(d, Segment(p, new Vector2(-16f, -5f), new Vector2(-16f, 6f)));
                    d = Mathf.Min(d, Segment(p, new Vector2(16f, -5f), new Vector2(16f, 6f)));
                    return White(d - 2.6f);
                });
            }
        }

        // kalın halka: bekleme ve süre göstergesi (Image.Type.Filled ile dolar)
        public static Sprite Ring
        {
            get
            {
                if (ring != null)
                    return ring;
                return ring = UiIcons.Draw(96, 96, (x, y) => White(Mathf.Abs(new Vector2(x, y).magnitude - 43f) - 4f));
            }
        }

        // keskin kenarlı yuvarlak (UiKit.Disc'ten küçük dokulu ama yumuşak kenarlı)
        public static Sprite Disc
        {
            get
            {
                if (disc != null)
                    return disc;
                return disc = UiIcons.Draw(96, 96, (x, y) => White(new Vector2(x, y).magnitude - 47f));
            }
        }

        private static Color White(float d) { return new Color(1f, 1f, 1f, Cover(d)); }
        private static float Cover(float d) { return Mathf.Clamp01(0.5f - d); }

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 e = b - a, w = p - a;
            return (w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude)).magnitude;
        }

        private static Vector2 Rot(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
