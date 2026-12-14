using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Açılış: siyah ekranda öncesinin hikâyesi, satır satır. Arkada oyun kurulu ve durmuştur; yazı bitince karanlık
    // açılır ve öğretici gelir.
    public class StoryIntro : MonoBehaviour
    {
        private static readonly string[] Lines =
        {
            "Bir kolum etten, öbürü ruhtan.",
            "Kardeşim beni bu zindandan çıkarmaya geldi.",
            "Beni buldu. Kendisi dönemedi.",
            "Bana kılıcı kaldı.",
            "Şimdi taşlar uyanıyor.",
            "Her dövüşte beni biraz daha öğreniyorlar.",
            "Çıkış aşağıda.",
        };

        private const float Fade = 0.9f, Pace = 2.3f, LineHeight = 78f, HoldToSkip = 0.9f, TextOut = 0.35f, DarkOut = 1.1f;

        public static StoryIntro Current { get; private set; }

        private readonly StoryFlow flow = new StoryFlow(Lines.Length, Fade, Pace);
        private readonly HoldGesture hold = new HoldGesture(HoldToSkip);
        private PlayerController player;
        private RectTransform[] rows;
        private Text[] texts;
        private CanvasGroup textGroup;
        private Image dark;
        private Text hint;
        private RectTransform holdBar;
        private float age, closing = -1f;

        public bool Closing { get { return closing >= 0f; } }
        public int LinesShown { get { return flow.Started; } }
        public static int LineCount { get { return Lines.Length; } }

        public static void Show(PlayerController player)
        {
            if (Current != null)
                return;
            StoryIntro s = new GameObject("Acilis Yazisi").AddComponent<StoryIntro>();
            s.player = player;
        }

        private void Awake()
        {
            Current = this;
            GameFreeze.Hold(this);
            Transform canvas = UiKit.Canvas("Canvas", transform, 90).transform;
            dark = UiKit.Image(UiKit.Fill("Karanlik", canvas), null, Color.black);
            RectTransform block = UiKit.Fill("Yazi", canvas);
            textGroup = block.gameObject.AddComponent<CanvasGroup>();
            rows = new RectTransform[Lines.Length];
            texts = new Text[Lines.Length];
            for (int i = 0; i < Lines.Length; i++)
            {
                rows[i] = UiKit.Rect("Satir " + (i + 1), block, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1400f, LineHeight));
                texts[i] = UiKit.Label(rows[i], Lines[i], UiKit.Title, 42, UiKit.Ink, TextAnchor.MiddleCenter);
            }
            RectTransform h = UiKit.Rect("Yonerge", block, new Vector2(0.5f, 0f), Vector2.one * 0.5f, new Vector2(0f, 74f), new Vector2(900f, 36f));
            hint = UiKit.Label(h, "", UiKit.Body, 22, UiKit.Dim, TextAnchor.MiddleCenter);
            holdBar = UiKit.Rect("Basili Tutma", block, new Vector2(0.5f, 0f), Vector2.one * 0.5f, new Vector2(0f, 46f), new Vector2(0f, 3f));
            UiKit.Image(holdBar, null, UiKit.Spirit);
            Draw();
        }

        private void OnDestroy()
        {
            GameFreeze.Release(this);
            if (Current == this)
                Current = null;
        }

        public void Next() { if (!Closing) flow.Next(); }
        public void Skip() { if (!Closing) flow.Skip(); }

        private void Update()
        {
            // oyuncuyu bot devraldıysa yazının yeri yok
            if (player == null || !player.RestartsRun)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // yükleme karesi satır atlatmasın
            age += dt;
            if (Closing)
            {
                Close(dt);
                return;
            }
            flow.Tick(dt);
            if (UiInput.Next)
                Next();
            if (UiInput.Skip || hold.Tick(UiInput.NextHeld, dt))
                Skip();
            if (flow.Done)
            {
                closing = 0f;
                RunProgress.Current.IntroSeen = true;
            }
            Draw();
        }

        private void Draw()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                float shown = flow.Shown(i), next = i + 1 < rows.Length ? flow.Shown(i + 1) : 0f;
                Color c = UiKit.Ink;
                c.a = Mathf.SmoothStep(0f, 1f, shown) * Mathf.Lerp(1f, 0.5f, next);   // okunan satır geri çekilir
                texts[i].color = c;
                rows[i].anchoredPosition = new Vector2(0f, ((rows.Length - 1) * 0.5f - i) * LineHeight + 30f - 10f * (1f - UiKit.EaseOut(shown)));
            }
            bool end = flow.AllStarted && flow.Shown(rows.Length - 1) >= 1f;
            hint.text = end ? "Devam etmek için tıkla" : "Tıkla: ilerle     Esc ya da basılı tut: geç";
            Color h = UiKit.Dim;
            h.a *= Mathf.Clamp01((age - 1f) / 0.6f);
            hint.color = h;
            holdBar.sizeDelta = new Vector2(220f * Mathf.InverseLerp(0.2f, 1f, hold.Progress), 3f);   // kısa tıkta görünmez
        }

        private void Close(float dt)
        {
            closing += dt;
            textGroup.alpha = 1f - Mathf.Clamp01(closing / TextOut);
            float k = Mathf.Clamp01((closing - TextOut) / DarkOut);
            dark.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, k));
            if (k < 1f)
                return;
            Lesson.Open(player, Lesson.Basics, "Başla");   // donmayı o devralır, arada oyun yürümez
            Destroy(gameObject);
        }
    }
}
