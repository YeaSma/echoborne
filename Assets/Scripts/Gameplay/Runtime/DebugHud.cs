using UnityEngine;

namespace Echoborne.Gameplay
{
    // Graybox aşaması için geçici ekran bilgisi: can, silah, bekleme süreleri. Kontrolleri öğretici anlatır (Lesson).
    // Gerçek arayüz gelince kaldırılacak.
    public class DebugHud : MonoBehaviour
    {
        [SerializeField] private PlayerController player;

        private GUIStyle style;
        private GUIStyle big;
        private GUIStyle hint;

        public string Message { get; set; }   // ekranın ortasında geçici yazı
        public string Prompt { get; set; }    // ekranın altında ne yapılacağı (sandık, kapı)

        // Yalnız editörde: F1 yapay zekâ modunu değiştirir (eğitimsiz ↔ eğitimli), golemler sıradaki kararda yeni ağa geçer.
        // Oyuncu yapısında mod ana menüden seçilir (MainMenu).
        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (!Application.isEditor || kb == null || !kb.f1Key.wasPressedThisFrame)
                return;
            GolemBrainHub.Mode = GolemBrainHub.Mode == Echoborne.AI.AiMode.Trained ? Echoborne.AI.AiMode.Untrained : Echoborne.AI.AiMode.Trained;
            Message = "Yapay zekâ: " + (GolemBrainHub.Mode == Echoborne.AI.AiMode.Trained ? "eğitimli (" + GolemBrainHub.Agent.epsilon.ToString("0.00") + ")" : "eğitimsiz");
            CancelInvoke(nameof(ClearMessage));
            Invoke(nameof(ClearMessage), 2f);
        }

        private void Start()
        {
            if (player != null)
                player.Health.Healed += OnHealed;
        }

        private void OnHealed(float amount)
        {
            Message = "Dalga bitti   +" + Mathf.CeilToInt(amount) + " can";
            CancelInvoke(nameof(ClearMessage));
            Invoke(nameof(ClearMessage), 2f);
        }

        private void ClearMessage() { Message = null; }

        private void OnGUI()
        {
            if (player == null || GameFreeze.Active || SceneTravel.Busy)   // IMGUI öğreticinin ve geçişin üstüne çizilir
                return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                style.normal.textColor = Color.white;
            }

            string text =
                (Application.isEditor ? "F1: yapay zekâ modu\n" : "") +
                GolemBrainHub.Summary();

            GUI.Label(new Rect(16, 12, 900, 170), text, style);

            if (!string.IsNullOrEmpty(Prompt))
            {
                if (hint == null)
                    hint = new GUIStyle(style) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, Screen.height * 0.8f, Screen.width, 50), Prompt, hint);
            }
            if (string.IsNullOrEmpty(Message))
                return;
            if (big == null)
                big = new GUIStyle(style) { fontSize = 44, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 80), Message, big);
        }

        private static string Ready(float cooldown01)
        {
            return cooldown01 <= 0f ? "hazır" : "%" + Mathf.RoundToInt((1f - cooldown01) * 100f);
        }
    }
}
