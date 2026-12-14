using System.Collections.Generic;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Gözden dökülen ve hedefi kovalayan lav. Evreler: işaret hedefin ayağında gezer → kilitlenir → lav oraya düşer,
    // hedefin peşinden yürür, geçtiği yer bir süre yanar → söner. Kovalama hızı yürüyüşten az fazla, atılmadan azdır:
    // yürüyen yakalanır, atılan kurtulur. Golemden ayrı nesnedir; hedefi her karede saldırı verir (Aim).
    public class LavaStream : MonoBehaviour
    {
        [SerializeField] private Transform mark;      // lavın düştüğü yer; yarıçapı radius
        [SerializeField] private GameObject puddle;   // yanan izin tek lekesi, kopyaları dizilir
        [SerializeField] private Transform beam;      // z ekseninde 1 m boyunda
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private Light glow;
        [SerializeField] private float radius = 1f;             // hasar alanı; işaretle aynı
        [SerializeField] private float near = 1.8f, far = 13f;  // golemden uzaklığı bu aralıkta kalır
        [SerializeField] private float aimSpeed = 14f;          // işaretin, lav düşmeden önceki hızı
        [SerializeField] private float lockTime = 0.35f;        // düşmeden bu kadar önce işaret durur
        [SerializeField] private float chaseSpeed = 7f;         // oyuncu 6 yürür, 20 atılır
        [SerializeField] private float pourTime = 2.4f, burnTime = 1.3f, fadeTime = 0.5f;
        [SerializeField] private float tick = 0.7f;             // aynı kişiye en sık bu kadar arayla vurur
        [SerializeField] private float spacing = 0.5f;          // iz lekelerinin arası

        private struct Burn { public NVector2 At; public float Time; public Transform Puddle; }

        private readonly List<Burn> trail = new List<Burn>();
        private AttackCast cast;                                // kimin hangi yuvası; yanan yer kalmayınca bırakılır
        private bool released;
        private Transform eye;
        private NVector2 origin, front;
        private WalkGrid floor;
        private float pourAt, damage, nextHit, glowFull, stoppedAt = -1f;
        private int dropped;

        public float PourTime { get { return pourTime; } }
        public float Radius { get { return radius; } }
        public float HitMin { get { return near - radius; } }
        public float HitMax { get { return far + radius; } }
        public float ChaseSpeed { get { return chaseSpeed; } }
        public Vector3 Aim { get; set; }              // kovaladığı nokta
        public Vector3 Front { get { return new Vector3(front.X, transform.position.y, front.Y); } } // lavın düştüğü yer
        private bool Pouring { get { return Time.time >= pourAt && Time.time < pourAt + pourTime && stoppedAt < 0f && eye != null; } }

        public static LavaStream Pour(LavaStream prefab, AttackCast cast, Transform eye, Vector3 aim, float charge, float damage)
        {
            LavaStream s = Instantiate(prefab, cast.By.transform.position, Quaternion.identity);
            s.cast = cast;
            cast.Hold();
            s.eye = eye;
            s.damage = damage;
            s.pourAt = Time.time + charge;
            s.glowFull = s.glow.intensity;
            s.glow.intensity = 0f;
            s.floor = WalkField.For(0.4f);
            s.origin = new NVector2(s.transform.position.x, s.transform.position.z);
            s.Aim = aim;
            s.Chase(1000f);
            s.mark.gameObject.SetActive(true);
            GameSound.Play(Sfx.LavSarj, s.transform.position, 1f / charge);
            return s;
        }

        // atan öldü: hüzme kesilir, dökülmüş kadarı söner
        public void Stop()
        {
            if (stoppedAt < 0f)
                stoppedAt = Time.time;
            mark.gameObject.SetActive(false);
            if (Time.time < pourAt)
                Destroy(gameObject);
        }

        private void Chase(float step)
        {
            front = ChasePath.Step(front, new NVector2(Aim.x, Aim.z), origin, near, far, step);
            mark.position = Front + Vector3.up * 0.04f;
        }

        private void Update()
        {
            float now = Time.time;
            if (now < pourAt)
            {
                if (now < pourAt - lockTime)
                    Chase(aimSpeed * Time.deltaTime);
                return;
            }
            bool pouring = Pouring;
            GameSound.Loop(this, Sfx.LavHuzme, pouring, Front);
            if (beam.gameObject.activeSelf != pouring)
            {
                beam.gameObject.SetActive(pouring);
                if (pouring) splash.Play(); else splash.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (pouring)
            {
                Chase(chaseSpeed * Time.deltaTime);
                GolemLavaThrow.Stretch(beam, eye.position, Front, 0.34f);
                splash.transform.position = Front;
                glow.transform.position = Front + Vector3.up * 0.8f;
                LeaveTrail(now);
            }
            else if (mark.gameObject.activeSelf)
                mark.gameObject.SetActive(false);
            glow.intensity = Mathf.MoveTowards(glow.intensity, pouring ? glowFull : 0f, glowFull * Time.deltaTime / (pouring ? 0.1f : burnTime));

            if (now >= nextHit && AreaDamage.Apply(cast, damage, p => Burns(p, now)) > 0)
                nextHit = now + tick;
            if (!pouring && (trail.Count == 0 || now - trail[trail.Count - 1].Time >= burnTime))
                Release();   // artık yakamaz, yalnız sönüyor
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                float age = now - trail[i].Time;
                trail[i].Puddle.localScale = Vector3.one * (Mathf.Clamp01(0.5f + age * 6f) * Mathf.Clamp01(1f - (age - burnTime) / fadeTime));
                if (age < burnTime + fadeTime)
                    continue;
                Destroy(trail[i].Puddle.gameObject);
                trail.RemoveAt(i);
            }
            if (!pouring && trail.Count == 0 && !splash.IsAlive(true))
                Destroy(gameObject);
        }

        private void Release()
        {
            if (released || cast == null)
                return;
            released = true;
            cast.Release();
        }

        private void OnDestroy()
        {
            GameSound.Loop(this, Sfx.LavHuzme, false, Vector3.zero);
            Release();
        }

        private bool Burns(NVector2 p, float now)
        {
            foreach (Burn b in trail)
                if (now - b.Time < burnTime && NVector2.DistanceSquared(b.At, p) <= radius * radius)
                    return true;
            return false;
        }

        private void LeaveTrail(float now)
        {
            // lav aynı yerde duruyorsa oradaki leke sönmez
            if (trail.Count > 0 && NVector2.Distance(trail[trail.Count - 1].At, front) < spacing)
            {
                Burn last = trail[trail.Count - 1];
                last.Time = Mathf.Max(last.Time, now - 0.2f);
                trail[trail.Count - 1] = last;
                return;
            }
            if (!floor.IsOpen(front))
                return;   // kayanın içine ya da lava leke bırakmaz
            GameObject g = Instantiate(puddle, transform);
            // üst üste binen lekeler titreşmesin
            g.transform.SetPositionAndRotation(Front + Vector3.up * (0.02f + dropped++ % 12 * 0.0015f), Quaternion.Euler(0f, Random.value * 360f, 0f));
            g.SetActive(true);
            trail.Add(new Burn { At = front, Time = now, Puddle = g.transform });
        }
    }
}
