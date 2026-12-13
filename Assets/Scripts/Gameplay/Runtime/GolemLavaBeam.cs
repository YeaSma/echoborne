using UnityEngine;

namespace Echoborne.Gameplay
{
    // C: gözünden lazer gibi lav döker. Şerit baştan işaretlidir; hüzme dibinden uzağa süpürür, geçtiği yer bir süre yanar.
    public class GolemLavaBeam : GolemAttack
    {
        [SerializeField] private LavaStream streamPrefab;
        [SerializeField] private Transform eye, glow;
        [SerializeField] private float charge = 1f, recover = 0.5f;

        private LavaStream stream;

        public override bool Posing { get { return false; } }
        public LavaStream Stream { get { return stream; } }

        protected override void OnBegin()
        {
            Vector3 d = TargetPoint() - transform.position;
            d.y = 0f;
            Quaternion aim = d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : transform.rotation;
            stream = LavaStream.Pour(streamPrefab, golem, eye, transform.position, aim, charge, damage);
        }

        internal override bool Tick()
        {
            float t = Elapsed, pouring = charge + stream.PourTime;
            if (t < pouring)
            {
                golem.TurnTo(stream.End);
                golem.LookAt(stream.Front);
            }
            EyeGlow.Show(glow, eye, t < pouring ? Mathf.Clamp01(t / charge) : 1f - (t - pouring) / 0.2f);
            return t < pouring + recover;
        }

        internal override void Cancel()
        {
            if (stream != null) stream.Stop();
            EyeGlow.Show(glow, null, 0f);
        }
    }
}
