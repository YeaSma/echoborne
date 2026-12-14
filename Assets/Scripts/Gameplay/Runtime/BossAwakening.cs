using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oda 2'nin akışı: boss odaya dağılmış taşlar hâlinde uyur. Son dalganın son mobu da ölünce uyanır.
    public class BossAwakening : MonoBehaviour
    {
        [SerializeField] private GolemSpawner spawner;
        [SerializeField] private Golem boss;                       // sahnede, uykuda başlar

        private AwakeningCounter counter;

        public Golem Boss { get { return boss; } }
        public int DeathsToWake { get { return counter.Required; } }
        public int Deaths { get { return counter.Count; } }

        private void Awake()
        {
            counter = new AwakeningCounter(spawner.WaveTotal);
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
