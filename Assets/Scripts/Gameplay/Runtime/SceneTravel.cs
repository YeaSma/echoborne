using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Odalar arası geçiş: ekran kararır, sahne yüklenir, aydınlanır. Oyuncunun canı istenirse yeni odaya taşınır.
    // Köye dönüş ise ışıkla olur (GoInLight): ruh kolundan ışık büyür, oyuncu içinde kaybolur, ekran ruh renginde
    // aydınlığa geçer; köyde aydınlık açılırken karşılama (VillageArrival) oynar. Geçiş karşılama bitene kadar sürer.
    public class SceneTravel : MonoBehaviour
    {
        private const float FadeOut = 0.7f, FadeIn = 0.8f;
        private static readonly Color LightColor = new Color(0.86f, 0.95f, 1f);

        private static SceneTravel current;
        private float dark;
        private bool inLight;
        private Image veil, bloom;

        public static bool Busy { get { return current != null; } }
        public static bool InLight { get { return current != null && current.inLight; } }
        public static Canvas Canvas { get { return current != null ? current.veil.canvas : null; } }   // çekim için

        // health: yeni odaya taşınacak can; null ise oyuncu dolu canla başlar
        public static void Go(string scene, float? health = null)
        {
            if (Busy)
                return;
            Begin(false).StartCoroutine(current.Run(scene, health));
        }

        // Işıkla köye: geçiş başladıysa true (zaten bir geçiş sürüyorsa false)
        public static bool GoInLight(string scene, PlayerController player)
        {
            if (Busy)
                return false;
            Begin(true).StartCoroutine(current.RunInLight(scene, player));
            return true;
        }

        private static SceneTravel Begin(bool inLight)
        {
            current = new GameObject("Sahne Gecisi").AddComponent<SceneTravel>();
            current.inLight = inLight;
            DontDestroyOnLoad(current.gameObject);
            return current;
        }

        private void Awake()
        {
            Canvas c = UiKit.Canvas("Canvas", transform, 100);
            bloom = UiKit.Image(UiKit.Rect("Isik", c.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 600f), UiKit.Soft, Color.clear);
            veil = UiKit.Image(UiKit.Fill("Ortu", c.transform), null, Color.clear);
            veil.transform.SetAsFirstSibling();
        }

        private IEnumerator Run(string scene, float? health)
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
                player.Frozen = true;
            while (dark < 1f)
            {
                dark = Mathf.MoveTowards(dark, 1f, Time.unscaledDeltaTime / FadeOut);
                Draw();
                yield return null;
            }
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            player = FindAnyObjectByType<PlayerController>();
            if (player != null && health.HasValue)
                player.Health.Health.TakeDamage(player.Health.Health.Max - Mathf.Max(1f, health.Value));
            yield return null;   // kamera yeni yerine otursun
            while (dark > 0f)
            {
                // yükleme karesi uzun sürer, aydınlanmayı atlatmasın
                dark = Mathf.MoveTowards(dark, 0f, Mathf.Min(Time.unscaledDeltaTime, 0.05f) / FadeIn);
                Draw();
                yield return null;
            }
            Destroy(gameObject);
        }

        private IEnumerator RunInLight(string scene, PlayerController player)
        {
            ArmLight arm = player != null ? player.GetComponentInChildren<ArmLight>() : null;
            if (player != null)
                player.Frozen = true;
            Vector3 hand = arm != null ? arm.HandPoint : player != null ? player.transform.position + Vector3.up : Vector3.zero;
            for (float t = 0f; t < SpiritFade.LeaveTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                LightPose p = SpiritFade.Leave(t);
                if (arm != null)
                {
                    if (p.BodyShown)
                        hand = arm.LeavePoint(p);   // örtene kadar elden gövdenin ortasına kayar; örtünce yerinde kalır
                    arm.Pose(p, hand);
                }
                dark = p.Screen;
                Draw(hand + Vector3.up * p.Lift);
                yield return null;
            }
            dark = 1f;
            Draw();
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;   // karşılama başlasın, kamera yerine otursun
            for (float t = 0f; t < SpiritFade.Clear; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                dark = SpiritFade.Arrive(t).Screen;
                Draw();
                yield return null;
            }
            dark = 0f;
            Draw();
            while (VillageArrival.Playing)
                yield return null;
            Destroy(gameObject);
        }

        // ışıkla geçişte aydınlık ışığın ekrandaki yerinden yayılır
        private void Draw(Vector3? from = null)
        {
            if (!inLight)
            {
                veil.color = new Color(0f, 0f, 0f, dark);
                return;
            }
            veil.color = new Color(LightColor.r, LightColor.g, LightColor.b, dark);
            Camera cam = Camera.main;
            RectTransform r = bloom.rectTransform;
            if (from.HasValue && cam != null)
            {
                Vector3 s = cam.WorldToViewportPoint(from.Value);
                RectTransform canvas = (RectTransform)veil.canvas.transform;
                r.anchoredPosition = new Vector2((s.x - 0.5f) * canvas.rect.width, (s.y - 0.5f) * canvas.rect.height);
            }
            r.sizeDelta = Vector2.one * Mathf.Lerp(500f, 4200f, dark);
            bloom.color = new Color(1f, 1f, 1f, Mathf.Clamp01(dark * 2.5f) * (1f - dark * dark));
        }

        private void OnDestroy()
        {
            if (current == this)
                current = null;
        }
    }
}
