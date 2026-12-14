using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oyuncunun görünen gövdesi: PlayerController'ın ve silahın yaptığını klibe çevirir, oyuna geri hiçbir şey yazmaz.
    //  - Bacaklar yürüme yönüne döner, bel geri burkulup nişana bakar.
    //  - Savuruş ve yay atışı dururken bütün gövdeyle, yürürken yalnız belden yukarısıyla ("...Ust" klipleri) oynar.
    //  - Atılma yuvarlanmadır; görüntüsü atılmadan biraz uzun sürer.
    [DefaultExecutionOrder(50)]   // PlayerController o karenin hızını yazdıktan sonra
    public class PlayerBody : MonoBehaviour
    {
        private const int UpperLayer = 1;
        private const float StillSpeed = 0.5f;

        [SerializeField] private Animation anim;
        [SerializeField] private Transform[] spine;          // belden göğse; burkulma bunlara paylaştırılır
        [SerializeField] private SwordTrail trail;

        [Header("Yürüyüş")]
        [SerializeField] private float walkGround = 1.42f;   // klip 1 hızında ayağın yerdeki hızı (m/sn)
        [SerializeField] private float runGround = 5.2f;
        [SerializeField] private float runAbove = 3.2f;      // bunun altı yürüme klibi
        [SerializeField] private float turnTime = 0.06f;
        [SerializeField] private float maxTwist = 70f;

        [Header("Savuruş (kombo sırasıyla)")]
        [SerializeField] private SwingTiming[] swings = new SwingTiming[0];
        [SerializeField] private float spinTime = 0.3f;      // dönen kesik: gövde bir tur döner
        [SerializeField] private float spinClipTime = 0.48f; // Kesik2'de kolun yana açık olduğu an

        [Header("Yay atışı")]
        [SerializeField] private BowView bow;
        [SerializeField] private SwingTiming shot;           // Strike, BowWeapon'ın germe süresiyle aynı

        [Header("Öbür hareketler (sn)")]
        [SerializeField] private float rollTime = 0.42f;
        [SerializeField] private float hitTime = 0.3f;
        [SerializeField] private float deathTime = 1.7f;     // yeniden doğmadan (2 sn) önce yere düşmüş olsun

        private PlayerController player;
        private string baseClip;
        private float yaw, yawVelocity, twist;
        private bool backward, wasDashing, wasDead;
        private int swing = -1;          // sürmekte olan savuruş; kılıçtan sonraki sıra yay atışıdır, yoksa -1
        private bool spinning;
        private float swingAt, rollAt = -1f, hitAt = -1f, deadAt;
        private float rollYaw;
        private float lastStep;          // yürüyüş klibinin geçen karedeki evresi (0..1)
        private BowWeapon shooter;
        private Quaternion[] twisted;    // belin son burkulmuş hâli

        public string BaseClip { get { return baseClip; } }
        public int Swing { get { return swing; } }
        public bool Rolling { get { return rollAt >= 0f; } }

        public bool Shooting { get { return swing == swings.Length; } }

        private string Full(int step) { return step == swings.Length ? "YayAt" : "Kesik" + (step + 1); }
        private string Upper(int step) { return Full(step) + "Ust"; }
        private SwingTiming Timing(int step) { return step == swings.Length ? shot : swings[step]; }

        private void Awake()
        {
            player = GetComponentInParent<PlayerController>();
            anim.playAutomatically = false;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            anim["Bekle"].wrapMode = WrapMode.Loop;
            anim["Kos"].wrapMode = WrapMode.Loop;
            anim["Yuru"].wrapMode = WrapMode.Loop;
            Manual("Yuvarlan", 0);
            Manual("Olum", 0);
            Manual("DarbeUst", UpperLayer);
            for (int i = 0; i <= swings.Length; i++)
            {
                Manual(Full(i), 0);
                Manual(Upper(i), UpperLayer);
            }
            yaw = transform.eulerAngles.y;
            twisted = new Quaternion[spine.Length];
            trail.Emitting = false;
            Base("Bekle", 0f);
        }

        // zamanını biz veririz
        private void Manual(string clip, int layer)
        {
            AnimationState s = anim[clip];
            s.wrapMode = WrapMode.ClampForever;
            s.speed = 0f;
            s.layer = layer;
        }

        private void OnEnable()
        {
            player.GetComponent<PlayerWeapons>().Used += OnWeaponUsed;
            player.GetComponent<Damageable>().Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            player.GetComponent<PlayerWeapons>().Used -= OnWeaponUsed;
            player.GetComponent<Damageable>().Damaged -= OnDamaged;
        }

        private void OnWeaponUsed(WeaponBase weapon, bool skill)
        {
            SwordWeapon sword = weapon as SwordWeapon;
            shooter = weapon as BowWeapon;
            if (swings.Length == 0 || (sword == null && shooter == null))
                return;
            StopUpper(0.04f);
            spinning = skill && sword != null;
            swing = shooter != null ? swings.Length : skill ? Mathf.Min(1, swings.Length - 1) : Mathf.Clamp(sword.LastComboStep, 0, swings.Length - 1);
            swingAt = Time.time;
            rollAt = -1f;
            hitAt = -1f;
            trail.Clear();
            if (sword == null)
                return;   // okun sesi çıkınca, yaydan
            GameSound.Play(skill ? Sfx.Don : swing == 0 ? Sfx.Savur1 : swing == 1 ? Sfx.Savur2 : Sfx.Savur3, transform.position);
            if (sword.LastHitCount > 0)
                GameSound.Play(Sfx.Isabet, transform.position + transform.forward);
        }

        private void OnDamaged(float amount, Vector3 source)
        {
            GameSound.Play(Sfx.Darbe, transform.position);
            if (swing < 0 && rollAt < 0f)
                hitAt = Time.time;
        }

        private void Base(string clip, float fade)
        {
            if (baseClip == clip)
                return;
            baseClip = clip;
            anim.CrossFade(clip, fade);
        }

        private void StopUpper(float fade)
        {
            for (int i = 0; i <= swings.Length; i++)
                if (anim.IsPlaying(Upper(i)))
                    anim.Blend(Upper(i), 0f, fade);
            if (anim.IsPlaying("DarbeUst"))
                anim.Blend("DarbeUst", 0f, fade);
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f)
                return;   // oyun durdu: poz donar
            float now = Time.time;
            bool dead = player.Health.IsDead;
            if (dead != wasDead)
            {
                wasDead = dead;
                deadAt = now;
                swing = -1;
                rollAt = hitAt = -1f;
                StopUpper(0.1f);
                if (dead)
                    GameSound.Play(Sfx.Olum, transform.position);
                yaw = player.transform.eulerAngles.y;
            }
            if (dead)
            {
                trail.Emitting = false;
                bow.Drawn = false;
                twist = 0f;
                Base("Olum", 0.12f);
                anim["Olum"].time = anim["Olum"].length * Mathf.Clamp01((now - deadAt) / deathTime);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                return;
            }

            Vector3 v = player.PlanarVelocity;
            float speed = v.magnitude;
            float aim = player.transform.eulerAngles.y;

            // atılma yuvarlanmadır; vuruş yuvarlanmayı keser
            if (player.IsDashing && !wasDashing && speed > 0.01f)
            {
                rollAt = now;
                GameSound.Play(Sfx.Yuvarlan, transform.position);
                rollYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                swing = -1;
                hitAt = -1f;
                StopUpper(0.04f);
            }
            wasDashing = player.IsDashing;
            if (rollAt >= 0f && now - rollAt >= rollTime)
                rollAt = -1f;

            float length = spinning ? spinTime : swing >= 0 ? Timing(swing).Duration : 0f;
            if (swing >= 0 && now - swingAt >= length)
            {
                swing = -1;
                StopUpper(0.15f);
            }
            // ilk anlar duruştan savuruşa geçiş: orada iz çıkarsa kılıcın gitmediği bir yay çizilir
            float since = now - swingAt;
            trail.Emitting = swing >= 0 && !Shooting && since > 0.03f && since < (spinning ? spinTime : swings[swing].Strike + 0.02f);
            bow.Drawn = Shooting && shooter.Drawing;

            if (rollAt >= 0f)
            {
                Base("Yuvarlan", 0.05f);
                anim["Yuvarlan"].time = anim["Yuvarlan"].length * (now - rollAt) / rollTime;
                yaw = Mathf.MoveTowardsAngle(yaw, rollYaw, 2000f * Time.deltaTime);
                yawVelocity = 0f;
                twist = 0f;
            }
            else if (spinning && swing >= 0)
            {
                Base(Full(swing), 0.04f);
                anim[Full(swing)].time = spinClipTime;
                yaw = aim + 360f * Mathf.Clamp01((now - swingAt) / spinTime);
                twist = 0f;
            }
            else
                Walk(now, v, speed, aim);

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void Walk(float now, Vector3 v, float speed, float aim)
        {
            bool moving = speed > StillSpeed;
            float legs = 0f;
            if (moving)
            {
                LegHeading h = LegHeading.From(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg - aim, backward);
                backward = h.Backward;
                legs = h.Yaw;
            }
            // dururken vururken gövde nişana hemen döner
            yaw = swing >= 0 && !moving ? aim : Mathf.SmoothDampAngle(yaw, aim + legs, ref yawVelocity, turnTime);
            float limit = swing >= 0 ? 180f : maxTwist;
            twist = moving ? Mathf.Clamp(Mathf.DeltaAngle(yaw, aim), -limit, limit) : 0f;

            if (swing >= 0)
            {
                if (moving)
                    anim.CrossFade(Upper(swing), 0.04f);
                else
                    StopUpper(0.06f);
            }
            else if (hitAt >= 0f)
            {
                float k = (now - hitAt) / hitTime;
                if (k < 1f)
                    anim.CrossFade("DarbeUst", 0.04f);
                else
                {
                    hitAt = -1f;
                    StopUpper(0.12f);
                }
                anim["DarbeUst"].time = anim["DarbeUst"].length * Mathf.Clamp01(k);
            }

            if (moving)
            {
                bool run = speed > runAbove;
                string clip = run ? "Kos" : "Yuru";
                anim[clip].speed = speed / (run ? runGround : walkGround) * (backward ? -1f : 1f);
                Base(clip, 0.1f);
                // ayak 0,27 ve 0,77'de yere basar (iki klipte de)
                float step = anim[clip].normalizedTime;
                if (StepPhase.Crossed(lastStep, step, 0.27f) || StepPhase.Crossed(lastStep, step, 0.77f))
                    GameSound.Play(Sfx.Adim, transform.position);
                lastStep = step;
            }
            else
                Base(swing >= 0 ? Full(swing) : "Bekle", swing >= 0 ? 0.04f : 0.15f);

            // klip zamanı geçiş başladıktan sonra verilir: yeni başlayan klip başa sarar
            if (swing >= 0)
                anim[Full(swing)].time = anim[Upper(swing)].time = Timing(swing).ClipTime(now - swingAt);
        }

        // Animation kareyi yazdıktan sonra: bel, bacakların döndüğü kadar geri burkulur
        private void LateUpdate()
        {
            if (Mathf.Abs(twist) < 0.1f || spine.Length == 0)
                return;
            // donmuşken Animation kemikleri yeniden yazmayabilir: burkulma üst üste binmesin, son poz geri konur
            bool frozen = Time.deltaTime <= 0f;
            for (int i = 0; i < spine.Length; i++)
            {
                if (frozen)
                    spine[i].localRotation = twisted[i];
                else
                    spine[i].Rotate(Vector3.up, twist / spine.Length, Space.World);
                twisted[i] = spine[i].localRotation;
            }
        }
    }
}
