using System.Collections.Generic;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Yerdeki tek kor taşı: saçılır, sekip durur, parlar; klavye-fare oyuncusu 3 m'ye gelince ona çekilir.
    public class EmberPiece : MonoBehaviour
    {
        private const float Gravity = -16f, Rest = 0.45f;   // yere değdikten sonra bu kadar bekler, sonra mıknatıs açılır

        private static readonly List<EmberPiece> all = new List<EmberPiece>();
        public static IReadOnlyList<EmberPiece> All { get { return all; } }

        private Vector3 velocity;
        private float floor, landedAt = -1f, pulledAt = -1f, seed;
        private PlayerController player;
        private Vector3 baseScale;
        private Transform stone, glow;   // prefabın parçaları: takla atan taş, yerdeki ışık

        public int Value { get; private set; }
        public bool Pulled { get { return pulledAt >= 0f; } }

        public void Launch(int value, float floorY, Vector3 v)
        {
            Value = value;
            floor = floorY;
            velocity = v;
            seed = UnityEngine.Random.value * 10f;
            baseScale = Vector3.one * Mathf.Min(1.7f, 0.85f + 0.12f * value);
            transform.localScale = baseScale;
            stone = transform.Find("Tas");
            glow = transform.Find("Isik");
        }

        private void OnEnable() { all.Add(this); }
        private void OnDisable() { all.Remove(this); }

        private void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            if (dt <= 0f)
                return;
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();

            if (landedAt < 0f)
            {
                Fly(dt, now);
                return;
            }

            Vector3 chest = player != null ? player.transform.position + Vector3.up * 0.9f : transform.position;
            bool canPull = player != null && player.RestartsRun && !player.Health.IsDead && now - landedAt >= Rest;
            if (!Pulled && canPull && EmberRules.Pulls(Flat(chest - transform.position)))
                pulledAt = now;

            if (Pulled && canPull)
            {
                Vector3 to = chest - transform.position;
                float step = EmberRules.PullSpeed(now - pulledAt) * dt;
                if (to.magnitude <= Mathf.Max(EmberRules.Reach, step))
                {
                    EmberDrops.Collect(Value, transform.position);
                    Destroy(gameObject);
                    return;
                }
                transform.position += to.normalized * step;
                transform.localScale = baseScale * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((now - pulledAt) * 2f));
                if (glow != null)
                    glow.gameObject.SetActive(false);
            }
            else
            {
                pulledAt = -1f;
                // yerde hafifçe solur ve döner: kor gibi
                Vector3 p = transform.position;
                p.y = floor + 0.02f + Mathf.Max(0f, Mathf.Sin(now * 2.4f + seed)) * 0.05f;
                transform.position = p;
                transform.localScale = baseScale * (1f + Mathf.Sin(now * 5.1f + seed) * 0.06f);
                if (glow != null)
                {
                    glow.gameObject.SetActive(true);
                    glow.position = new Vector3(transform.position.x, floor + 0.02f, transform.position.z);
                    glow.localScale = Vector3.one * (1.1f + Mathf.Sin(now * 3.3f + seed) * 0.15f);
                }
            }
            transform.Rotate(0f, 70f * dt, 0f, Space.World);
        }

        private void Fly(float dt, float now)
        {
            velocity.y += Gravity * dt;
            Vector3 p = transform.position + velocity * dt;
            if (p.y <= floor && velocity.y < 0f)
            {
                p.y = floor;
                if (velocity.y < -2.5f)
                {
                    velocity = new Vector3(velocity.x * 0.45f, -velocity.y * 0.3f, velocity.z * 0.45f);   // bir kez seker
                }
                else
                {
                    velocity = Vector3.zero;
                    landedAt = now;
                }
            }
            transform.position = p;
            if (stone != null)
                stone.Rotate(new Vector3(260f, 190f, 0f) * dt, Space.Self);
            if (glow != null)
            {
                // ışık yerde kalır, taş yaklaştıkça belirir
                glow.position = new Vector3(p.x, floor + 0.02f, p.z);
                glow.localScale = Vector3.one * 1.1f * (1f - Mathf.Clamp01((p.y - floor) / 1.6f));
            }
        }

        private static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
    }
}
