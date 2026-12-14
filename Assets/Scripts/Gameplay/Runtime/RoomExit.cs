using System;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oda 1'in çıkışı (Emre, 2026-12-14): son dalga ölünce sandık parlar; oyuncu sandıktan anahtarı alır, sağ duvardaki
    // demir parmaklığı açar ve merdivenden Oda 2'ye iner. Sıra RoomExitFlow'da. Ruh yayı da bu sandıktan, yalnız ilk seferde.
    public class RoomExit : MonoBehaviour
    {
        [SerializeField] private GolemSpawner spawner;
        [SerializeField] private DebugHud hud;
        [SerializeField] private float reach = 2.4f;      // bu kadar yakından etkileşir
        [Header("Sandık")]
        [SerializeField] private Transform chest;
        [SerializeField] private Transform lid;           // menteşesi arkada, x ekseninde açılır
        [SerializeField] private Transform key;
        [SerializeField] private Transform bow;           // oyuncuda yay yoksa anahtarla birlikte çıkar
        [SerializeField] private Light chestLight;
        [Header("Kapı")]
        [SerializeField] private Transform gate;          // açılınca eşiğe gömülür
        [SerializeField] private Collider blocker;
        [SerializeField] private float gateDepth = 3.75f;
        [SerializeField] private float leaveX = 17.4f;    // merdivenin dördüncü basamağı: oyuncu buradan sonra Oda 2'dedir
        [SerializeField] private string nextScene = "Oda2";

        private const float LidTime = 0.6f, LidAngle = 105f, KeyRise = 1.1f, KeyFly = 0.4f, GateTime = 1.7f, GateYaw = 38f;
        private const float BowDelay = 0.45f, BowSide = 0.42f;

        private readonly RoomExitFlow flow = new RoomExitFlow();
        private AwakeningCounter kills;
        private PlayerController player;
        private CameraRig rig;
        private Vector3 gateClosed, keyRest, bowRest;
        private bool bowInside;
        private float chestAt, gateAt, lightFull;

        public ExitState State { get { return flow.State; } }
        public bool Blocked { get { return blocker.enabled; } }
        public Vector3 ChestSpot { get { return chest.position; } }
        public Vector3 GateSpot { get { return gateClosed; } }
        public event Action BowTaken;                     // yay oyuncunun eline vardı

        private void Awake()
        {
            kills = new AwakeningCounter(spawner.WaveTotal);
            gateClosed = gate.position;
            keyRest = key.localPosition;
            key.gameObject.SetActive(false);
            bowRest = bow.localPosition;
            bow.gameObject.SetActive(false);
            lightFull = chestLight.intensity;
            chestLight.intensity = 0f;
        }

        private void OnEnable() { spawner.GolemDied += OnKill; }
        private void OnDisable() { spawner.GolemDied -= OnKill; }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            rig = FindAnyObjectByType<CameraRig>();
        }

        private void OnKill()
        {
            if (kills.Add())
                flow.Cleared();
        }

        private void Update()
        {
            if (player == null)
                return;
            string prompt = null;
            bool atChest = Near(chest.position), atGate = Near(gateClosed);
            switch (flow.State)
            {
                case ExitState.Fighting:
                    if (atGate) prompt = "Kapı kilitli";
                    break;
                case ExitState.ChestReady:
                    prompt = atChest ? "E: sandığı aç" : atGate ? "Kapı kilitli, anahtar sandıkta" : "Sandığın kilidi açıldı";
                    if (atChest && player.InteractPressed && flow.TakeKey())
                    {
                        chestAt = Time.time;
                        bowInside = !RunProgress.Current.HasBow;
                        GameSound.Play(Sfx.Sandik, chest.position);
                    }
                    break;
                case ExitState.HasKey:
                    prompt = atGate ? "E: kapıyı aç" : "Anahtar sende";
                    if (atGate && player.InteractPressed && flow.OpenGate())
                    {
                        gateAt = Time.time;
                        GameSound.Play(Sfx.Kapi, gateClosed);
                    }
                    break;
                case ExitState.GateOpen:
                    if (player.transform.position.x > leaveX && flow.Leave())
                        SceneTravel.Go(nextScene, player.Health.Health.Current);
                    break;
            }
            if (hud != null)
                hud.Prompt = prompt;
            // anahtarla kapıya yaklaşınca kamera kapıya döner: yan duvar önden bakışta kenarından görünüyor
            if (rig != null)
                rig.Yaw = flow.State >= ExitState.HasKey && player.transform.position.x > gateClosed.x - 6f
                    && Mathf.Abs(player.transform.position.z - gateClosed.z) < 5f ? GateYaw : 0f;
            ShowChest();
            ShowGate();
        }

        private bool Near(Vector3 spot)
        {
            Vector3 d = player.transform.position - spot;
            d.y = 0f;
            return d.sqrMagnitude <= reach * reach;
        }

        private void ShowChest()
        {
            float want = flow.State == ExitState.ChestReady ? lightFull * (0.8f + 0.2f * Mathf.Sin(Time.time * 3f))
                : flow.State > ExitState.ChestReady ? lightFull * 0.35f : 0f;
            chestLight.intensity = Mathf.MoveTowards(chestLight.intensity, want, lightFull * Time.deltaTime * 2f);
            if (flow.State < ExitState.HasKey)
                return;
            float t = Time.time - chestAt;
            lid.localRotation = Quaternion.Euler(LidAngle * Mathf.SmoothStep(0f, 1f, t / LidTime), 0f, 0f);
            GiveOut(key, bowInside ? keyRest + Vector3.left * BowSide : keyRest, 1.2f, t, 220f);
            if (bowInside && GiveOut(bow, bowRest + Vector3.right * BowSide, 1.25f, t - BowDelay, 55f))
            {
                bowInside = false;
                RunProgress.Current.HasBow = true;
                player.Weapons.TakeBow();
                BowTaken?.Invoke();
            }
        }

        // sandıktan çıkan eşya yükselir, sonra oyuncuya uçar; vardıysa true
        private bool GiveOut(Transform item, Vector3 rest, float height, float t, float spin)
        {
            float rise = Mathf.SmoothStep(0f, 1f, (t - LidTime * 0.5f) / (KeyRise - LidTime * 0.5f)), fly = (t - KeyRise) / KeyFly;
            bool show = t > LidTime * 0.5f && fly < 1f;
            if (item.gameObject.activeSelf != show)
                item.gameObject.SetActive(show);
            if (!show)
                return fly >= 1f;
            Vector3 up = chest.TransformPoint(rest + Vector3.up * (height * rise));
            float f = Mathf.Clamp01(fly);
            item.position = Vector3.Lerp(up, player.transform.position + Vector3.up * 1.1f, f * f);
            item.rotation = Quaternion.Euler(0f, (t - KeyRise) * spin, 0f);   // en yukarıdayken yüzü kameraya dönük
            item.localScale = Vector3.one * (Mathf.Lerp(0.4f, 1f, rise * 2f) * (1f - 0.7f * f * f));
            return false;
        }

        private void ShowGate()
        {
            if (flow.State < ExitState.GateOpen)
                return;
            float t = Time.time - gateAt, k = Mathf.Clamp01((t - 0.25f) / GateTime);
            // önce sarsılır, sonra ağır ağır gömülür
            Vector3 shake = k < 1f ? new Vector3(Mathf.Sin(t * 53f), 0f, Mathf.Cos(t * 47f)) * 0.012f : Vector3.zero;
            gate.position = gateClosed + shake + Vector3.down * (gateDepth * k * k * (3f - 2f * k));
            if (k > 0.75f)
                blocker.enabled = false;
        }
    }
}
