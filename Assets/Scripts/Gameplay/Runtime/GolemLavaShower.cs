using System.Collections.Generic;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Sırayla birden çok noktaya lav topu. B: yere saplanır, sırtından çevresine halka halka saçar.
    // C: gözünden oyuncunun bulunduğu yere ve çevresine atar. Bütün düşme yerleri ilk andan işaretlidir.
    public class GolemLavaShower : GolemAttack
    {
        [SerializeField] private LavaBall ballPrefab;
        [SerializeField] private Transform[] muzzles;
        [SerializeField] private Transform glow;               // atarken namluda büyüyen kor; boş olabilir
        [Header("Çevreye (halka sayısı 0 ise hedefe)")]
        [SerializeField] private float[] ringRadii = new float[0];
        [SerializeField] private int[] ringCounts = new int[0];
        [SerializeField] private float jitter = 0.3f;
        [Header("Hedefe")]
        [SerializeField] private int count = 6;
        [SerializeField] private float spread = 4.5f, gap = 2f;
        [Header("Zamanlar")]
        [SerializeField] private float firstShot = 0.6f, interval = 0.07f, flight = 0.8f, apex = 2.5f, recover = 0.6f;
        [SerializeField] private string clip = "";             // boşsa bekleme klibi, kafa hedefe bakar
        [SerializeField] private float clipLength;

        private readonly List<NVector2> points = new List<NVector2>();
        private readonly List<LavaBall> balls = new List<LavaBall>();
        private readonly System.Random rng = new System.Random();

        public override bool Posing { get { return clip.Length > 0; } }
        public int LastCount { get { return points.Count; } }
        // halkaların iç ve dış kenarı; toplar arasında boşluk vardır
        public override float HitMin { get { return ringRadii.Length > 0 ? Mathf.Max(0f, ringRadii[0] - ballPrefab.Radius) : 0f; } }
        public override float HitMax { get { return ringRadii.Length > 0 ? ringRadii[ringRadii.Length - 1] + ballPrefab.Radius : maxRange; } }

        protected override void OnBegin()
        {
            WalkGrid floor = WalkField.For(0.4f);   // oyuncunun basabildiği her yer
            Vector3 at = transform.position, target = TargetPoint();
            if (ringRadii.Length > 0)
                BurstPattern.Rings(rng, new NVector2(at.x, at.z), ringRadii, ringCounts, jitter, floor.IsOpen, points);
            else
                BurstPattern.Around(rng, new NVector2(target.x, target.z), count, spread, gap, floor.IsOpen, points);
            balls.Clear();
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 to = new Vector3(points[i].X, at.y, points[i].Y);
                balls.Add(LavaBall.Throw(ballPrefab, cast,Muzzle(to), to, firstShot + i * interval, flight, apex, damage));
            }
        }

        // topun gideceği yana en yakın çıkış: sırttaki taşlar arasından
        private Transform Muzzle(Vector3 to)
        {
            Transform best = muzzles[0];
            float bestDot = float.MinValue;
            Vector3 dir = (to - transform.position).normalized;
            foreach (Transform m in muzzles)
            {
                Vector3 d = m.position - transform.position;
                d.y = 0f;
                float dot = Vector3.Dot(d, dir) + Random.value * 0.3f;
                if (dot > bestDot) { bestDot = dot; best = m; }
            }
            return best;
        }

        internal override bool Tick()
        {
            float t = Elapsed, lastShot = firstShot + Mathf.Max(0, points.Count - 1) * interval;
            float end = Mathf.Max(lastShot + recover, clipLength);
            if (Posing)
                golem.Pose(clip, t, 0.15f);
            else if (points.Count > 0)
            {
                // sıradaki topun düşeceği yere bakar
                int i = Mathf.Clamp(Mathf.CeilToInt((t - firstShot) / interval), 0, points.Count - 1);
                Vector3 p = new Vector3(points[i].X, transform.position.y, points[i].Y);
                if (t < lastShot)
                {
                    golem.LookAt(p);
                    golem.TurnTo(p, t < firstShot ? 1f : 0.5f);
                }
            }
            EyeGlow.Show(glow, muzzles[0], t < lastShot ? Mathf.Clamp01(t / firstShot) : 1f - (t - lastShot) / 0.25f);
            return t < end;
        }

        internal override void Cancel()
        {
            foreach (LavaBall b in balls)
                if (b != null) b.CancelIfWaiting();
            EyeGlow.Show(glow, null, 0f);
        }
    }

    // gözde, atıştan önce büyüyen kor parıltısı
    internal static class EyeGlow
    {
        internal static void Show(Transform glow, Transform eye, float k)
        {
            if (glow == null)
                return;
            bool on = eye != null && k > 0.01f;
            if (glow.gameObject.activeSelf != on)
                glow.gameObject.SetActive(on);
            if (!on)
                return;
            glow.position = eye.position;
            glow.localScale = Vector3.one * (0.5f * Mathf.Clamp01(k) * (1f + 0.12f * Mathf.Sin(Time.time * 34f)));
        }
    }
}
