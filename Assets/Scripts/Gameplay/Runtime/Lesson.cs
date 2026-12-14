using System;
using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Durmuş oyunun üstündeki öğretici. Düzen Emre'nin çizimi: üst satır resim, fare, yazı; alt satır tuş, yazı, resim;
    // en altta sayfa noktaları ve ileri oku. Sayfalar koddan kurulur, resimler oyuncunun kendi modelinden çekilmiştir.
    public class Lesson : MonoBehaviour
    {
        private const float Enter = 0.22f, Leave = 0.1f, CloseTime = 0.15f;
        private const float Deaf = 0.35f;      // açılır açılmaz gelen tık savaştan kalmadır, sayfayı geçirmesin
        private const float RowGap = 330f, PictureW = 400f, PictureH = 290f;

        public static Lesson Current { get; private set; }

        private PlayerController player;
        private Action<RectTransform>[] pages;
        private PageFlow flow;
        private CanvasGroup all, pageGroup;
        private RectTransform page, next;
        private Image[] dots;
        private Image arrow, pill;
        private Text pillText;
        private float openedAt, pageAt, leavingAt = -1f, closedAt = -1f, nextScale = 1f;

        public int Page { get { return flow.Page; } }
        public int PageCount { get { return flow.Count; } }
        public bool Closed { get { return closedAt >= 0f; } }

        public static void Open(PlayerController player, Action<RectTransform>[] pages, string lastLabel)
        {
            if (Current != null)
                return;
            Lesson l = new GameObject("Ogretici").AddComponent<Lesson>();
            l.Build(player, pages, lastLabel);
        }

        // ---------------- sayfalar ----------------

        public static readonly Action<RectTransform>[] Basics =
        {
            p =>
            {
                Picture(p, new Vector2(-470f, RowGap * 0.5f), LessonArt.Load().Attack);
                Mouse(p, new Vector2(-80f, RowGap * 0.5f), UiIcons.LeftMouse);
                Words(p, new Vector2(60f, RowGap * 0.5f), "Saldırı", "Art arda üç vuruş, üçüncüsü ağır");
                UiIcons.Key(p, "Boşluk", new Vector2(-470f, -RowGap * 0.5f), new Vector2(330f, 84f), 32);
                Words(p, new Vector2(-230f, -RowGap * 0.5f), "Atılma", "O an hasar almazsın");
                Picture(p, new Vector2(470f, -RowGap * 0.5f), LessonArt.Load().Roll);
            },
            p =>
            {
                Picture(p, new Vector2(-470f, RowGap * 0.5f), LessonArt.Load().Spin);
                Mouse(p, new Vector2(-80f, RowGap * 0.5f), UiIcons.RightMouse);
                Words(p, new Vector2(60f, RowGap * 0.5f), "Dönen kesik", "Çevrendeki herkese vurur");
                float y = -RowGap * 0.5f;
                Vector2 key = Vector2.one * 78f;
                UiIcons.Key(p, "W", new Vector2(-470f, y + 45f), key, 32);
                UiIcons.Key(p, "A", new Vector2(-560f, y - 45f), key, 32);
                UiIcons.Key(p, "S", new Vector2(-470f, y - 45f), key, 32);
                UiIcons.Key(p, "D", new Vector2(-380f, y - 45f), key, 32);
                Words(p, new Vector2(-230f, y), "Yürü", "Fareyle nişan al");
                Picture(p, new Vector2(470f, y), LessonArt.Load().Run);
            },
        };

        public static readonly Action<RectTransform>[] Bow =
        {
            p =>
            {
                Picture(p, new Vector2(-400f, 110f), LessonArt.Load().Bow, 1.25f);
                UiIcons.Key(p, "Q", new Vector2(0f, 110f), Vector2.one * 108f, 46);
                Words(p, new Vector2(130f, 110f), "Silah değiştir", "Ruh yayı artık sende");
                Mouse(p, new Vector2(-400f, -230f), UiIcons.LeftMouse, 0.8f);
                Words(p, new Vector2(-300f, -230f), "Ok", "Uzaktan vurur");
                Mouse(p, new Vector2(170f, -230f), UiIcons.RightMouse, 0.8f);
                Words(p, new Vector2(270f, -230f), "Delici ok", "Sıradaki herkesi deler");
            },
        };

        private static void Picture(RectTransform parent, Vector2 pos, Texture2D image, float scale = 1f)
        {
            RectTransform r = UiKit.Rect("Resim", parent, Vector2.one * 0.5f, Vector2.one * 0.5f, pos, new Vector2(PictureW, PictureH) * scale);
            UiKit.Image(r, UiKit.Round, new Color(0.075f, 0.085f, 0.105f, 0.96f));
            RectTransform light = UiKit.Rect("Isik", r, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(PictureW, PictureH) * scale);
            Color c = UiKit.Spirit;
            c.a = 0.16f;
            UiKit.Image(light, UiKit.Soft, c);
            RawImage i = UiKit.Fill("Karakter", r).gameObject.AddComponent<RawImage>();
            i.texture = image;
            i.raycastTarget = false;
            UiKit.Image(UiKit.Fill("Cerceve", r), UiKit.Ring, new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.28f));
        }

        private static void Mouse(RectTransform parent, Vector2 pos, Sprite sprite, float scale = 1f)
        {
            UiKit.Image(UiKit.Rect("Fare", parent, Vector2.one * 0.5f, Vector2.one * 0.5f, pos, new Vector2(124f, 180f) * scale), sprite, Color.white);
        }

        // pos: yazının sol ortası
        private static void Words(RectTransform parent, Vector2 pos, string title, string note)
        {
            Vector2 left = new Vector2(0f, 0.5f);
            UiKit.Label(UiKit.Rect("Baslik", parent, Vector2.one * 0.5f, left, pos + Vector2.up * 24f, new Vector2(560f, 60f)), title, UiKit.Title, 46, UiKit.Ink, TextAnchor.MiddleLeft);
            UiKit.Label(UiKit.Rect("Not", parent, Vector2.one * 0.5f, left, pos + Vector2.down * 28f, new Vector2(560f, 40f)), note, UiKit.Body, 26, UiKit.Dim, TextAnchor.MiddleLeft);
        }

        // ---------------- kuruluş ve akış ----------------

        private void Awake()
        {
            Current = this;
            GameFreeze.Hold(this);
        }

        private void OnDestroy()
        {
            GameFreeze.Release(this);
            if (Current == this)
                Current = null;
        }

        private void Build(PlayerController who, Action<RectTransform>[] list, string lastLabel)
        {
            player = who;
            pages = list;
            flow = new PageFlow(list.Length);
            openedAt = Time.unscaledTime;
            RectTransform canvas = UiKit.Canvas("Canvas", transform, 80).GetComponent<RectTransform>();
            all = canvas.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(UiKit.Fill("Karartma", canvas), null, new Color(0.01f, 0.012f, 0.018f, 0.8f));

            Vector2 bottom = new Vector2(0.5f, 0f), mid = Vector2.one * 0.5f;
            bool many = list.Length > 1;
            dots = new Image[many ? list.Length : 0];
            for (int i = 0; i < dots.Length; i++)
                dots[i] = UiKit.Image(UiKit.Rect("Nokta", canvas, bottom, mid, new Vector2((i - (dots.Length - 1) * 0.5f) * 38f, 104f), Vector2.one * 16f), UiKit.Disc, UiKit.Ink);
            next = UiKit.Rect("Ileri", canvas, bottom, mid, new Vector2(many ? 330f : 0f, 104f), new Vector2(190f, 88f));
            arrow = UiKit.Image(UiKit.Rect("Ok", next, mid, mid, Vector2.zero, new Vector2(95f, 75f)), UiIcons.Arrow, UiKit.Ink);
            RectTransform pr = UiKit.Rect("Son", next, mid, mid, Vector2.zero, new Vector2(190f, 66f));
            pill = UiKit.Image(pr, UiKit.Round, UiKit.Spirit);
            pillText = UiKit.Label(UiKit.Fill("Yazi", pr), lastLabel, UiKit.Body, 30, new Color(0.04f, 0.07f, 0.1f), TextAnchor.MiddleCenter);
            pillText.fontStyle = FontStyle.Bold;
            ShowPage();
            Animate();
        }

        private void ShowPage()
        {
            if (page != null)
                Destroy(page.gameObject);
            page = UiKit.Rect("Sayfa " + (flow.Page + 1), all.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            pageGroup = page.gameObject.AddComponent<CanvasGroup>();
            pages[flow.Page](page);
            pageAt = Time.unscaledTime;
            leavingAt = -1f;
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].color = i == flow.Page ? UiKit.Spirit : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.3f);
                dots[i].rectTransform.sizeDelta = Vector2.one * (i == flow.Page ? 20f : 14f);
            }
            arrow.gameObject.SetActive(!flow.Last);
            pill.gameObject.SetActive(flow.Last);
        }

        public void Next()
        {
            if (Closed)
                return;
            if (leavingAt >= 0f)
                ShowPage();   // hızlı basan beklemez
            flow.Next();
            nextScale = 0.92f;
            if (flow.Done)
            {
                closedAt = Time.unscaledTime;
                GameFreeze.Release(this);   // oyun hemen yürür, ekran üstünde söner
            }
            else
                leavingAt = Time.unscaledTime;
        }

        private void Update()
        {
            if (player == null || !player.RestartsRun)
            {
                Destroy(gameObject);
                return;
            }
            if (!Closed && Time.unscaledTime - openedAt > Deaf && UiInput.Next)
                Next();
            if (leavingAt >= 0f && Time.unscaledTime - leavingAt >= Leave)
                ShowPage();
            Animate();
            if (Closed && Time.unscaledTime - closedAt >= CloseTime)
                Destroy(gameObject);
        }

        private void Animate()
        {
            float now = Time.unscaledTime, open = UiKit.EaseOut((now - openedAt) / Enter);
            all.alpha = Closed ? 1f - Mathf.Clamp01((now - closedAt) / CloseTime) : open;
            float k = UiKit.EaseOut((now - pageAt) / Enter), gone = leavingAt >= 0f ? Mathf.Clamp01((now - leavingAt) / Leave) : 0f;
            bool first = flow.Page == 0 && leavingAt < 0f;
            pageGroup.alpha = k * (1f - gone);
            page.localScale = Vector3.one * (first ? Mathf.Lerp(0.95f, 1f, k) : 1f);
            page.anchoredPosition = new Vector2((first ? 0f : 36f * (1f - k)) - 24f * gone, 60f);

            UnityEngine.InputSystem.Mouse m = UnityEngine.InputSystem.Mouse.current;
            bool over = m != null && RectTransformUtility.RectangleContainsScreenPoint(next, m.position.ReadValue(), null);
            nextScale = Mathf.MoveTowards(nextScale, over ? 1.06f : 1f, Time.unscaledDeltaTime * 0.9f);
            next.localScale = Vector3.one * nextScale;
        }
    }
}
