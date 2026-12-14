using System.Collections;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Yadigâr kılıç: 3 vuruşluk kombo, beceri olarak dönen kesik.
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

        [Header("Görünüş")]
        [SerializeField] private Transform swingPivot;

        private Cooldown attackCooldown;
        private Cooldown skillCooldown;
        private ComboTracker combo;
        private Coroutine swingRoutine;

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

            // kombo adımına göre sağdan sola, soldan sağa, son vuruş geniş
            float from = step % 2 == 0 ? -70f : 70f;
            float to = -from;
            if (combo.IsFinisher(step)) { from = -100f; to = 100f; }
            PlaySwing(from, to, 0.12f);
            return true;
        }

        public override bool TrySkill()
        {
            if (!Equipped || !skillCooldown.TryTrigger(Time.time))
                return false;

            SlowWalk();
            combo.Reset();
            LastHitCount = HitArc(spinRadius, 360f, spinDamage);
            PlaySwing(0f, 360f, 0.3f);
            return true;
        }

        public override void SetEquipped(bool on)
        {
            base.SetEquipped(on);
            if (!on)
                combo.Reset();
        }

        private void PlaySwing(float fromYaw, float toYaw, float duration)
        {
            if (swingPivot == null)
                return;
            if (swingRoutine != null)
                StopCoroutine(swingRoutine);
            swingRoutine = StartCoroutine(Swing(fromYaw, toYaw, duration));
        }

        private IEnumerator Swing(float fromYaw, float toYaw, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                k = 1f - (1f - k) * (1f - k); // hızlı başlayıp yavaşlayan
                swingPivot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(fromYaw, toYaw, k), 0f);
                yield return null;
            }
            swingPivot.localRotation = Quaternion.identity;
            swingRoutine = null;
        }
    }
}
