using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oda 2'nin akışı: boss odaya dağılmış taşlar hâlinde uyur. Belli sayıda mob ölünce uyanır.
    // Doğurucu da yalnız o kadar mob çıkarır; boss dirildiğinde odada başka mob kalmaz.
    public class BossAwakening : MonoBehaviour
    {
        [SerializeField] private GolemSpawner spawner;
        [SerializeField] private Golem boss;                       // sahnede, uykuda başlar
        [SerializeField, Min(1)] private int deathsToWake = 12;    // beşle başlandı, oynayınca kolay geldi (Emre, 2026-12-14)

        private AwakeningCounter counter;

        public Golem Boss { get { return boss; } }
        public int DeathsToWake { get { return deathsToWake; } }
        public int Deaths { get { return counter.Count; } }

        private void Awake()
        {
            counter = new AwakeningCounter(deathsToWake);
            spawner.SpawnLimit = deathsToWake;
        }

        private void OnEnable() { spawner.GolemDied += OnMobDied; }
        private void OnDisable() { spawner.GolemDied -= OnMobDied; }

        private void OnMobDied()
        {
            if (counter.Add() && boss != null)
                boss.Wake();
        }
    }
}
