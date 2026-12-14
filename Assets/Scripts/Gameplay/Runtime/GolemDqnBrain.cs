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
        private readonly float[] slotDistance = new float[GolemLayout.SlotCount];
        private float potential;   // son gözlemin şekillendirme potansiyeli

        public int LastAction { get; private set; } = -1;
        public bool LastWasRandom { get; private set; }
        public int Decisions { get; private set; }

        private void Awake()
        {
            golem = GetComponent<Golem>();
            body = GetComponent<CharacterController>();
            log = new GolemTransitions(GolemBrainHub.Experience, GolemBrainHub.Gamma);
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
                golem.Lead(RunLead(action));            // nişan oyuncunun koşu yolunda ne kadar ileri düşsün
            else if (!chain)
            {
                golem.Move(Walk(action, target, dir));
                golem.Face(dir);
            }

            if (kind == DecisionKind.AttackStarted && leads >= 0)
                leads = -1;
            log.Decide(state, action, kind, castNumber, leads, potential);
            lastState = state;
            LastAction = action;
            Decisions++;
            GolemBrainHub.Stats.Decisions++;
            GolemBrainHub.Stats.Chosen[action]++;
            GolemBrainHub.AfterDecision();
        }

        // Kovalayan lavın nişanı oyuncunun koşu yoluna göre (Emre: "koşu yoluna atmayı öğrensin"). İlk sürüm golem–oyuncu
        // eksenini kullanıyordu, lav oyuncunun önüne ya da arkasına düşüyordu. Oyuncu durursa hepsi oyuncunun üstüne düşer.
        //   dur: oyuncunun kendisi · yaklaş: koşu yolunda yarım · uzaklaş: koşu yolunda tam ·
        //   sola/sağa çember: koşu yolunda tam, yolun 35° soluna/sağına (döner ya da kaçarken)
        private Vector3 RunLead(int action)
        {
            Vector3 vel = lastPlayer != null ? lastPlayer.PlanarVelocity : Vector3.zero;
            vel.y = 0f;
            float speed = Mathf.Clamp01(vel.magnitude / GolemObservation.Speed);
            if (speed < 0.1f)
                return Vector3.zero;
            Vector3 run = vel.normalized * speed;
            switch (action)
            {
                case GolemLayout.Approach: return run * 0.5f;
                case GolemLayout.Retreat: return run;
                case GolemLayout.CircleLeft: return Quaternion.Euler(0f, -35f, 0f) * run;
                case GolemLayout.CircleRight: return Quaternion.Euler(0f, 35f, 0f) * run;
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
                case GolemLayout.Retreat: way = Slide(-dir); break;
                case GolemLayout.CircleLeft: way = Slide(-right); break;
                case GolemLayout.CircleRight: way = Slide(right); break;
                default: return Vector3.zero;
            }
            if (way == Vector3.zero)
            {
                stuck = 0;
                return way;
            }
            way = Unstick(way);
            return (way + Spacing(way)).normalized;
        }

        // Yürümek istediği hâlde ~0,6 sn yerinden kıpırdamadıysa 0,6 sn yana sapar (takılma kurtarıcısı, motor katmanı).
        private Vector3 Unstick(Vector3 way)
        {
            Vector3 at = transform.position;
            float moved = (at - lastWalkFrom).sqrMagnitude;
            lastWalkFrom = at;
            if (Time.time < unstickUntil)
                return unstickWay;
            stuck = moved < 0.05f * 0.05f ? stuck + 1 : 0;
            if (stuck < 4)
                return way;
            stuck = 0;
            unstickSign = -unstickSign;
            Vector3 side = Slide(Quaternion.Euler(0f, 90f * unstickSign, 0f) * way);
            if (side == Vector3.zero)
                side = Slide(Quaternion.Euler(0f, -90f * unstickSign, 0f) * way);
            unstickWay = side == Vector3.zero ? -way : side;
            unstickUntil = Time.time + 0.6f;
            return unstickWay;
        }

        private Vector3 lastWalkFrom, unstickWay;
        private float unstickUntil;
        private int stuck, unstickSign = 1;

        // Engel varsa yanından kayar: istenen yöne en yakın açık yön (±100°'ye kadar). Golem engele dayanıp kalıyordu.
        private Vector3 Slide(Vector3 way)
        {
            const float Clear = 1.2f;
            if (Free(way) >= Clear)
                return way;
            for (int step = 1; step <= 5; step++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 turned = Quaternion.Euler(0f, sign * step * 20f, 0f) * way;
                    if (Free(turned) >= Clear)
                        return turned;
                }
            }
            return Vector3.zero;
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
                slotDistance[k] = float.NaN;
            }
            // yere vurma: golem vururken dönmez; pay, gövdenin önündeki çemberin merkezinden ölçülür
            float offset, radius;
            golem.SlamReach(out offset, out radius);
            Vector3 center = to - fwd * offset;
            slotMin[0] = 0f;
            slotMax[0] = radius;
            slotDistance[0] = center.magnitude;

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
                SlotDistance = slotDistance,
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
            potential = GolemShaping.Potential(s);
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
