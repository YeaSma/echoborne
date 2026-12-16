using System;
using System.Collections.Generic;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoborne.EditorTools
{
    // Okun geçtiği görünmez sınırlar (Emre, 2026-12-15): ok oyuncuyu tutan görünmez kutuda değil, görünen engelde söner.
    // Arena'nın yan ve arka sınırları duvarın kendisidir, ok orada durur; alçak ön duvar, köyün çitleri ve Oda 2'nin
    // lav kıyıları geçilir. Reach: sınırın ardında gidilecek yol; ötesinde çarpışmasız kaya, uçurum ya da ağaç var.
    // Kurucular sahneyi kurarken çağırır; kurulu sahnelere menü/batch ile eklenir (sahne baştan kurulmaz).
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.ArrowBounds.PatchScenes -quit
    public static class ArrowBounds
    {
        private struct Pass
        {
            public string Path;     // "ebeveyn/ad"
            public float Reach;
            public int Count;       // sahnede kaç tane olmalı
            public Pass(string path, float reach, int count = 1) { Path = path; Reach = reach; Count = count; }
        }

        private static readonly Dictionary<string, Pass[]> Passes = new Dictionary<string, Pass[]>
        {
            { "Arena", new[] { new Pass("Carpisma/Sinir On", 3f) } },
            { "Oda2", new[]
            {
                new Pass("Carpisma/Sinir Arka (lav nehri)", 7.5f),   // nehrin ardındaki uçurumun önünde
                new Pass("Carpisma/Sinir Sag (lav kanali)", 5.5f),
                new Pass("Carpisma/Sinir Sol On", 1.5f),             // yarık dar, duvar hemen arkada
                new Pass("Carpisma/Sinir Sol Arka", 1.5f),
                new Pass("Carpisma/Sinir On", 2f),                   // öndeki alçak kayalar
                new Pass("Lav Havuzu/Sinir (lav havuzu)", 0f),        // ortasındaki kaya oku tutar (aşağıda)
                new Pass("Katli Lav Kayasi/Sinir (dip golu)", 0f),   // ardındaki katlı kaya oku tutar
            } },
            { "Koy", new[]
            {
                new Pass("Cit/Sinir (cit)", 2.5f, 4),                // çitin üstünden geçer, ağaç ve evlerden önce söner
                new Pass("Sinirlar/Sinir Sol Arka", 2.5f),
                new Pass("Sinirlar/Sinir Sag Arka", 2.5f),
                new Pass("Sinirlar/Sinir Arka Sol", 2.5f),           // dükkânın ardındaki ağaçlık; sağ arka yamaçtır, ok orada durur
            } },
        };

        // görünen ama çarpışmasız kayalar: sınır kalkınca ok içlerinden geçmesin
        private static readonly Dictionary<string, string[]> Solid = new Dictionary<string, string[]>
        {
            { "Oda2", new[] { "Lav Havuzu/Havuz Kayasi Alt", "Lav Havuzu/Havuz Kayasi Ust" } },
        };

        // açık sahneye ekler; ikinci kez çağrılınca bir şey değiştirmez
        public static void Apply(string scene)
        {
            List<Transform> all = new List<Transform>();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                all.AddRange(root.GetComponentsInChildren<Transform>(true));
            if (Passes.TryGetValue(scene, out Pass[] passes))
                foreach (Pass p in passes)
                {
                    List<Transform> found = Find(all, p.Path);
                    if (found.Count != p.Count)
                        throw new InvalidOperationException(scene + ": " + p.Path + " " + found.Count + " tane, " + p.Count + " bekleniyordu.");
                    foreach (Transform t in found)
                    {
                        ArrowPass pass = t.GetComponent<ArrowPass>();
                        if (pass == null)
                            pass = t.gameObject.AddComponent<ArrowPass>();
                        pass.Reach = p.Reach;
                        EditorUtility.SetDirty(pass);
                    }
                }
            if (Solid.TryGetValue(scene, out string[] solid))
                foreach (string path in solid)
                {
                    List<Transform> found = Find(all, path);
                    if (found.Count != 1)
                        throw new InvalidOperationException(scene + ": " + path + " bulunamadı.");
                    if (found[0].GetComponent<Collider>() == null)
                        found[0].gameObject.AddComponent<MeshCollider>().convex = true;
                }
        }

        // Oda 2'nin boss kayasının kabuğu çarpışmasız: ok, nehrin sınırını geçince kabuğun içinden geçerdi. Önü sınır kutusunun
        // içinde kalır (z 11,45 > 11): odadan atılan her ışın önce sınıra çarpar, yürüyüş ve golem ışınları değişmez.
        // Kabuk dağılınca BossRock bunu kapatır; içinden çıkan akı kayasının kendi çarpışması var.
        public static void BlockBossRock(GameObject root)
        {
            BoxCollider box = root.GetComponent<BoxCollider>();
            if (box == null)
                box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 2f, 0.15f);
            box.size = new Vector3(4f, 4.8f, 3.6f);
        }

        // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.ArrowBounds.PatchBossRock -quit
        public static void PatchBossRock()
        {
            Scene s = EditorSceneManager.OpenScene("Assets/Scenes/Oda2.unity", OpenSceneMode.Single);
            BlockBossRock(GameObject.Find("Boss Kayasi"));
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            Debug.Log("[OLCUM] Oda2: boss kayasi oku tutar");
        }

        private static List<Transform> Find(List<Transform> all, string path)
        {
            string[] part = path.Split('/');
            return all.FindAll(t => t.name == part[1] && t.parent != null && t.parent.name == part[0]);
        }

        [MenuItem("Echoborne/Okun geçtiği sınırları işaretle")]
        public static void PatchScenes()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            SceneSetup[] before = EditorSceneManager.GetSceneManagerSetup();
            foreach (string scene in new[] { "Arena", "Oda2", "Koy" })
            {
                Scene s = EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity", OpenSceneMode.Single);
                Apply(scene);
                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s);
                Debug.Log("[OLCUM] " + scene + ": okun geçtiği sınırlar işaretlendi");
            }
            if (!Application.isBatchMode && before.Length > 0 && Array.TrueForAll(before, b => !string.IsNullOrEmpty(b.path)))
                EditorSceneManager.RestoreSceneManagerSetup(before);
        }
    }
}
