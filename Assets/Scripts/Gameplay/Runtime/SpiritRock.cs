using UnityEngine;

namespace Echoborne.Gameplay
{
    // Akı kayası (Emre, 2026-12-15): köy meydanında ruh kolunun renginde akıyla yaşayan kaya; lav eşi arenada çıkar.
    // Durgunken izleri nabız gibi atar. Flare ile izler parlar, çevresine ışınlar ve halkalar yayılır; oyuncu Halo'da belirir.
    public class SpiritRock : MonoBehaviour
    {
        [SerializeField] private Transform halo;          // hareye gelinecek nokta, kayanın önünde yerde
        [SerializeField] private Renderer stone;          // akı izleri ışıma haritasında
        [SerializeField] private Renderer streams;        // izlerin üstünden aşağı kayan parıltı
        [SerializeField] private Renderer haloGlow;       // yerdeki ışık lekesi
        [SerializeField] private Transform rays;          // kameraya dönük ışınların kökü
        [SerializeField] private Transform[] rings;       // yerde yayılan halkalar
        [SerializeField] private ParticleSystem burst;
        [SerializeField] private Light glow;
        [SerializeField] private float flowSpeed = 0.55f;
        [SerializeField] private float ringReach = 9f;    // halkanın vardığı yarıçap (m)

        private const float FlareGlow = 1.6f, FlareLight = 2.6f, RingTime = 1.3f, RingGap = 0.35f;

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private Transform[] ray;
        private float[] rayLength;
        private Renderer[] ringShow;
        private MaterialPropertyBlock block;
        private Material stoneMat, streamMat;
        private Color stoneEmission, streamColor, haloColor, rayColor, ringColor;
        private float lightFull, flareAt, flareTime, offset, seed;

        public Transform Halo { get { return halo; } }
        public float Level { get; private set; }          // 0 durgun, 1 en parlak
        public bool Flaring { get { return flareTime > 0f; } }

        // izler parlar, ışık çevreye yayılır, seconds sonunda yatışmış olur
        public void Flare(float seconds)
        {
            flareAt = Time.time;
            flareTime = Mathf.Max(0.1f, seconds);
            rays.gameObject.SetActive(true);
            if (burst != null)
                burst.Play();
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            stoneMat = stone.material;       // kopya: proje dosyası değişmez
            streamMat = streams.material;
            stoneEmission = stoneMat.GetColor(Emission);
            streamColor = streamMat.GetColor(BaseColor);
            haloColor = haloGlow.sharedMaterial.GetColor(BaseColor);
            lightFull = glow.intensity;
            seed = Random.value * 50f;

            ray = new Transform[rays.childCount];
            rayLength = new float[ray.Length];
            for (int i = 0; i < ray.Length; i++)
            {
                ray[i] = rays.GetChild(i);
                rayLength[i] = ray[i].localScale.y;
            }
            rayColor = rays.GetComponentInChildren<Renderer>(true).sharedMaterial.GetColor(BaseColor);
            ringShow = new Renderer[rings.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                ringShow[i] = rings[i].GetComponent<Renderer>();
                ringShow[i].enabled = false;
            }
            ringColor = ringShow[0].sharedMaterial.GetColor(BaseColor);
            rays.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            Destroy(stoneMat);
            Destroy(streamMat);
        }

        private void Update()
        {
            float since = Time.time - flareAt;
            if (Flaring && since >= flareTime && since >= RingTime + RingGap * rings.Length)
            {
                flareTime = 0f;
                rays.gameObject.SetActive(false);
            }
            Level = Flaring ? FlareCurve.Level(since, flareTime) : 0f;

            // ağır nabız: iki yavaş dalga, makine gibi düzenli atmasın
            float t = Time.time + seed;
            float pulse = 1f + 0.13f * Mathf.Sin(t * 1.7f) + 0.07f * Mathf.Sin(t * 2.9f + 1f);
            stoneMat.SetColor(Emission, stoneEmission * (pulse + Level * FlareGlow));
            glow.intensity = lightFull * (pulse + Level * FlareLight);
            offset = Mathf.Repeat(offset + Time.deltaTime * flowSpeed * (1f + Level * 2f), 1f);
            streamMat.SetTextureOffset(BaseMap, new Vector2(0f, offset));
            streamMat.SetColor(BaseColor, Alpha(streamColor, Mathf.Min(1f, streamColor.a * (pulse + Level))));
            Show(haloGlow, Alpha(haloColor, haloColor.a * Mathf.Lerp(0.45f * pulse, 2.4f, Level)));
            if (!Flaring)
                return;
            for (int i = 0; i < rings.Length; i++)
            {
                float k = (since - i * RingGap) / RingTime;
                bool on = k > 0f && k < 1f;
                ringShow[i].enabled = on;
                if (!on)
                    continue;
                float reach = Mathf.Lerp(1.5f, ringReach, UiKit.EaseOut(k)) * 2f;
                rings[i].localScale = new Vector3(reach, 1f, reach);
                Show(ringShow[i], Alpha(ringColor, ringColor.a * (1f - k) * (1f - k)));
            }
        }

        // ışınlar kameranın son yerine göre döner
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (!Flaring || cam == null)
                return;
            rays.rotation = cam.transform.rotation;
            for (int i = 0; i < ray.Length; i++)
            {
                float live = 0.75f + 0.25f * Mathf.Sin(Time.time * (2.2f + i % 4 * 0.7f) + i * 2.4f);
                Vector3 s = ray[i].localScale;
                ray[i].localScale = new Vector3(s.x, rayLength[i] * Mathf.Lerp(0.35f, 1f, Level) * live, s.z);
                Show(ray[i].GetChild(0).GetComponent<Renderer>(), Alpha(rayColor, rayColor.a * Level * live));
            }
        }

        private void Show(Renderer r, Color c)
        {
            block.SetColor(BaseColor, c);
            r.SetPropertyBlock(block);
        }

        private static Color Alpha(Color c, float a) { c.a = a; return c; }
    }
}
