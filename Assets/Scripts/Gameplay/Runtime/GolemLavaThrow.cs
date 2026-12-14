using UnityEngine;

namespace Echoborne.Gameplay
{
    // C: elini gözünün önüne götürür, avcuna gözünden lav dolar, sonra dolan topu oyuncuya fırlatır.
    // Hedef, kol gerilirken kilitlenir ve o andan düşene kadar işaretlidir.
    public class GolemLavaThrow : GolemAttack
    {
        [SerializeField] private LavaBall ballPrefab;
        [SerializeField] private Transform palm, eye;
        [SerializeField] private Transform palmBall;           // avuçta büyüyen lav
        [SerializeField] private Transform pour;               // gözden avuca akan lav (z ekseninde 1 m boyunda)
        [SerializeField] private float palmSize = 0.9f;
        [SerializeField] private string clip = "Firlat";
        [SerializeField] private float clipStart = 0.95f, clipFill = 1.45f, clipFull = 3.03f, clipRelease = 4.06f, clipEnd = 5.3f;
        [SerializeField] private float reach = 0.35f, fill = 1.1f, wind = 0.65f, recover = 0.8f;
        [SerializeField] private float flight = 0.6f, apex = 1.6f;

        private LavaBall ball;

        protected override void OnBegin() { ball = null; }

        internal override bool Tick()
        {
            float t = Elapsed, filling = reach, full = reach + fill, release = full + wind;
            float clipTime = t < filling ? Along(t, 0f, filling, clipStart, clipFill)
                : t < full ? Along(t, filling, full, clipFill, clipFull)
                : t < release ? Along(t, full, release, clipFull, clipRelease)
                : Along(t, release, release + recover, clipRelease, clipEnd);
            golem.Pose(clip, clipTime, 0.25f);
            if (t < full)
                golem.TurnTo(TargetPoint());
            else if (ball == null && t < release)
                ball = LavaBall.Throw(ballPrefab, golem, palm, TargetPoint(), release - t, flight, apex, damage);

            float size = Mathf.Clamp01((t - filling) / fill);
            bool held = t >= filling && t < release;
            Set(palmBall, held);
            if (held)
            {
                palmBall.position = palm.position;
                palmBall.localScale = Vector3.one * (palmSize * Mathf.Sqrt(size) * (1f + 0.05f * Mathf.Sin(Time.time * 21f)));
                palmBall.Rotate(Vector3.up, 160f * Time.deltaTime, Space.World);
            }
            bool pouring = t >= filling && t < full;
            Set(pour, pouring);
            if (pouring)
                Stretch(pour, eye.position, palm.position, 0.16f);
            return t < release + recover;
        }

        internal override void Cancel()
        {
            if (ball != null) ball.CancelIfWaiting();
            Set(palmBall, false);
            Set(pour, false);
        }

        private static void Set(Transform t, bool on)
        {
            if (t.gameObject.activeSelf != on)
                t.gameObject.SetActive(on);
        }

        // z ekseninde 1 m boyundaki parçayı iki nokta arasına gerer
        internal static void Stretch(Transform t, Vector3 a, Vector3 b, float width)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-6f)
                return;
            t.SetPositionAndRotation(a, Quaternion.LookRotation(d));
            float w = width * (1f + 0.12f * Mathf.Sin(Time.time * 41f));
            t.localScale = new Vector3(w, w, d.magnitude);
        }
    }
}
