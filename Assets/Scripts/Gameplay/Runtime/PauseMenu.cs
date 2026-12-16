using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Esc (gamepad Start) ile açılan durdurma menüsü: Devam, Yeniden başla (zindanın başı, Arena; ilerleme korunur, ölüm sayılmaz),
    // Ana menü; altında efekt ve müzik sesi, ekran sarsıntısı. Oyuncunun olduğu her sahnede kendini kurar.
    // Yalnız klavye-fare oyuncusunda ve grafikli koşuda: bot ve eğitimde hiç yoktur (oyunu durduran her şey gibi).
    public class PauseMenu : MonoBehaviour
    {
        public const int Resume = 0, Restart = 1, ToMenu = 2, Effect = 3, Music = 4, Shake = 5;
        private const float Enter = 0.2f, Leave = 0.12f, Width = 720f;

        public static bool ForceInBatch { get; set; }      // test ve kare çekimi için
        public static PauseMenu Current { get; private set; }

        private readonly MenuFocus focus = new MenuFocus(6);
        private PlayerController player;
        private MenuRow[] items;
        private MenuSlider effect, music;
        private MenuToggle shake;
        private CanvasGroup all;
        private RectTransform card;
        private Vector2 lastMouse;
        private float openedAt, closedAt = -1f;
        private bool open;
        private MenuSlider dragging;

        public Canvas Canvas { get; private set; }
        public bool IsOpen { get { return open; } }
        public int FocusIndex { get { return focus.Index; } }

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
            if (p == null || !p.RestartsRun || (Current != null && Current.gameObject.scene == scene))
                return;
            PauseMenu m = new GameObject("Durdurma Menusu").AddComponent<PauseMenu>();   // sahneyle birlikte yok olur
            m.player = p;
        }

        private void Awake()
        {
            Current = this;
            Build();
            Canvas.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            GameFreeze.Release(this);
            if (Current == this)
                Current = null;
        }

        private void Build()
        {
            Canvas = UiKit.Canvas("Canvas", transform, 95);
            RectTransform root = UiKit.Fill("Durdu", Canvas.transform);
            all = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(UiKit.Fill("Karartma", root), null, new Color(0.01f, 0.012f, 0.018f, 0.72f));
            Vector2 mid = Vector2.one * 0.5f;
            UiKit.Image(UiKit.Rect("Isik", root, mid, mid, new Vector2(0f, 20f), new Vector2(1500f, 1100f)), UiKit.Soft, Alpha(UiKit.Spirit, 0.12f));

            card = UiKit.Rect("Kart", root, mid, mid, new Vector2(0f, 0f), new Vector2(Width + 80f, 760f));
            UiKit.Image(card, UiKit.Round, Alpha(UiKit.Panel, 0.96f));
            UiKit.Image(UiKit.Fill("Cerceve", card), UiKit.Ring, Alpha(UiKit.Gold, 0.4f));
            Text title = UiKit.Label(UiKit.Rect("Baslik", card, new Vector2(0.5f, 1f), mid, new Vector2(0f, -70f), new Vector2(Width, 70f)),
                "Durdu", UiKit.Title, 58, UiKit.Gold, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            UiKit.Image(UiKit.Rect("Cizgi", card, new Vector2(0.5f, 1f), mid, new Vector2(0f, -114f), new Vector2(180f, 2f)), null, Alpha(UiKit.Gold, 0.5f));

            items = new MenuRow[6];
            items[Resume] = new MenuButton(card, "Devam", new Vector2(0f, 214f), new Vector2(Width, 74f), "Devam", null, 32);
            items[Restart] = new MenuButton(card, "Yeniden Basla", new Vector2(0f, 134f), new Vector2(Width, 74f), "Yeniden başla", null, 32);
            items[ToMenu] = new MenuButton(card, "Ana Menu", new Vector2(0f, 54f), new Vector2(Width, 74f), "Ana menü", null, 32);
            UiKit.Label(UiKit.Rect("Ayarlar", card, mid, new Vector2(0f, 0.5f), new Vector2(-Width * 0.5f + 4f, -18f), new Vector2(Width, 30f)),
                "AYARLAR", UiKit.Body, 20, Alpha(UiKit.Spirit, 0.8f), TextAnchor.MiddleLeft);
            items[Effect] = effect = new MenuSlider(card, "Efekt", new Vector2(0f, -76f), new Vector2(Width, 72f), "Efekt sesi");
            items[Music] = music = new MenuSlider(card, "Muzik", new Vector2(0f, -156f), new Vector2(Width, 72f), "Müzik");
            items[Shake] = shake = new MenuToggle(card, "Sarsinti", new Vector2(0f, -236f), new Vector2(Width, 72f), "Ekran sarsıntısı");
            UiKit.Label(UiKit.Rect("Yonerge", card, new Vector2(0.5f, 0f), mid, new Vector2(0f, 40f), new Vector2(Width, 30f)),
                "W / S: seç     A / D: ayarla     Enter: onayla     Esc: devam", UiKit.Body, 19, Alpha(UiKit.Ink, 0.42f), TextAnchor.MiddleCenter);
        }

        // ---------------- açma ve kapama ----------------

        public bool CanOpen
        {
            get
            {
                return PauseGate.CanOpen(new PauseBlockers
                {
                    Human = player != null && player.RestartsRun,
                    OtherFreeze = GameFreeze.BlocksInput,
                    OtherScreen = StoryIntro.Current != null || Lesson.Current != null || ThanksCard.Current != null,
                    Dialogue = DialogueBox.IsOpen,
                    Travel = SceneTravel.Busy,
                    Arrival = VillageArrival.Playing,
                    Dead = player != null && player.Health.IsDead,
                    PlayerHeld = player != null && player.Frozen,
                });
            }
        }

        public bool Open()
        {
            if (open || !CanOpen)
                return false;
            open = true;
            GameFreeze.Hold(this);
            openedAt = Time.unscaledTime;
            closedAt = -1f;
            dragging = null;
            focus.Hover(Resume);
            effect.Value = GameOptions.Current.Effect;
            music.Value = GameOptions.Current.Music;
            shake.On = GameOptions.Current.Shake;
            shake.Snap();
            Canvas.gameObject.SetActive(true);
            if (Mouse.current != null)
                lastMouse = Mouse.current.position.ReadValue();
            Cursor.visible = true;
            Animate();
            return true;
        }

        public void Close()
        {
            if (!open)
                return;
            open = false;
            dragging = null;
            closedAt = Time.unscaledTime;
            GameOptions.Flush();
            GameFreeze.Release(this);   // oyun hemen yürür; bu karede basılan tuş oyuna geçmez (GameFreeze.BlocksInput)
        }

        // zindanın başı: ilerleme (yay, görülen öğretici) korunur, ölüm sayılmaz, can dolar
        public void RestartRun()
        {
            if (!open || SceneTravel.Busy)
                return;
            Close();
            SceneTravel.Go(MainMenu.FirstScene);
        }

        public void ToMainMenu()
        {
            if (!open || SceneTravel.Busy)
                return;
            Close();
            GolemBrainHub.SaveNow();
            SceneTravel.Go(MainMenu.SceneName);
        }

        // ---------------- akış ----------------

        private void Update()
        {
            // oyuncuyu bot devraldıysa durdurma menüsünün yeri yok
            if (player == null || !player.RestartsRun)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (open)
                ReadInput();
            else if (closedAt < 0f && UiInput.Pause)
                Open();
            if (!Canvas.gameObject.activeSelf)
                return;
            for (int i = 0; i < items.Length; i++)
                items[i].Tick(open && i == focus.Index, dt);
            Animate();
            if (!open && Time.unscaledTime - closedAt >= Leave)
            {
                Canvas.gameObject.SetActive(false);
                closedAt = -1f;
            }
        }

        private void ReadInput()
        {
            if (UiInput.Back && Time.unscaledTime > openedAt)
            {
                Close();
                return;
            }
            int step = UiInput.Vertical;
            if (step != 0)
                focus.Move(step);
            int side = UiInput.Horizontal;
            if (side != 0)
                Adjust(focus.Index, side);

            Mouse m = Mouse.current;
            if (m != null)
            {
                Vector2 at = m.position.ReadValue();
                int over = -1;
                for (int i = 0; i < items.Length; i++)
                    if (items[i].Contains(at, Canvas.worldCamera))
                        over = i;
                if (over >= 0 && (at - lastMouse).sqrMagnitude > 1f && dragging == null)
                    focus.Hover(over);
                lastMouse = at;
                if (m.leftButton.wasPressedThisFrame && over >= 0)
                {
                    focus.Hover(over);
                    if (items[over] is MenuSlider s)
                        dragging = s;
                    else
                    {
                        Activate(over);
                        return;
                    }
                }
                if (dragging != null)
                {
                    if (m.leftButton.isPressed)
                        SetSlider(dragging, dragging.ValueAt(at, Canvas.worldCamera));
                    else
                        dragging = null;
                }
            }
            if (UiInput.Confirm)
                Activate(focus.Index);
        }

        public void Activate(int index)
        {
            if (!open)
                return;
            items[index].Pressed();
            switch (index)
            {
                case Resume: Close(); break;
                case Restart: RestartRun(); break;
                case ToMenu: ToMainMenu(); break;
                case Shake: Adjust(Shake, 1); break;
            }
        }

        // kaydırıcıda bir adım, anahtarda aç/kapa
        public void Adjust(int index, int direction)
        {
            if (!open)
                return;
            if (index == Effect)
                SetSlider(effect, GameSettings.Nudge(effect.Value, direction));
            else if (index == Music)
                SetSlider(music, GameSettings.Nudge(music.Value, direction));
            else if (index == Shake)
            {
                shake.On = !shake.On;
                GameOptions.SetShake(shake.On);
            }
        }

        private void SetSlider(MenuSlider s, float v)
        {
            s.Value = v;
            if (s == effect)
                GameOptions.SetEffect(v);
            else
                GameOptions.SetMusic(v);
        }

        private void Animate()
        {
            float now = Time.unscaledTime, k = UiKit.EaseOut((now - openedAt) / Enter);
            float gone = open ? 0f : Mathf.Clamp01((now - closedAt) / Leave);
            all.alpha = open ? k : 1f - gone;
            card.localScale = Vector3.one * (open ? Mathf.Lerp(0.95f, 1f, k) : Mathf.Lerp(1f, 0.97f, gone));
        }

        private static Color Alpha(Color c, float a) { c.a = a; return c; }
    }
}
