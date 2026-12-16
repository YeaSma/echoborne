using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace Echoborne.Gameplay
{
    // Ölen golemin kor parçaları (Hades döngüsü: dene, öl, para kazan, geliştir). Kendini kurar, sahnelerde nesnesi yoktur.
    // Yalnız klavye-fare oyuncusunun sahnesinde düşer; bot, eğitim ve batch koşuda hiçbir şey düşmez.
    public static class EmberDrops
    {
        public const string PrefabName = "KorParcasi";   // Resources altında (ShopBuilder kurar)

        public static bool ForceInBatch { get; set; }     // test ve kare çekimi için
        public static event Action<int> Collected;        // toplanan kor; HUD sayacı parlar

        private static readonly HashSet<Damageable> dropped = new HashSet<Damageable>();
        private static GameObject prefab;

        public static bool Allowed { get { return !Application.isBatchMode || ForceInBatch; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            Damageable.AnyDamaged -= OnDamaged;
            Damageable.AnyDamaged += OnDamaged;
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        private static void OnScene(Scene scene, LoadSceneMode mode) { dropped.RemoveWhere(d => d == null); }

        // öldüren vuruş: golem bir kez düşürür
        private static void OnDamaged(Damageable who, float amount, Vector3 from)
        {
            if (who == null || !who.IsDead || who.Team != Team.Enemy || !Allowed || who.GetComponent<Golem>() == null)
                return;
            PlayerController player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            if (player == null || !player.RestartsRun || !dropped.Add(who))
                return;
            Drop(who.transform.position, EmberRules.DropFor(who.Health.Max));
        }

        // yere saçar; taşlar sekip durur, oyuncu yaklaşınca ona akar
        public static void Drop(Vector3 at, int total)
        {
            if (prefab == null)
                prefab = Resources.Load<GameObject>(PrefabName);
            int[] pieces = EmberRules.Split(total);
            for (int i = 0; i < pieces.Length; i++)
            {
                float angle = (i + Random.value * 0.6f) / pieces.Length * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GameObject go = prefab != null ? UnityEngine.Object.Instantiate(prefab) : new GameObject(PrefabName);
                go.name = "Kor " + pieces[i];
                go.transform.position = at + dir * 0.3f + Vector3.up * 0.9f;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                EmberPiece piece = go.AddComponent<EmberPiece>();
                piece.Launch(pieces[i], at.y, dir * Random.Range(1.4f, 2.8f + Mathf.Min(1.5f, total * 0.03f)) + Vector3.up * Random.Range(3.6f, 5.2f));
            }
        }

        internal static void Collect(int value, Vector3 at)
        {
            RunProgress.Current.AddEmbers(value);
            GameSound.Play(Sfx.Isabet, at, 2.1f + Random.Range(-0.08f, 0.12f));
            Collected?.Invoke(value);
        }
    }
}
