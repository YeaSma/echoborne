using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Kolunu önünde savurma (B). Alan, önündeki daire dilimi.
    public class GolemSweep : GolemAttack
    {
        [SerializeField] private string clip = "Savur";
        [SerializeField] private float radius = 3.3f;
        [SerializeField] private float halfAngle = 80f;
        [SerializeField] private float windup = 0.6f, swing = 0.22f, recover = 0.7f;
        [SerializeField] private float clipBack = 0.36f, clipFront = 0.57f, clipAcross = 0.7f, clipEnd = 1.3f; // kol geride, önde, öbür yanda
        [SerializeField] private Transform mark;

        private bool struck, sounded;

        public override float HitMax { get { return radius; } }

        protected override void OnBegin()
        {
            struck = sounded = false;
            mark.gameObject.SetActive(true);
        }

        internal override bool Tick()
        {
            float t = Elapsed, done = windup + swing;
            float clipTime = t < windup ? clipBack * Mathf.SmoothStep(0f, 1f, t / windup)
                : t < done ? Along(t, windup, done, clipBack, clipAcross)
                : Along(t, done, done + recover, clipAcross, clipEnd);
            golem.Pose(clip, clipTime);
            if (!sounded && t >= windup - 0.15f)
            {
                sounded = true;
                GameSound.Play(Sfx.GolemSavur, transform.position);
            }
            if (!struck && clipTime >= clipFront)
            {
                struck = true;
                Vector3 at = transform.position, f = transform.forward;
                AreaDamage.Apply(cast, damage, p => AttackAreas.Sector(new NVector2(at.x, at.z), new NVector2(f.x, f.z), radius, halfAngle, p));
            }
            if (t > done && mark.gameObject.activeSelf)
                mark.gameObject.SetActive(false);
            return t < done + recover;
        }

        internal override void Cancel() { mark.gameObject.SetActive(false); }
    }
}
