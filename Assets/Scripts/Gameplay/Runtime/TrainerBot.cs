using UnityEngine;

namespace Echoborne.Gameplay
{
    // Golem beynini eğitmek ve ölçmek için oyuncu botu (kural tabanlıdır; yapay zekâlı karakter oyuncu değil, golemdir).
    // OrbitBot'tan farkı: uzaklığı sürekli değiştirir ve saldırılardan atılarak kaçar. OrbitBot dibinde döndüğü için
    // rastgele ağ da hep vuruyordu, iyi ağla kötüyü ayıramıyorduk (ezg, 2026-12-14).
    //  - Döven: dibine girip vurur (Emre'nin beklentisi: oyuncu refleksle saldırır).
    //  - Dönen: orta uzaklıkta çember çizer, 1,5–3 sn'de bir dibine dalıp 1–2 sn vurur, sonra çekilir.
    //  - Uzak: uzakta kalır; uzak saldırılar ancak böyle denenir (golem 6 m/sn'lik oyuncuya yetişemez: A'da kapalı).
    //  - Duran: yerinde durur, golem gelirse vurur.
    //  - Bekleyen: 3–6 m'de durur, dalmaz: golem ancak yaklaşarak vurabilir (Emre, 2026-12-14: A uzakta mesafe koruyordu,
    //    çünkü bot hep üstüne geldiği için ağ "beklersem gelir" öğrenmişti).
    // Biçim birkaç saniyede bir ağırlıklara göre rastgele değişir.
    [RequireComponent(typeof(ScriptedPlayerInput))]
    public class TrainerBot : MonoBehaviour
    {
        public enum Style { Brawler, Orbiter, Distant, Stand, Hold }

        [Range(0f, 1f)] public float DodgeChance = 0.5f;   // golemin bir saldırısına atılarak karşılık verme olasılığı
        public bool Attacks = true;
        public int Seed = 1;
        public bool Mixed = true;
        public Style Fixed = Style.Brawler;
        public float BrawlerWeight = 1f, OrbiterWeight = 1f, DistantWeight = 0.3f, StandWeight = 0.6f, HoldWeight = 0.8f;

        private ScriptedPlayerInput input;
        private System.Random rng;
        private Style style;
        private float switchAt, gap, diveUntil, nextDive;
        private bool clockwise;
        private int lastJudged = -1;
        private Golem lastJudgedBy;
        private float dodgeUntil;
        private Vector3 dodgeDir;

        public Style Current { get { return style; } }

        private void Awake() { input = GetComponent<ScriptedPlayerInput>(); }

        // AddComponent'ten sonra atanan tohum ve ağırlıklar ilk Update'ten önce burada okunur
        private void Start()
        {
            rng = new System.Random(Seed);
            Pick();
        }

        private float Range(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        private void Pick()
        {
            style = Fixed;
            if (Mixed)
            {
                float[] w = { BrawlerWeight, OrbiterWeight, DistantWeight, StandWeight, HoldWeight };
                float total = 0f;
                foreach (float x in w) total += x;
                float roll = Range(0f, total);
                for (int i = 0; i < w.Length; i++)
                {
                    style = (Style)i;
                    if (roll < w[i]) break;
                    roll -= w[i];
                }
            }
            switch (style)
            {
                case Style.Brawler: gap = Range(0.6f, 1.4f); break;
                case Style.Orbiter: gap = Range(2.5f, 6f); break;
                case Style.Hold: gap = Range(3f, 6f); break;
                case Style.Stand: gap = 0f; break;
                default: gap = Range(7f, 12f); break;
            }
            clockwise = rng.Next(2) == 0;
            switchAt = Time.time + Range(2f, 6f);
            nextDive = Time.time + Range(0.5f, 2f);
        }

        private void Update()
        {
            if (Time.time >= switchAt)
                Pick();
            Damageable foe = Nearest();
            input.HasAim = foe != null;
            if (foe == null)
            {
                input.Move = Vector2.zero;
                return;
            }
            input.AimPoint = foe.transform.position;

            if (Time.time < dodgeUntil)
            {
                input.Move = new Vector2(dodgeDir.x, dodgeDir.z);
                return;
            }

            Vector3 to = foe.transform.position - transform.position;
            to.y = 0f;
            CharacterController body = foe.GetComponent<CharacterController>();
            if (style == Style.Orbiter && Time.time >= nextDive)
            {
                diveUntil = Time.time + Range(1f, 2f);
                nextDive = diveUntil + Range(1.5f, 3f);
            }
            bool diving = style == Style.Orbiter && Time.time < diveUntil;
            float want = diving ? 0.8f : gap;
            float off = to.magnitude - want - (body != null ? body.radius : 0.5f);
            Vector3 ahead = to.normalized, side = Vector3.Cross(Vector3.up, ahead) * (clockwise ? 1f : -1f);
            float orbit = style == Style.Brawler || diving ? 0.3f : (style == Style.Hold ? 0.15f : 1f);
            Vector3 way = (side * orbit + ahead * Mathf.Clamp(off * 2f, -3f, 3f)).normalized;
            if (style == Style.Stand || (style == Style.Hold && Mathf.Abs(off) < 0.5f))
                way = Vector3.zero;   // yerinde bekler
            input.Move = new Vector2(way.x, way.z);

            float reach = to.magnitude - (body != null ? body.radius : 0.5f);
            if (Attacks && reach < 1.6f)
                input.PressAttack();
            Dodge();
        }

        // yakındaki bir golem yeni saldırıya kalktıysa, olasılıkla yana atılır
        private void Dodge()
        {
            var all = Damageable.All;
            for (int i = 0; i < all.Count; i++)
            {
                Golem g;
                if (all[i].IsDead || all[i].Team == Team.Player || !all[i].TryGetComponent(out g))
                    continue;
                AttackCast cast = g.LastCast;
                if (cast == null || !g.IsAttacking || (cast.Number == lastJudged && g == lastJudgedBy))
                    continue;
                Vector3 d = g.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > 9f)
                    continue;
                lastJudged = cast.Number;
                lastJudgedBy = g;
                if (rng.NextDouble() < DodgeChance)
                {
                    dodgeFrom = g;
                    dodgeAt = Time.time + Range(0.3f, 1.4f);   // vuruş anını bilmez; hazırlık süresi içinde bir an
                }
            }
            if (dodgeFrom == null || Time.time < dodgeAt)
                return;
            Vector3 away = dodgeFrom.transform.position - transform.position;
            away.y = 0f;
            dodgeFrom = null;
            if (away.sqrMagnitude < 0.01f)
                return;
            Vector3 dir = away.normalized;
            Vector3 sideways = Vector3.Cross(Vector3.up, dir) * (rng.Next(2) == 0 ? 1f : -1f);
            dodgeDir = (sideways - dir * 0.5f).normalized;
            dodgeUntil = Time.time + 0.25f;
            input.Move = new Vector2(dodgeDir.x, dodgeDir.z);
            input.PressDash();
        }

        private Golem dodgeFrom;
        private float dodgeAt;

        // yalnız savaştaki golemler: Arena'daki talim mankenleri de düşman takımında, bot onlara gidiyordu
        private Damageable Nearest()
        {
            Damageable best = null;
            float bestD = float.MaxValue;
            foreach (Damageable d in Damageable.All)
            {
                Golem g;
                if (d.IsDead || d.Team == Team.Player || !d.TryGetComponent(out g) || !g.IsActive)
                    continue;
                float dd = (d.transform.position - transform.position).sqrMagnitude;
                if (dd < bestD) { bestD = dd; best = d; }
            }
            return best;
        }
    }
}
