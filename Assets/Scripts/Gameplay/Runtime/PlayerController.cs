using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oyuncunun hareketi, nişanı, atılması ve silah komutları. Girişi IPlayerInput'tan okur:
    // aynı oyuncuyu insan da (KeyboardMouseInput) bot da (ScriptedPlayerInput) sürebilir.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Damageable))]
    [RequireComponent(typeof(PlayerWeapons))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Hareket")]
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float turnSpeed = 900f;
        [SerializeField] private float gravity = -25f;

        [Header("Atılma")]
        [SerializeField] private float dashSpeed = 20f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.8f;

        [Header("Ölüm")]
        [SerializeField] private float respawnDelay = 2f;      // bot yerinde doğar
        [SerializeField] private float lightDelay = 1.7f;      // ölüm klibi bitince ruh ışığı (PlayerBody.deathTime)
        // Ölen oyuncu ruh ışığıyla köye, akı kayasının haresine döner; zindan baştan başlar (Emre, 2026-12-15)
        [SerializeField] private string restartScene = "Koy";

        private CharacterController body;
        private Damageable health;
        private PlayerWeapons weapons;
        private IPlayerInput input;

        private Cooldown dashTimer;
        private Vector3 dashDirection;
        private float dashEndsAt;
        private float verticalSpeed;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private float respawnAt = -1f;

        public bool IsDashing { get { return Time.time < dashEndsAt; } }
        public float DashCooldown01 { get { return dashTimer.Normalized(Time.time); } }
        public Vector3 PlanarVelocity { get; private set; }
        public PlayerWeapons Weapons { get { return weapons; } }
        public Damageable Health { get { return health; } }
        public bool RestartsRun { get; set; }      // ölünce köye döner; yalnız insan oyuncuda, bot yerinde yeniden doğar
        public bool Frozen { get; set; }           // oda değişirken: girişe bakmaz, hasar almaz
        public event System.Action<Potion> Drank;   // içme parıltısı ve HUD bunu dinler

        // iksirin hıza ve atılmaya etkisi; yalnız klavye-fare oyuncusunda, bot ve eğitimde hep 1
        public float SpeedScale { get { return RestartsRun ? RunProgress.Current.Belt.MoveScale(Time.time) : 1f; } }

        public bool InteractPressed { get { return !Frozen && !GameFreeze.BlocksInput && !health.IsDead && input != null && input.InteractPressed; } }

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            health = GetComponent<Damageable>();
            weapons = GetComponent<PlayerWeapons>();
            dashTimer = new Cooldown(dashCooldown);
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            if (input == null)
                SetInput(PickInput());
        }

        private void OnEnable() { health.Died += OnDied; }
        private void OnDisable() { health.Died -= OnDied; }

        // bot ya da test girişi takmak için
        public void SetInput(IPlayerInput source)
        {
            input = source;
            RestartsRun = source is KeyboardMouseInput;
        }

        // bundan sonra ölünce burada doğar
        public void SetSpawn(Vector3 position, Quaternion rotation)
        {
            spawnPosition = position;
            spawnRotation = rotation;
        }

        private IPlayerInput PickInput()
        {
            // etkin bir ScriptedPlayerInput varsa o (bot/test), yoksa klavye-fare
            ScriptedPlayerInput scripted = GetComponent<ScriptedPlayerInput>();
            if (scripted != null && scripted.enabled)
                return scripted;
            return GetComponent<IPlayerInput>();
        }

        private void Update()
        {
            if (GameFreeze.BlocksInput)
                return;   // oyun durmuş ya da tam bu karede yürümeye başladı
            float now = Time.time;

            if (health.IsDead)
            {
                if (respawnAt > 0f && now >= respawnAt)
                    Respawn();
                return;
            }
            if (Frozen)
            {
                health.Invulnerable = true;
                PlanarVelocity = Vector3.zero;
                return;
            }
            if (input == null)
                return;
            health.TakenScale = RestartsRun ? RunProgress.Current.Belt.TakenScale(now) : 1f;

            KeyboardMouseInput keys = input as KeyboardMouseInput;
            int potion = RestartsRun && keys != null ? keys.PotionPressed : -1;
            if (potion >= 0)
                Drink((Potion)potion);

            Vector2 m = input.Move;
            Vector3 moveDir = new Vector3(m.x, 0f, m.y);
            if (moveDir.sqrMagnitude > 1f)
                moveDir.Normalize();

            // atılma
            if (input.DashPressed && dashTimer.IsReady(now))
            {
                // Rüzgâr iksiri beklemeyi kısaltır; süre yalnız atılırken değişir ki bekleme oranı geri kaymasın
                dashTimer.Duration = dashCooldown * (RestartsRun ? RunProgress.Current.Belt.DashCooldownScale(now) : 1f);
                dashTimer.TryTrigger(now);
                dashDirection = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : transform.forward;
                dashEndsAt = now + dashDuration;
                weapons.Interrupt();   // gerili ok yuvarlanırken çıkmasın
            }
            bool dashing = IsDashing;
            health.Invulnerable = dashing;

            // yön: nişan varsa nişana, yoksa yürüdüğü yöne
            Vector3 face = Vector3.zero;
            if (input.HasAim)
            {
                face = input.AimPoint - transform.position;
                face.y = 0f;
            }
            if (face.sqrMagnitude < 0.04f)
                face = dashing ? dashDirection : moveDir;
            if (face.sqrMagnitude > 0.0001f)
            {
                Quaternion want = Quaternion.LookRotation(face.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            }

            // silah komutları: saldırırken nişana anında dön ki vuruş gittiği yere gitsin
            if (input.SwitchPressed)
                weapons.Switch();
            if ((input.AttackPressed || input.SkillPressed) && face.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);
            if (input.AttackPressed)
                weapons.Attack();
            if (input.SkillPressed)
                weapons.Skill();

            // hareket
            Vector3 planar = dashing ? dashDirection * dashSpeed : moveDir * (moveSpeed * weapons.MoveScale * SpeedScale);
            if (body.isGrounded && verticalSpeed < 0f)
                verticalSpeed = -2f;
            verticalSpeed += gravity * Time.deltaTime;
            body.Move((planar + Vector3.up * verticalSpeed) * Time.deltaTime);
            PlanarVelocity = planar;
        }

        // iksir içer: adet düşer, etki 45 sn; yeniden içmek süreyi yeniler. Bot, donmuş ya da ölü oyuncu içemez.
        public bool Drink(Potion potion)
        {
            if (!RestartsRun || Frozen || health.IsDead || GameFreeze.Active)
                return false;
            if (!RunProgress.Current.Belt.Drink(potion, Time.time))
                return false;
            GameSound.Play(Sfx.Kaya, transform.position + Vector3.up, 1.5f);
            Drank?.Invoke(potion);
            return true;
        }

        private void OnDied()
        {
            health.Invulnerable = false;
            dashEndsAt = 0f;
            PlanarVelocity = Vector3.zero;
            respawnAt = Time.time + (RestartsRun ? lightDelay : respawnDelay);
        }

        private void Respawn()
        {
            respawnAt = -1f;
            if (RestartsRun)
            {
                if (SceneTravel.GoInLight(restartScene, this))
                    RunProgress.Current.Died();
                return;
            }
            body.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            body.enabled = true;
            verticalSpeed = 0f;
            dashTimer.Reset();
            health.ResetHealth();
        }
    }
}
