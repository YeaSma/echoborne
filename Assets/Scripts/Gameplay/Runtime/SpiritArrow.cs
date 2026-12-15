using System.Collections.Generic;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Yaydan çıkan ruh oku: yatay uçar, ilk düşmana saplanır (delici olan hepsinden geçer), duvarda ve büyük dekorda söner.
    // Hızlı gittiği için çarpışma, karede aldığı yol boyunca aranır. Alçak dekorun ve görünmez sınırların (ArrowPass) üstünden geçer.
    public class SpiritArrow : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private ParticleSystem burst;
        [SerializeField] private Light glow;
        [SerializeField] private float hitRadius = 0.3f;     // düşmana karşı; duvara ince çizgiyle bakılır, köşeye takılmasın
        [SerializeField] private float startAhead = 0.6f;    // gövdenin içinden değil önünden görünsün
        [SerializeField] private float pierceScale = 1.6f;
        [SerializeField] private float fadeTime = 0.45f;

        private static readonly RaycastHit[] hits = new RaycastHit[32];

        private readonly List<Damageable> struck = new List<Damageable>();
        private Damageable owner;
        private ArrowFlight flight;
        private float damage, goneAt = -1f, glowFull;
        private bool pierce;

        public bool Piercing { get { return pierce; } }
        public bool Flying { get { return goneAt < 0f; } }
        public int HitCount { get { return struck.Count; } }

        public void Fly(Damageable from, float amount, float speed, float range, bool piercing)
        {
            owner = from;
            damage = amount;
            pierce = piercing;
            flight = new ArrowFlight(speed, range);
            glowFull = glow.intensity * (piercing ? 1.8f : 1f);
            glow.intensity = glowFull;
            if (piercing)
            {
                model.localScale *= pierceScale;
                trail.widthMultiplier *= pierceScale * 1.3f;
                trail.time *= 1.5f;
            }
            Advance(flight.Step(startAhead / speed));   // dibindeki düşman ve duvar da sayılır
            trail.Clear();
        }

        private void Update()
        {
            if (Flying)
            {
                Advance(flight.Step(Time.deltaTime));
                if (Flying && flight.Spent)
                    Stop(false);
                return;
            }
            float k = (Time.time - goneAt) / fadeTime;
            glow.intensity = glowFull * Mathf.Clamp01(1f - k * 2.5f);
            if (k >= 1f)
                Destroy(gameObject);
        }

        private void Advance(float step)
        {
            if (step <= 0f)
                return;
            Vector3 at = transform.position, ahead = transform.forward;
            float fade;
            float wall = Wall(at, ahead, step, out fade);
            if (fade < float.PositiveInfinity)
            {
                // sınırın ardındaki çarpışmasız kayaya varınca söner: menzil oraya kısalır
                flight.Cap(flight.Travelled - step + fade);
                step = Mathf.Min(step, fade);
            }
            bool blocked = wall < step;
            float reach = Mathf.Min(wall, step);

            Damageable target;
            float distance;
            while ((target = Nearest(at, ahead, reach, out distance)) != null)
            {
                struck.Add(target);
                if (target.TakeDamage(damage, owner != null ? owner.transform.position : at) > 0f)
                    GameSound.Play(Sfx.Isabet, target.transform.position);
                if (pierce)
                {
                    burst.transform.position = at + ahead * distance;
                    burst.Play();
                    continue;
                }
                transform.position = at + ahead * distance;
                Stop(true);
                return;
            }
            transform.position = at + ahead * reach;
            if (blocked)
                Stop(true);
        }

        // yoldaki ilk cansız engel; yoksa sonsuz. fade: geçilen sınırların ardındaki sönme yeri; yoksa sonsuz
        private static float Wall(Vector3 at, Vector3 ahead, float step, out float fade)
        {
            float best = float.PositiveInfinity;
            fade = float.PositiveInfinity;
            int n = Physics.RaycastNonAlloc(at, ahead, hits, step, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= best || hits[i].collider.GetComponentInParent<Damageable>() != null)
                    continue;
                ArrowPass pass = hits[i].collider.GetComponent<ArrowPass>();
                if (pass == null)
                    best = hits[i].distance;
                else if (pass.Reach > 0f)
                    fade = Mathf.Min(fade, hits[i].distance + pass.Reach);
            }
            return best;
        }

        // yoldaki en yakın, daha vurulmamış düşman
        private Damageable Nearest(Vector3 at, Vector3 ahead, float reach, out float distance)
        {
            Damageable best = null;
            distance = float.PositiveInfinity;
            int n = Physics.SphereCastNonAlloc(at, hitRadius, ahead, hits, reach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= distance)
                    continue;
                Damageable d = hits[i].collider.GetComponentInParent<Damageable>();
                if (d == null || d.IsDead || struck.Contains(d) || !Damageable.AreEnemies(owner, d))
                    continue;
                best = d;
                distance = hits[i].distance;
            }
            return best;
        }

        private void Stop(bool hit)
        {
            goneAt = Time.time;
            model.gameObject.SetActive(false);
            trail.emitting = false;
            if (!hit)
                return;
            burst.transform.position = transform.position;
            burst.Play();
        }
    }
}
