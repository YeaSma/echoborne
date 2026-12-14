using UnityEngine;

namespace Echoborne.Gameplay
{
    public enum GolemPhase { Warning, Gathering, Active, Dying }

    // Yere vuruşun bir adımı. Klip zamanları sn (klibin kendi zamanı), öbür süreler oyun zamanı.
    [System.Serializable]
    public struct SlamStep
    {
        public string Clip;
        public float ClipStart, ClipTop, ClipImpact, ClipEnd;  // kalkış başı, kollar tepede, yere değme, son duruş
        public float Windup, Drop, Recover;
        public float ChainRecover;       // ardından vuruş gelecekse toparlanma bu kadar kısa sürer
        public float Offset, Radius, Damage;
        public Transform Mark;
    }

    // Taşlardan oluşan küçük düşman. Doğuşu ve ölümü kendi animasyonudur:
    //  - Uyarı: çevreye saçılmış taşlar titrer, koru yanmaya başlar, çekirdek yerden yükselir (yerde halka yok).
    //  - Toplanma: taşlar dağılmanın tersi bir hareketle kalkıp yuvalarına oturur; bu sürede hasar almaz.
    //  - Savaş: kararları bir beyinden alır (Move, Face, TryAttack). GolemDqnBrain: kararların hepsini ortak DQN ağı verir.
    //    Saldırı yuvaları: 0 yere vurma (burada; boss'ta peş peşe üç vuruş), sonrakiler gövdedeki GolemAttack bileşenleri.
    //  - Ölüm: taşlar dağılır, sekip durur, yere gömülür; golem silinir.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Damageable))]
    public class Golem : MonoBehaviour
    {
        [Header("Parçalar")]
        [SerializeField] private Transform[] stones;
        [SerializeField] private Transform core;
        [SerializeField] private Light coreLight;
        [SerializeField] private Transform armLeft;
        [SerializeField] private Transform armRight;
        [SerializeField] private Transform slamMark;  // vuruş alanının yerdeki işareti, kendi ölçüsünde (slamRadius)
        [SerializeField] private Transform[] seams;   // taş aralıklarından sızan ışık: doğuşta önce bunlar belirir
        [SerializeField] private Transform[] marks;   // gözler ve oymalar: golem toplanınca yanar

        [Header("İskeletli gövde (boşsa kollar koddan oynar)")]
        [SerializeField] private Animation anim;          // klipler: Bekle, yürüme, vuruş; öbürlerini saldırılar oynatır (Pose)
        [SerializeField] private string walkClip = "Yuru";
        [SerializeField] private string slamClip = "Vur";
        [SerializeField] private float walkClipSpeed = 1.5f;
        [SerializeField] private float slamClipTop = 1.4f;     // klipte kolların tepede olduğu an
        [SerializeField] private float slamClipImpact = 1.72f;  // klipte yumruğun yere değdiği an
        [SerializeField] private float slamClipEnd = 1.74f; // yumruk yerde kalır, sonra beklemeye geçilir
        [SerializeField] private float[] stoneHalf;       // taş pivotu ortadaysa yarı yüksekliği: yere gömülmesin
        [SerializeField] private Vector3[] stoneHull;     // taş başına HullPoints uç nokta (m, taşın kendi ekseninde): yerde ne havada kalsın ne gömülsün
        [SerializeField] private Vector3[] stoneFlat;     // taşın en ince ekseni: yere düşünce bunun üstüne yatar
        [SerializeField] private Renderer[] emberRenderers; // kor haritalı taşlar: parlaklık evreye göre değişir

        [Header("Doğuş")]
        [SerializeField] private float warnTime = 0.8f;
        [SerializeField] private float gatherTime = 1.5f;
        [SerializeField] private float chestHeight = 1.1f;     // taşların çevresine döküldüğü yükseklik
        [SerializeField] private bool startAsleep;             // Wake gelene kadar dağılmış taşlar hâlinde uyur (boss C)
        [SerializeField] private Vector3[] scatter = new Vector3[0]; // (x, z, açı): taşların odada yattığı yerler, en iri taşınki önce; boşsa gövdenin çevresi

        [Header("Savaş")]
        [SerializeField] private float moveSpeed = 2.4f;
        [SerializeField] private float turnSpeed = 220f;
        [SerializeField] private float slamRange = 2.6f;          // beynin vuruşa kalktığı uzaklık
        [SerializeField] private float slamImpactOffset = 1.2f;   // yumruğun indiği nokta: golemin bu kadar önü
        [SerializeField] private float slamRadius = 3f;           // indiği noktanın çevresinde hasar alanı
        [SerializeField] private float slamDamage = 14f;
        [SerializeField] private float slamWindup = 0.55f;
        [SerializeField] private float slamDrop = 0.12f;          // kolun tepeden yere iniş süresi
        [SerializeField] private float slamRecover = 0.45f;
        [SerializeField] private float slamCooldown = 1.8f;
        [SerializeField] private float slamChainRecover = 0.4f;
        [SerializeField] private SlamStep[] followUps = new SlamStep[0]; // oyuncu hâlâ dibindeyse peş peşe gelen vuruşlar
        [SerializeField] private Transform head;                  // LookAt bunu çevirir; boşsa kafa bakmaz

        [Header("Ölüm")]
        [SerializeField] private float debrisTime = 2.4f;
        [SerializeField] private float sinkTime = 1.4f;

        private CharacterController body;
        private Damageable health;
        private Vector3[] slotPos;
        private Quaternion[] slotRot;
        public const int HullPoints = 26;
        private const int CollapseSteps = 150;   // 2,5 sn dağılma, 60 adım/sn: boss'un en üst taşı da yere inip dursun
        private Vector3[][] collapsePos;
        private Quaternion[][] collapseRot;
        private int[] collapseRest;              // taşın yerde durduğu adım: öncesi hareket, sonrası ölü süre
        private Vector3 bodyScale;
        private Vector3 coreSlot;
        private Vector3[] seamScale;
        private float coreIntensity;
        private float phaseStart;
        private Material ember;
        private Color emberColor;
        private float emberLevel;
        private float warnEmber = 0.05f;   // dağılmış taşların sönük koru; uykuda çok daha sönük
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        // savaş durumu
        private Vector3 moveCommand;
        private Vector3 faceCommand;
        private Vector3 leadCommand;
        private float slamStartedAt = -1f;
        private bool slamHit;
        private SlamStep[] steps;     // ilk adım yukarıdaki alanlardan, sonrakiler followUps
        private string[] stepState;   // aynı klip peş peşe oynayınca geçiş yumuşasın diye adım başına ayrı durum
        private int slamIndex;
        private bool slamChains;
        private GolemAttack[] attacks;
        private GolemAttack current;
        private int castCount;
        private Vector3 lookPoint;
        private bool looking;
        private float lookWeight;
        private Cooldown slamTimer;

        // dağılma
        private Vector3[] debrisVel;
        private Vector3[] debrisSpin;

        public GolemPhase Phase { get; private set; }
        public bool IsActive { get { return Phase == GolemPhase.Active; } }
        public bool IsAsleep { get; private set; }
        public bool IsSlamming { get { return slamStartedAt >= 0f; } }
        public bool IsAttacking { get { return IsSlamming || current != null; } }
        public float SlamRange { get { return slamRange; } }
        public Damageable Health { get { return health; } }
        public int SlamHits { get; private set; }
        public int Hits { get; private set; }         // bütün saldırıların isabeti
        public AttackCast LastCast { get; private set; }              // son başlayan saldırının kaydı
        public event System.Action<AttackCast, float> AttackLanded;   // isabet ve verdiği hasar; golem öldükten sonra da gelebilir
        public event System.Action<AttackCast> AttackClosed;          // hareketi bitti, son mermisi de düştü

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            health = GetComponent<Damageable>();
            slamTimer = new Cooldown(slamCooldown);
            attacks = GetComponents<GolemAttack>();
            BuildSteps();
            slotPos = new Vector3[stones.Length];
            slotRot = new Quaternion[stones.Length];
            for (int i = 0; i < stones.Length; i++)
            {
                slotPos[i] = stones[i].localPosition;
                slotRot[i] = stones[i].localRotation;
            }
            coreSlot = core != null ? core.localPosition : Vector3.zero;
            seamScale = new Vector3[seams != null ? seams.Length : 0];
            for (int i = 0; i < seamScale.Length; i++)
                seamScale[i] = seams[i].localScale;
            coreIntensity = coreLight != null ? coreLight.intensity : 0f;
            if (emberRenderers != null && emberRenderers.Length > 0)
            {
                // her golemin kendi kor malzemesi: biri sönerken öbürü yanabilsin
                ember = new Material(emberRenderers[0].sharedMaterial);
                emberColor = ember.GetColor(EmissionId);
                foreach (Renderer r in emberRenderers)
                    r.sharedMaterial = ember;
            }
            if (anim != null)
            {
                // toplanırken iskelet bekleme pozunda donuk durur, taşlar bu poza kilitlenir
                anim.playAutomatically = false;
                bodyScale = anim.transform.localScale;
                anim["Bekle"].wrapMode = WrapMode.Loop;
                anim[walkClip].wrapMode = WrapMode.Loop;
                anim[walkClip].speed = walkClipSpeed;
                for (int i = 0; i < steps.Length; i++)
                {
                    if (anim[stepState[i]] == null)
                        anim.AddClip(anim.GetClip(steps[i].Clip), stepState[i]);
                    HoldClip(stepState[i]);
                }
                anim.Play("Bekle");
                anim.Sample();
                anim.Stop();
                for (int i = 0; i < stones.Length; i++)
                {
                    slotPos[i] = stones[i].localPosition;
                    slotRot[i] = stones[i].localRotation;
                }
            }
            // Instantiate konumu Awake'ten önce kurulur; toplu golem tek kare bile görünmesin diye burada
            ShowSlamMark(false);
            BeginWarning();
            if (startAsleep)
                FallAsleep();
        }

        private void OnEnable() { health.Died += OnDied; }
        private void OnDisable() { health.Died -= OnDied; }
        private void OnDestroy() { if (ember != null) Destroy(ember); }

        private float Half(int i) { return stoneHalf != null && i < stoneHalf.Length ? stoneHalf[i] : 0f; }

        // q dönüşündeki taşın pivotu yerden ne kadar yukarıda durmalı
        private float RestHeight(int i, Quaternion q)
        {
            if (stoneHull == null || stoneHull.Length < (i + 1) * HullPoints)
                return Half(i) * 0.8f;
            float low = 0f;
            for (int k = i * HullPoints; k < (i + 1) * HullPoints; k++)
                low = Mathf.Min(low, (q * stoneHull[k]).y);
            return -low - 0.01f;
        }

        // yere değen taş en geniş yüzüne devrilir
        private Quaternion LieFlat(int i, Quaternion q, float dt)
        {
            if (stoneFlat == null || i >= stoneFlat.Length)
                return q;
            Vector3 thin = q * stoneFlat[i];
            Quaternion flat = Quaternion.FromToRotation(thin, thin.y < 0f ? Vector3.down : Vector3.up) * q;
            return Quaternion.Slerp(q, flat, 1f - Mathf.Exp(-7f * dt));
        }

        private void SetEmber(float level)
        {
            emberLevel = level;
            if (ember != null)
                ember.SetColor(EmissionId, emberColor * level);
        }

        // ---------------- beynin kullandığı komutlar ----------------

        // düzlemde yürüme yönü (boyu 0..1); savaş dışında yok sayılır
        public void Move(Vector3 direction)
        {
            direction.y = 0f;
            moveCommand = direction.sqrMagnitude > 1f ? direction.normalized : direction;
        }

        public void Face(Vector3 direction)
        {
            direction.y = 0f;
            faceCommand = direction;
        }

        // Kovalayan saldırıda nişanı oyuncunun önüne kaydırır (dünya yönü, boyu 0..1): ağ, oyuncunun yürüyüş yoluna
        // atmayı bununla öğrenir. Saldırırken yürünmediği için hareket aksiyonları o sırada buraya bağlanabilir; aksiyon sayısı artmaz.
        public void Lead(Vector3 direction)
        {
            direction.y = 0f;
            leadCommand = Vector3.ClampMagnitude(direction, 1f);
        }

        internal Vector3 LeadCommand { get { return leadCommand; } }

        // Kombolu yere vurmada (C) vuruştan sonraki kısa pencere: beyin TryAttack(0) derse sıradaki vuruş gelir, demezse
        // kombo biter. Sürdürme kararı beynindir (Emre, 2026-12-14); her vuruş ayrı AttackCast'tir.
        public bool CanChain
        {
            get
            {
                if (!IsActive || !IsSlamming || !slamHit || slamChains || slamIndex + 1 >= steps.Length)
                    return false;
                SlamStep step = steps[slamIndex];
                return Time.time - slamStartedAt < step.Windup + step.Drop + step.ChainRecover;
            }
        }

        public bool TrySlam()
        {
            if (CanChain)
            {
                slamChains = true;
                LastCast.EndMove();
                NewCast(0);
                return true;
            }
            if (!IsActive || IsAttacking || !slamTimer.TryTrigger(Time.time))
                return false;
            slamIndex = 0;
            slamStartedAt = Time.time;
            slamHit = false;
            NewCast(0);
            return true;
        }

        private AttackCast NewCast(int slot)
        {
            return LastCast = new AttackCast(this, slot, ++castCount);
        }

        internal void OnLanded(AttackCast cast, float dealt)
        {
            Hits++;
            AttackLanded?.Invoke(cast, dealt);
        }

        internal void OnClosed(AttackCast cast) { AttackClosed?.Invoke(cast); }

        public int AttackCount { get { return attacks.Length + 1; } }

        // Yuvadaki saldırıyı başlatır. Süresi dolmadıysa ya da başka saldırı sürüyorsa false.
        public bool TryAttack(int slot)
        {
            if (slot == 0)
                return TrySlam();
            GolemAttack a = attacks[slot - 1];
            if (!IsActive || IsAttacking || !a.Ready)
                return false;
            current = a;
            a.Begin(NewCast(slot));
            return true;
        }

        // 0 = hazır, 1 = yeni kullanıldı; durum vektörüne bu girer
        public float AttackCooldown01(int slot)
        {
            return slot == 0 ? (CanChain ? 0f : slamTimer.Normalized(Time.time)) : attacks[slot - 1].Cooldown01;
        }

        // Yuvanın gerçek hasar alanı: golem oyuncuya bakarken en yakın ve en uzak isabet uzaklığı (m). Ağın gözlemine bu girer.
        public void AttackRange(int slot, out float min, out float max)
        {
            SlamStep step = steps[CanChain ? slamIndex + 1 : 0];
            min = slot == 0 ? Mathf.Max(0f, step.Offset - step.Radius) : attacks[slot - 1].HitMin;
            max = slot == 0 ? step.Offset + step.Radius : attacks[slot - 1].HitMax;
        }

        // Sıradaki yere vurmanın çemberi: golemin önüne kayma (m) ve yarıçap. Golem vururken dönmediği için menzil payı
        // golemin merkezinden değil bu çemberin merkezinden ölçülür (yanında duran oyuncu "menzilde" görünmesin).
        public void SlamReach(out float offset, out float radius)
        {
            SlamStep step = steps[CanChain ? slamIndex + 1 : 0];
            offset = step.Offset;
            radius = step.Radius;
        }

        // geçici beynin saldırıya kalktığı uzaklık; hasar alanından dardır (AttackRange'e bakın)
        public bool AttackReaches(int slot, float distance)
        {
            return slot == 0 ? distance <= slamRange * 0.95f : attacks[slot - 1].Reaches(distance);
        }

        // en yakın canlı oyuncu; yoksa null
        public Damageable NearestEnemy()
        {
            Damageable best = null;
            float bestD = float.MaxValue;
            var all = Damageable.All;
            for (int i = 0; i < all.Count; i++)
            {
                Damageable d = all[i];
                if (d.IsDead || !Damageable.AreEnemies(health, d) || d.Team != Team.Player)
                    continue;
                float dd = (d.transform.position - transform.position).sqrMagnitude;
                if (dd < bestD) { bestD = dd; best = d; }
            }
            return best;
        }

        // ---------------- saldırıların kullandıkları ----------------

        // klibi verilen anında tutar; saldırı zamanı kendisi ilerletir
        internal void Pose(string clip, float clipTime, float fade = 0.12f)
        {
            if (anim == null) return;
            if (anim[clip].speed != 0f)
                HoldClip(clip);
            if (!anim.IsPlaying(clip) || anim[clip].weight < 0.01f)
                anim.CrossFade(clip, fade);
            anim[clip].time = clipTime;
        }

        private void HoldClip(string clip)
        {
            anim[clip].wrapMode = WrapMode.ClampForever;
            anim[clip].speed = 0f;
        }

        // bir noktaya bakar: gövde döner, boynu varsa kafa da eğilir
        internal void LookAt(Vector3 point)
        {
            lookPoint = point;
            looking = true;
        }

        internal void TurnTo(Vector3 point, float speed01 = 1f)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), turnSpeed * speed01 * Time.deltaTime);
        }

        private void BuildSteps()
        {
            steps = new SlamStep[followUps.Length + 1];
            stepState = new string[steps.Length];
            steps[0] = new SlamStep
            {
                Clip = slamClip, ClipTop = slamClipTop, ClipImpact = slamClipImpact, ClipEnd = slamClipEnd,
                Windup = slamWindup, Drop = slamDrop, Recover = slamRecover, ChainRecover = slamChainRecover,
                Offset = slamImpactOffset, Radius = slamRadius, Damage = slamDamage, Mark = slamMark,
            };
            followUps.CopyTo(steps, 1);
            for (int i = 0; i < steps.Length; i++)
                stepState[i] = i > 0 && steps[i].Clip == steps[i - 1].Clip ? steps[i].Clip + " " + i : steps[i].Clip;
        }

        // Uyku: taşlar yerde, kıpırtısız, koru sönük. Can listesinden çıkar ki kamera uyuyana dönmesin,
        // gövde kapsülü kapanır ki oyuncu boş yerde görünmez duvara takılmasın. Yatan taşların çarpışması da
        // yoktur: oyuncu ve B'ler aralarında dövüşürken takılıyordu.
        private void FallAsleep()
        {
            IsAsleep = true;
            health.enabled = false;
            body.enabled = false;
            warnEmber = 0.015f;
            SetEmber(warnEmber);
        }

        // Uyuyan golemi uyandırır: taşlar titrer, toplanır, savaş başlar.
        public void Wake()
        {
            if (!IsAsleep)
                return;
            IsAsleep = false;
            phaseStart = Time.time;
            health.enabled = true;
        }

        // ---------------- evreler ----------------

        private void BeginWarning()
        {
            Phase = GolemPhase.Warning;
            phaseStart = Time.time;
            health.Invulnerable = true;
            RecordCollapse();
            for (int i = 0; i < stones.Length; i++)
                PlaceFromCollapse(i, 1f);
            if (core != null)
                core.localPosition = new Vector3(0f, -0.4f, 0f);
            if (coreLight != null)
                coreLight.intensity = 0f;
            SetMarks(false);
            SetSeams(0f);
            SetEmber(warnEmber);
        }

        // Doğuş, dağılmanın tersidir: taşlar yuvalarından ölümdeki fizikle dökülür, yol kaydedilir,
        // toplanırken geriye oynatılır. Böylece yuvarlanarak kalkar ve yerlerine çarparak otururlar.
        private void RecordCollapse()
        {
            collapsePos = new Vector3[stones.Length][];
            collapseRot = new Quaternion[stones.Length][];
            collapseRest = new int[stones.Length];
            Vector3 center = transform.position + Vector3.up * chestHeight;
            const float dt = 1f / 60f;
            for (int i = 0; i < stones.Length; i++)
            {
                Vector3 p = stones[i].parent.TransformPoint(slotPos[i]);
                Quaternion q = stones[i].parent.rotation * slotRot[i];
                Vector3 v = LaunchVelocity(p, center);
                Vector3 spin = Random.insideUnitSphere * 300f;
                collapsePos[i] = new Vector3[CollapseSteps];
                collapseRot[i] = new Quaternion[CollapseSteps];
                for (int k = 0; k < CollapseSteps; k++)
                {
                    collapsePos[i][k] = p;
                    collapseRot[i][k] = q;
                    StepDebris(i, ref p, ref q, ref v, ref spin, dt);
                }
                int rest = CollapseSteps - 1;
                while (rest > 2 && (collapsePos[i][rest - 1] - p).sqrMagnitude < 0.05f * 0.05f && Quaternion.Angle(collapseRot[i][rest - 1], q) < 3f)
                    rest--;
                collapseRest[i] = rest;
            }
            if (scatter != null && scatter.Length > 0)
                ScatterAcrossRoom();
        }

        // yerde yatan taşın dünyada kapladığı kutu
        private Bounds LyingBounds(int i)
        {
            Vector3 p = collapsePos[i][collapseRest[i]];
            Quaternion q = collapseRot[i][collapseRest[i]];
            Bounds b = new Bounds(p, Vector3.zero);
            if (stoneHull != null && stoneHull.Length >= (i + 1) * HullPoints)
            {
                b = new Bounds(p + q * stoneHull[i * HullPoints], Vector3.zero);
                for (int k = i * HullPoints + 1; k < (i + 1) * HullPoints; k++)
                    b.Encapsulate(p + q * stoneHull[k]);
            }
            return b;
        }

        // Taşlar gövdenin çevresi yerine odadaki yerlerine yatar: her yerin ortasında iri bir taş, çevresinde
        // küçükleri. Kayıtlı yol oraya kadar uzatılır; toplanırken taş yuvarlanarak, alçak bir yayla döner.
        private void ScatterAcrossRoom()
        {
            float[] foot = new float[stones.Length];
            int[] order = new int[stones.Length];
            for (int i = 0; i < stones.Length; i++)
            {
                Bounds b = LyingBounds(i);
                foot[i] = Mathf.Max(b.extents.x, b.extents.z);
                order[i] = i;
            }
            System.Array.Sort(order, (a, b) => foot[b].CompareTo(foot[a]));
            int around = Mathf.Max(1, (stones.Length - 1) / scatter.Length); // ortadaki taşın çevresindekiler
            for (int n = 0; n < order.Length; n++)
            {
                int i = order[n];
                Vector3 spot = scatter[n % scatter.Length];
                Vector3 target = new Vector3(spot.x, 0f, spot.y);
                int ring = n / scatter.Length;
                if (ring > 0)
                    target += Quaternion.Euler(0f, spot.z + (ring - 1) * 360f / around, 0f) * Vector3.forward * (foot[order[n % scatter.Length]] + foot[i] + 0.05f);
                Vector3 shift = target - LyingBounds(i).center;
                shift.y = 0f;
                float distance = shift.magnitude;
                Vector3 axis = Vector3.Cross(Vector3.up, shift.normalized);
                float turn = 360f * Mathf.Max(1f, Mathf.Round(distance / 5f)); // tam tur: iki uçta da duruşu aynı
                float arc = Mathf.Min(2f, distance * 0.2f);
                for (int k = 0; k <= collapseRest[i]; k++)
                {
                    float s = Mathf.SmoothStep(0f, 1f, (float)k / collapseRest[i]);
                    collapsePos[i][k] += shift * s + Vector3.up * (arc * 4f * s * (1f - s));
                    collapseRot[i][k] = Quaternion.AngleAxis(turn * s, axis) * collapseRot[i][k];
                }
            }
        }

        // u 0 = yuvasında, 1 = yerde
        private void PlaceFromCollapse(int i, float u)
        {
            float f = Mathf.Clamp01(u) * collapseRest[i];
            int a = Mathf.Min((int)f, collapseRest[i] - 1);
            stones[i].SetPositionAndRotation(
                Vector3.LerpUnclamped(collapsePos[i][a], collapsePos[i][a + 1], f - a),
                Quaternion.Slerp(collapseRot[i][a], collapseRot[i][a + 1], f - a));
        }

        // patlama değil çöküş: taşlar az yükselir, çevreye yuvarlanır
        private static Vector3 LaunchVelocity(Vector3 at, Vector3 center)
        {
            Vector3 away = at - center;
            away.y = Mathf.Max(0.2f, away.y);
            return away.normalized * Random.Range(1.6f, 3.2f) + Vector3.up * Random.Range(0.6f, 2f);
        }

        private void StepDebris(int i, ref Vector3 p, ref Quaternion q, ref Vector3 v, ref Vector3 spin, float dt)
        {
            v += Physics.gravity * dt;
            p += v * dt;
            q = Quaternion.Euler(spin * dt) * q;
            float ground = transform.position.y + RestHeight(i, q);
            if (p.y >= ground)
                return;
            p.y = ground;
            v = new Vector3(v.x * 0.55f, -v.y * 0.3f, v.z * 0.55f);
            spin *= 0.5f;
            q = LieFlat(i, q, dt);
        }

        private void SetMarks(bool on)
        {
            if (marks == null) return;
            foreach (Transform e in marks)
                if (e != null) e.gameObject.SetActive(on);
        }

        // aralık ışıkları yuvalarında büyür ya da söner (0..1)
        private void SetSeams(float k)
        {
            for (int i = 0; i < seamScale.Length; i++)
            {
                seams[i].gameObject.SetActive(k > 0.001f);
                seams[i].localScale = new Vector3(seamScale[i].x * k, seamScale[i].y, seamScale[i].z * k);
            }
        }

        private void Update()
        {
            float t = Time.time - phaseStart;
            switch (Phase)
            {
                case GolemPhase.Warning: UpdateWarning(t); break;
                case GolemPhase.Gathering: UpdateGathering(t); break;
                case GolemPhase.Active: UpdateActive(); break;
                case GolemPhase.Dying: UpdateDying(t); break;
            }
        }

        private void UpdateWarning(float t)
        {
            if (IsAsleep)
                return; // taşlar yerde, kıpırtısız
            float k = Mathf.Clamp01(t / warnTime);
            for (int i = 0; i < stones.Length; i++)
            {
                // yerinde titreme, uyarının sonuna doğru artar
                Vector3 jitter = new Vector3(Mathf.Sin(t * 40f + i), Mathf.Abs(Mathf.Sin(t * 33f + i * 1.7f)), Mathf.Cos(t * 37f + i)) * 0.03f * k;
                stones[i].position = collapsePos[i][collapseRest[i]] + jitter;
            }
            if (core != null)
                core.localPosition = Vector3.Lerp(new Vector3(0f, -0.4f, 0f), coreSlot, k);
            // yankının iskeleti: aralık ışıkları yuvalarında belirir, taşlar sonra bunlara kilitlenir
            SetSeams(Mathf.SmoothStep(0f, 1f, k));
            if (coreLight != null)
                coreLight.intensity = coreIntensity * 0.35f * k;
            SetEmber(Mathf.Lerp(warnEmber, 0.45f, k));
            if (t >= warnTime)
            {
                Phase = GolemPhase.Gathering;
                phaseStart = Time.time;
                GameSound.Play(Sfx.GolemToplan, transform.position, 1.5f / gatherTime);   // ses 1,5 sn'lik toplanmaya göre
                body.enabled = true; // uykudan kalkan golemde kapalıydı
            }
        }

        private void UpdateGathering(float t)
        {
            // ayaktan başa sırayla; her taş sürenin %62'sini yolda geçirir (taş sayısından bağımsız)
            float stagger = stones.Length > 1 ? (1f / 0.62f - 1f) / (stones.Length - 1) : 0f;
            for (int i = 0; i < stones.Length; i++)
            {
                float p = GatherPath.StoneProgress(t, gatherTime, i, stones.Length, stagger);
                // yerde ağır ağır kıpırdar, gövdeye yaklaştıkça hızlanır, yuvasına çarpar
                PlaceFromCollapse(i, 1f - Mathf.Pow(p, 1.45f));
            }
            float k = Mathf.Clamp01(t / gatherTime);
            if (coreLight != null)
                coreLight.intensity = coreIntensity * Mathf.Lerp(0.35f, 1f, k * k);
            SetEmber(Mathf.Lerp(0.45f, 2.3f, k * k * k));
            if (t >= gatherTime)
                BeginActive();
        }

        private void BeginActive()
        {
            Phase = GolemPhase.Active;
            phaseStart = Time.time;
            for (int i = 0; i < stones.Length; i++)
                stones[i].SetLocalPositionAndRotation(slotPos[i], slotRot[i]);
            if (coreLight != null)
                coreLight.intensity = coreIntensity;
            SetMarks(true);
            SetSeams(1f);
            health.Invulnerable = false;
            if (anim != null)
                anim.Play("Bekle");
        }

        private void UpdateActive()
        {
            float now = Time.time;
            if (anim != null)
            {
                // son taş oturunca gövde ağırlığıyla bir kez çöküp toparlanır
                float a = now - phaseStart;
                float dip = a < 0.7f ? 0.07f * Mathf.Exp(-7f * a) * Mathf.Sin(a * 20f) : 0f;
                anim.transform.localScale = new Vector3(bodyScale.x * (1f + dip * 0.5f), bodyScale.y * (1f - dip), bodyScale.z * (1f + dip * 0.5f));
            }
            Vector3 move = moveCommand;
            float armAngle = 0f;
            looking = false;
            if (current != null)
            {
                move = Vector3.zero;
                if (!current.Tick())
                {
                    current = null;
                    LastCast.EndMove();
                }
            }

            if (IsSlamming)
            {
                // kollar başın üstüne kalkar, hızla yere iner; vuruş anında hasar
                move = Vector3.zero;
                SlamStep step = steps[slamIndex];
                float s = now - slamStartedAt;
                // alanın tamamı ilk kareden görünür, büyümez; vuruştan hemen sonra söner
                ShowSlamMark(s < step.Windup + step.Drop + SlamMarkHold);
                if (s < step.Windup)
                {
                    armAngle = -150f * Mathf.SmoothStep(0f, 1f, s / step.Windup);
                    Pose(stepState[slamIndex], Mathf.Lerp(step.ClipStart, step.ClipTop, Mathf.SmoothStep(0f, 1f, s / step.Windup)), slamIndex > 0 ? 0.2f : 0.12f);
                }
                else
                {
                    float d = (s - step.Windup) / step.Drop;
                    float back = (s - step.Windup - step.Drop) / step.Recover;
                    // x ekseninde eksi açı kolu öne kaldırır: -150 başın üstü, -40 önde yere vurmuş
                    armAngle = Mathf.Lerp(-150f, -40f, Mathf.Clamp01(d));
                    if (!slamHit && d >= 1f)
                    {
                        slamHit = true;
                        Strike();
                    }
                    Pose(stepState[slamIndex], d < 1f ? Mathf.Lerp(step.ClipTop, step.ClipImpact, d)
                        : Mathf.Lerp(step.ClipImpact, step.ClipEnd, back));
                    if (d >= 1f && (back >= 1f || (slamChains && back * step.Recover >= step.ChainRecover)))
                    {
                        ShowSlamMark(false);
                        if (slamChains)
                        {
                            slamIndex++;
                            slamStartedAt = now;
                            slamHit = false;
                        }
                        else
                        {
                            slamStartedAt = -1f;
                            slamIndex = 0;
                            LastCast.EndMove();
                        }
                        slamChains = false;
                    }
                    else if (d >= 1f)
                        armAngle = Mathf.Lerp(-40f, 0f, back);
                }
            }

            Vector3 face = IsAttacking ? Vector3.zero : (faceCommand.sqrMagnitude > 0.0001f ? faceCommand : move);
            if (face.sqrMagnitude > 0.0001f)
            {
                Quaternion want = Quaternion.LookRotation(face.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            }
            body.SimpleMove(move * moveSpeed);

            // ağır, sallanarak yürüme
            float sway = move.sqrMagnitude > 0.01f ? Mathf.Sin(now * 7f) * 6f : 0f;
            if (anim != null && !IsSlamming && (current == null || !current.Posing))
                anim.CrossFade(move.sqrMagnitude > 0.01f ? walkClip : "Bekle", 0.25f);
            // kor: sakinken nefes alır, kol kalkarken harlanır
            float wantEmber = IsAttacking ? 1.9f : 1f + 0.12f * Mathf.Sin(now * 3f);
            SetEmber(Mathf.MoveTowards(emberLevel, wantEmber, Time.deltaTime * 3f));
            if (armLeft != null) armLeft.localRotation = Quaternion.Euler(armAngle + sway, 0f, 0f);
            if (armRight != null) armRight.localRotation = Quaternion.Euler(armAngle - sway, 0f, 0f);
            if (coreLight != null)
                coreLight.intensity = coreIntensity * (0.85f + 0.15f * Mathf.Sin(now * 3f));
        }

        // kafa, animasyonun üstüne bakılan noktaya eğilir; gövde düz dururken gözden çıkan saldırılar için
        private void LateUpdate()
        {
            lookWeight = Mathf.MoveTowards(lookWeight, looking && IsActive ? 1f : 0f, Time.deltaTime * 4f);
            if (head == null || lookWeight <= 0f || !IsActive)
                return;
            Vector3 to = lookPoint - head.position;
            if (to.sqrMagnitude < 0.01f)
                return;
            Quaternion bend = Quaternion.FromToRotation(transform.forward, to.normalized);
            bend = Quaternion.RotateTowards(Quaternion.identity, bend, MaxHeadBend);
            head.rotation = Quaternion.Slerp(Quaternion.identity, bend, Mathf.SmoothStep(0f, 1f, lookWeight)) * head.rotation;
        }

        private const float MaxHeadBend = 38f;

        // iri golemin sesi kalındır: A 0,94, C 0,76
        private float Heavy { get { return Mathf.Clamp(1.2f - 0.25f * chestHeight, 0.65f, 1f); } }

        // alan vuruşu: yumruğun indiği noktanın çevresindeki herkes (SlamArea)
        private void Strike()
        {
            GameSound.Play(Sfx.GolemVur, transform.position, Heavy);
            Vector3 origin = transform.position;
            System.Numerics.Vector2 pos = new System.Numerics.Vector2(origin.x, origin.z);
            System.Numerics.Vector2 fwd = new System.Numerics.Vector2(transform.forward.x, transform.forward.z);
            var all = Damageable.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Damageable d = all[i];
                if (d == null || d.IsDead || !Damageable.AreEnemies(health, d))
                    continue;
                Vector3 tp = d.transform.position;
                if (!SlamArea.Hits(pos, fwd, steps[slamIndex].Offset, steps[slamIndex].Radius, new System.Numerics.Vector2(tp.x, tp.z)))
                    continue;
                float dealt = d.TakeDamage(steps[slamIndex].Damage, origin);
                if (dealt > 0f)
                {
                    SlamHits++;
                    LastCast.AddHit(dealt);
                }
            }
        }

        public Vector3 SlamCenter
        {
            get { return transform.position + transform.forward * steps[slamIndex].Offset; }
        }

        public float SlamRadius { get { return steps[slamIndex].Radius; } }

        private const float SlamMarkHold = 0.08f;   // vuruş anında işaret bu kadar daha kalır

        private void ShowSlamMark(bool on)
        {
            Transform mark = steps[slamIndex].Mark;
            if (mark == null) return;
            if (mark.gameObject.activeSelf != on)
                mark.gameObject.SetActive(on);
            if (on)
                mark.position = new Vector3(SlamCenter.x, transform.position.y + 0.03f, SlamCenter.z);
        }

        // ---------------- ölüm ----------------

        private void OnDied()
        {
            Phase = GolemPhase.Dying;
            phaseStart = Time.time;
            GameSound.Play(Sfx.GolemDagil, transform.position, Heavy);
            ShowSlamMark(false);
            bool wasAttacking = IsAttacking;
            slamStartedAt = -1f;
            if (current != null)
                current.Cancel();
            current = null;
            if (wasAttacking)
                LastCast.EndMove();
            body.enabled = false;
            SetMarks(false);
            if (anim != null)
                anim.Stop();
            debrisVel = new Vector3[stones.Length];
            debrisSpin = new Vector3[stones.Length];
            Vector3 center = transform.position + Vector3.up * chestHeight;
            for (int i = 0; i < stones.Length; i++)
            {
                // kollar da gövdeye bağlansın: hepsi kökün altında serbest kalır
                stones[i].SetParent(transform, true);
                debrisVel[i] = LaunchVelocity(stones[i].position, center);
                debrisSpin[i] = Random.insideUnitSphere * 360f;
            }
        }

        private void UpdateDying(float t)
        {
            SetSeams(Mathf.Max(0f, 1f - t * 4f)); // taşları tutan ışık söner
            SetEmber(Mathf.Max(0f, 1.2f - t * 0.7f)); // kor yavaş soğur
            float dt = Time.deltaTime;
            bool sinking = t > debrisTime;
            for (int i = 0; i < stones.Length; i++)
            {
                Transform s = stones[i];
                Vector3 p = s.position;
                if (!sinking)
                {
                    Quaternion q = s.rotation;
                    StepDebris(i, ref p, ref q, ref debrisVel[i], ref debrisSpin[i], dt);
                    s.rotation = q;
                }
                else
                {
                    // iri taş da silinmeden önce tamamen gömülsün
                    p.y -= dt * Mathf.Max(0.5f, 2.2f * RestHeight(i, s.rotation)) / sinkTime;
                }
                s.position = p;
            }
            if (core != null)
                core.localScale = Vector3.one * core.localScale.x * Mathf.Max(0f, 1f - dt * 3f);
            if (coreLight != null)
                coreLight.intensity = Mathf.MoveTowards(coreLight.intensity, 0f, coreIntensity * dt * 2f);
            if (t > debrisTime + sinkTime)
                Destroy(gameObject);
        }

    }
}
