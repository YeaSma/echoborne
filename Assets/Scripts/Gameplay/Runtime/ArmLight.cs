using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oyuncunun ruh ışığı (Emre, 2026-12-15): ölünce ya da kayaya dokununca ruh kolundan büyüyüp gövdeyi örten,
    // köyde harede belirip oyuncuyu geri veren ışık. Yalnız görüntü: zamanı SpiritFade'den, çağıran verir.
    public class ArmLight : MonoBehaviour
    {
        [SerializeField] private Transform hand;          // ruh kolunun eli (kılıcı tutan)
        [SerializeField] private Transform glow;          // kameraya dönük ışık; kökü gövdeden bağımsız döner
        [SerializeField] private Renderer halo;           // geniş, yumuşak
        [SerializeField] private Renderer core;           // ortadaki ak çekirdek
        [SerializeField] private Light lamp;              // çevreyi aydınlatır
        [SerializeField] private Transform rays;          // ışığın içinden çıkan ince ışınlar (akı kayasındaki gibi)
        [SerializeField] private Renderer ring;           // yerde genişleyen tek halka
        [SerializeField] private float ringReach = 4.5f;  // halkanın vardığı yarıçap (m)
        [SerializeField] private float coverSize = 2.7f;  // gövdeyi örten çap (m)

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private Renderer[] body;
        private bool[] bodyWas;
        private Light[] bodyLights;
        private SkinnedMeshRenderer skin;
        private MaterialPropertyBlock block;
        private Color haloColor, coreColor, skinColor, rayColor, ringColor;
        private Renderer[] ray;
        private float[] rayLength;
        private float alpha;
        private float lampFull;
        private bool hidden;
        private Vector3 anchor;

        public Vector3 HandPoint { get { return hand.position; } }
        public Vector3 Center { get { return transform.position + Vector3.up * 1.05f; } }
        // gövdenin ortası (yere düşmüşse de): kalça kemiği
        public Vector3 BodyPoint { get { return skin != null && skin.rootBone != null ? skin.rootBone.position : Center; } }

        // gidişte ışık elden çıkar, büyüdükçe gövdenin ortasına kayar ki bütün gövdeyi örtsün
        public Vector3 LeavePoint(LightPose p)
        {
            float k = Mathf.Clamp01((p.Size - SpiritFade.StartSize) / (SpiritFade.CoverSize - SpiritFade.StartSize));
            return Vector3.Lerp(HandPoint, BodyPoint, k * k * (3f - 2f * k));
        }
        public bool BodyHidden { get { return hidden; } }
        public bool Lit { get { return glow.gameObject.activeSelf; } }
        public float Size { get { return glow.localScale.x; } }
        public float CoverSize { get { return coverSize; } }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            haloColor = halo.sharedMaterial.GetColor(BaseColor);
            coreColor = core.sharedMaterial.GetColor(BaseColor);
            lampFull = lamp.intensity;
            glow.gameObject.SetActive(false);
            ray = rays.GetComponentsInChildren<Renderer>(true);
            rayLength = new float[ray.Length];
            for (int i = 0; i < ray.Length; i++)
                rayLength[i] = ray[i].transform.localScale.y;
            rayColor = ray.Length > 0 ? ray[0].sharedMaterial.GetColor(BaseColor) : Color.white;
            ringColor = ring.sharedMaterial.GetColor(BaseColor);
            ring.enabled = false;

            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            System.Collections.Generic.List<Renderer> mine = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer r in all)
                if (!r.transform.IsChildOf(glow) && r != ring)
                    mine.Add(r);
            body = mine.ToArray();
            bodyWas = new bool[body.Length];
            System.Collections.Generic.List<Light> lights = new System.Collections.Generic.List<Light>();
            foreach (Light l in GetComponentsInChildren<Light>(true))
                if (!l.transform.IsChildOf(glow))
                    lights.Add(l);
            bodyLights = lights.ToArray();
            skin = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin != null)
                skinColor = skin.sharedMaterial.GetColor(BaseColor);
        }

        // at: ışığın dibi (gidişte el, gelişte gövdenin ortası); lamp: çevreyi aydınlatma payı (gündüz köyde az)
        public void Pose(LightPose p, Vector3 at, float lampScale = 1f)
        {
            bool lit = p.Size > 0.001f && p.Alpha > 0.001f;
            if (glow.gameObject.activeSelf != lit)
                glow.gameObject.SetActive(lit);
            if (lit)
            {
                anchor = at + Vector3.up * p.Lift;
                glow.localScale = Vector3.one * (coverSize * p.Size);
                Tint(halo, haloColor, p.Alpha);
                Tint(core, coreColor, p.Alpha * Mathf.Clamp01(0.5f + p.Size));
                alpha = p.Alpha;
                lamp.intensity = lampFull * lampScale * p.Alpha * Mathf.Clamp01(p.Size * 1.5f);
                Face();
            }
            ShowRing(p.Ring, at);
            ShowBody(p.BodyShown);
            if (skin != null)
            {
                // gövde ışığa döner: rengi ruh rengine ve parlaklığa kayar
                Color c = Color.Lerp(skinColor, UiKit.Spirit * 3.5f, p.BodyGlow);
                skin.GetPropertyBlock(block);
                block.SetColor(BaseColor, c);
                skin.SetPropertyBlock(block);
            }
        }

        // halka ışığın altında, yerde: hızla açılır, açıldıkça söner
        private void ShowRing(float k, Vector3 at)
        {
            bool on = k > 0f && k < 1f;
            ring.enabled = on;
            if (!on)
                return;
            float reach = Mathf.Lerp(0.4f, ringReach, UiKit.EaseOut(k)) * 2f;
            ring.transform.position = new Vector3(at.x, transform.position.y + 0.04f, at.z);
            ring.transform.rotation = Quaternion.identity;
            ring.transform.localScale = new Vector3(reach, 1f, reach);
            Tint(ring, ringColor, (1f - k) * (1f - k));
        }

        // ışık söner, gövde olduğu gibi görünür
        public void Clear() { Pose(new LightPose { BodyShown = true }, Center); }

        private void ShowBody(bool on)
        {
            if (hidden == !on)
                return;
            hidden = !on;
            for (int i = 0; i < body.Length; i++)
            {
                if (body[i] == null)
                    continue;
                if (hidden)
                {
                    bodyWas[i] = body[i].enabled;
                    body[i].enabled = false;
                }
                else
                    body[i].enabled = bodyWas[i];
            }
            foreach (Light l in bodyLights)
                if (l != null)
                    l.enabled = on;
        }

        private void Tint(Renderer r, Color c, float alpha)
        {
            c.a *= alpha;
            block.Clear();
            block.SetColor(BaseColor, c);
            r.SetPropertyBlock(block);
        }

        // kameraya döner ve kameraya doğru yarı çapı kadar öne alınır: yere ve gövdeye gömülmeden ikisini de örter.
        // Bakış doğrultusunda kaydığı için ekrandaki yeri değişmez.
        private void Face()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                glow.position = anchor;
                return;
            }
            glow.rotation = cam.transform.rotation;
            Vector3 toCam = cam.transform.position - anchor;
            float reach = Mathf.Min(glow.localScale.x * 0.6f + 0.3f, toCam.magnitude * 0.5f);
            glow.position = anchor + toCam.normalized * reach;
        }

        // ışık kameranın son yerine göre döner; ışınlar ağır döner, boyları kıpırdar
        private void LateUpdate()
        {
            if (!glow.gameObject.activeSelf)
                return;
            Face();
            float t = Time.unscaledTime;
            rays.localRotation = Quaternion.Euler(0f, 0f, t * 14f);
            for (int i = 0; i < ray.Length; i++)
            {
                float live = 0.75f + 0.25f * Mathf.Sin(t * (2.3f + i % 3 * 0.8f) + i * 2.1f);
                Transform r = ray[i].transform;
                r.localScale = new Vector3(r.localScale.x, rayLength[i] * live, r.localScale.z);
                Tint(ray[i], rayColor, alpha * live);
            }
        }
    }
}
