using UnityEngine;

namespace Echoborne.Gameplay
{
    // Golemin yere vurma dışındaki bir saldırısı, bir yuva. Ne zaman kullanılacağına beyin karar verir (Golem.TryAttack);
    // burada yalnız saldırının kendisi var: işareti, hareketi, hasarı, bekleme süresi.
    [RequireComponent(typeof(Golem))]
    public abstract class GolemAttack : MonoBehaviour
    {
        [SerializeField] protected float minRange;      // bu uzaklık aralığında işe yarar
        [SerializeField] protected float maxRange = 4f;
        [SerializeField] protected float cooldown = 6f;
        [SerializeField] protected float damage = 14f;

        protected Golem golem;
        protected AttackCast cast;                      // süren saldırının kaydı; hasar ve mermiler buna yazılır
        private Cooldown timer;
        private float startedAt;

        public float Cooldown01 { get { return timer.Normalized(Time.time); } }
        public float Damage { get { return damage; } }
        public virtual bool Posing { get { return true; } }   // klibi kendisi mi oynatıyor; değilse golem bekleme klibinde kalır

        protected float Elapsed { get { return Time.time - startedAt; } }

        protected virtual void Awake()
        {
            golem = GetComponent<Golem>();
            timer = new Cooldown(cooldown);
        }

        // Hasar alanının golemden uzaklığı, golem oyuncuya bakarken. Alanı çizen ölçülerden hesaplanır.
        // Hedefe atılan mermiler oyuncunun olduğu yere düşer: onlarda 0…maxRange.
        public virtual float HitMin { get { return 0f; } }
        public virtual float HitMax { get { return maxRange; } }

        public bool Reaches(float distance) { return distance >= minRange && distance <= maxRange; }

        internal bool Ready { get { return enabled && timer.IsReady(Time.time); } }

        internal void Begin(AttackCast record)
        {
            timer.TryTrigger(Time.time);
            cast = record;
            startedAt = Time.time;
            OnBegin();
        }

        protected abstract void OnBegin();

        // saldırı sürerken her karede; bitince false
        internal abstract bool Tick();

        // golem ölünce: işaretler söner, atılmamış toplar iptal olur
        internal virtual void Cancel() { }

        // oyuncunun o anki yeri; oyuncu yoksa golemin önü
        protected Vector3 TargetPoint()
        {
            Damageable d = golem.NearestEnemy();
            Vector3 p = d != null ? d.transform.position : transform.position + transform.forward * 5f;
            p.y = transform.position.y;
            return p;
        }

        // klip zamanı: a…b süresinde from…to
        protected static float Along(float t, float a, float b, float from, float to)
        {
            return Mathf.Lerp(from, to, Mathf.InverseLerp(a, b, t));
        }
    }
}
