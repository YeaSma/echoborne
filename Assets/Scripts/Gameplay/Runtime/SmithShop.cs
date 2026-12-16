using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Demirci dükkânı (Emre: "silahlar ona götürülüp parayla geliştirilir"): tek sütunda önce silah kademeleri, sonra iksirler.
    // Kart dövme demir çerçeveli; solunda, karta yaslanmış demircinin görseli ve ocak ışığı (Emre, 2026-12-15: "dükkânın kendi temasını taşımalı").
    // Her satır aynı boyda: simge kuyusu, ad, tek satır ayrıntı, kademe/çanta noktaları, aynı hizada tek boy fiyat düğmesi.
    // Demirciyle konuşma bitince açılır, oyun durur. Fare, klavye ve gamepad: W/S seç, Enter al; Esc, E, sağ tık kapatır.
    // Kapatan basış oyuna geçmez (GameFreeze.BlocksInput). Yalnız klavye-fare oyuncusunda; bot ve batch koşuda hiç açılmaz.
    public class SmithShop : MonoBehaviour
    {
        public const int Rows = 5;   // 0 kılıç, 1 yay, 2 Öfke, 3 Rüzgâr, 4 Taş Deri
        private const float Enter = 0.2f, Leave = 0.12f, Deaf = 0.25f, Width = 980f, Height = 760f;
        private const float RowWidth = 900f, RowHeight = 92f, RowGap = 8f, Well = 72f, ButtonWidth = 184f, ButtonHeight = 48f;
        private const float SmithWidth = 480f, SmithHeight = 640f, Overlap = 40f;

        public static bool ForceInBatch { get; set; }      // test ve kare çekimi için
        public static SmithShop Current { get; private set; }

        private static readonly Color Short = new Color(1f, 0.62f, 0.48f);   // eksik kor

        private class Row
        {
            public RectTransform Root, Button;
            public Image Focus, Flash, Plate, Icon;
            public Text Price, Note, Name, Detail, Caption;
            public Image[] Dots;
            public float FlashAt = -10f, ShakeAt = -10f;
        }

        private readonly Row[] rows = new Row[Rows];
        private PlayerController player;
        private CanvasGroup all;
        private RectTransform card, smith;
        private Image forge;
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
        public string Detail(int row) { return rows[row].Detail.text; }
        public bool Lit(int row) { return rows[row].Plate.sprite == UiKit.Plaque; }   // pirinç: kor yetiyor
        public RectTransform ButtonRect(int row) { return rows[row].Button; }
        public RectTransform CardRect { get { return card; } }
        public RectTransform SmithRect { get { return smith; } }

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
                int price, have;
                Color on;
                if (i < 2)
                {
                    Gear g = i == 0 ? Gear.Sword : Gear.Bow;
                    have = run.Level(g);
                    d = Smithy.CanUpgrade(run, g);
                    price = Smithy.UpgradePrice(have);
                    on = UiKit.Brass;
                    r.Detail.text = d == Deal.Locked ? "Önce zindanda yayı bul." : Smithy.LevelText(g, have);
                    r.Icon.color = d == Deal.Locked ? new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.25f) : UiKit.Ink;
                    r.Name.color = d == Deal.Locked ? UiKit.Dim : UiKit.Ink;
                }
                else
                {
                    Potion p = (Potion)(i - 2);
                    have = run.Belt.Count(p);
                    d = Smithy.CanBuy(run, p);
                    price = Smithy.PotionPrice;
                    on = GearIcons.Potion(p);
                }
                for (int k = 0; k < r.Dots.Length; k++)
                    r.Dots[k].color = k < have ? on : new Color(1f, 1f, 1f, 0.14f);

                bool buyable = d == Deal.Ok || d == Deal.Poor;
                r.Button.gameObject.SetActive(buyable);
                r.Price.text = Smithy.PriceText(price, run.Embers);
                bool ok = d == Deal.Ok;
                r.Plate.sprite = ok ? UiKit.Plaque : UiKit.Slab;
                r.Price.color = ok ? UiKit.Engraved : Short;
                r.Price.GetComponent<Shadow>().enabled = ok;
                r.Note.text = d == Deal.Top ? "En üst kademe" : d == Deal.Full ? "Çanta dolu" : d == Deal.Locked ? "Kilitli" : "";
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
            Vector2 mid = Vector2.one * 0.5f, left = new Vector2(0f, 0.5f), tl = new Vector2(0f, 1f);
            Canvas = UiKit.Canvas("Canvas", transform, 80);
            RectTransform root = UiKit.Fill("Dukkan", Canvas.transform);
            all = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(UiKit.Fill("Karartma", root), null, new Color(0.01f, 0.01f, 0.012f, 0.66f));

            // demirci ve kart birlikte ortalanır: demirci solda, sağ kenarı kartın altına girer
            float group = SmithWidth + Width - Overlap, cardX = -group * 0.5f + SmithWidth - Overlap + Width * 0.5f, cardY = 6f;
            float bottom = cardY - Height * 0.5f;
            forge = UiKit.Image(UiKit.Rect("Ocak", root, mid, mid, new Vector2(-group * 0.5f + SmithWidth * 0.5f, bottom + 140f), new Vector2(900f, 640f)), UiKit.Soft, Alpha(UiKit.Ember, 0.2f));
            smith = SmithPicture(root, new Vector2(-group * 0.5f + SmithWidth * 0.5f, bottom), new Vector2(SmithWidth, SmithHeight));

            card = UiKit.Rect("Kart", root, mid, mid, new Vector2(cardX, cardY), new Vector2(Width, Height));
            UiKit.Image(UiKit.Rect("Golge", card, mid, mid, new Vector2(0f, -14f), new Vector2(Width + 160f, Height + 160f)), UiKit.Soft, new Color(0f, 0f, 0f, 0.6f));
            UiKit.Framed(UiKit.Fill("Govde", card), 1f, 1f);   // saydam levhada arkadaki taşlar okunuyordu
            // ocak tarafından vuran sıcak ışık
            UiKit.Image(UiKit.Rect("Sicak", card, new Vector2(0f, 0f), mid, new Vector2(40f, 120f), new Vector2(900f, 700f)), UiKit.Soft, Alpha(UiKit.Ember, 0.07f));

            // başlık: kartın üst kenarına perçinlenmiş pirinç levha
            RectTransform plaque = UiKit.Rect("Levha", card, tl, left, new Vector2(40f, -4f), new Vector2(248f, 66f));
            UiKit.Sheet(plaque, UiKit.Plaque, 1f, Color.white);
            Text title = UiKit.Label(UiKit.Fill("Ad", plaque), "Demirci", UiKit.Title, 40, UiKit.Engraved, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            UiKit.Engrave(title);
            UiKit.Label(UiKit.Rect("Soz", card, tl, left, new Vector2(48f, -66f), new Vector2(560f, 32f)),
                "Kor getir, gerisini örs halleder.", UiKit.Body, 21, UiKit.Dim, TextAnchor.MiddleLeft).fontStyle = FontStyle.Italic;

            emberPill = UiKit.Rect("Kor", card, Vector2.one, new Vector2(1f, 0.5f), new Vector2(-40f, -50f), new Vector2(170f, 50f));
            UiKit.Sheet(emberPill, UiKit.Slab, 0.8f, Color.white);
            UiKit.Image(UiKit.Rect("Isik", emberPill, left, mid, new Vector2(30f, 0f), new Vector2(66f, 66f)), UiKit.Soft, Alpha(UiKit.Ember, 0.45f));
            UiKit.Image(UiKit.Rect("Tas", emberPill, left, mid, new Vector2(30f, 0f), new Vector2(30f, 30f)), GearIcons.EmberStone, Color.white);
            embers = UiKit.Label(UiKit.Rect("Sayi", emberPill, left, left, new Vector2(56f, 0f), new Vector2(108f, 50f)), "", UiKit.Body, 26, new Color(1f, 0.82f, 0.58f), TextAnchor.MiddleLeft);
            embers.fontStyle = FontStyle.Bold;

            // iki bölüm, tek sütun: aynı satır boyu, düğmeler tek hizada
            float y = -112f;
            Section("SİLAHLAR", "", y);
            y -= 24f;
            rows[0] = WeaponRow("Yadigâr kılıç", GearIcons.Sword, y);
            rows[1] = WeaponRow("Ruh yayı", GearIcons.Bow, y - (RowHeight + RowGap));
            y -= 2f * (RowHeight + RowGap) + 26f;
            Section("İKSİRLER", "her biri " + (int)PotionBelt.Duration + " sn", y);
            y -= 24f;
            string[] effect = { "Hasar ×1,35", "Hız ×1,3 · atılma sıklaşır", "Alınan hasar ×0,6" };
            for (int i = 0; i < 3; i++)
                rows[2 + i] = PotionRow((Potion)i, effect[i], y - i * (RowHeight + RowGap));

            UiKit.Label(UiKit.Rect("Yonerge", card, new Vector2(0.5f, 0f), mid, new Vector2(0f, 38f), new Vector2(Width, 30f)),
                "W / S: seç      Enter · tık: al      Esc: kapat", UiKit.Body, 18, Alpha(UiKit.Ink, 0.45f), TextAnchor.MiddleCenter);
        }

        // demircinin görseli: oranı dosyadan, sağ ve alt kenarı karta doğru söner (görsel değişince yalnız dosya değişir)
        private static RectTransform SmithPicture(RectTransform parent, Vector2 bottomCenter, Vector2 box)
        {
            LessonArt art = LessonArt.Load();
            Texture2D src = art != null ? art.Smith : null;
            Vector2 size = box;
            if (src != null)
            {
                float aspect = src.width / (float)src.height;
                size = aspect > box.x / box.y ? new Vector2(box.x, box.x / aspect) : new Vector2(box.y * aspect, box.y);
            }
            RectTransform r = UiKit.Rect("Demirci", parent, Vector2.one * 0.5f, new Vector2(0.5f, 0f), bottomCenter, size);
            RawImage img = r.gameObject.AddComponent<RawImage>();
            img.texture = UiKit.Faded(src, 0.28f, 0.2f);
            img.raycastTarget = false;
            img.enabled = src != null;
            return r;
        }

        private void Section(string label, string aside, float y)
        {
            Vector2 tl = new Vector2(0f, 1f), left = new Vector2(0f, 0.5f), right = new Vector2(1f, 0.5f);
            Text t = UiKit.Label(UiKit.Rect(label, card, tl, left, new Vector2(48f, y), new Vector2(300f, 26f)), label, UiKit.Body, 18, UiKit.Brass, TextAnchor.MiddleLeft);
            t.fontStyle = FontStyle.Bold;
            UiKit.Image(UiKit.Rect("Cizgi", card, tl, left, new Vector2(48f + t.preferredWidth + 14f, y), new Vector2(RowWidth - 8f - t.preferredWidth - 14f - (aside.Length > 0 ? 140f : 0f), 2f)),
                null, Alpha(UiKit.Brass, 0.28f));
            if (aside.Length > 0)
                UiKit.Label(UiKit.Rect("Not", card, Vector2.one, right, new Vector2(-40f, y), new Vector2(200f, 26f)), aside, UiKit.Body, 17, UiKit.Dim, TextAnchor.MiddleRight);
        }

        private Row RowBase(string name, float y, string caption, int dots)
        {
            Vector2 tl = new Vector2(0f, 1f), ml = new Vector2(0f, 0.5f), mid = Vector2.one * 0.5f;
            Row r = new Row();
            r.Root = UiKit.Rect(name, card, tl, tl, new Vector2(40f, y), new Vector2(RowWidth, RowHeight));
            r.Focus = UiKit.Image(r.Root, UiKit.Round, new Color(1f, 1f, 1f, 0f));
            r.Flash = UiKit.Image(UiKit.Fill("Parlama", r.Root), UiKit.Ring, Alpha(UiKit.Spirit, 0f));

            RectTransform well = UiKit.Rect("Kuyu", r.Root, ml, mid, new Vector2(10f + Well * 0.5f, 0f), new Vector2(Well, Well));
            UiKit.Sheet(well, UiKit.Slab, 0.8f, Color.white);

            r.Name = UiKit.Label(UiKit.Rect("Ad", r.Root, tl, ml, new Vector2(104f, -30f), new Vector2(380f, 40f)), name, UiKit.Title, 29, UiKit.Ink, TextAnchor.MiddleLeft);
            r.Name.fontStyle = FontStyle.Bold;
            r.Detail = UiKit.Label(UiKit.Rect("Ayrinti", r.Root, tl, ml, new Vector2(104f, -65f), new Vector2(420f, 28f)), "", UiKit.Body, 19, UiKit.Dim, TextAnchor.MiddleLeft);

            // kademe ya da çanta: üç nokta, altında küçük yazı; düğmenin solunda sabit sütun
            const float col = RowWidth - ButtonWidth - 12f - 120f;
            r.Dots = new Image[dots];
            for (int i = 0; i < dots; i++)
                r.Dots[i] = UiKit.Image(UiKit.Rect("Nokta", r.Root, tl, mid, new Vector2(col + 36f + i * 24f, -36f), new Vector2(15f, 15f)), GearIcons.Disc, Color.white);
            r.Caption = UiKit.Label(UiKit.Rect("Alt", r.Root, tl, mid, new Vector2(col + 60f, -62f), new Vector2(120f, 24f)), caption, UiKit.Body, 16, UiKit.Dim, TextAnchor.MiddleCenter);

            // fiyat düğmesi: sağda dikey ortada, hep aynı boy; yoksa yerinde durum yazısı
            Vector2 at = new Vector2(1f, 0.5f);
            r.Button = UiKit.Rect("Al", r.Root, at, at, new Vector2(-12f, 0f), new Vector2(ButtonWidth, ButtonHeight));
            r.Plate = UiKit.Sheet(r.Button, UiKit.Plaque, 0.7f, Color.white);
            UiKit.Image(UiKit.Rect("Tas", r.Button, ml, mid, new Vector2(30f, 0f), new Vector2(26f, 26f)), GearIcons.EmberStone, Color.white);
            r.Price = UiKit.Label(UiKit.Rect("Fiyat", r.Button, ml, ml, new Vector2(50f, 0f), new Vector2(ButtonWidth - 58f, ButtonHeight)), "", UiKit.Body, 21, UiKit.Engraved, TextAnchor.MiddleLeft);
            r.Price.fontStyle = FontStyle.Bold;
            UiKit.Engrave(r.Price);
            r.Note = UiKit.Label(UiKit.Rect("Not", r.Root, at, at, new Vector2(-12f, 0f), new Vector2(ButtonWidth, ButtonHeight)), "", UiKit.Body, 18, UiKit.Dim, TextAnchor.MiddleCenter);
            return r;
        }

        private Row WeaponRow(string name, Sprite icon, float y)
        {
            Row r = RowBase(name, y, "kademe", Smithy.MaxLevel);
            RectTransform well = (RectTransform)r.Root.Find("Kuyu");
            UiKit.Image(UiKit.Rect("Isik", well, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(110f, 110f)), UiKit.Soft, Alpha(UiKit.Spirit, 0.16f));
            r.Icon = UiKit.Image(UiKit.Rect("Simge", well, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(44f, 44f)), icon, UiKit.Ink);
            return r;
        }

        private Row PotionRow(Potion p, string effect, float y)
        {
            Row r = RowBase(GearIcons.PotionNames[(int)p] + " iksiri", y, "çantada", PotionBelt.MaxCarry);
            RectTransform well = (RectTransform)r.Root.Find("Kuyu");
            UiKit.Image(UiKit.Rect("Isik", well, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(110f, 110f)), UiKit.Soft, Alpha(GearIcons.Potion(p), 0.3f));
            r.Icon = UiKit.Image(UiKit.Rect("Sise", well, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0f, 1f), new Vector2(40f, 48f)), GearIcons.Bottle(p), Color.white);
            r.Detail.text = effect;
            return r;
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

            int v = 0;
            if (k != null)
            {
                if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) v = -1;
                if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) v = 1;
            }
            if (g != null)
            {
                if (g.dpad.up.wasPressedThisFrame) v = -1;
                if (g.dpad.down.wasPressedThisFrame) v = 1;
            }
            if (v != 0)
                focus = (focus + v + Rows) % Rows;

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
            smith.localScale = card.localScale;
            // ocak ateşi: yavaş, küçük titreşim
            forge.color = Alpha(UiKit.Ember, 0.2f * (1f + 0.08f * Mathf.Sin(now * 5.3f) + 0.05f * Mathf.Sin(now * 12.7f)));
            float paid = 1f - Mathf.Clamp01((now - paidAt) / 0.3f);
            emberPill.localScale = Vector3.one * (1f - 0.08f * paid);
            for (int i = 0; i < Rows; i++)
            {
                Row r = rows[i];
                bool on = i == focus;
                Color f = r.Focus.color;
                f.a = Mathf.MoveTowards(f.a, on ? 0.05f : 0f, Time.unscaledDeltaTime / 0.12f);
                r.Focus.color = f;
                float flash = 1f - Mathf.Clamp01((now - r.FlashAt) / 0.4f);
                r.Flash.color = Alpha(on ? UiKit.Spirit : UiKit.Gold, Mathf.Max(on ? 0.5f : 0f, flash));
                float shake = 1f - Mathf.Clamp01((now - r.ShakeAt) / 0.3f);
                r.Button.localScale = Vector3.one * (1f + 0.06f * flash);
                r.Button.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(shake * 40f) * 3f * shake);
            }
        }
    }
}
