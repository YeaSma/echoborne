using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Oyuncunun sol alt köşesi (Emre, 2026-12-15): can barı, yanında beceri ve atılma daireleri (bekleme saat yönünde dolar),
    // can barının üstünde 1 2 3 iksir yuvaları, kor sayacı. Tam envanter yerine bu. Kendini kurar; yalnız klavye-fare oyuncusunda
    // görünür, öğretici, açılış, ölüm ışığı ve geçişte gizlenir, konuşurken söner. Batch koşuda hiç kurulmaz.
    public class PlayerHud : MonoBehaviour
    {
        private const float Margin = 28f, Width = 420f, Height = 200f;
        private const float Circle = 72f, Slot = 58f, BarWidth = 250f, BarHeight = 32f;
        private const float FadeIn = 0.2f, FadeOut = 0.12f, Flash = 0.35f, HintTime = 7f, BurstTime = 0.75f;

        private static readonly Color Life = new Color(0.78f, 0.2f, 0.17f), LifeTrail = new Color(1f, 0.72f, 0.5f);
        private static readonly Color Track = new Color(1f, 1f, 1f, 0.1f);

        public static bool ForceInBatch { get; set; }      // test ve kare çekimi için
        public static PlayerHud Current { get; private set; }

        private class Dial
        {
            public RectTransform Root;
            public Image Fill, Icon, Glow;
            public float Before = 1f, FlashAt = -10f;
        }

        private class PotionSlot
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Time, Glow;
            public Text Count;
        }

        private PlayerController player;
        private CanvasGroup group;
        private RectTransform root, burstRoot, emberBox;
        private Image lifeFill, lifeTrail, weaponIcon, otherIcon;
        private Text lifeText, emberText;
        private RectTransform qKey;
        private Dial skill, dash;
        private readonly PotionSlot[] slots = new PotionSlot[PotionBelt.Kinds];
        private CanvasGroup hint;
        private HealthBarModel life;
        private float shownAt = -10f, emberPulseAt = -10f, hintAt = -1f, burstAt = -10f;
        private Potion burstKind;
        private Image burstGlow, burstRing;
        private readonly Image[] sparks = new Image[10];

        public Canvas Canvas { get; private set; }
        public float Alpha { get { return group.alpha; } }
        public float SkillFill { get { return skill.Fill.fillAmount; } }
        public float DashFill { get { return dash.Fill.fillAmount; } }
        public Sprite SkillIcon { get { return skill.Icon.sprite; } }
        public Sprite WeaponIcon { get { return weaponIcon.sprite; } }
        public string LifeText { get { return lifeText.text; } }
        public string EmberText { get { return emberText.text; } }
        public string CountText(Potion p) { return slots[(int)p].Count.text; }
        public float SlotAlpha(Potion p) { return slots[(int)p].Group.alpha; }
        public float PotionTimeFill(Potion p) { return slots[(int)p].Time.fillAmount; }
        public bool HintShown { get { return hint.alpha > 0.01f; } }
        public bool Bursting { get { return Time.unscaledTime - burstAt < BurstTime; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        private static void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (Application.isBatchMode && !ForceInBatch)
                return;
            PlayerController p = FindAnyObjectByType<PlayerController>();
            if (p != null)
                Create(p);
        }

        public static PlayerHud Create(PlayerController player)
        {
            if (Current != null && Current.player == player)
                return Current;
            PlayerHud h = new GameObject("Oyuncu HUD").AddComponent<PlayerHud>();   // sahneyle birlikte yok olur
            h.Bind(player);
            return h;
        }

        private void Bind(PlayerController p)
        {
            player = p;
            player.Drank += OnDrank;
        }

        private void Awake()
        {
            Current = this;
            Build();
            EmberDrops.Collected += OnEmber;
        }

        private void OnDestroy()
        {
            EmberDrops.Collected -= OnEmber;
            if (player != null)
                player.Drank -= OnDrank;
            if (Current == this)
                Current = null;
        }

        private void OnEmber(int n) { emberPulseAt = Time.unscaledTime; }

        private void OnDrank(Potion p)
        {
            burstKind = p;
            burstAt = Time.unscaledTime;
            slots[(int)p].Root.localScale = Vector3.one * 1.12f;
        }

        // ---------------- kurulum ----------------

        private void Build()
        {
            Canvas = UiKit.Canvas("Canvas", transform, 30);   // konuşma kutusunun (40) altında
            RectTransform all = UiKit.Fill("Oyuncu", Canvas.transform);
            group = all.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Vector2 zero = Vector2.zero;
            root = UiKit.Rect("Sol Alt", all, zero, zero, new Vector2(Margin, Margin - 4f), new Vector2(Width, Height));

            // köşeyi koyulaştıran yumuşak gölge: açık zeminde de okunur
            UiKit.Image(UiKit.Rect("Golge", root, zero, new Vector2(0.5f, 0.5f), new Vector2(170f, 70f), new Vector2(620f, 330f)), UiKit.Soft, new Color(0f, 0f, 0f, 0.55f));

            // can barı
            RectTransform bar = UiKit.Rect("Can", root, zero, zero, zero, new Vector2(BarWidth, BarHeight));
            UiKit.Image(bar, UiKit.Round, UiKit.Panel);
            RectTransform inner = UiKit.Fill("Ic", bar);
            inner.offsetMin = new Vector2(5f, 5f);
            inner.offsetMax = new Vector2(-5f, -5f);
            UiKit.Image(inner, UiKit.Round, new Color(1f, 1f, 1f, 0.06f)).pixelsPerUnitMultiplier = 2.4f;
            lifeTrail = BarPart("Iz", inner, LifeTrail);
            lifeFill = BarPart("Dolu", inner, Life);
            lifeText = UiKit.Label(UiKit.Fill("Sayi", bar), "", UiKit.Body, 19, UiKit.Ink, TextAnchor.MiddleCenter);
            lifeText.fontStyle = FontStyle.Bold;
            Shadow(lifeText);

            // beceri ve atılma
            skill = MakeDial("Beceri", new Vector2(BarWidth + 14f + Circle * 0.5f, Circle * 0.5f - 6f), "Sağ tık", GearIcons.Spin);
            dash = MakeDial("Atilma", new Vector2(BarWidth + 22f + Circle * 1.5f, Circle * 0.5f - 6f), "Boşluk", GearIcons.Dash);

            // eldeki silah: becerinin üstünde, yay varsa Q ve öbür silah
            RectTransform chip = UiKit.Rect("Silah", root, zero, new Vector2(0.5f, 0f), new Vector2(BarWidth + 14f + Circle * 0.5f + 40f, Circle + 8f), new Vector2(156f, 40f));
            UiKit.Image(chip, UiKit.Round, UiKit.Panel);
            weaponIcon = UiKit.Image(UiKit.Rect("Elde", chip, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26f, 0f), new Vector2(32f, 32f)), GearIcons.Sword, UiKit.Ink);
            qKey = KeyPill(chip, "Q", new Vector2(78f, 0f), new Vector2(30f, 24f), new Vector2(0f, 0.5f));
            otherIcon = UiKit.Image(UiKit.Rect("Oteki", chip, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-26f, 0f), new Vector2(26f, 26f)), GearIcons.Bow, UiKit.Dim);

            // iksir yuvaları: can barının üstünde
            for (int i = 0; i < slots.Length; i++)
                slots[i] = MakeSlot((Potion)i, new Vector2(Slot * 0.5f + i * (Slot + 12f), BarHeight + 12f + Slot * 0.5f));

            // kor sayacı: yuvaların üstünde
            emberBox = UiKit.Rect("Kor", root, zero, new Vector2(0f, 0.5f), new Vector2(0f, BarHeight + Slot + 42f), new Vector2(112f, 34f));
            UiKit.Image(emberBox, UiKit.Round, UiKit.Panel);
            UiKit.Image(UiKit.Rect("Isik", emberBox, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20f, 0f), new Vector2(46f, 46f)), UiKit.Soft, new Color(1f, 0.5f, 0.15f, 0.35f));
            UiKit.Image(UiKit.Rect("Tas", emberBox, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20f, 0f), new Vector2(26f, 26f)), GearIcons.EmberStone, Color.white);
            RectTransform num = UiKit.Rect("Sayi", emberBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(68f, 34f));
            emberText = UiKit.Label(num, "0", UiKit.Body, 22, new Color(1f, 0.8f, 0.55f), TextAnchor.MiddleLeft);
            emberText.fontStyle = FontStyle.Bold;

            // bir defalık ipucu
            RectTransform h = UiKit.Rect("Ipucu", root, zero, new Vector2(0f, 0.5f), new Vector2(0f, BarHeight + Slot + 82f), new Vector2(190f, 34f));
            hint = h.gameObject.AddComponent<CanvasGroup>();
            hint.alpha = 0f;
            UiKit.Image(h, UiKit.Round, new Color(UiKit.Spirit.r * 0.25f, UiKit.Spirit.g * 0.25f, UiKit.Spirit.b * 0.3f, 0.9f));
            UiKit.Image(UiKit.Fill("Cerceve", h), UiKit.Ring, new Color(UiKit.Spirit.r, UiKit.Spirit.g, UiKit.Spirit.b, 0.6f));
            UiKit.Label(UiKit.Fill("Yazi", h), "1 2 3: iksir iç", UiKit.Body, 19, UiKit.Ink, TextAnchor.MiddleCenter);

            // içme parıltısı: oyuncunun üstünde, kendi renginde
            burstRoot = UiKit.Rect("Parilti", all, zero, new Vector2(0.5f, 0.5f), zero, new Vector2(10f, 10f));
            burstGlow = UiKit.Image(UiKit.Rect("Isik", burstRoot, Vector2.one * 0.5f, Vector2.one * 0.5f, zero, new Vector2(260f, 260f)), UiKit.Soft, Color.clear);
            burstRing = UiKit.Image(UiKit.Rect("Halka", burstRoot, Vector2.one * 0.5f, Vector2.one * 0.5f, zero, new Vector2(150f, 150f)), GearIcons.Ring, Color.clear);
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = UiKit.Image(UiKit.Rect("Kivilcim", burstRoot, Vector2.one * 0.5f, Vector2.one * 0.5f, zero, new Vector2(22f, 22f)), UiKit.Soft, Color.clear);
            burstRoot.gameObject.SetActive(false);
        }

        private static Image BarPart(string name, RectTransform parent, Color color)
        {
            RectTransform r = UiKit.Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            r.anchorMax = new Vector2(1f, 1f);
            Image i = UiKit.Image(r, UiKit.Round, color);
            i.pixelsPerUnitMultiplier = 2.4f;
            return i;
        }

        private static void Shadow(Text t)
        {
            UnityEngine.UI.Shadow s = t.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.7f);
            s.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private Dial MakeDial(string name, Vector2 center, string key, Sprite icon)
        {
            Vector2 mid = Vector2.one * 0.5f;
            Dial d = new Dial();
            d.Root = UiKit.Rect(name, root, Vector2.zero, mid, center, new Vector2(Circle, Circle));
            d.Glow = UiKit.Image(UiKit.Rect("Parlama", d.Root, mid, mid, Vector2.zero, Vector2.one * (Circle * 1.9f)), UiKit.Soft, Color.clear);
            UiKit.Image(UiKit.Fill("Zemin", d.Root), GearIcons.Disc, UiKit.Panel);
            UiKit.Image(UiKit.Fill("Iz", d.Root), GearIcons.Ring, Track);
            d.Fill = UiKit.Image(UiKit.Fill("Dolum", d.Root), GearIcons.Ring, UiKit.Spirit);
            d.Fill.type = Image.Type.Filled;
            d.Fill.fillMethod = Image.FillMethod.Radial360;
            d.Fill.fillOrigin = (int)Image.Origin360.Top;
            d.Fill.fillClockwise = true;
            d.Icon = UiKit.Image(UiKit.Rect("Simge", d.Root, mid, mid, Vector2.zero, new Vector2(40f, 40f)), icon, UiKit.Ink);
            KeyPill(d.Root, key, new Vector2(Circle * 0.5f - 6f, -Circle * 0.5f + 6f), new Vector2(key.Length * 8.5f + 16f, 22f), mid);
            return d;
        }

        private PotionSlot MakeSlot(Potion p, Vector2 center)
        {
            Vector2 mid = Vector2.one * 0.5f;
            PotionSlot s = new PotionSlot();
            s.Root = UiKit.Rect(GearIcons.PotionNames[(int)p], root, Vector2.zero, mid, center, new Vector2(Slot, Slot));
            s.Group = s.Root.gameObject.AddComponent<CanvasGroup>();
            Color c = GearIcons.Potion(p);
            s.Glow = UiKit.Image(UiKit.Rect("Isik", s.Root, mid, mid, Vector2.zero, Vector2.one * (Slot * 1.8f)), UiKit.Soft, Color.clear);
            UiKit.Image(UiKit.Fill("Zemin", s.Root), GearIcons.Disc, UiKit.Panel);
            UiKit.Image(UiKit.Fill("Iz", s.Root), GearIcons.Ring, Track);
            s.Time = UiKit.Image(UiKit.Fill("Sure", s.Root), GearIcons.Ring, Color.Lerp(c, Color.white, 0.25f));
            s.Time.type = Image.Type.Filled;
            s.Time.fillMethod = Image.FillMethod.Radial360;
            s.Time.fillOrigin = (int)Image.Origin360.Top;
            s.Time.fillClockwise = false;   // kalan süre saatin tersine erir
            s.Time.fillAmount = 0f;
            UiKit.Image(UiKit.Rect("Sise", s.Root, mid, mid, new Vector2(0f, 1f), new Vector2(34f, 41f)), GearIcons.Bottle(p), Color.white);
            KeyPill(s.Root, HudMath.PotionKeys[(int)p], new Vector2(-Slot * 0.5f + 6f, Slot * 0.5f - 6f), new Vector2(22f, 22f), mid);
            RectTransform count = UiKit.Rect("Adet", s.Root, mid, mid, new Vector2(Slot * 0.5f - 8f, -Slot * 0.5f + 8f), new Vector2(30f, 22f));
            s.Count = UiKit.Label(count, "0", UiKit.Body, 18, UiKit.Ink, TextAnchor.MiddleCenter);
            s.Count.fontStyle = FontStyle.Bold;
            Shadow(s.Count);
            return s;
        }

        // köşedeki tuş etiketi
        private static RectTransform KeyPill(RectTransform parent, string label, Vector2 pos, Vector2 size, Vector2 anchor)
        {
            RectTransform r = UiKit.Rect("Tus " + label, parent, anchor, new Vector2(0.5f, 0.5f), pos, size);
            UiKit.Image(r, UiKit.Round, new Color(0.16f, 0.17f, 0.2f, 0.96f)).pixelsPerUnitMultiplier = 2.6f;
            UiKit.Image(UiKit.Fill("Cerceve", r), UiKit.Ring, new Color(1f, 1f, 1f, 0.28f)).pixelsPerUnitMultiplier = 2.6f;
            Text t = UiKit.Label(UiKit.Fill("Yazi", r), label, UiKit.Body, 14, UiKit.Ink, TextAnchor.MiddleCenter);
            t.fontStyle = FontStyle.Bold;
            return r;
        }

        // ---------------- her kare ----------------

        // gizli: başka bir ekran oyunu kaplıyor, oyuncu öldü ya da yolda; sönük: konuşma sürüyor
        private float Want()
        {
            if (player == null || !player.RestartsRun || player.Health.IsDead || SceneTravel.Busy || VillageArrival.Playing
                || StoryIntro.Current != null || Lesson.Current != null || ThanksCard.Current != null || GiftCard.Current != null)
                return 0f;
            return DialogueBox.IsOpen ? 0.2f : 1f;
        }

        private void Update()
        {
            if (player == null)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime, t = Time.time;
            float want = Want();
            group.alpha = Mathf.MoveTowards(group.alpha, want, dt / (want > group.alpha ? FadeIn : FadeOut));
            if (want > 0f && shownAt < 0f)
                shownAt = now;

            // can
            HealthModel hp = player.Health.Health;
            life.Tick(hp.Normalized, Time.deltaTime);
            SetBar(lifeFill, life.Fill);
            SetBar(lifeTrail, life.Trail);
            lifeText.text = HudMath.HealthText(hp.Current, hp.Max);

            // silah ve beceri
            PlayerWeapons w = player.Weapons;
            WeaponBase current = w.Current;
            bool bow = current is BowWeapon;
            weaponIcon.sprite = bow ? GearIcons.Bow : GearIcons.Sword;
            skill.Icon.sprite = bow ? GearIcons.Pierce : GearIcons.Spin;
            bool two = w.Count > 1;
            qKey.gameObject.SetActive(two);
            otherIcon.gameObject.SetActive(two);
            otherIcon.sprite = bow ? GearIcons.Sword : GearIcons.Bow;
            Tick(skill, HudMath.Fill(current != null ? current.SkillCooldown01 : 0f), now);
            Tick(dash, HudMath.Fill(player.DashCooldown01), now);

            // iksirler
            PotionBelt belt = RunProgress.Current.Belt;
            for (int i = 0; i < slots.Length; i++)
            {
                Potion p = (Potion)i;
                PotionSlot s = slots[i];
                bool active = belt.Active(p, t);
                int n = belt.Count(p);
                s.Count.text = n.ToString();
                s.Group.alpha = Mathf.MoveTowards(s.Group.alpha, n > 0 || active ? 1f : 0.38f, dt / 0.15f);
                s.Time.fillAmount = belt.Remaining01(p, t);
                Color g = GearIcons.Potion(p);
                g.a = active ? 0.32f + Mathf.Sin(now * 3f) * 0.06f : 0f;
                s.Glow.color = g;
                s.Root.localScale = Vector3.one * Mathf.MoveTowards(s.Root.localScale.x, 1f, dt / 0.2f);
            }

            // kor
            emberText.text = RunProgress.Current.Embers.ToString();
            float pulse = 1f - Mathf.Clamp01((now - emberPulseAt) / 0.25f);
            emberBox.localScale = Vector3.one * (1f + 0.12f * pulse);

            Hint(now, want);
            Burst(now);
        }

        private static void SetBar(Image bar, float fill)
        {
            RectTransform r = bar.rectTransform;
            r.anchorMax = new Vector2(Mathf.Max(0.0001f, fill), 1f);
            bar.enabled = fill > 0.001f;
        }

        // bekleme saat yönünde dolar; dolunca kısa bir parlama
        private static void Tick(Dial d, float fill, float now)
        {
            d.Fill.fillAmount = fill;
            bool ready = fill >= 0.999f;
            if (ready && d.Before < 0.999f)
                d.FlashAt = now;
            d.Before = fill;
            d.Fill.color = ready ? UiKit.Spirit : new Color(UiKit.Spirit.r, UiKit.Spirit.g, UiKit.Spirit.b, 0.75f);
            d.Icon.color = ready ? UiKit.Ink : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.4f);
            float f = 1f - Mathf.Clamp01((now - d.FlashAt) / Flash);
            d.Glow.color = new Color(UiKit.Spirit.r, UiKit.Spirit.g, UiKit.Spirit.b, 0.7f * f * f);
            d.Root.localScale = Vector3.one * (1f + 0.08f * f * f);
        }

        // "1 2 3: iksir iç": ilk iksir verilince bir kez, birkaç saniye
        private void Hint(float now, float want)
        {
            RunProgress run = RunProgress.Current;
            if (hintAt < 0f && run.GiftGiven && !run.PotionHintSeen && want >= 1f && !GameFreeze.Active)   // dükkânın ardında boşa geçmesin
            {
                hintAt = now;
                run.PotionHintSeen = true;
            }
            float age = hintAt < 0f ? 999f : now - hintAt;
            float a = age < 0.25f ? UiKit.EaseOut(age / 0.25f) : 1f - Mathf.Clamp01((age - HintTime) / 0.4f);
            hint.alpha = a * (0.85f + 0.15f * Mathf.Sin(now * 4f));
        }

        private void Burst(float now)
        {
            float k = (now - burstAt) / BurstTime;
            bool on = k >= 0f && k < 1f;
            burstRoot.gameObject.SetActive(on);
            if (!on)
                return;
            Camera cam = Camera.main;
            if (cam == null)
                return;
            Vector3 sp = cam.WorldToScreenPoint(player.transform.position + Vector3.up * 1.1f);
            RectTransform canvasRect = (RectTransform)Canvas.transform;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, Canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Canvas.worldCamera, out local);
            burstRoot.anchorMin = burstRoot.anchorMax = new Vector2(0.5f, 0.5f);
            burstRoot.anchoredPosition = local;

            Color c = Color.Lerp(GearIcons.Potion(burstKind), Color.white, 0.2f);
            float e = UiKit.EaseOut(k), fade = 1f - k;
            burstGlow.color = new Color(c.r, c.g, c.b, 0.75f * fade);
            burstGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.25f, e);
            burstRing.color = new Color(c.r, c.g, c.b, 0.9f * fade * fade);
            burstRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.6f, e);
            for (int i = 0; i < sparks.Length; i++)
            {
                float a = (i / (float)sparks.Length) * Mathf.PI * 2f + i * 0.37f;
                float r = Mathf.Lerp(18f, 70f + (i % 3) * 18f, e);
                sparks[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.6f + e * (50f + (i % 4) * 14f));
                sparks[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.4f, k);
                sparks[i].color = new Color(Mathf.Lerp(c.r, 1f, 0.4f), Mathf.Lerp(c.g, 1f, 0.4f), Mathf.Lerp(c.b, 1f, 0.4f), fade);
            }
        }
    }
}
