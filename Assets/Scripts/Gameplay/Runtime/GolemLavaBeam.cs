using UnityEngine;

namespace Echoborne.Gameplay
{
    // C: gözünden lazer gibi lav döker, lav oyuncuyu kovalar. Emre, 2026-12-14: "karakter sağa sola kaçsa da lav onu
    // takip etsin, hatta ai yürüyüş yoluna atmayı öğrenebilir": beyin Golem.Lead ile nişanı oyuncunun önüne kaydırır.
    public class GolemLavaBeam : GolemAttack
    {
        [SerializeField] private LavaStream streamPrefab;
        [SerializeField] private Transform eye, glow;
        [SerializeField] private float charge = 1f, recover = 0.5f;
        [SerializeField] private float leadDistance = 2.5f;   // Lead tam verilince nişanın oyuncudan uzaklığı

        private LavaStream stream;

        public override bool Posing { get { return false; } }
        public LavaStream Stream { get { return stream; } }
        public override float HitMin { get { return streamPrefab.HitMin; } }
        public override float HitMax { get { return streamPrefab.HitMax; } }

        private Vector3 AimPoint { get { return TargetPoint() + golem.LeadCommand * leadDistance; } }

        protected override void OnBegin()
        {
            stream = LavaStream.Pour(streamPrefab, cast,eye, AimPoint, charge, damage);
        }

        internal override bool Tick()
        {
            float t = Elapsed, pouring = charge + stream.PourTime;
            if (t < pouring)
            {
                stream.Aim = AimPoint;
                golem.TurnTo(stream.Front);
                golem.LookAt(stream.Front);
            }
            EyeGlow.Show(glow, eye, t < pouring ? Mathf.Clamp01(t / charge) : 1f - (t - pouring) / 0.2f);
            if (t < pouring + recover)
                return true;
            golem.Lead(Vector3.zero);   // eski kaydırma sonraki atışa kalmasın
            return false;
        }

        internal override void Cancel()
        {
            if (stream != null) stream.Stop();
            EyeGlow.Show(glow, null, 0f);
        }
    }
}
