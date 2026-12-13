using UnityEngine;

namespace Echoborne.Gameplay
{
    // Lav yüzeyinin akışı: dokuyu kaydırır, parlaklığı yavaşça nefes alır gibi dalgalandırır.
    // Malzemenin oyun sırasında kopyası alınır; proje dosyasındaki malzeme değişmez.
    [RequireComponent(typeof(Renderer))]
    public class LavaFlow : MonoBehaviour
    {
        [SerializeField] private Vector2 scrollSpeed = new Vector2(0.03f, 0f);
        [SerializeField] private float pulse = 0.12f;
        [SerializeField] private float pulseSpeed = 0.8f;

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        private Material material;
        private Color baseEmission;
        private Vector2 offset;
        private float seed;

        private void Awake()
        {
            material = GetComponent<Renderer>().material;
            baseEmission = material.GetColor(Emission);
            offset = material.GetTextureOffset(BaseMap);
            seed = Random.value * 10f;
        }

        private void Update()
        {
            offset += scrollSpeed * Time.deltaTime;
            offset.x -= Mathf.Floor(offset.x);
            offset.y -= Mathf.Floor(offset.y);
            material.SetTextureOffset(BaseMap, offset);
            float k = 1f + pulse * (Mathf.PerlinNoise(Time.time * pulseSpeed, seed) - 0.5f) * 2f;
            material.SetColor(Emission, baseEmission * k);
        }

        private void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}
