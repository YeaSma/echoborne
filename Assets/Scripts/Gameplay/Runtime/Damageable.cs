using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echoborne.Gameplay
{
    public enum Team { Player, Enemy }

    // Canı olan her şey: oyuncu, düşman, boss, manken.
    // Etkin olanlar statik listede tutulur; kamera ve yapay zekâ buradan okur.
    public class Damageable : MonoBehaviour
    {
        [SerializeField] private Team team = Team.Enemy;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private Renderer[] flashRenderers;
        [SerializeField] private Color flashColor = Color.white;

        private static readonly List<Damageable> all = new List<Damageable>();
        public static IReadOnlyList<Damageable> All { get { return all; } }

        public Team Team { get { return team; } }
        public HealthModel Health { get; private set; }
        public bool IsDead { get { return Health.IsDead; } }
        public bool Invulnerable { get; set; }
        public float TakenScale { get; set; } = 1f;   // gelen hasarın çarpanı (Taş Deri iksiri); oyuncu her kare yazar

        // hasar miktarı ve vuranın konumu
        public event Action<float, Vector3> Damaged;
        public event Action<float> Healed;
        public event Action Died;
        // sahnedeki herkes için tek yerden (ekrandaki sayılar ve barlar)
        public static event Action<Damageable, float, Vector3> AnyDamaged;
        public static event Action<Damageable, float> AnyHealed;

        private MaterialPropertyBlock block;
        private float flashUntil;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private Color[] baseColors;

        private void Awake()
        {
            Health = new HealthModel(maxHealth);
            block = new MaterialPropertyBlock();
            if (flashRenderers == null || flashRenderers.Length == 0)
                flashRenderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[flashRenderers.Length];
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                Material m = flashRenderers[i].sharedMaterial;
                baseColors[i] = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.gray;
            }
        }

        private void OnEnable() { all.Add(this); }
        private void OnDisable() { all.Remove(this); }

        public float TakeDamage(float amount, Vector3 sourcePosition)
        {
            if (Invulnerable || IsDead)
                return 0f;

            float dealt = Health.TakeDamage(amount * TakenScale);
            if (dealt <= 0f)
                return 0f;

            flashUntil = Time.time + 0.08f;
            SetFlash(true);
            Damaged?.Invoke(dealt, sourcePosition);
            AnyDamaged?.Invoke(this, dealt, sourcePosition);
            if (Health.IsDead)
                Died?.Invoke();
            return dealt;
        }

        // ölüye işlemez; gerçekten eklenen canı döndürür
        public float Heal(float amount)
        {
            float healed = Health.Heal(amount);
            if (healed > 0f)
            {
                Healed?.Invoke(healed);
                AnyHealed?.Invoke(this, healed);
            }
            return healed;
        }

        public void ResetHealth()
        {
            Health.Reset();
            SetFlash(false);
        }

        private void Update()
        {
            if (flashUntil > 0f && Time.time >= flashUntil)
            {
                flashUntil = 0f;
                SetFlash(false);
            }
        }

        private void SetFlash(bool on)
        {
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                if (flashRenderers[i] == null) continue;
                flashRenderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColorId, on ? flashColor : baseColors[i]);
                flashRenderers[i].SetPropertyBlock(block);
            }
        }

        public static bool AreEnemies(Damageable a, Damageable b)
        {
            return a != null && b != null && a.team != b.team;
        }
    }
}
