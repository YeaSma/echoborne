using System.Collections.Generic;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Bıçağın süpürdüğü yüzeyden kalan ruh izi. Savuruş 8 kare sürdüğü için kare araları eğriyle doldurulur,
    // yoksa iz köşeli görünür. Uçta parlak, kabzaya ve geriye doğru söner.
    [DefaultExecutionOrder(100)]   // gövde belini büktükten sonra
    public class SwordTrail : MonoBehaviour
    {
        private const int Fill = 6;   // iki kare arasına düşen dilim
        private const int MaxSamples = 32;

        [SerializeField] private Transform bladeBase;
        [SerializeField] private Transform bladeTip;
        [SerializeField] private Material material;
        [SerializeField] private float lifetime = 0.15f;
        [SerializeField] private Color color = new Color(0.3f, 0.68f, 1f, 0.6f);

        private struct Sample { public Vector3 Root, Tip; public float At; }

        private readonly List<Sample> samples = new List<Sample>();
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();
        private GameObject ribbon;
        private Mesh mesh;

        public bool Emitting { get; set; }
        public void Clear() { samples.Clear(); }

        private void Awake()
        {
            mesh = new Mesh { name = "Savurma Izi" };
            mesh.MarkDynamic();
            ribbon = new GameObject("Savurma Izi");   // dünya uzayında çizilir, oyuncuyla dönmez
            ribbon.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = ribbon.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void OnDestroy()
        {
            Destroy(ribbon);
            Destroy(mesh);
        }

        private void LateUpdate()
        {
            float now = Time.time;
            samples.RemoveAll(s => now - s.At > lifetime);
            if (Emitting && samples.Count < MaxSamples)
                samples.Add(new Sample { Root = bladeBase.position, Tip = bladeTip.position, At = now });

            mesh.Clear();
            if (samples.Count < 2)
                return;

            points.Clear();
            colors.Clear();
            triangles.Clear();
            for (int i = 0; i < samples.Count - 1; i++)
            {
                Sample a = samples[Mathf.Max(i - 1, 0)], b = samples[i], c = samples[i + 1], d = samples[Mathf.Min(i + 2, samples.Count - 1)];
                int steps = i == samples.Count - 2 ? Fill + 1 : Fill;
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)Fill;
                    float fresh = 1f - Mathf.Clamp01((now - Mathf.Lerp(b.At, c.At, t)) / lifetime);
                    Color edge = color;
                    edge.a *= fresh * fresh;
                    Color inner = edge;
                    inner.a = 0f;
                    points.Add(Curve(a.Root, b.Root, c.Root, d.Root, t));
                    points.Add(Curve(a.Tip, b.Tip, c.Tip, d.Tip, t));
                    colors.Add(inner);
                    colors.Add(edge);
                }
            }
            for (int i = 0; i + 3 < points.Count; i += 2)
            {
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                triangles.Add(i + 2); triangles.Add(i + 1); triangles.Add(i + 3);
            }
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        // Catmull-Rom: b ile c arası
        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }
    }
}
