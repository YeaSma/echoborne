using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // GEÇİCİ beyin (Emre, 2026-12-13: "önce gövde, beyin sonra"). En yakın oyuncuya yürür, araya engel
    // girerse dolaşır (WalkField), menzile girince yere vurur. DQN beyni geldiğinde bu bileşen onunla değişir; golem yalnız
    // Move / Face / TrySlam komutlarını bilir, kararın nereden geldiğini bilmez.
    [RequireComponent(typeof(Golem))]
    public class GolemChaseBrain : MonoBehaviour
    {
        [SerializeField] private float thinkInterval = 0.2f;

        private const float Elbow = 0.7f;   // öbür golemle arasında bırakmaya çalıştığı boşluk (m)

        private Golem golem;
        private CharacterController body;
        private float nextThink;

        private void Awake()
        {
            golem = GetComponent<Golem>();
            body = GetComponent<CharacterController>();
        }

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
            bool direct = true;
            Vector3 way = dist > golem.SlamRange * 0.75f ? Way(target.transform.position, out direct) : Vector3.zero;
            // düz gidemiyor ama vuruşu yetişiyorsa (oyuncu golemin sığmadığı köşede) dolaşmaz, olduğu yerden vurur
            if (!direct && dist <= golem.SlamRange * 0.95f)
                way = Vector3.zero;
            golem.Move(way);
            golem.Face(direct || way == Vector3.zero ? to : way); // dolaşırken yürüdüğü yere bakar

            if (dist <= golem.SlamRange * 0.95f && Vector3.Angle(transform.forward, to) < 35f)
                golem.TrySlam();
        }

        // hedefe giden yürüme yönü: engelin çevresinden, öbür golemlere sürtünmeden
        private Vector3 Way(Vector3 target, out bool direct)
        {
            Vector3 at = transform.position;
            NVector2 goal = new NVector2(target.x, target.z), next;
            if (!WalkField.For(body.radius).Next(new NVector2(at.x, at.z), goal, out next))
                next = goal;
            direct = next == goal;
            Vector3 way = new Vector3(next.X - at.x, 0f, next.Y - at.z);
            if (way.sqrMagnitude < 0.01f)
                return Vector3.zero; // gidilebilecek en yakın yerde
            way.Normalize();

            Vector3 push = Vector3.zero;
            var all = Damageable.All;
            for (int i = 0; i < all.Count; i++)
            {
                CharacterController other;
                if (all[i] == golem.Health || all[i].IsDead || all[i].Team != golem.Health.Team || !all[i].TryGetComponent(out other))
                    continue;
                Vector3 away = at - all[i].transform.position;
                away.y = 0f;
                float gap = away.magnitude - body.radius - other.radius;
                if (gap > Elbow || away.sqrMagnitude < 0.0001f)
                    continue;
                away.Normalize();
                float k = 1f - Mathf.Clamp01(gap / Elbow);
                // tam önündeyse geri itilip durmasın, yanından geçsin
                if (Vector3.Dot(way, away) < -0.3f)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, away);
                    push += side * (Vector3.Dot(side, way) >= 0f ? 1.2f : -1.2f) * k;
                }
                push += away * (0.6f * k);
            }
            return (way + push).normalized;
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
