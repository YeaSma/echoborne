using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoborne.Gameplay
{
    // Odalar arası geçiş: ekran kararır, sahne yüklenir, aydınlanır. Oyuncunun canı istenirse yeni odaya taşınır.
    public class SceneTravel : MonoBehaviour
    {
        private const float FadeOut = 0.7f, FadeIn = 0.8f;

        private static SceneTravel current;
        private float dark;

        public static bool Busy { get { return current != null; } }

        // health: yeni odaya taşınacak can; null ise oyuncu dolu canla başlar
        public static void Go(string scene, float? health = null)
        {
            if (Busy)
                return;
            current = new GameObject("Sahne Gecisi").AddComponent<SceneTravel>();
            DontDestroyOnLoad(current.gameObject);
            current.StartCoroutine(current.Run(scene, health));
        }

        private IEnumerator Run(string scene, float? health)
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
                player.Frozen = true;
            while (dark < 1f)
            {
                dark = Mathf.MoveTowards(dark, 1f, Time.unscaledDeltaTime / FadeOut);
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
                yield return null;
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        private void OnGUI()
        {
            GUI.depth = -100;
            GUI.color = new Color(0f, 0f, 0f, dark);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        }
    }
}
