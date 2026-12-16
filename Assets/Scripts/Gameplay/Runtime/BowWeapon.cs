using UnityEngine;

namespace Echoborne.Gameplay
{
    // Ruh yayı: temel atış tek ok, beceri sıradaki herkesi delen ok. Ok, basınca germe kadar sonra o anki nişana çıkar.
    // Görüntüsü PlayerBody ve BowView'da. Oyuncuda kapalı hazır durur, sandıktan alınınca açılır (PlayerWeapons.TakeBow).
    public class BowWeapon : WeaponBase
    {
        [SerializeField] private SpiritArrow arrowPrefab;
        [SerializeField] private float drawTime = 0.12f;      // basışla okun çıkışı arası
        [SerializeField] private float arrowHeight = 1.2f;

        [Header("Ok")]
        [SerializeField] private float damage = 9f;
        [SerializeField] private float attackInterval = 0.45f;
        [SerializeField] private float arrowSpeed = 26f;
        [SerializeField] private float arrowRange = 16f;

        [Header("Beceri: delici ok")]
        [SerializeField] private float pierceDamage = 24f;
        [SerializeField] private float pierceCooldown = 6f;

        private readonly PendingShot shot = new PendingShot();
        private Cooldown attackCooldown;
        private Cooldown skillCooldown;
        private bool piercing;
        private PlayerController mover;

        public bool Drawing { get { return shot.Waiting; } }
        public override float SkillCooldown01 { get { return skillCooldown.Normalized(Time.time); } }

        // yuvarlanırken yay gerilmez: ok yuvarlanmanın ortasında çıkardı
        private bool Rolling { get { return mover != null && mover.IsDashing; } }

        protected override void Awake()
        {
            base.Awake();
            attackCooldown = new Cooldown(attackInterval);
            skillCooldown = new Cooldown(pierceCooldown);
            mover = GetComponentInParent<PlayerController>();
        }

        public override bool TryAttack()
        {
            if (!Equipped || Rolling || !attackCooldown.TryTrigger(Time.time))
                return false;
            Draw(false);
            return true;
        }

        public override bool TrySkill()
        {
            if (!Equipped || Rolling || !skillCooldown.TryTrigger(Time.time))
                return false;
            attackCooldown.TryTrigger(Time.time);   // delici oku germek de yayı meşgul eder
            Draw(true);
            return true;
        }

        private void Draw(bool pierce)
        {
            if (shot.Waiting)
                Loose();   // elde gerili ok kaldıysa boşa gitmesin
            SlowWalk();
            piercing = pierce;
            shot.Start(Time.time, drawTime);
        }

        private void Update()
        {
            if (Owner.IsDead)
                shot.Cancel();
            else if (shot.TryRelease(Time.time))
                Loose();
        }

        private void Loose()
        {
            shot.Cancel();
            Transform o = Owner.transform;
            Vector3 from = o.position + Vector3.up * arrowHeight;
            SpiritArrow arrow = Instantiate(arrowPrefab, from, Quaternion.LookRotation(o.forward, Vector3.up));
            arrow.Fly(Owner, (piercing ? pierceDamage : damage) * DamageScale, arrowSpeed, arrowRange, piercing);
            GameSound.Play(Sfx.Savur1, from, piercing ? 1.3f : 1.7f);
        }

        // atılma germeyi keser: ok çıkmaz, harcanan bekleme geri verilir
        public override void Interrupt()
        {
            if (!shot.Waiting)
                return;
            shot.Cancel();
            attackCooldown.Reset();
            if (piercing)
                skillCooldown.Reset();
        }

        public override void SetEquipped(bool on)
        {
            base.SetEquipped(on);
            if (!on)
                shot.Cancel();
        }
    }
}
