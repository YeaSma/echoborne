using System.Collections.Generic;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oyuncunun taşıdığı her silahın ortak yüzü: temel saldırı ve beceri.
    public abstract class WeaponBase : MonoBehaviour
    {
        [SerializeField] private string displayName = "Silah";
        [SerializeField] private GameObject visual;

        // Vururken yürüyüş yavaşlar: golemin çevresinde tam hızla dönerken bedava vurulmasın (Emre, 2026-12-14).
        // Atılma yavaşlamaz, vuruştan her an atılarak çıkılır.
        [Header("Vururken yürüyüş")]
        [SerializeField, Range(0f, 1f)] private float swingMoveScale = 0.35f;
        [SerializeField] private float swingMoveTime = 0.35f;

        private float slowUntil;

        public float MoveScale { get { return Time.time < slowUntil ? swingMoveScale : 1f; } }
        protected void SlowWalk() { slowUntil = Time.time + swingMoveTime; }

        public string DisplayName { get { return displayName; } }
        public bool Equipped { get; private set; }
        protected Damageable Owner { get; private set; }

        private PlayerController wielder;

        // demirci kademesi × Öfke iksiri. Silahın kendi değerleri değişmez, vuruşta çarpılır. Bot ve eğitimde hep 1.
        public float DamageScale
        {
            get
            {
                if (wielder == null || !wielder.RestartsRun)
                    return 1f;
                RunProgress run = RunProgress.Current;
                Gear g = Kind;
                return Smithy.DamageScale(g, run.Level(g)) * run.Belt.DamageScale(Time.time);
            }
        }

        public Gear Kind { get { return this is BowWeapon ? Gear.Bow : Gear.Sword; } }

        private static readonly Collider[] hitBuffer = new Collider[64];
        private readonly HashSet<Damageable> hitThisSwing = new HashSet<Damageable>();

        protected virtual void Awake()
        {
            Owner = GetComponentInParent<Damageable>();
            wielder = GetComponentInParent<PlayerController>();
        }

        public abstract bool TryAttack();
        public abstract bool TrySkill();

        // 0 = beceri hazır, 1 = yeni kullanıldı
        public abstract float SkillCooldown01 { get; }

        // atılma araya girince; yalnız hazırlığı olan silah (yayın germesi) bir şey yapar
        public virtual void Interrupt() { }

        public virtual void SetEquipped(bool on)
        {
            Equipped = on;
            if (visual != null)
                visual.SetActive(on);
        }

        // Sahibinin önündeki yaya (arc derece) ya da etrafına (arc >= 360) vurur. Vurulan sayısını döndürür.
        protected int HitArc(float radius, float arcDegrees, float damage)
        {
            Transform origin = Owner != null ? Owner.transform : transform;
            Vector3 center = origin.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(center, radius, hitBuffer, ~0, QueryTriggerInteraction.Ignore);

            hitThisSwing.Clear();
            int hits = 0;
            damage *= DamageScale;
            for (int i = 0; i < count; i++)
            {
                Damageable target = hitBuffer[i].GetComponentInParent<Damageable>();
                if (target == null || target == Owner || target.IsDead || hitThisSwing.Contains(target))
                    continue;
                if (Owner != null && !Damageable.AreEnemies(Owner, target))
                    continue;

                Vector3 to = target.transform.position - origin.position;
                to.y = 0f;
                bool inArc = arcDegrees >= 360f || to.sqrMagnitude < 0.25f
                    || Vector3.Angle(origin.forward, to) <= arcDegrees * 0.5f;
                if (!inArc)
                    continue;

                hitThisSwing.Add(target);
                if (target.TakeDamage(damage, origin.position) > 0f)
                    hits++;
            }
            return hits;
        }
    }
}
