using UnityEngine;

namespace Echoborne.Gameplay
{
    // GEÇİCİ beyin (Emre, 2026-12-13: "önce gövde, beyin sonra"). En yakın oyuncuya yürür,
    // menzile girince yere vurur. DQN beyni geldiğinde bu bileşen onunla değişir; golem yalnız
    // Move / Face / TrySlam komutlarını bilir, kararın nereden geldiğini bilmez.
    [RequireComponent(typeof(Golem))]
    public class GolemChaseBrain : MonoBehaviour
    {
        [SerializeField] private float thinkInterval = 0.2f;

        private Golem golem;
        private float nextThink;

        private void Awake() { golem = GetComponent<Golem>(); }

        private void Update()
        {
            if (!golem.IsActive || Time.time < nextThink)
                return;
            nextThink = Time.time + thinkInterval;

            Damageable target = NearestEnemy();
            if (target == null)
            {
                golem.Move(Vector3.zero);
                return;
            }
            Vector3 to = target.transform.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            golem.Face(to);
            if (dist > golem.SlamRange * 0.75f)
                golem.Move(to / dist);
            else
                golem.Move(Vector3.zero);

            if (dist <= golem.SlamRange * 0.95f && Vector3.Angle(transform.forward, to) < 35f)
                golem.TrySlam();
        }

        private Damageable NearestEnemy()
        {
            Damageable best = null;
            float bestD = float.MaxValue;
            var all = Damageable.All;
            for (int i = 0; i < all.Count; i++)
            {
                Damageable d = all[i];
                if (d.IsDead || !Damageable.AreEnemies(golem.Health, d) || d.Team != Team.Player)
                    continue;
                float dd = (d.transform.position - transform.position).sqrMagnitude;
                if (dd < bestD) { bestD = dd; best = d; }
            }
            return best;
        }
    }
}
