using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Gözden dökülen lavın yerdeki şeridi. Evreler: işaret → hüzme dipten uzağa yürür → şerit yanar → söner.
    // Üstünde durana aralıkla vurur. Golemden ayrı nesnedir: golem yürüse de şerit yerinde yanar.
    public class LavaStream : MonoBehaviour
    {
        [SerializeField] private Transform mark;
        [SerializeField] private Transform lava;      // z ekseninde 1 m boyunda, şeridin eninde
        [SerializeField] private Transform beam;      // z ekseninde 1 m boyunda
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private Light glow;
        [SerializeField] private float near = 1.8f, far = 12f, halfWidth = 0.9f; // işaretle aynı
        [SerializeField] private float pourTime = 0.7f, burnTime = 1.3f, fadeTime = 0.5f;
        [SerializeField] private float tick = 0.7f;   // aynı kişiye en sık bu kadar arayla vurur

        private Golem owner;
        private Transform eye;
        private float pourAt, damage, nextHit, glowFull, stoppedAt = -1f;

        public float PourTime { get { return pourTime; } }
        public float HalfWidth { get { return halfWidth; } }
        public Vector3 End { get { return transform.position + transform.forward * far; } }
        public Vector3 Front { get { return transform.position + transform.forward * FrontDistance; } }

        private float FrontDistance { get { return Mathf.Lerp(near, far, (Last - pourAt) / pourTime); } }
        private float Last { get { return stoppedAt >= 0f ? stoppedAt : Time.time; } }

        public static LavaStream Pour(LavaStream prefab, Golem owner, Transform eye, Vector3 at, Quaternion aim, float charge, float damage)
        {
            LavaStream s = Instantiate(prefab, at, aim);
            s.owner = owner;
            s.eye = eye;
            s.damage = damage;
            s.pourAt = Time.time + charge;
            s.glowFull = s.glow.intensity;
            s.glow.intensity = 0f;
            s.lava.gameObject.SetActive(false);
            s.beam.gameObject.SetActive(false);
            s.mark.gameObject.SetActive(true);
            return s;
        }

        // atan öldü: hüzme kesilir, dökülmüş kadarı söner
        public void Stop()
        {
            if (stoppedAt < 0f)
                stoppedAt = Time.time;
            if (Time.time < pourAt)
                Destroy(gameObject);
        }

        private void Update()
        {
            float t = Time.time - pourAt;
            if (t < 0f)
                return;
            bool pouring = t < pourTime && stoppedAt < 0f && eye != null;
            Vector3 front = Front;
            if (beam.gameObject.activeSelf != pouring)
            {
                beam.gameObject.SetActive(pouring);
                if (pouring) splash.Play(); else splash.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (pouring)
            {
                GolemLavaThrow.Stretch(beam, eye.position, front, 0.34f);
                splash.transform.position = front;
            }
            float end = stoppedAt >= 0f ? stoppedAt - pourAt : pourTime + burnTime;
            float fade = Mathf.Clamp01((t - end) / fadeTime);
            if (mark.gameObject.activeSelf && (t >= pourTime || stoppedAt >= 0f))
                mark.gameObject.SetActive(false);
            lava.gameObject.SetActive(true);
            lava.localPosition = new Vector3(0f, 0.02f, near);
            lava.localScale = new Vector3(1f - fade, 1f, FrontDistance - near);
            glow.transform.position = Vector3.Lerp(transform.position + transform.forward * near, front, pouring ? 1f : 0.6f) + Vector3.up * 0.8f;
            glow.intensity = glowFull * (1f - fade);

            if (t < end && Time.time >= nextHit)
            {
                NVector2 at = new NVector2(transform.position.x, transform.position.z), f = new NVector2(transform.forward.x, transform.forward.z);
                float reach = FrontDistance;
                if (AreaDamage.Apply(owner, damage, p => AttackAreas.Strip(at, f, near, reach, halfWidth, p)) > 0)
                    nextHit = Time.time + tick;
            }
            if (fade >= 1f && !splash.IsAlive(true))
                Destroy(gameObject);
        }
    }
}
