using Echoborne.AI;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Golemin beyni: her kararı ortak DQN ağı verir (GolemBrainHub). Hocanın şartı gereği burada koşul tabanlı seçim yoktur:
    // menzil, açı ya da bekleme süresine bakıp saldırı eleyen kod yok, aksiyon maskesi yok. Ağ yuvayı seçer, TryAttack doğrudan
    // çağrılır; başlamazsa aksiyon boşa gider ve küçük ceza alır. Bu bileşen yalnız kararı yürütür:
    //  - hareketler oyuncuya göredir (yaklaş yolu WalkField'dan bulur, öbür golemlere sürtünmez);
    //  - golem her kararda oyuncuya döner (dönme transform işlevi, aksiyon sayılmaz);
    //  - kovalayan lav akarken hareket aksiyonları nişanı kaydırır (Golem.Lead), kombo penceresinde yuva 0 komboyu sürdürür.
    [RequireComponent(typeof(Golem))]
    public class GolemDqnBrain : MonoBehaviour
    {
        [SerializeField] private float thinkInterval = 0.15f;   // kombo penceresi 0,35 sn; ondan kısa olmalı

        private const float Elbow = 0.7f;     // öbür golemle arasında bırakmaya çalıştığı boşluk (m)
        private const float FreeLook = 5f;    // engel ışınlarının boyu (m)

        private Golem golem;
        private CharacterController body;
        private GolemTransitions log;
        private int beamSlot = -1;            // kovalayan lavın yuvası; yoksa -1
        private float nextThink;
        private int chainDecidedFor = -1;
        private float[] lastState;
        private Damageable lastTarget;
        private PlayerController lastPlayer;
        private readonly float[] slotMin = new float[GolemLayout.SlotCount];
        private readonly float[] slotMax = new float[GolemLayout.SlotCount];
        private readonly float[] slotCooldown = new float[GolemLayout.SlotCount];

        public int LastAction { get; private set; } = -1;
        public bool LastWasRandom { get; private set; }
        public int Decisions { get; private set; }

        private void Awake()
        {
            golem = GetComponent<Golem>();
            body = GetComponent<CharacterController>();
            log = new GolemTransitions(GolemBrainHub.Experience);
            GolemAttack[] attacks = GetComponents<GolemAttack>();   // Golem yuvaları aynı sırayla kurar
            for (int i = 0; i < attacks.Length; i++)
                if (attacks[i] is GolemLavaBeam)
                    beamSlot = i + 1;
        }

        private void OnEnable()
        {
            golem.AttackLanded += OnLanded;
            golem.AttackClosed += OnClosed;
            if (golem.Health != null)
                golem.Health.Died += OnDied;
        }

        private void OnDisable()
        {
            golem.AttackLanded -= OnLanded;
            golem.AttackClosed -= OnClosed;
            if (golem.Health != null)
                golem.Health.Died -= OnDied;
        }

        private void OnLanded(AttackCast cast, float damage)
        {
            log.Landed(cast.Number, damage);
            GolemBrainHub.Stats.DamageDealt += damage;
        }

        private void OnClosed(AttackCast cast)
        {
            log.Closed(cast.Number);
            if (cast.Slot >= 0 && cast.Slot < GolemLayout.SlotCount && cast.Hits > 0)
                GolemBrainHub.Stats.HitCasts[cast.Slot]++;
        }

        private void OnDied()
        {
            // bitişte sonraki durum hedefe girmez (yalnız ödül); son görülen durum yeter
            if (lastState != null)
                log.Die(lastState);
        }

        private void Update()
        {
            if (!golem.IsActive)
                return;
            Damageable target = golem.NearestEnemy();
            if (target == null)
            {
                golem.Move(Vector3.zero);
                return;
            }

            AttackCast cast = golem.LastCast;
            bool leading = beamSlot > 0 && golem.IsAttacking && cast != null && cast.Slot == beamSlot;
            bool chain = golem.CanChain;
            if (chain)
            {
                if (cast == null || chainDecidedFor == cast.Number)
                    return;
                chainDecidedFor = cast.Number;          // pencere açılır açılmaz bir kez karar verilir
            }
            else if (golem.IsAttacking && !leading)
                return;                                 // saldırının içinde karar yok
            else if (Time.time < nextThink)
                return;
            nextThink = Time.time + thinkInterval;

            Vector3 to = target.transform.position - transform.position;
            to.y = 0f;
            Vector3 dir = to.sqrMagnitude > 0.0001f ? to.normalized : transform.forward;

            float[] state = Observe(target, to, leading, chain);
            bool random;
            int action = GolemBrainHub.Act(state, out random);
            LastWasRandom = random;
            if (random)
                GolemBrainHub.Stats.RandomDecisions++;
            if (leading)
                GolemBrainHub.Stats.LeadDecisions++;
            if (chain)
                GolemBrainHub.Stats.ChainDecisions++;
            Execute(action, target, dir, leading, chain, state);
        }

        private void Execute(int action, Damageable target, Vector3 dir, bool leading, bool chain, float[] state)
        {
            DecisionKind kind = DecisionKind.Move;
            int castNumber = -1;
            int leads = leading && golem.LastCast != null ? golem.LastCast.Number : -1;

            if (GolemLayout.IsAttack(action))
            {
                int slot = GolemLayout.SlotOf(action);
                bool started = slot < golem.AttackCount && golem.TryAttack(slot);
                if (started)
                {
                    kind = DecisionKind.AttackStarted;
                    castNumber = golem.LastCast.Number;
                    golem.Move(Vector3.zero);
                    GolemBrainHub.Stats.Casts[slot]++;
                }
                else
                {
                    kind = DecisionKind.Wasted;
                    GolemBrainHub.Stats.Wasted[slot]++;
                    // boşa giden saldırı "yürümeye devam" olmasın: önceki yürüyüş komutu sürerse ağ bunu ucuz hareket diye kullanıyordu
                    if (!leading && !chain)
                    {
                        golem.Move(Vector3.zero);
                        golem.Face(dir);
                    }
                }
            }
            else if (leading)
                golem.Lead(Relative(action, dir));      // nişan oyuncunun önüne/arkasına/yanına kayar
            else if (!chain)
            {
                golem.Move(Walk(action, target, dir));
                golem.Face(dir);
            }

            if (kind == DecisionKind.AttackStarted && leads >= 0)
                leads = -1;
            log.Decide(state, action, kind, castNumber, leads);
            lastState = state;
            LastAction = action;
            Decisions++;
            GolemBrainHub.Stats.Decisions++;
            GolemBrainHub.Stats.Chosen[action]++;
            GolemBrainHub.AfterDecision();
        }

        // oyuncuya göre yön: dir golemden oyuncuya
        private static Vector3 Relative(int action, Vector3 dir)
        {
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            switch (action)
            {
                case GolemLayout.Approach: return -dir;     // nişan: oyuncunun golem tarafı
                case GolemLayout.Retreat: return dir;       // nişan: oyuncunun arkası
                case GolemLayout.CircleLeft: return -right;
                case GolemLayout.CircleRight: return right;
                default: return Vector3.zero;
            }
        }

        private Vector3 Walk(int action, Damageable target, Vector3 dir)
        {
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 way;
            switch (action)
            {
                case GolemLayout.Approach: way = Path(target.transform.position); break;
                case GolemLayout.Retreat: way = -dir; break;
                case GolemLayout.CircleLeft: way = -right; break;
                case GolemLayout.CircleRight: way = right; break;
                default: return Vector3.zero;
            }
            return way == Vector3.zero ? way : (way + Spacing(way)).normalized;
        }

        // "Yaklaş" aksiyonunun yürüme yönü (yol + öbür golemlerden aralık). Testler motoru beyinsiz sınamak için de kullanır.
        public Vector3 ApproachWay(Vector3 target)
        {
            Vector3 way = Path(target);
            return way == Vector3.zero ? way : (way + Spacing(way)).normalized;
        }

        // hedefe giden yürüme yönü, engelin çevresinden
        private Vector3 Path(Vector3 target)
        {
            Vector3 at = transform.position;
            NVector2 goal = new NVector2(target.x, target.z), next;
            if (!WalkField.For(body.radius).Next(new NVector2(at.x, at.z), goal, out next))
                next = goal;
            Vector3 way = new Vector3(next.X - at.x, 0f, next.Y - at.z);
            return way.sqrMagnitude < 0.01f ? Vector3.zero : way.normalized;
        }

        // öbür golemlere sürtünmeden: yakındakinden uzaklaş, tam önündeyse yanından geç
        private Vector3 Spacing(Vector3 way)
        {
            Vector3 at = transform.position, push = Vector3.zero;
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
                if (Vector3.Dot(way, away) < -0.3f)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, away);
                    push += side * (Vector3.Dot(side, way) >= 0f ? 1.2f : -1.2f) * k;
                }
                push += away * (0.6f * k);
            }
            return push;
        }

        private float[] Observe(Damageable target, Vector3 to, bool leading, bool chain)
        {
            if (target != lastTarget)
            {
                lastTarget = target;
                lastPlayer = target.GetComponent<PlayerController>();
            }
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 dir = to.sqrMagnitude > 0.0001f ? to.normalized : fwd;
            Vector3 side = Vector3.Cross(Vector3.up, dir);

            int used = Mathf.Min(golem.AttackCount, GolemLayout.SlotCount);
            for (int k = 0; k < used; k++)
            {
                golem.AttackRange(k, out slotMin[k], out slotMax[k]);
                slotCooldown[k] = golem.AttackCooldown01(k);
            }

            Vector3 vel = lastPlayer != null ? lastPlayer.PlanarVelocity : Vector3.zero;
            WeaponBase weapon = lastPlayer != null ? lastPlayer.Weapons.Current : null;
            GolemSenses s = new GolemSenses
            {
                PlayerRight = Vector3.Dot(to, right),
                PlayerForward = Vector3.Dot(to, fwd),
                ClosingSpeed = -Vector3.Dot(vel, dir),
                SideSpeed = Vector3.Dot(vel, side),
                OwnHealth = golem.Health.Health.Normalized,
                PlayerHealth = target.Health.Normalized,
                SlotMin = slotMin,
                SlotMax = slotMax,
                SlotCooldown = slotCooldown,
                SlotsUsed = used,
                Busy = golem.IsAttacking,
                CanChain = chain,
                Leading = leading,
                PlayerDashing = lastPlayer != null && lastPlayer.IsDashing,
                PlayerSwinging = lastPlayer != null && lastPlayer.Weapons.MoveScale < 0.99f,
                PlayerDashCooldown = lastPlayer != null ? lastPlayer.DashCooldown01 : 0f,
                FreeToward = Free(dir),
                FreeAway = Free(-dir),
                FreeLeft = Free(-side),
                FreeRight = Free(side),
                Weapon = weapon == null ? 2 : (weapon is SwordWeapon ? 0 : 1),
            };
            return GolemObservation.Build(s);
        }

        // o yönde yürünebilir uzaklık (WalkField ızgarasında, en çok FreeLook)
        private float Free(Vector3 dir)
        {
            WalkGrid grid = WalkField.For(body.radius);
            Vector3 at = transform.position;
            for (float d = 0.5f; d <= FreeLook; d += 0.5f)
            {
                Vector3 p = at + dir * d;
                if (!grid.IsOpen(new NVector2(p.x, p.z)))
                    return d - 0.5f;
            }
            return FreeLook;
        }
    }
}
