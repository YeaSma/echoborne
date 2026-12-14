using System;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Sol duvardaki merdiven. Oyuncu odaya inince yolu tavandan düşen kayalar kapatır ve moblar doğmaya başlar;
    // boss ölünce kayalar yarığa çöker, yukarıdan gün ışığı gelir. Merdivenin başına çıkan oyuncu zindandan ayrılır.
    public class StairGate : MonoBehaviour
    {
        [SerializeField] private Transform[] rocks;      // sahnede kapalı yerlerinde dururlar
        [SerializeField] private Collider blocker;
        [SerializeField] private Light exitLight;        // yalnız yol açılınca yanar
        [SerializeField] private GolemSpawner spawner;
        [SerializeField] private Golem boss;
        [SerializeField] private DebugHud hud;
        [SerializeField] private Vector3 entry;          // odanın girişi: yol kapandıktan sonra ölen oyuncu burada doğar
        [SerializeField] private float roomX = -12.4f;   // oyuncu bunun sağındaysa odaya girmiştir
        [SerializeField] private float topX = -22f;      // merdivenin başı
        [SerializeField] private float openDelay = 1.5f; // boss'un dağılışı görülsün

        private const float DropHeight = 9f, FallTime = 0.75f, Shake = 0.5f, SinkTime = 1.3f, Stagger = 0.07f;

        private readonly RoomPassage passage = new RoomPassage();
        private Vector3[] closedAt;
        private PlayerController player;
        private float changedAt;
        private bool bossDead, collapsing;
        private float exitIntensity;

        public PassageState State { get { return passage.State; } }
        public bool Blocked { get { return blocker.enabled; } }
        public event Action PlayerLeft;                  // sonraki bölüm (demirci mekânı) buraya bağlanır

        private void Awake()
        {
            closedAt = new Vector3[rocks.Length];
            for (int i = 0; i < rocks.Length; i++)
            {
                closedAt[i] = rocks[i].position;
                rocks[i].gameObject.SetActive(false);
            }
            blocker.enabled = false;
            spawner.Hold = true;
            exitIntensity = exitLight.intensity;
            exitLight.intensity = 0f;
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            boss.Health.Died += () => bossDead = true;
        }

        private void Update()
        {
            if (player == null)
                return;
            float x = player.transform.position.x;
            if (passage.Tick(x > roomX, bossDead, x < topX))
            {
                changedAt = Time.time;
                if (State == PassageState.Closed)
                {
                    blocker.enabled = true;
                    GameSound.Play(Sfx.Kaya, blocker.transform.position);
                    player.SetSpawn(entry, player.transform.rotation);
                    spawner.Hold = false;
                }
                else if (State == PassageState.Left)
                {
                    if (hud != null) hud.Message = "Zindandan çıktın";
                    PlayerLeft?.Invoke();
                }
            }
            if (State == PassageState.Closed)
                Drop(Time.time - changedAt);
            else if (State == PassageState.Open)
                Collapse(Time.time - changedAt - openDelay);
        }

        private void Drop(float t)
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                float k = Mathf.Clamp01((t - i * Stagger) / FallTime);
                if (k > 0f && !rocks[i].gameObject.activeSelf)
                    rocks[i].gameObject.SetActive(true);
                rocks[i].position = closedAt[i] + Vector3.up * (DropHeight * (1f - k * k));
            }
        }

        private void Collapse(float t)
        {
            if (t < 0f)
                return;
            if (!collapsing)
            {
                collapsing = true;
                GameSound.Play(Sfx.Kaya, blocker.transform.position, 0.85f);
            }
            bool done = true;
            for (int i = 0; i < rocks.Length; i++)
            {
                float k = Mathf.Clamp01((t - Shake - i * Stagger) / SinkTime);
                done &= k >= 1f;
                Vector3 jitter = k < 1f ? new Vector3(Mathf.Sin(t * 47f + i), 0f, Mathf.Cos(t * 41f + i * 2f)) * 0.04f : Vector3.zero;
                rocks[i].position = closedAt[i] + jitter + Vector3.down * (6f * k * k);
                if (k >= 1f)
                    rocks[i].gameObject.SetActive(false);
            }
            exitLight.intensity = exitIntensity * Mathf.SmoothStep(0f, 1f, t / 2.5f);
            if (done)
                blocker.enabled = false;
        }
    }
}
