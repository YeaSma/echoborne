using UnityEngine;

namespace Echoborne.Gameplay
{
    // Graybox aşaması için geçici ekran bilgisi: can, silah, bekleme süreleri, kontroller.
    // Gerçek arayüz gelince kaldırılacak.
    public class DebugHud : MonoBehaviour
    {
        [SerializeField] private PlayerController player;

        private GUIStyle style;

        private void OnGUI()
        {
            if (player == null)
                return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                style.normal.textColor = Color.white;
            }

            Damageable hp = player.Health;
            WeaponBase weapon = player.Weapons.Current;
            string text =
                "Can: " + Mathf.CeilToInt(hp.Health.Current) + " / " + Mathf.CeilToInt(hp.Health.Max) +
                (hp.IsDead ? "  (öldün, yeniden doğuyorsun)" : "") + "\n" +
                "Silah: " + (weapon != null ? weapon.DisplayName : "-") +
                "  (" + (player.Weapons.CurrentIndex + 1) + "/" + player.Weapons.Count + ")\n" +
                "Beceri: " + Ready(weapon != null ? weapon.SkillCooldown01 : 0f) +
                "   Atılma: " + Ready(player.DashCooldown01) + "\n\n" +
                "WASD yürü · fare nişan · sol tık saldırı · sağ tık beceri · boşluk atılma · Q silah";

            GUI.Label(new Rect(16, 12, 900, 140), text, style);
        }

        private static string Ready(float cooldown01)
        {
            return cooldown01 <= 0f ? "hazır" : "%" + Mathf.RoundToInt((1f - cooldown01) * 100f);
        }
    }
}
