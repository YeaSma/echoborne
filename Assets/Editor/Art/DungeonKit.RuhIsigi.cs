using Echoborne.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoborne.EditorTools
{
    // Ruh ışığı (Emre, 2026-12-15): ölünce ve kayaya dokununca ruh kolundan büyüyüp gövdeyi örten, köyde harede oyuncuyu
    // geri veren ışık. Oyuncu gövdesi prefabının parçası; zamanını SceneTravel ve VillageArrival verir (ArmLight).
    public static partial class DungeonKit
    {
        private static void ArmGlow(GameObject root, Transform hand)
        {
            GameObject glow = new GameObject("Ruh Isigi Kuresi");
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            Mesh quad = Square("OrtaKare", new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f));
            Texture2D soft = FluxTexture("Kure");
            // dışı ruh renginde, çekirdeği ak
            Renderer halo = Plane(glow.transform, "Hare", quad, Vector3.zero, AddMat("RuhKuresiHare", soft, new Color(0.8f, 1.4f, 2.4f, 1f))).GetComponent<Renderer>();
            GameObject core = Plane(glow.transform, "Cekirdek", quad, new Vector3(0f, 0f, -0.05f), AddMat("RuhKuresiCekirdek", soft, new Color(2.6f, 3f, 3.4f, 1f)));
            core.transform.localScale = Vector3.one * 0.5f;

            // akı kayasının parlamasındaki gibi ince ışınlar: kökü ışığın ortasında
            Transform rays = new GameObject("Isinlar").transform;
            rays.SetParent(glow.transform, false);
            rays.localPosition = new Vector3(0f, 0f, -0.03f);
            Mesh upright = UprightSquare();
            Material beam = AddMat("RuhKuresiIsin", FluxTexture("Isin"), new Color(0.6f, 0.92f, 1.6f, 1f));
            System.Random r = new System.Random(31);
            const int count = 7;
            for (int i = 0; i < count; i++)
            {
                Transform ray = Plane(rays, "Isin " + i, upright, Vector3.zero, beam).transform;
                ray.localRotation = Quaternion.Euler(0f, 0f, i * 360f / count + (float)(r.NextDouble() - 0.5) * 30f);
                ray.localScale = new Vector3(0.05f + (float)r.NextDouble() * 0.04f, 0.8f + (float)r.NextDouble() * 0.45f, 1f);
            }

            // yerde tek, genişleyen halka
            Renderer ring = Plane(root.transform, "Isik Halkasi", FlatSquare(), Vector3.zero,
                AddMat("RuhKuresiHalka", FluxTexture("Halka"), new Color(0.55f, 0.85f, 1f, 0.9f))).GetComponent<Renderer>();

            Light lamp = new GameObject("Kure Isigi").AddComponent<Light>();
            lamp.transform.SetParent(glow.transform, false);
            lamp.type = LightType.Point;
            lamp.color = SpiritGlow;
            lamp.intensity = 24f;
            lamp.range = 8f;
            lamp.shadows = LightShadows.None;

            ArmLight arm = root.AddComponent<ArmLight>();
            SetAll(arm, ("hand", hand), ("glow", glow.transform), ("halo", halo), ("core", core.GetComponent<Renderer>()), ("lamp", lamp),
                ("rays", rays), ("ring", ring));
            glow.SetActive(false);
        }
    }
}
