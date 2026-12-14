using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoborne.Gameplay
{
    // Oyunu durdurur: öğretici, açılış yazısı, menü. Zaman akmaz, oyuncu girdi okumaz; müzik ve arayüz sürer
    // (onlar unscaledDeltaTime kullanır). Her sahip kendi bıraktığını geri verir, sıraları önemli değildir.
    public static class GameFreeze
    {
        private static readonly FreezeOwners owners = new FreezeOwners();
        private static float scaleBefore = 1f;

        public static bool Active { get { return owners.Active; } }

        // donmuşken ve bırakıldığı karede: ekranı kapatan basış silaha, atılmaya ya da sandığa geçmez
        public static bool BlocksInput { get { return owners.BlocksInput(Time.frameCount); } }

        public static void Hold(object owner)
        {
            if (!owners.Hold(owner))
                return;
            scaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
        }

        public static void Release(object owner)
        {
            if (owners.Release(owner, Time.frameCount))
                Time.timeScale = scaleBefore;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        private static void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (owners.Prune(o => o is Object && (Object)o == null, Time.frameCount))
                Time.timeScale = scaleBefore;
        }
    }
}
