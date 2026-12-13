using UnityEngine;

namespace Echoborne.Gameplay
{
    // Meşale ışığının titremesi: yoğunluk ve konum hafifçe dalgalanır.
    [RequireComponent(typeof(Light))]
    public class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private float intensityJitter = 0.18f;
        [SerializeField] private float positionJitter = 0.03f;
        [SerializeField] private float speed = 7f;

        private Light lightSource;
        private float baseIntensity;
        private Vector3 basePosition;
        private float seed;

        private void Awake()
        {
            lightSource = GetComponent<Light>();
            baseIntensity = lightSource.intensity;
            basePosition = transform.localPosition;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time * speed + seed;
            float n = Mathf.PerlinNoise(t, seed) - 0.5f;
            lightSource.intensity = baseIntensity * (1f + n * 2f * intensityJitter);
            transform.localPosition = basePosition + new Vector3(
                (Mathf.PerlinNoise(seed, t) - 0.5f) * positionJitter,
                (Mathf.PerlinNoise(t * 0.7f, seed + 3f) - 0.5f) * positionJitter,
                0f);
        }
    }
}
