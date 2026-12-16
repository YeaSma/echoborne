using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oda 2'nin sonu (Emre, 2026-12-15). Lav nehrinin kıyısındaki büyük kaya savaş boyunca orada durur; boss C dağıldıktan
    // sonra sarsılır, çatlaklarından kor sızar, parçalanır ve içinden lav akı kayası yükselip parlar. Haresinde "E: kayaya dokun":
    // oyuncu ruh ışığıyla köye döner. Merdivenin başına çıkan oyuncu da aynı kapanışla köye gelir. Bu nesne harenin üstündedir.
    public class BossRock : Interactable
    {
        [SerializeField] private Golem boss;
        [SerializeField] private StairGate gate;
        [SerializeField] private SpiritRock rock;         // kabuğun içinde kapalı bekler
        [SerializeField] private Transform[] shell;       // kabuğun parçaları
        [SerializeField] private Light crack;             // çatlaklardan sızan kor
        [SerializeField] private ParticleSystem dust;     // parçalanırken saçılan kıvılcım
        [SerializeField] private Transform view;          // kamera açılırken buraya bakar
        [SerializeField] private float sunk = 0.9f;       // içteki kaya yükselmeden önce bu kadar gömülü
        [SerializeField] private string village = "Koy";

        private const float Gravity = -22f, SinkTime = 1.8f, SinkDepth = 2.2f, LavaZ = 11.6f, LavaY = -0.4f;

        private PlayerController player;
        private CameraRig rig;
        private Vector3[] rest, velocity, spin;
        private float[] landedAt;
        private Vector3 rockRest, center;
        private float crackFull, diedAt = -1f;
        private bool burst, flared, looking, froze;

        public RockStage Stage { get { return diedAt < 0f ? RockStage.Waiting : RockBreak.Stage(Time.time - diedAt); } }
        public SpiritRock Rock { get { return rock; } }
        public override string Prompt { get { return "E: kayaya dokun"; } }
        public override bool Ready { get { return Stage == RockStage.Revealed && !SceneTravel.Busy; } }

        private void Awake()
        {
            rest = new Vector3[shell.Length];
            for (int i = 0; i < shell.Length; i++)
                rest[i] = shell[i].position;
            rockRest = rock.transform.localPosition;
            center = rock.transform.parent != null ? rock.transform.parent.position : rock.transform.position;
            rock.gameObject.SetActive(false);
            crackFull = crack.intensity;
            crack.intensity = 0f;
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            rig = FindAnyObjectByType<CameraRig>();
            if (boss != null)
                boss.Health.Died += () => diedAt = Time.time;
            if (gate != null)
                gate.PlayerLeft += Leave;
        }

        protected override void Use() { Leave(); }

        // yalnız klavye-fare oyuncusu köye döner; bot ve eğitim odada kalır
        private void Leave()
        {
            if (player != null && player.RestartsRun && SceneTravel.GoInLight(village, player))
                RunProgress.Current.BossDown();
        }

        protected override void Update()
        {
            base.Update();
            if (diedAt < 0f)
                return;
            float t = Time.time - diedAt;
            Look(t);
            if (!burst)
                Tremble(t);
            if (!burst && t >= RockBreak.BurstAt)
                Burst();
            if (burst)
                Fly(t);
            crack.intensity = crackFull * RockBreak.Crack(t);
            if (rock.gameObject.activeSelf)
                rock.transform.localPosition = rockRest + Vector3.down * (sunk * (1f - RockBreak.Rise(t)));
            if (!flared && t >= RockBreak.FlareAt)
            {
                flared = true;
                rock.Flare(RockBreak.FlareTime);
                GameSound.Play(Sfx.Kaya, rock.transform.position, 0.6f);
            }
        }

        // kamera kayaya döner; klavyeyle oynayan o sırada bekler
        private void Look(float t)
        {
            bool want = RockBreak.Looking(t) && view != null && rig != null && player != null;
            if (want == looking)
                return;
            looking = want;
            rig.Follow(want ? view : player.transform);
            if (player.RestartsRun && !player.Health.IsDead && (want || froze))
            {
                froze = want;
                player.Frozen = want;
            }
        }

        private void Tremble(float t)
        {
            float a = RockBreak.Tremble(t) * 0.07f, open = RockBreak.Open(t) * 0.14f;
            for (int i = 0; i < shell.Length; i++)
            {
                Vector3 outward = rest[i] - center;
                outward.y = 0f;
                Vector3 jitter = new Vector3(Mathf.Sin(t * 51f + i * 1.7f), Mathf.Sin(t * 37f + i) * 0.4f, Mathf.Cos(t * 43f + i * 2.3f)) * a;
                shell[i].position = rest[i] + jitter + outward.normalized * open;
            }
            if (t >= RockBreak.Delay && !rock.gameObject.activeSelf)
            {
                GameSound.Play(Sfx.Kaya, center, 0.7f);
                rock.gameObject.SetActive(true);   // kabuğun içinde, gömülü: çatlaklardan ışığı sızar
                rock.transform.localPosition = rockRest + Vector3.down * sunk;
            }
        }

        private void Burst()
        {
            burst = true;
            // kabuğun oku tutan kutusu (köke takılı) kalkar: parçalar savrulur, içteki kayanın kendi çarpışması var
            Collider block = transform.parent != null ? transform.parent.GetComponent<Collider>() : null;
            if (block != null)
                block.enabled = false;
            GameSound.Play(Sfx.GolemDagil, rock.transform.position, 1f);
            if (dust != null)
                dust.Play();
            if (rig != null)
                rig.Shake(0.6f);
            velocity = new Vector3[shell.Length];
            spin = new Vector3[shell.Length];
            landedAt = new float[shell.Length];
            for (int i = 0; i < shell.Length; i++)
            {
                Vector3 away = shell[i].position - center;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
                float h = Mathf.Clamp01((shell[i].position.y - center.y) / 4f);
                // öne (odaya) ve yanlara açılır; üsttekiler daha uzağa
                velocity[i] = away * (3.5f + 3f * h + (i % 3) * 0.6f) + Vector3.up * (3f + 4f * h) + Vector3.back * 1.2f;
                spin[i] = new Vector3(Mathf.Sin(i * 3.1f), Mathf.Cos(i * 1.3f), Mathf.Sin(i * 2.2f)) * 260f;
                landedAt[i] = -1f;
            }
        }

        // parçalar savrulur, yere ya da lava düşer, gömülüp kaybolur. Çarpışmaları yoktur: yürünen alanı kapatmazlar.
        private void Fly(float t)
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < shell.Length; i++)
            {
                Transform s = shell[i];
                if (!s.gameObject.activeSelf)
                    continue;
                Vector3 p = s.position;
                if (landedAt[i] < 0f)
                {
                    velocity[i].y += Gravity * dt;
                    p += velocity[i] * dt;
                    s.Rotate(spin[i] * dt, Space.World);
                    float ground = p.z > LavaZ ? LavaY : 0f;
                    if (p.y < ground && velocity[i].y < 0f)
                    {
                        p.y = ground;
                        landedAt[i] = t;
                    }
                }
                else
                {
                    float k = (t - landedAt[i]) / SinkTime;
                    p.y -= dt * SinkDepth / SinkTime * (0.4f + k);
                    if (k >= 1f)
                        s.gameObject.SetActive(false);
                }
                s.position = p;
            }
        }
    }
}
