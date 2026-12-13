using System.Collections.Generic;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;
using NVector3 = System.Numerics.Vector3;

namespace Echoborne.Gameplay
{
    // Golemleri arenada rastgele, her seferinde değişen noktalarda doğurur. Kural tabanlıdır
    // (yapay zekâ değil): nokta seçimi SpawnPicker'da, zamanlama SpawnSchedule'da.
    public class GolemSpawner : MonoBehaviour
    {
        [SerializeField] private Golem prefab;
        [SerializeField] private SpawnRules rules = SpawnRules.Default;
        [SerializeField] private Vector3[] obstacles = new Vector3[0]; // (x, z, yarıçap): büyük dekor
        [SerializeField] private int maxAlive = 3;
        [SerializeField] private float interval = 5f;
        [SerializeField] private float firstDelay = 3f;
        [SerializeField] private int seed = 0;            // 0 = her oyunda farklı
        [SerializeField] private bool autoRun = true;

        private readonly List<Golem> alive = new List<Golem>();
        private readonly List<NVector2> occupied = new List<NVector2>();
        private NVector3[] obstacleList;
        private System.Random rng;
        private SpawnSchedule schedule;
        private Transform player;

        public bool AutoRun { get { return autoRun; } set { autoRun = value; } }
        public IReadOnlyList<Golem> Alive { get { return alive; } }
        public int TotalSpawned { get; private set; }
        public int SpawnLimit { get; set; }          // kendiliğinden en çok bu kadar golem doğar; 0 = sınırsız
        public bool Hold { get; set; }               // true iken kendiliğinden doğurmaz (oyuncu odaya girene kadar)
        public event System.Action GolemDied;

        private void Awake()
        {
            rng = seed != 0 ? new System.Random(seed) : new System.Random();
            obstacleList = new NVector3[obstacles.Length];
            for (int i = 0; i < obstacles.Length; i++)
                obstacleList[i] = new NVector3(obstacles[i].x, obstacles[i].y, obstacles[i].z);
        }

        private void Start()
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null)
                player = pc.transform;
        }

        private void Update()
        {
            alive.RemoveAll(g => g == null || g.Health.IsDead);
            if (Hold || !autoRun || prefab == null || (SpawnLimit > 0 && TotalSpawned >= SpawnLimit))
                return;
            if (schedule == null) // ilk doğuş gecikmesi doğurucu serbest kalınca başlar
                schedule = new SpawnSchedule(maxAlive, interval, firstDelay, Time.time);
            if (schedule.Tick(Time.time, alive.Count))
                SpawnNow();
        }

        // kurallara uyan rastgele bir noktada hemen doğurur; yer yoksa null
        public Golem SpawnNow()
        {
            Vector3 p = player != null ? player.position : Vector3.zero;
            occupied.Clear();
            foreach (Golem g in alive)
                if (g != null)
                    occupied.Add(new NVector2(g.transform.position.x, g.transform.position.z));
            NVector2 point;
            if (!SpawnPicker.TryPick(rng, rules, new NVector2(p.x, p.z), obstacleList, occupied, out point))
                return null;
            return SpawnAt(new Vector3(point.X, 0f, point.Y));
        }

        public Golem SpawnAt(Vector3 position)
        {
            Vector3 look = player != null ? player.position - position : Vector3.back;
            look.y = 0f;
            Quaternion rot = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;
            Golem g = Instantiate(prefab, position, rot);
            g.name = "Golem " + (++TotalSpawned);
            alive.Add(g);
            g.Health.Died += () => GolemDied?.Invoke();
            return g;
        }
    }
}
