using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Ana menü ve pause menüsünün satırları: düğme, kaydırıcı, anahtar. Koddan kurulur, EventSystem yoktur:
    // odağı ve basışı sahibi menü verir, satır yalnız kendini çizer. Odak 150 ms'de gelir, basınca 0,97'ye iner.
    public abstract class MenuRow
    {
        protected const float FocusTime = 0.15f, PressTime = 0.16f;

        public RectTransform Root { get; protected set; }
        protected float focus, press;

        public float Focus01 { get { return focus; } }

        public bool Contains(Vector2 screen, Camera cam)
        {
            return Root.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(Root, screen, cam);
        }

        public void Pressed() { press = 1f; }

        public void Tick(bool focused, float dt)
        {
            focus = Mathf.MoveTowards(focus, focused ? 1f : 0f, dt / FocusTime);
            press = Mathf.MoveTowards(press, 0f, dt / PressTime);
            Root.localScale = Vector3.one * Mathf.Lerp(1f, 0.97f, Mathf.Sin(press * Mathf.PI * 0.5f));
            Draw(UiKit.EaseOut(focus), dt);
        }

        protected abstract void Draw(float f, float dt);

        protected static Color Alpha(Color c, float a) { c.a = a; return c; }

        // satırın zemini: odakta koyulaşır, çerçevesi ruh rengine döner, solda ince bir ışık çizgisi belirir
        protected Image back, frame, mark;

        protected void Frame(RectTransform r)
        {
            back = UiKit.Image(UiKit.Fill("Zemin", r), UiKit.Round, Alpha(UiKit.Panel, 0f));
            frame = UiKit.Image(UiKit.Fill("Cerceve", r), UiKit.Ring, Alpha(UiKit.Ink, 0.1f));
            // soldan sızan yumuşak ışık
            RectTransform m = UiKit.Rect("Isik", r, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(100f, 0f), new Vector2(220f, r.sizeDelta.y));
            mark = UiKit.Image(m, UiKit.Soft, Alpha(UiKit.Spirit, 0f));
            mark.transform.SetSiblingIndex(1);
        }

        protected void DrawFrame(float f)
        {
            back.color = Color.Lerp(Alpha(UiKit.Panel, 0.3f), new Color(0.07f, 0.1f, 0.13f, 0.9f), f);
            frame.color = Color.Lerp(Alpha(UiKit.Ink, 0.12f), Alpha(UiKit.Spirit, 0.8f), f);
            mark.color = Alpha(UiKit.Spirit, 0.22f * f);
        }
    }

    // başlık ve altında küçük açıklama
    public class MenuButton : MenuRow
    {
        private readonly Text title, note;

        public MenuButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, string description, int labelSize = 38)
        {
            Root = UiKit.Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            Frame(Root);
            bool two = !string.IsNullOrEmpty(description);
            Vector2 left = new Vector2(0f, 0.5f);
            title = UiKit.Label(UiKit.Rect("Baslik", Root, left, left, new Vector2(40f, two ? 17f : 0f), new Vector2(size.x - 70f, 50f)),
                label, UiKit.Title, labelSize, UiKit.Ink, TextAnchor.MiddleLeft);
            if (two)
                note = UiKit.Label(UiKit.Rect("Not", Root, left, left, new Vector2(41f, -24f), new Vector2(size.x - 70f, 34f)),
                    description, UiKit.Body, 21, UiKit.Dim, TextAnchor.MiddleLeft);
        }

        protected override void Draw(float f, float dt)
        {
            DrawFrame(f);
            title.color = Color.Lerp(Alpha(UiKit.Ink, 0.72f), UiKit.Ink, f);
            title.rectTransform.anchoredPosition = new Vector2(40f + 8f * f, title.rectTransform.anchoredPosition.y);
            if (note != null)
                note.color = Alpha(UiKit.Ink, Mathf.Lerp(0.45f, 0.8f, f));
        }
    }

    // ses düzeyi: sola-sağa ya da sürükleyerek
    public class MenuSlider : MenuRow
    {
        private const float TrackWidth = 300f;
        private readonly Text label, shown;
        private readonly RectTransform track, fill, knob;
        private readonly Image fillImage, knobImage;

        public float Value { get; set; }

        public MenuSlider(Transform parent, string name, Vector2 pos, Vector2 size, string text)
        {
            Root = UiKit.Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            Frame(Root);
            Vector2 left = new Vector2(0f, 0.5f), right = new Vector2(1f, 0.5f);
            label = UiKit.Label(UiKit.Rect("Ad", Root, left, left, new Vector2(40f, 0f), new Vector2(220f, 44f)), text, UiKit.Body, 28, UiKit.Ink, TextAnchor.MiddleLeft);
            shown = UiKit.Label(UiKit.Rect("Deger", Root, right, right, new Vector2(-28f, 0f), new Vector2(80f, 40f)), "", UiKit.Body, 24, UiKit.Dim, TextAnchor.MiddleRight);
            track = UiKit.Rect("Yol", Root, right, right, new Vector2(-122f, 0f), new Vector2(TrackWidth, 8f));
            UiKit.Image(track, UiKit.Round, Alpha(UiKit.Ink, 0.16f));
            fill = UiKit.Rect("Dolu", track, left, left, Vector2.zero, new Vector2(0f, 8f));
            fillImage = UiKit.Image(fill, UiKit.Round, UiKit.Spirit);
            knob = UiKit.Rect("Tutamak", track, left, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 24f);
            knobImage = UiKit.Image(knob, UiKit.Disc, UiKit.Ink);
        }

        // fare tutamağı sürüklerken: ekrandaki x yoldaki değere
        public float ValueAt(Vector2 screen, Camera cam)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, cam, out local);
            return Mathf.Clamp01(local.x / track.rect.width + track.pivot.x);
        }

        protected override void Draw(float f, float dt)
        {
            DrawFrame(f);
            label.color = Color.Lerp(Alpha(UiKit.Ink, 0.72f), UiKit.Ink, f);
            fill.sizeDelta = new Vector2(Mathf.Max(8f, TrackWidth * Value), 8f);
            fillImage.color = Color.Lerp(Alpha(UiKit.Spirit, 0.55f), UiKit.Spirit, f);
            knob.anchoredPosition = new Vector2(TrackWidth * Value, 0f);
            knob.sizeDelta = Vector2.one * Mathf.Lerp(20f, 26f, f);
            knobImage.color = Color.Lerp(Alpha(UiKit.Ink, 0.8f), Color.white, f);
            shown.text = "%" + Mathf.RoundToInt(Value * 100f);
        }
    }

    // açık/kapalı
    public class MenuToggle : MenuRow
    {
        private readonly Text label, shown;
        private readonly RectTransform knob;
        private readonly Image body;
        private float slide;

        public bool On { get; set; }
        public void Snap() { slide = On ? 1f : 0f; }   // açılışta kaymadan yerinde

        public MenuToggle(Transform parent, string name, Vector2 pos, Vector2 size, string text)
        {
            Root = UiKit.Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            Frame(Root);
            Vector2 left = new Vector2(0f, 0.5f), right = new Vector2(1f, 0.5f), mid = Vector2.one * 0.5f;
            label = UiKit.Label(UiKit.Rect("Ad", Root, left, left, new Vector2(40f, 0f), new Vector2(320f, 44f)), text, UiKit.Body, 28, UiKit.Ink, TextAnchor.MiddleLeft);
            shown = UiKit.Label(UiKit.Rect("Deger", Root, right, right, new Vector2(-138f, 0f), new Vector2(120f, 40f)), "", UiKit.Body, 24, UiKit.Dim, TextAnchor.MiddleRight);
            RectTransform sw = UiKit.Rect("Anahtar", Root, right, right, new Vector2(-28f, 0f), new Vector2(84f, 42f));
            body = UiKit.Image(sw, UiKit.Round, UiKit.Spirit);
            knob = UiKit.Rect("Tutamak", sw, mid, mid, Vector2.zero, Vector2.one * 32f);
            UiKit.Image(knob, UiKit.Disc, UiKit.Ink);
            slide = 1f;
        }

        protected override void Draw(float f, float dt)
        {
            DrawFrame(f);
            label.color = Color.Lerp(Alpha(UiKit.Ink, 0.72f), UiKit.Ink, f);
            slide = Mathf.MoveTowards(slide, On ? 1f : 0f, dt / 0.15f);
            float k = Mathf.SmoothStep(0f, 1f, slide);
            knob.anchoredPosition = new Vector2(Mathf.Lerp(-21f, 21f, k), 0f);
            body.color = Color.Lerp(Alpha(UiKit.Ink, 0.18f), UiKit.Spirit, k);
            shown.text = On ? "Açık" : "Kapalı";
        }
    }
}
