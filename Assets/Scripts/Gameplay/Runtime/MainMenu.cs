using Echoborne.AI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Ana menü (hocanın şartı: oyun eğitimsiz ya da ön eğitimli golemlerle başlatılabilmeli, seçenek açıkça sunulmalı).
    // Arkada karanlıkta akı kayası ruh ışığıyla durur, kamera ağır ağır nefes alır. Seçim fareyle, klavyeyle (W/S, oklar,
    // Enter, boşluk) ya da gamepad'le. Seçilen modla golem beyni yeniden kurulur, ilerleme sıfırlanır ve Arena açılır.
    public class MainMenu : MonoBehaviour
    {
        public const string SceneName = "AnaMenu", FirstScene = "Arena";
        public const int Untrained = 0, Trained = 1, Quit = 2;

        private const float Enter = 0.22f, Stagger = 0.05f, TitleIn = 0.7f, VeilOut = 0.9f;
        private const float ColumnX = -430f, ColumnW = 780f;

        [SerializeField] private Camera view;
        [SerializeField] private Transform pivot;          // kamera bunun çevresinde nefes alır (kaya)

        public static MainMenu Current { get; private set; }

        private readonly MenuFocus focus = new MenuFocus(3);
        private MenuButton[] items;
        private CanvasGroup group, titleGroup;
        private CanvasGroup[] itemGroups;
        private RectTransform title;
        private Image veil;
        private Vector3 camPos;
        private Quaternion camRot;
        private Vector2 lastMouse;
        private float openedAt;
        private bool picked;

        public Canvas Canvas { get; private set; }
        public int FocusIndex { get { return focus.Index; } }
        public bool Picked { get { return picked; } }

        private void Awake()
        {
            Current = this;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            openedAt = Time.unscaledTime;
            if (view != null)
            {
                camPos = view.transform.position;
                camRot = view.transform.rotation;
            }
            Build();
            if (Mouse.current != null)
                lastMouse = Mouse.current.position.ReadValue();
            Draw(0f);
        }

        private void OnDestroy()
        {
            if (Current == this)
                Current = null;
        }

        private void Build()
        {
            Canvas = UiKit.Canvas("Canvas", transform, 50);
            RectTransform root = UiKit.Fill("Menu", Canvas.transform);
            group = root.gameObject.AddComponent<CanvasGroup>();
            Vector2 mid = Vector2.one * 0.5f, leftPivot = new Vector2(0f, 0.5f);

            // sol yan hafifçe kararır: yazı kayanın ışığıyla yarışmasın
            UiKit.Image(UiKit.Rect("Golge", root, new Vector2(0f, 0.5f), mid, new Vector2(260f, 0f), new Vector2(1500f, 1700f)), UiKit.Soft, new Color(0f, 0f, 0f, 0.55f));

            title = UiKit.Rect("Baslik", root, mid, leftPivot, new Vector2(ColumnX - ColumnW * 0.5f, 250f), new Vector2(900f, 150f));
            titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            Text name = UiKit.Label(UiKit.Fill("Ad", title), "Echoborne", UiKit.Title, 132, UiKit.Ink, TextAnchor.MiddleLeft);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Image(UiKit.Rect("Cizgi", title, new Vector2(0f, 0f), leftPivot, new Vector2(6f, -6f), new Vector2(200f, 2f)), null, Alpha(UiKit.Gold, 0.6f));
            Text motto = UiKit.Label(UiKit.Rect("Soz", title, new Vector2(0f, 0f), leftPivot, new Vector2(6f, -44f), new Vector2(700f, 44f)),
                "Yankı seni hatırlar.", UiKit.Title, 32, UiKit.Dim, TextAnchor.MiddleLeft);
            motto.fontStyle = FontStyle.Italic;

            UiKit.Label(UiKit.Rect("Soru", root, mid, leftPivot, new Vector2(ColumnX - ColumnW * 0.5f + 4f, 52f), new Vector2(ColumnW, 36f)),
                "GOLEMLER NASIL BAŞLASIN?", UiKit.Body, 20, Alpha(UiKit.Spirit, 0.8f), TextAnchor.MiddleLeft);

            items = new MenuButton[3];
            items[Untrained] = new MenuButton(root, "Egitimsiz Basla", new Vector2(ColumnX, -30f), new Vector2(ColumnW, 112f),
                "Eğitimsiz başla", "Golemler sıfırdan, rastgele başlar ve oynadıkça öğrenir");
            items[Trained] = new MenuButton(root, "Egitimli Basla", new Vector2(ColumnX, -156f), new Vector2(ColumnW, 112f),
                "Eğitimli başla", "Golemler ön eğitimli modelle başlar, oynadıkça öğrenmeyi sürdürür");
            items[Quit] = new MenuButton(root, "Cikis", new Vector2(ColumnX, -268f), new Vector2(ColumnW, 76f), "Çıkış", null, 32);
            itemGroups = new CanvasGroup[items.Length];
            for (int i = 0; i < items.Length; i++)
                itemGroups[i] = items[i].Root.gameObject.AddComponent<CanvasGroup>();

            UiKit.Label(UiKit.Rect("Yonerge", root, mid, leftPivot, new Vector2(ColumnX - ColumnW * 0.5f + 4f, -420f), new Vector2(900f, 32f)),
                "W / S ya da oklar: seç     Enter: başla     Esc oyunda: durdur", UiKit.Body, 20, Alpha(UiKit.Ink, 0.42f), TextAnchor.MiddleLeft);

            // oyun ilk açılışta karanlıktan gelir; menüye sahne geçişiyle dönülünce örtüyü geçiş verir
            veil = UiKit.Image(UiKit.Fill("Ortu", Canvas.transform), null, SceneTravel.Busy ? Color.clear : Color.black);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (!picked && !SceneTravel.Busy)
                ReadInput();
            for (int i = 0; i < items.Length; i++)
                items[i].Tick(i == focus.Index, dt);
            Draw(Time.unscaledTime - openedAt);
            Breathe(Time.unscaledTime - openedAt);
        }

        private void ReadInput()
        {
            int step = UiInput.Vertical;
            if (step != 0)
                focus.Move(step);

            Mouse m = Mouse.current;
            if (m != null)
            {
                Vector2 at = m.position.ReadValue();
                int over = -1;
                for (int i = 0; i < items.Length; i++)
                    if (items[i].Contains(at, Canvas.worldCamera))
                        over = i;
                // durgun imleç klavyenin odağını çalmasın: yalnız fare kıpırdayınca
                if (over >= 0 && (at - lastMouse).sqrMagnitude > 1f)
                    focus.Hover(over);
                lastMouse = at;
                if (over >= 0 && m.leftButton.wasPressedThisFrame)
                {
                    focus.Hover(over);
                    Pick(over);
                    return;
                }
            }
            if (UiInput.Confirm)
                Pick(focus.Index);
        }

        // seçim: tıkta düğme hemen basılır, ekran kararırken yeni oyun kurulur
        public void Pick(int index)
        {
            if (picked || index < 0 || index >= items.Length)
                return;
            focus.Hover(index);
            items[index].Pressed();
            if (index == Quit)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }
            picked = true;
            StartRun(index == Trained ? AiMode.Trained : AiMode.Untrained);
        }

        // Golem beyni seçilen modla başlar: eğitimsiz her seferinde yeni bir rastgele ağ; eğitimli oyun açıldıktan sonraki ilk
        // seçimde gömülü modelden, sonra (oyun açıkken) o ana kadar öğrendiği ağla (GolemBrainHub.NewRun, ModelStore).
        // Önceki oyunun ağı kendi modunun klasörüne yazılır (açılışta okunmaz); eğitimsiz mod eğitimli kayda hiç yazmaz.
        public static void StartRun(AiMode mode)
        {
            GolemBrainHub.NewRun(mode);
            RunProgress.Restart();
            SceneTravel.Go(FirstScene);
        }

        private void Draw(float age)
        {
            veil.color = new Color(0f, 0f, 0f, veil.color.a > 0f ? 1f - Mathf.SmoothStep(0f, 1f, age / VeilOut) : 0f);
            float t = Mathf.Clamp01(age / TitleIn);
            titleGroup.alpha = Mathf.SmoothStep(0f, 1f, t);
            title.anchoredPosition = new Vector2(title.anchoredPosition.x, 250f - 12f * (1f - UiKit.EaseOut(t)));
            for (int i = 0; i < items.Length; i++)
            {
                // düğmeler başlıktan sonra sırayla gelir
                float k = UiKit.EaseOut((age - 0.25f - i * Stagger) / Enter);
                itemGroups[i].alpha = k;
                if (!picked || i != focus.Index)
                    items[i].Root.localScale *= Mathf.Lerp(0.95f, 1f, k);
            }
        }

        // ağır nefes: kaya çevresinde birkaç derece yana, birkaç santim yukarı
        private void Breathe(float age)
        {
            if (view == null || pivot == null)
                return;
            Quaternion turn = Quaternion.Euler(0f, 2.2f * Mathf.Sin(age * 0.11f), 0f);
            Vector3 p = pivot.position;
            view.transform.SetPositionAndRotation(p + turn * (camPos - p) + Vector3.up * (0.07f * Mathf.Sin(age * 0.17f)), turn * camRot);
        }

        private static Color Alpha(Color c, float a) { c.a = a; return c; }
    }
}
