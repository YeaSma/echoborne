using UnityEngine;
using UnityEngine.Rendering;

namespace Echoborne.EditorTools
{
    // Vuruş alanının yerdeki işareti (Hades gibi): alanın tamamı ilk andan görünür, büyümez.
    // İnce kırmızı bir çizgi ve içinde çok hafif bir kızıllık. Çizgi kalınlığı alanın boyundan bağımsızdır.
    public static partial class DungeonKit
    {
        private const float MarkLine = 0.07f;   // çizgi kalınlığı (m)

        // radius: hasar alanının yarıçapı (m). Kapalı kaydedilir, vuruş başlayınca Golem açar.
        private static Transform SlamMark(GameObject root, string owner, float radius)
        {
            return Mark(root.transform, "Vurus Alani", owner + "_Vurus", Annulus(radius - MarkLine, radius, 96), Annulus(0f, radius - MarkLine, 96));
        }

        // çizgi ve dolgu mesh'inden yerdeki işaret; dosya adı saldırıya özel olmalı
        private static Transform Mark(Transform parent, string name, string file, Mesh lineMesh, Mesh fillMesh)
        {
            Material line = ArtGen.Mat("VurusCizgisi", new Color(0.8f, 0.02f, 0.02f, 0.95f), 0f, 0f, new Color(0.75f, 0.012f, 0.015f), true);
            Material fill = ArtGen.Mat("VurusDolgusu", new Color(0.4f, 0.01f, 0.01f, 0.1f), 0f, 0f, new Color(0.022f, 0.0006f, 0.0008f), true); // ışıma saydamlıkla kısılmıyor: çok düşük tut
            GameObject mark = new GameObject(name);
            mark.transform.SetParent(parent, false);
            MarkPart(mark, "Dolgu", ArtGen.SaveMesh(fillMesh, GolemFolder + file + "Dolgu.asset"), fill, 0f);
            MarkPart(mark, "Cizgi", ArtGen.SaveMesh(lineMesh, GolemFolder + file + "Cizgi.asset"), line, 0.005f);
            mark.SetActive(false);
            return mark.transform;
        }

        private static void MarkPart(GameObject parent, string name, Mesh mesh, Material mat, float lift)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = new Vector3(0f, lift, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
