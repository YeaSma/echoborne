using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Bir noktaya fırlatılan lav topu. Düşeceği yerin işareti ilk andan görünür; top namludan `delay` sonra çıkar,
    // yayla uçar, düşünce işaretin içindekilere vurur. Çıkmadan önce atan ölürse iptal olur, havadaysa yine düşer.
    public class LavaBall : MonoBehaviour
    {
        [SerializeField] private Transform ball;
        [SerializeField] private Transform mark;
        [SerializeField] private ParticleSystem trail;
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private Transform splat;        // düştüğü yerde bir an yanan lav
        [SerializeField] private Light glow;             // boş olabilir
        [SerializeField] private float radius = 1.2f;    // hasar alanı; işaretle aynı
        [SerializeField] private float spin = 300f;
        [SerializeField] private float lingerTime = 1.1f;

        private AttackCast cast;                         // kim, hangi yuvadan attı; düşene kadar açık tutar
        private Transform muzzle;
        private Vector3 from, to, axis;
        private float launchAt, flight, apex, damage, landedAt = -1f, glowFull;
        private bool flying;

        public float Radius { get { return radius; } }
        public bool Landed { get { return landedAt >= 0f; } }

        public AttackCast Cast { get { return cast; } }

        public static LavaBall Throw(LavaBall prefab, AttackCast cast, Transform muzzle, Vector3 target, float delay, float flight, float apex, float damage)
        {
            LavaBall b = Instantiate(prefab, target, Quaternion.identity);
            b.cast = cast;
            cast.Hold();
            b.muzzle = muzzle;
            b.to = target;
            b.launchAt = Time.time + delay;
            b.flight = flight;
            b.apex = apex;
            b.damage = damage;
            b.axis = Random.onUnitSphere;
            b.glowFull = b.glow != null ? b.glow.intensity : 0f;
            if (b.glow != null) b.glow.intensity = 0f;
            b.mark.position = target + Vector3.up * (0.03f + Random.value * 0.004f); // üst üste binen işaretler titreşmesin
            b.mark.gameObject.SetActive(true);
            b.ball.gameObject.SetActive(false);
            return b;
        }

        // atan öldü: havada değilse vazgeç
        public void CancelIfWaiting()
        {
            if (!flying && !Landed)
                Destroy(gameObject);
        }

        private void Update()
        {
            if (Landed)
            {
                float k = Mathf.Clamp01((Time.time - landedAt) / lingerTime);
                float spread = Mathf.Clamp01(k * 9f), shrink = Mathf.SmoothStep(1f, 0f, (k - 0.35f) / 0.65f);
                splat.localScale = new Vector3(1f, 1f, 1f) * (Mathf.Lerp(0.35f, 1f, spread) * shrink);
                if (glow != null) glow.intensity = glowFull * 1.6f * (1f - k) * (1f - k);
                if (k >= 1f) Destroy(gameObject);
                return;
            }
            float t = Time.time - launchAt;
            if (t < 0f)
                return;
            if (!flying)
            {
                flying = true;
                from = muzzle != null ? muzzle.position : to + Vector3.up * 2f;
                ball.gameObject.SetActive(true);
                ball.position = from;
                GameSound.Play(Sfx.LavFirlat, from);
                trail.Clear();
                trail.Play();
            }
            float u = t / flight;
            System.Numerics.Vector3 p = LobPath.At(new System.Numerics.Vector3(from.x, from.y, from.z), new System.Numerics.Vector3(to.x, to.y + 0.15f, to.z), apex, u);
            ball.position = new Vector3(p.X, p.Y, p.Z);
            ball.Rotate(axis, spin * Time.deltaTime, Space.World);
            if (glow != null)
            {
                glow.intensity = glowFull;
                glow.transform.position = ball.position + Vector3.up * 0.4f;
            }
            if (u >= 1f)
                Land();
        }

        private void Land()
        {
            landedAt = Time.time;
            GameSound.Play(Sfx.LavDus, to);
            mark.gameObject.SetActive(false);
            ball.GetComponent<Renderer>().enabled = false;
            trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            splash.Play();
            splat.localRotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
            splat.gameObject.SetActive(true);
            NVector2 c = new NVector2(to.x, to.z);
            AreaDamage.Apply(cast, damage, p => NVector2.DistanceSquared(c, p) <= radius * radius);
            cast.Release();
        }

        // düşmeden iptal olan da kaydı bırakır
        private void OnDestroy()
        {
            if (!Landed && cast != null)
                cast.Release();
        }
    }
}
