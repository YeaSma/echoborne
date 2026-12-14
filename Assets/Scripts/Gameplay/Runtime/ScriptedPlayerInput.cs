using UnityEngine;

namespace Echoborne.Gameplay
{
    // Botların ve testlerin kullandığı giriş: değerleri kod yazar, "basıldı" bayrakları tek kare sürer.
    [DefaultExecutionOrder(-100)]
    public class ScriptedPlayerInput : MonoBehaviour, IPlayerInput
    {
        public Vector2 Move { get; set; }
        public bool HasAim { get; set; }
        public Vector3 AimPoint { get; set; }
        public bool AttackPressed { get; private set; }
        public bool SkillPressed { get; private set; }
        public bool DashPressed { get; private set; }
        public bool SwitchPressed { get; private set; }

        public bool InteractPressed { get; private set; }

        private bool queueAttack, queueSkill, queueDash, queueSwitch, queueInteract;

        public void PressAttack() { queueAttack = true; }
        public void PressSkill() { queueSkill = true; }
        public void PressDash() { queueDash = true; }
        public void PressSwitch() { queueSwitch = true; }
        public void PressInteract() { queueInteract = true; }

        // kuyruktaki basış bu karede görünür, sonraki karede söner
        private void Update()
        {
            AttackPressed = queueAttack; queueAttack = false;
            SkillPressed = queueSkill; queueSkill = false;
            DashPressed = queueDash; queueDash = false;
            SwitchPressed = queueSwitch; queueSwitch = false;
            InteractPressed = queueInteract; queueInteract = false;
        }
    }
}
