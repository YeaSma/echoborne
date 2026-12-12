using UnityEngine;

namespace Echoborne.Gameplay
{
    // Vurulunca sallanan, ölünce bir süre sonra canı dolup geri kalkan antrenman mankeni.
    [RequireComponent(typeof(Damageable))]
    public class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private Transform wobbleRoot;
        [SerializeField] private float respawnDelay = 2.5f;
        [SerializeField] private float wobbleAngle = 14f;

        private Damageable health;
        private float wobble;
        private Vector3 wobbleAxis = Vector3.right;
        private float reviveAt = -1f;

        public float TotalDamageTaken { get; private set; }

        private void Awake()
        {
            health = GetComponent<Damageable>();
            if (wobbleRoot == null)
                wobbleRoot = transform;
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void OnDamaged(float amount, Vector3 from)
        {
            TotalDamageTaken += amount;
            Vector3 away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
                wobbleAxis = Vector3.Cross(Vector3.up, away.normalized);
            wobble = 1f;
        }

        private void OnDied()
        {
            reviveAt = Time.time + respawnDelay;
        }

        private void Update()
        {
            if (reviveAt > 0f && Time.time >= reviveAt)
            {
                reviveAt = -1f;
                health.ResetHealth();
            }

            float tilt = health.IsDead ? 80f : wobbleAngle * wobble * Mathf.Sin(Time.time * 30f);
            wobbleRoot.localRotation = Quaternion.AngleAxis(tilt, transform.InverseTransformDirection(wobbleAxis));
            wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 3f);
        }
    }
}
