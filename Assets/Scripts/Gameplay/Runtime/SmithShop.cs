using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Demirci dükkânı (Emre: "silahlar ona götürülüp parayla geliştirilir"): solda silah kademeleri, sağda iksirler.
    // Demirciyle konuşma bitince açılır, oyun durur. Fare, klavye ve gamepad: W/S seç, A/D sütun, Enter al; Esc, E, sağ tık kapatır.
    // Kapatan basış oyuna geçmez (GameFreeze.BlocksInput). Yalnız klavye-fare oyuncusunda; bot ve batch koşuda hiç açılmaz.
    public class SmithShop : MonoBehaviour
    {
        public const int Rows = 5;   // 0 kılıç, 1 yay, 2 Öfke, 3 Rüzgâr, 4 Taş Deri
        private const float Enter = 0.2f, Leave = 0.12f, Deaf = 0.25f, Width = 1300f, Height = 740f;

        public static bool ForceInBatch { get; set; }      // test ve kare çekimi için
        public static SmithShop Current { get; private set; }

        private class Row
        {
            public RectTransform Root, Button;
            public Image Focus, ButtonFill, Flash;
            public Text Price, Note, Name, Now, Next;
            public Image[] Dots;
            public RawImage Picture;
            public CanvasGroup ButtonGroup;
            public float FlashAt = -10f, ShakeAt = -10f;
        }

        private readonly Row[] rows = new Row[Rows];
        private PlayerController player;
        private CanvasGroup all;
        private RectTransform card;
        private Text embers;
        private RectTransform emberPill;
        private Vector2 lastMouse;
        private float openedAt, closedAt = -1f, paidAt = -10f;
        private int focus;

        public Canvas Canvas { get; private set; }
        public bool Closed { get { return closedAt >= 0f; } }
        public int Focus { get { return focus; } }
        public string Note(int row) { return rows[row].Note.text; }
        public string Price(int row) { return rows[row].Price.text; }
        public float ButtonAlpha(int row) { return rows[row].ButtonGroup.alpha; }
        public RectTransform ButtonRect(int row) { return rows[row].Button; }

        public static bool Allowed(PlayerController p) { return p != null && p.RestartsRun && (ForceInBatch || !Application.isBatchMode); }

        public static SmithShop Show(PlayerController p)
        {
            if (!Allowed(p) || Current != null)
                return null;
            SmithShop s = new GameObject("Demirci Dukkani").AddComponent<SmithShop>();
            s.player = p;
            s.Refresh();
            return s;
        }

        // ---------------- alım ----------------

        public Deal Buy(int row)
        {
            RunProgress run = RunProgress.Current;
            Deal d = row < 2 ? Smithy.Upgrade(run, row == 0 ? Gear.Sword : Gear.Bow) : Smithy.Buy(run, (Potion)(row - 2));
            Row r = rows[row];
            if (d == Deal.Ok)
            {
                r.FlashAt = paidAt = Time.unscaledTime;
                GameSound.Play(Sfx.Isabet, player.transform.position, 1.35f);
            }
            else
            {
                r.ShakeAt = Time.unscaledTime;
                GameSound.Play(Sfx.Don, player.transform.position, 0.7f);
            }
            Refresh();
            return d;
        }

        public void Close()
        {
            if (Closed)
                return;
            closedAt = Time.unscaledTime;
            GameFreeze.Release(this);   // oyun hemen yürür; kapatan basış bu karede oyuna geçmez
        }

        private void Refresh()
        {
            RunProgress run = RunProgress.Current;
            embers.text = run.Embers + " kor";
            for (int i = 0; i < Rows; i++)
            {
                Row r = rows[i];
                Deal d;
                int price;
                if (i < 2)
                {
                    Gear g = i == 0 ? Gear.Sword : Gear.Bow;
                    int level = run.Level(g);
                    d = Smithy.CanUpgrade(run, g);
                    price = Smithy.UpgradePrice(level);
                    for (int k = 0; k < r.Dots.Length; k++)
                        r.Dots[k].color = k < level ? UiKit.Gold : new Color(1f, 1f, 1f, 0.16f);
                    r.Now.text = level > 0 ? "Şimdi: hasar " + Smithy.PercentText(Smithy.Bonus(g, level)) : "Şimdi: dövüldüğü gibi";
                    r.Next.text = level < Smithy.MaxLevel ? "Sonraki: hasar " + Smithy.PercentText(Smithy.Bonus(g, level + 1)) : "Daha iyisi dövülmez.";
                    if (d == Deal.Locked)
                    {
                        r.Now.text = "Sandıkta duruyor.";
                        r.Next.text = "Önce zindandan yayı al.";
                    }
                    r.Picture.color = d == Deal.Locked ? new Color(0.35f, 0.35f, 0.38f, 0.55f) : Color.white;
                }
                else
                {
                    Potion p = (Potion)(i - 2);
                    d = Smithy.CanBuy(run, p);
                    price = Smithy.PotionPrice;
                    for (int k = 0; k < r.Dots.Length; k++)
                        r.Dots[k].color = k < run.Belt.Count(p) ? GearIcons.Potion(p) : new Color(1f, 1f, 1f, 0.16f);
                    r.Now.text = "Çantada " + run.Belt.Count(p) + " / " + PotionBelt.MaxCarry;
                }
                bool buyable = d == Deal.Ok || d == Deal.Poor;
                r.Button.gameObject.SetActive(buyable);
                r.Price.text = price + " kor";
                r.ButtonGroup.alpha = d == Deal.Ok ? 1f : 0.38f;
                r.ButtonFill.color = d == Deal.Ok ? UiKit.Gold : new Color(0.3f, 0.28f, 0.25f);
                r.Note.text = d == Deal.Poor ? "kor yetmiyor" : d == Deal.Top ? "en üst kademe" : d == Deal.Full ? "çanta dolu" : "";
                r.Note.color = d == Deal.Poor ? new Color(1f, 0.55f, 0.45f, 0.9f) : UiKit.Dim;
            }
        }

        // ---------------- kurulum ----------------

        private void Awake()
        {
            Current = this;
            GameFreeze.Hold(this);
            openedAt = Time.unscaledTime;
            if (Mouse.current != null)
                lastMouse = Mouse.current.position.ReadValue();
            Build();
            Animate();
        }

        private void OnDestroy()
        {
            GameFreeze.Release(this);
            if (Current == this)
                Current = null;
        }

        private void Build()
        {
            Vector2 mid = Vector2.one * 0.5f, top = new Vector2(0.5f, 1f), left = new Vector2(0f, 0.5f);
            Canvas = UiKit.Canvas("Canvas", transform, 80);
            RectTransform root = UiKit.Fill("Dukkan", Canvas.transform);
            all = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(UiKit.Fill("Karartma", root), null, new Color(0.01f, 0.012f, 0.018f, 0.62f));
            UiKit.Image(UiKit.Rect("Isik", root, mid, mid, new Vector2(0f, 20f), new Vector2(1900f, 1200f)), UiKit.Soft, Alpha(UiKit.Gold, 0.1f));

            card = UiKit.Rect("Kart", root, mid, mid, new Vector2(0f, 6f), new Vector2(Width, Height));
            UiKit.Image(card, UiKit.Round, Alpha(UiKit.Panel, 0.97f));
            UiKit.Image(UiKit.Fill("Cerceve", card), UiKit.Ring, Alpha(UiKit.Gold, 0.42f));

            Text title = UiKit.Label(UiKit.Rect("Baslik", card, new Vector2(0f, 1f), left, new Vector2(64f, -62f), new Vector2(600f, 70f)),
                "Demirci", UiKit.Title, 56, UiKit.Gold, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            UiKit.Label(UiKit.Rect("Soz", card, new Vector2(0f, 1f), left, new Vector2(300f, -66f), new Vector2(560f, 40f)),
                "Kor getir, ağzını açayım.", UiKit.Body, 24, UiKit.Dim, TextAnchor.MiddleLeft).fontStyle = FontStyle.Italic;

            emberPill = UiKit.Rect("Kor", card, Vector2.one, new Vector2(1f, 0.5f), new Vector2(-56f, -62f), new Vector2(196f, 54f));
            UiKit.Image(emberPill, UiKit.Round, new Color(0.12f, 0.07f, 0.04f, 0.95f));
            UiKit.Image(UiKit.Fill("Cerceve", emberPill), UiKit.Ring, new Color(1f, 0.55f, 0.2f, 0.5f));
            UiKit.Image(UiKit.Rect("Isik", emberPill, left, mid, new Vector2(32f, 0f), new Vector2(70f, 70f)), UiKit.Soft, new Color(1f, 0.5f, 0.15f, 0.4f));
            UiKit.Image(UiKit.Rect("Tas", emberPill, left, mid, new Vector2(32f, 0f), new Vector2(36f, 36f)), GearIcons.EmberStone, Color.white);
            embers = UiKit.Label(UiKit.Rect("Sayi", emberPill, left, left, new Vector2(60f, 0f), new Vector2(130f, 54f)), "", UiKit.Body, 28, new Color(1f, 0.82f, 0.58f), TextAnchor.MiddleLeft);
            embers.fontStyle = FontStyle.Bold;

            UiKit.Image(UiKit.Rect("Cizgi", card, new Vector2(0.5f, 1f), mid, new Vector2(0f, -114f), new Vector2(Width - 120f, 2f)), null, Alpha(UiKit.Gold, 0.3f));

            Section("SİLAHLAR", new Vector2(64f, -150f));
            Section("İKSİRLER · " + (int)PotionBelt.Duration + " SN", new Vector2(720f, -150f));
            UiKit.Image(UiKit.Rect("Ayrac", card, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(690f, -140f), new Vector2(2f, 520f)), null, Alpha(UiKit.Ink, 0.08f));

            LessonArt art = LessonArt.Load();
            rows[0] = WeaponRow("Yadigâr kılıç", new Vector2(44f, -176f), art != null ? art.Attack : null, new Rect(0.28f, 0.03f, 0.66f, 0.76f));
            rows[1] = WeaponRow("Ruh yayı", new Vector2(44f, -432f), art != null ? art.Bow : null, new Rect(0.19f, 0.2f, 0.66f, 0.76f));
            string[] effect = { "Hasar ×1,35", "Hız ×1,3 · sık atılma", "Alınan hasar ×0,6" };
            for (int i = 0; i < 3; i++)
                rows[2 + i] = PotionRow((Potion)i, effect[i], new Vector2(700f, -176f - i * 170f));

            UiKit.Label(UiKit.Rect("Yonerge", card, new Vector2(0.5f, 0f), mid, new Vector2(0f, 34f), new Vector2(Width, 30f)),
                "W / S: seç     A / D: sütun     Enter: al     Esc · E · sağ tık: kapat", UiKit.Body, 19, Alpha(UiKit.Ink, 0.42f), TextAnchor.MiddleCenter);
        }

        private void Section(string label, Vector2 pos)
        {
            UiKit.Label(UiKit.Rect(label, card, new Vector2(0f, 1f), new Vector2(0f, 0.5f), pos, new Vector2(400f, 30f)),
                label, UiKit.Body, 20, Alpha(UiKit.Spirit, 0.85f), TextAnchor.MiddleLeft);
        }

        private Row RowBase(string name, Vector2 pos, Vector2 size)
        {
            Row r = new Row();
            r.Root = UiKit.Rect(name, card, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            r.Focus = UiKit.Image(r.Root, UiKit.Round, new Color(1f, 1f, 1f, 0f));
            r.Flash = UiKit.Image(UiKit.Fill("Parlama", r.Root), UiKit.Ring, Alpha(UiKit.Spirit, 0f));
            return r;
        }

        private Row WeaponRow(string name, Vector2 pos, Texture2D picture, Rect crop)
        {
            Vector2 tl = new Vector2(0f, 1f);
            Row r = RowBase(name, pos, new Vector2(626f, 240f));
            RectTransform frame = UiKit.Rect("Resim", r.Root, tl, tl, new Vector2(16f, -16f), new Vector2(250f, 208f));
            UiKit.Image(frame, UiKit.Round, new Color(0.08f, 0.09f, 0.11f, 1f));
            UiKit.Image(UiKit.Rect("Isik", frame, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(300f, 260f)), UiKit.Soft, Alpha(UiKit.Spirit, 0.12f));
            r.Picture = UiKit.Fill("Kare", frame).gameObject.AddComponent<RawImage>();
            r.Picture.texture = picture;
            r.Picture.uvRect = crop;
            r.Picture.raycastTarget = false;
            UiKit.Image(UiKit.Fill("Cerceve", frame), UiKit.Ring, Alpha(UiKit.Gold, 0.25f));
            Details(r, name, 290f);
            r.Dots = new Image[Smithy.MaxLevel];
            for (int i = 0; i < r.Dots.Length; i++)
                r.Dots[i] = UiKit.Image(UiKit.Rect("Kademe", r.Root, tl, new Vector2(0.5f, 0.5f), new Vector2(302f + i * 30f, -78f), new Vector2(20f, 20f)), GearIcons.Disc, Color.white);
            Buy(r, false);
            return r;
        }

        private Row PotionRow(Potion p, string effect, Vector2 pos)
        {
            Vector2 tl = new Vector2(0f, 1f), mid = Vector2.one * 0.5f;
            Row r = RowBase(GearIcons.PotionNames[(int)p], pos, new Vector2(560f, 156f));
            RectTransform bottle = UiKit.Rect("Sise", r.Root, tl, mid, new Vector2(76f, -78f), new Vector2(110f, 110f));
            UiKit.Image(UiKit.Rect("Isik", bottle, mid, mid, Vector2.zero, new Vector2(150f, 150f)), UiKit.Soft, Alpha(GearIcons.Potion(p), 0.3f));
            UiKit.Image(UiKit.Rect("Cam", bottle, mid, mid, Vector2.zero, new Vector2(76f, 92f)), GearIcons.Bottle(p), Color.white);
            Details(r, GearIcons.PotionNames[(int)p] + " iksiri", 150f);
            r.Next.text = effect;
            r.Next.fontSize = 20;
            r.Next.lineSpacing = 0.95f;
            r.Next.rectTransform.anchoredPosition = new Vector2(150f, -82f);
            r.Next.rectTransform.sizeDelta = new Vector2(220f, 52f);
            r.Name.fontSize = 32;
            r.Name.rectTransform.anchoredPosition = new Vector2(150f, -34f);
            r.Dots = new Image[PotionBelt.MaxCarry];
            for (int i = 0; i < r.Dots.Length; i++)
                r.Dots[i] = UiKit.Image(UiKit.Rect("Adet", r.Root, tl, mid, new Vector2(160f + i * 24f, -132f), new Vector2(15f, 15f)), GearIcons.Disc, Color.white);
            r.Now.rectTransform.anchoredPosition = new Vector2(150f + 86f, -132f);
            r.Now.fontSize = 20;
            Buy(r, true);
            return r;
        }

        private static void Details(Row r, string name, float x)
        {
            Vector2 tl = new Vector2(0f, 1f), ml = new Vector2(0f, 0.5f);
            r.Name = UiKit.Label(UiKit.Rect("Ad", r.Root, tl, ml, new Vector2(x, -36f), new Vector2(330f, 46f)), name, UiKit.Title, 36, UiKit.Ink, TextAnchor.MiddleLeft);
            r.Name.fontStyle = FontStyle.Bold;
            r.Now = UiKit.Label(UiKit.Rect("Simdi", r.Root, tl, ml, new Vector2(x, -114f), new Vector2(320f, 32f)), "", UiKit.Body, 22, UiKit.Dim, TextAnchor.MiddleLeft);
            r.Next = UiKit.Label(UiKit.Rect("Sonraki", r.Root, tl, ml, new Vector2(x, -146f), new Vector2(320f, 32f)), "", UiKit.Body, 22, UiKit.Ink, TextAnchor.MiddleLeft);
        }

        // silahta düğme sağ altta, notu solunda; iksirde düğme sağda ortada, notu altında
        private static void Buy(Row r, bool potion)
        {
            Vector2 mid = Vector2.one * 0.5f, at = potion ? new Vector2(1f, 0.5f) : new Vector2(1f, 0f);
            Vector2 corner = potion ? new Vector2(-20f, 10f) : new Vector2(-24f, 22f);
            r.Button = UiKit.Rect("Al", r.Root, at, potion ? at : new Vector2(1f, 0f), corner, new Vector2(170f, 54f));
            r.ButtonGroup = r.Button.gameObject.AddComponent<CanvasGroup>();
            r.ButtonFill = UiKit.Image(r.Button, UiKit.Round, UiKit.Gold);
            UiKit.Image(UiKit.Rect("Tas", r.Button, new Vector2(0f, 0.5f), mid, new Vector2(30f, 0f), new Vector2(28f, 28f)), GearIcons.EmberStone, Color.white);
            r.Price = UiKit.Label(UiKit.Rect("Fiyat", r.Button, mid, mid, new Vector2(16f, 0f), new Vector2(120f, 54f)), "", UiKit.Body, 25, new Color(0.08f, 0.06f, 0.04f), TextAnchor.MiddleCenter);
            r.Price.fontStyle = FontStyle.Bold;
            r.Note = potion
                ? UiKit.Label(UiKit.Rect("Not", r.Root, at, mid, new Vector2(corner.x - 85f, corner.y - 44f), new Vector2(220f, 26f)), "", UiKit.Body, 19, UiKit.Dim, TextAnchor.MiddleCenter)
                : UiKit.Label(UiKit.Rect("Not", r.Root, at, new Vector2(1f, 0.5f), new Vector2(corner.x - 184f, corner.y + 27f), new Vector2(220f, 26f)), "", UiKit.Body, 19, UiKit.Dim, TextAnchor.MiddleRight);
        }

        private static Color Alpha(Color c, float a) { c.a = a; return c; }

        // ---------------- her kare ----------------

        private void Update()
        {
            if (player == null)
            {
                Destroy(gameObject);   // sahne değişti
                return;
            }
            if (!Closed && Time.unscaledTime - openedAt > Deaf)
                Read();
            Animate();
            if (Closed && Time.unscaledTime - closedAt >= Leave)
                Destroy(gameObject);
        }

        private void Read()
        {
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            Gamepad g = Gamepad.current;
            if ((k != null && (k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) || (m != null && m.rightButton.wasPressedThisFrame)
                || (g != null && (g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame)))
            {
                Close();
                return;
            }

            int v = 0, h = 0;
            if (k != null)
            {
                if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) v = -1;
                if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) v = 1;
                if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) h = -1;
                if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) h = 1;
            }
            if (g != null)
            {
                if (g.dpad.up.wasPressedThisFrame) v = -1;
                if (g.dpad.down.wasPressedThisFrame) v = 1;
                if (g.dpad.left.wasPressedThisFrame) h = -1;
                if (g.dpad.right.wasPressedThisFrame) h = 1;
            }
            if (v != 0)
                focus = (focus + v + Rows) % Rows;
            if (h < 0 && focus >= 2)
                focus = focus == 2 ? 0 : 1;
            else if (h > 0 && focus < 2)
                focus = focus == 0 ? 2 : 3;

            // fare yalnız kıpırdayınca odağı alır: klavyeyle seçileni üstünde duran imleç çalmasın
            if (m != null)
            {
                Vector2 at = m.position.ReadValue();
                Camera cam = Canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Canvas.worldCamera;
                if ((at - lastMouse).sqrMagnitude > 1f)
                    for (int i = 0; i < Rows; i++)
                        if (RectTransformUtility.RectangleContainsScreenPoint(rows[i].Root, at, cam))
                            focus = i;
                lastMouse = at;
                if (m.leftButton.wasPressedThisFrame)
                    for (int i = 0; i < Rows; i++)
                        if (rows[i].Button.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(rows[i].Button, at, cam))
                        {
                            focus = i;
                            Buy(i);
                        }
            }
            if ((k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                || (g != null && g.buttonSouth.wasPressedThisFrame))
                Buy(focus);
        }

        private void Animate()
        {
            float now = Time.unscaledTime, k = UiKit.EaseOut((now - openedAt) / Enter);
            all.alpha = Closed ? 1f - Mathf.Clamp01((now - closedAt) / Leave) : k;
            card.localScale = Vector3.one * (Closed ? Mathf.Lerp(1f, 0.97f, Mathf.Clamp01((now - closedAt) / Leave)) : Mathf.Lerp(0.95f, 1f, k));
            float paid = 1f - Mathf.Clamp01((now - paidAt) / 0.3f);
            emberPill.localScale = Vector3.one * (1f - 0.08f * paid);
            for (int i = 0; i < Rows; i++)
            {
                Row r = rows[i];
                bool on = i == focus;
                Color f = r.Focus.color;
                f.a = Mathf.MoveTowards(f.a, on ? 0.06f : 0f, Time.unscaledDeltaTime / 0.12f);
                r.Focus.color = f;
                float flash = 1f - Mathf.Clamp01((now - r.FlashAt) / 0.4f);
                r.Flash.color = Alpha(on ? UiKit.Spirit : UiKit.Gold, Mathf.Max(on ? 0.55f : 0f, flash));
                float shake = 1f - Mathf.Clamp01((now - r.ShakeAt) / 0.3f);
                r.Button.localScale = Vector3.one * (1f + 0.06f * flash);
                r.Button.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(shake * 40f) * 3f * shake);
            }
        }
    }
}
