using UnityEngine;

namespace Echoborne.Gameplay
{
    public enum GolemPhase { Warning, Gathering, Active, Dying }

    // Taşlardan oluşan küçük düşman. Doğuşu ve ölümü kendi animasyonudur:
    //  - Uyarı: yerde mavi halka, çevreye saçılmış taşlar titrer, çekirdek yerden yükselir.
    //  - Toplanma: taşlar dağılmanın tersi bir hareketle kalkıp yuvalarına oturur; bu sürede hasar almaz.
    //  - Savaş: kararları bir beyinden alır (Move, Face, TrySlam). Şimdilik GolemChaseBrain; ileride DQN.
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
        [SerializeField] private Transform warnRing;
        [SerializeField] private Transform[] seams;   // taş aralıklarından sızan ışık: doğuşta önce bunlar belirir
        [SerializeField] private Transform[] marks;   // gözler ve oymalar: golem toplanınca yanar

        [Header("İskeletli gövde (boşsa kollar koddan oynar)")]
        [SerializeField] private Animation anim;          // klipler: Bekle, Yuru, Vur
        [SerializeField] private float walkClipSpeed = 1.5f;
        [SerializeField] private float slamClipTop = 1.4f;     // klipte kolların tepede olduğu an
        [SerializeField] private float slamClipImpact = 1.72f;  // klipte yumruğun yere değdiği an
        [SerializeField] private float slamClipEnd = 1.74f; // yumruk yerde kalır, sonra beklemeye geçilir
        [SerializeField] private float[] stoneHalf;       // taş pivotu ortadaysa yarı yüksekliği: yere gömülmesin
        [SerializeField] private Renderer[] emberRenderers; // kor haritalı taşlar: parlaklık evreye göre değişir

        [Header("Doğuş")]
        [SerializeField] private float warnTime = 0.8f;
        [SerializeField] private float gatherTime = 1.5f;

        [Header("Savaş")]
        [SerializeField] private float moveSpeed = 2.4f;
        [SerializeField] private float turnSpeed = 220f;
        [SerializeField] private float slamRange = 2.6f;          // beynin vuruşa kalktığı uzaklık
        [SerializeField] private float slamImpactOffset = 1.2f;   // yumruğun indiği nokta: golemin bu kadar önü
        [SerializeField] private float slamRadius = 3f;           // indiği noktanın çevresinde hasar alanı
        [SerializeField] private float slamDamage = 14f;
        [SerializeField] private float slamWindup = 0.55f;
        [SerializeField] private float slamRecover = 0.45f;
        [SerializeField] private float slamCooldown = 1.8f;

        [Header("Ölüm")]
        [SerializeField] private float debrisTime = 2.4f;
        [SerializeField] private float sinkTime = 1.4f;

        private CharacterController body;
        private Damageable health;
        private Vector3[] slotPos;
        private Quaternion[] slotRot;
        private const int CollapseSteps = 84;    // 1,4 sn dağılma, 60 adım/sn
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
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        // savaş durumu
        private Vector3 moveCommand;
        private Vector3 faceCommand;
        private float slamStartedAt = -1f;
        private bool slamHit;
        private Cooldown slamTimer;
        private Transform slamRing;   // doğuş halkasının kopyası: vuruş alanını yerde gösterir

        // dağılma
        private Vector3[] debrisVel;
        private Vector3[] debrisSpin;

        public GolemPhase Phase { get; private set; }
        public bool IsActive { get { return Phase == GolemPhase.Active; } }
        public bool IsSlamming { get { return slamStartedAt >= 0f; } }
        public float SlamRange { get { return slamRange; } }
        public Damageable Health { get { return health; } }
        public int SlamHits { get; private set; }

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            health = GetComponent<Damageable>();
            slamTimer = new Cooldown(slamCooldown);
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
                anim["Yuru"].wrapMode = WrapMode.Loop;
                anim["Yuru"].speed = walkClipSpeed;
                anim["Vur"].wrapMode = WrapMode.ClampForever;
                anim["Vur"].speed = 0f;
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
            if (warnRing != null)
            {
                slamRing = Instantiate(warnRing.gameObject, transform).transform;
                slamRing.name = "Vurus Alani";
                slamRing.gameObject.SetActive(false);
            }
            BeginWarning();
        }

        private void OnEnable() { health.Died += OnDied; }
        private void OnDisable() { health.Died -= OnDied; }
        private void OnDestroy() { if (ember != null) Destroy(ember); }

        private float Half(int i) { return stoneHalf != null && i < stoneHalf.Length ? stoneHalf[i] : 0f; }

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

        public bool TrySlam()
        {
            if (!IsActive || IsSlamming || !slamTimer.TryTrigger(Time.time))
                return false;
            slamStartedAt = Time.time;
            slamHit = false;
            return true;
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
            if (warnRing != null)
                warnRing.gameObject.SetActive(true);
            SetMarks(false);
            SetSeams(0f);
            SetEmber(0.05f);
        }

        // Doğuş, dağılmanın tersidir: taşlar yuvalarından ölümdeki fizikle dökülür, yol kaydedilir,
        // toplanırken geriye oynatılır. Böylece yuvarlanarak kalkar ve yerlerine çarparak otururlar.
        private void RecordCollapse()
        {
            collapsePos = new Vector3[stones.Length][];
            collapseRot = new Quaternion[stones.Length][];
            collapseRest = new int[stones.Length];
            Vector3 center = transform.position + Vector3.up * 1.1f;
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
                    StepDebris(ref p, ref v, ref spin, transform.position.y + Half(i) * 0.8f, dt);
                    q = Quaternion.Euler(spin * dt) * q;
                }
                int rest = CollapseSteps - 1;
                while (rest > 2 && (collapsePos[i][rest - 1] - p).sqrMagnitude < 0.05f * 0.05f)
                    rest--;
                collapseRest[i] = rest;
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

        private static void StepDebris(ref Vector3 p, ref Vector3 v, ref Vector3 spin, float ground, float dt)
        {
            v += Physics.gravity * dt;
            p += v * dt;
            if (p.y >= ground)
                return;
            p.y = ground;
            v = new Vector3(v.x * 0.55f, -v.y * 0.3f, v.z * 0.55f);
            spin *= 0.5f;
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
            float k = Mathf.Clamp01(t / warnTime);
            if (warnRing != null)
                warnRing.localScale = Vector3.one * (0.6f + 0.4f * k + 0.05f * Mathf.Sin(t * 25f));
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
            SetEmber(Mathf.Lerp(0.05f, 0.45f, k));
            if (t >= warnTime)
            {
                Phase = GolemPhase.Gathering;
                phaseStart = Time.time;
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
            if (warnRing != null)
                warnRing.localScale = Vector3.one * (1f - k);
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
            if (warnRing != null)
                warnRing.gameObject.SetActive(false);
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

            if (IsSlamming)
            {
                // kollar başın üstüne kalkar, hızla yere iner; vuruş anında hasar
                move = Vector3.zero;
                float s = now - slamStartedAt;
                UpdateSlamRing(s);
                if (s < slamWindup)
                {
                    armAngle = -150f * Mathf.SmoothStep(0f, 1f, s / slamWindup);
                    SlamPose(slamClipTop * Mathf.SmoothStep(0f, 1f, s / slamWindup));
                }
                else
                {
                    float d = (s - slamWindup) / 0.12f;
                    // x ekseninde eksi açı kolu öne kaldırır: -150 başın üstü, -40 önde yere vurmuş
                    armAngle = Mathf.Lerp(-150f, -40f, Mathf.Clamp01(d));
                    SlamPose(d < 1f ? Mathf.Lerp(slamClipTop, slamClipImpact, d)
                        : Mathf.Lerp(slamClipImpact, slamClipEnd, (s - slamWindup - 0.12f) / slamRecover));
                    if (!slamHit && d >= 1f)
                    {
                        slamHit = true;
                        Strike();
                    }
                    if (s >= slamWindup + 0.12f + slamRecover)
                        slamStartedAt = -1f;
                    else if (d >= 1f)
                        armAngle = Mathf.Lerp(-40f, 0f, (s - slamWindup - 0.12f) / slamRecover);
                }
            }

            Vector3 face = IsSlamming ? Vector3.zero : (faceCommand.sqrMagnitude > 0.0001f ? faceCommand : move);
            if (face.sqrMagnitude > 0.0001f)
            {
                Quaternion want = Quaternion.LookRotation(face.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            }
            body.SimpleMove(move * moveSpeed);

            // ağır, sallanarak yürüme
            float sway = move.sqrMagnitude > 0.01f ? Mathf.Sin(now * 7f) * 6f : 0f;
            if (anim != null && !IsSlamming)
                anim.CrossFade(move.sqrMagnitude > 0.01f ? "Yuru" : "Bekle", 0.25f);
            // kor: sakinken nefes alır, kol kalkarken harlanır
            float wantEmber = IsSlamming ? 1.9f : 1f + 0.12f * Mathf.Sin(now * 3f);
            SetEmber(Mathf.MoveTowards(emberLevel, wantEmber, Time.deltaTime * 3f));
            if (armLeft != null) armLeft.localRotation = Quaternion.Euler(armAngle + sway, 0f, 0f);
            if (armRight != null) armRight.localRotation = Quaternion.Euler(armAngle - sway, 0f, 0f);
            if (coreLight != null)
                coreLight.intensity = coreIntensity * (0.85f + 0.15f * Mathf.Sin(now * 3f));
        }

        private void SlamPose(float clipTime)
        {
            if (anim == null) return;
            if (!anim.IsPlaying("Vur") || anim["Vur"].weight < 0.01f)
                anim.CrossFade("Vur", 0.12f);
            anim["Vur"].time = clipTime;
        }

        // alan vuruşu: yumruğun indiği noktanın çevresindeki herkes (SlamArea)
        private void Strike()
        {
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
                if (!SlamArea.Hits(pos, fwd, slamImpactOffset, slamRadius, new System.Numerics.Vector2(tp.x, tp.z)))
                    continue;
                if (d.TakeDamage(slamDamage, origin) > 0f)
                    SlamHits++;
            }
        }

        public Vector3 SlamCenter
        {
            get { return transform.position + transform.forward * slamImpactOffset; }
        }

        public float SlamRadius { get { return slamRadius; } }

        // Yerdeki uyarı: kol kalkarken vurulacak alan kor halkayla belirir, vuruşta dalga olup yayılır.
        private void UpdateSlamRing(float s)
        {
            if (slamRing == null) return;
            float ringScale = slamRadius / 1.15f; // halka meshinin dış yarıçapı 1,15 m
            float k;
            if (s < slamWindup)
                k = Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0f, 1f, s / slamWindup)) + 0.03f * Mathf.Sin(s * 40f);
            else
            {
                float w = (s - slamWindup - 0.12f) / 0.3f;   // vuruştan sonra 0,3 sn şok dalgası
                if (w > 1f) { slamRing.gameObject.SetActive(false); return; }
                k = 1f + 0.35f * Mathf.Max(0f, w);
            }
            slamRing.gameObject.SetActive(true);
            slamRing.position = new Vector3(SlamCenter.x, transform.position.y + 0.03f, SlamCenter.z);
            slamRing.localScale = Vector3.one * ringScale * k;
        }

        // ---------------- ölüm ----------------

        private void OnDied()
        {
            Phase = GolemPhase.Dying;
            phaseStart = Time.time;
            slamStartedAt = -1f;
            body.enabled = false;
            SetMarks(false);
            if (anim != null)
                anim.Stop();
            if (warnRing != null)
                warnRing.gameObject.SetActive(false);
            if (slamRing != null)
                slamRing.gameObject.SetActive(false);
            debrisVel = new Vector3[stones.Length];
            debrisSpin = new Vector3[stones.Length];
            Vector3 center = transform.position + Vector3.up * 1.1f;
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
                float ground = transform.position.y + Half(i) * 0.8f;
                if (!sinking)
                {
                    StepDebris(ref p, ref debrisVel[i], ref debrisSpin[i], ground, dt);
                    s.Rotate(debrisSpin[i] * dt, Space.World);
                }
                else
                {
                    p.y -= dt * 0.5f / sinkTime;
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
