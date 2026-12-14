using UnityEngine;

namespace Echoborne.Gameplay
{
    // Yadigâr kılıç: 3 vuruşluk kombo, beceri olarak dönen kesik. Savuruşun görüntüsü PlayerBody'de.
    public class SwordWeapon : WeaponBase
    {
        [Header("Kombo")]
        [SerializeField] private float[] comboDamage = { 10f, 10f, 18f };
        [SerializeField] private float attackRange = 2.1f;
        [SerializeField] private float attackArc = 120f;
        [SerializeField] private float attackInterval = 0.3f;
        [SerializeField] private float comboWindow = 0.7f;

        [Header("Beceri: dönen kesik")]
        [SerializeField] private float spinRadius = 2.9f;
        [SerializeField] private float spinDamage = 22f;
        [SerializeField] private float spinCooldown = 5f;

        private Cooldown attackCooldown;
        private Cooldown skillCooldown;
        private ComboTracker combo;

        public int LastComboStep { get; private set; } = -1;
        public int LastHitCount { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            attackCooldown = new Cooldown(attackInterval);
            skillCooldown = new Cooldown(spinCooldown);
            combo = new ComboTracker(comboDamage.Length, comboWindow);
        }

        public override float SkillCooldown01 { get { return skillCooldown.Normalized(Time.time); } }

        public override bool TryAttack()
        {
            if (!Equipped || !attackCooldown.TryTrigger(Time.time))
                return false;

            SlowWalk();
            int step = combo.Advance(Time.time);
            LastComboStep = step;
            float range = combo.IsFinisher(step) ? attackRange * 1.15f : attackRange;
            LastHitCount = HitArc(range, attackArc, comboDamage[step]);
            return true;
        }

        public override bool TrySkill()
        {
            if (!Equipped || !skillCooldown.TryTrigger(Time.time))
                return false;

            SlowWalk();
            combo.Reset();
            LastHitCount = HitArc(spinRadius, 360f, spinDamage);
            return true;
        }

        public override void SetEquipped(bool on)
        {
            base.SetEquipped(on);
            if (!on)
                combo.Reset();
        }
    }
}
