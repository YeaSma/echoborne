using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Echoborne.EditorTools
{
    // B ve C'nin yere vurma dışındaki saldırıları (Emre'nin tarifi, Oyun-Tasarimi "Aşama 0"). Ölçüler, hasarlar ve
    // süreler burada; hareketin kendisi Runtime'daki GolemAttack bileşenlerinde.
    public static partial class DungeonKit
    {
        private const string AttackFolder = "Assets/Prefabs/Saldiri/";

        // B: kolunu savurma, saplanıp sırtından çevresine ateş topu saçma
        private static void MobBAttacks(GameObject root, StoneGolemSpec spec)
        {
            const float radius = 3.4f, halfAngle = 80f;   // parmak ucu savururken 2,9 m'ye uzanır
            RequireClips(root, spec, "Savur", "Sapla");
            List<Vector2> slice = new List<Vector2> { Vector2.zero };
            for (int i = 0; i <= 40; i++)
            {
                float a = Mathf.Lerp(-halfAngle, halfAngle, i / 40f) * Mathf.Deg2Rad;
                slice.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius);
            }
            Transform mark = Mark(root.transform, "Savurma Alani", spec.Name + "_Savurma", Outline(slice), Fan(slice));
            mark.localPosition = new Vector3(0f, 0.03f, 0f);
            GolemSweep sweep = root.AddComponent<GolemSweep>();
            SetAll(sweep, ("maxRange", 3.2f), ("cooldown", 4f), ("damage", 14f), ("radius", radius), ("halfAngle", halfAngle), ("mark", mark));

            // sırtın en üstteki taşları: toplar bunların arasından çıkar
            Transform[] back = root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Tas_") && t.name.EndsWith("_Spine2"))
                .OrderByDescending(t => t.name, StringComparer.Ordinal).Take(27).Where((t, i) => i % 3 == 0).ToArray();
            GolemLavaShower shower = root.AddComponent<GolemLavaShower>();
            SetAll(shower, ("maxRange", 7f), ("cooldown", 9f), ("damage", 12f), ("muzzles", back), ("ballPrefab", Ball("AtesTopu", 1.15f, 0.42f, false)),
                ("ringRadii", new[] { 2.9f, 5.4f }), ("ringCounts", new[] { 5, 8 }), ("jitter", 0.3f),
                ("firstShot", 0.62f), ("interval", 0.07f), ("flight", 0.85f), ("apex", 3f), ("clip", "Sapla"), ("clipLength", 2.3f));
        }

        // C: gözünden lav hüzmesi, avcuna doldurup fırlatma, gözünden sırayla birden çok noktaya lav topu
        private static void BossCAttacks(GameObject root, StoneGolemSpec spec)
        {
            RequireClips(root, spec, "VurCift", "Firlat");
            Transform eye = Find(root, "GozCikis"), palm = Find(root, "AvucCikis");
            ArenaSceneBuilder.SetField(root.GetComponent<Golem>(), "head", Find(root, "Head"));
            Transform glow = Part(root.transform, "Goz Parlamasi", Lump(901), Hot(), false).transform;

            GolemLavaBeam beam = root.AddComponent<GolemLavaBeam>();
            SetAll(beam, ("minRange", 3f), ("maxRange", 12.5f), ("cooldown", 9f), ("damage", 14f), ("streamPrefab", Stream()), ("eye", eye), ("glow", glow));

            GolemLavaThrow toss = root.AddComponent<GolemLavaThrow>();
            SetAll(toss, ("minRange", 4f), ("maxRange", 18f), ("cooldown", 10f), ("damage", 30f), ("palm", palm), ("eye", eye),
                ("palmBall", Part(root.transform, "Avuc Lavi", Lump(902), Molten(), false).transform),
                ("pour", Part(root.transform, "Avuca Akan Lav", Tube(), Hot(), false).transform),
                ("ballPrefab", Ball("LavGullesi", 2.7f, 0.9f, true)));

            GolemLavaShower shower = root.AddComponent<GolemLavaShower>();
            SetAll(shower, ("minRange", 2.5f), ("maxRange", 18f), ("cooldown", 11f), ("damage", 15f), ("muzzles", new[] { eye }), ("glow", glow),
                ("ballPrefab", Ball("LavTopu", 1.5f, 0.55f, false)), ("count", 6), ("spread", 5f), ("gap", 2.4f),
                ("firstShot", 0.8f), ("interval", 0.28f), ("flight", 0.8f), ("apex", 2.6f), ("recover", 0.6f));
        }

        private static SlamStep BothHands(float damage)
        {
            return new SlamStep
            {
                Clip = "VurCift", ClipStart = 0.3f, ClipTop = 0.8f, ClipImpact = 1.13f, ClipEnd = 2f,
                Windup = 0.6f, Drop = 0.14f, Recover = 0.9f, ChainRecover = 0.35f, Offset = 1.5f, Radius = 4.4f, Damage = damage,
            };
        }

        private static void SetFollowUps(Golem golem, GameObject root, StoneGolemSpec spec)
        {
            SerializedObject so = new SerializedObject(golem);
            SerializedProperty list = so.FindProperty("followUps");
            list.arraySize = spec.FollowUps.Length;
            Transform mark = null;
            for (int i = 0; i < spec.FollowUps.Length; i++)
            {
                SlamStep s = spec.FollowUps[i];
                // ölçüsü aynı olan adımlar işareti paylaşır
                if (i == 0 || s.Radius != spec.FollowUps[i - 1].Radius)
                    mark = Mark(root.transform, "Cift Vurus Alani", spec.Name + "_CiftVurus" + (i > 0 ? i.ToString() : ""),
                        Annulus(s.Radius - MarkLine, s.Radius, 96), Annulus(0f, s.Radius - MarkLine, 96));
                SerializedProperty p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("Clip").stringValue = s.Clip;
                p.FindPropertyRelative("Mark").objectReferenceValue = mark;
                foreach ((string name, float value) in new[] { ("ClipStart", s.ClipStart), ("ClipTop", s.ClipTop), ("ClipImpact", s.ClipImpact), ("ClipEnd", s.ClipEnd),
                    ("Windup", s.Windup), ("Drop", s.Drop), ("Recover", s.Recover), ("ChainRecover", s.ChainRecover), ("Offset", s.Offset), ("Radius", s.Radius), ("Damage", s.Damage) })
                    p.FindPropertyRelative(name).floatValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- lav topu ve hüzme prefabları ----------------

        // radius: hasar alanı (m), size: topun çapı
        private static LavaBall Ball(string name, float radius, float size, bool lit)
        {
            GameObject root = new GameObject(name);
            LavaBall b = root.AddComponent<LavaBall>();
            GameObject ball = Part(root.transform, "Top", Lump(903), Molten(), true);
            ball.transform.localScale = Vector3.one * size;
            ParticleSystem trail = Sparks(ball.transform, "Iz", size * 0.4f, 0.4f, 0.3f);
            ParticleSystem.EmissionModule em = trail.emission;
            em.rateOverTime = 55f;
            ParticleSystem splash = Splash(root.transform, "Patlama", radius, (short)Mathf.RoundToInt(16f * radius));
            GameObject splat = Part(root.transform, "Sicrayan Lav", ArtGen.SaveMesh(ArtGen.Blob(904, radius * 0.75f, 0.45f), GolemFolder + name + "_Leke.asset"), LoadMaterial("LavAkinti"), false);
            splat.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            SetAll(b, ("splat", splat.transform), ("ball", ball.transform), ("trail", trail), ("splash", splash), ("radius", radius),
                ("mark", Mark(root.transform, "Isaret", name, Annulus(radius - MarkLine, radius, 64), Annulus(0f, radius - MarkLine, 64))));
            if (lit)
                ArenaSceneBuilder.SetField(b, "glow", LavaGlow(root.transform, 22f, 7f));
            return SavePrefab(root).GetComponent<LavaBall>();
        }

        private static LavaStream Stream()
        {
            const float near = 1.8f, far = 12f, half = 0.95f;
            GameObject root = new GameObject("LavHuzmesi");
            LavaStream s = root.AddComponent<LavaStream>();
            List<Vector2> strip = new List<Vector2> { new Vector2(-half, near), new Vector2(-half, far), new Vector2(half, far), new Vector2(half, near) };
            Transform mark = Mark(root.transform, "Isaret", "LavHuzmesi", Outline(strip), Fan(strip));
            mark.localPosition = new Vector3(0f, 0.03f, 0f);
            GameObject lava = Part(root.transform, "Lav", ArtGen.SaveMesh(LavaStrip(half), GolemFolder + "LavSeridi.asset"), LoadMaterial("LavAkinti"), false);
            LavaFlow flow = lava.AddComponent<LavaFlow>();
            LavKit.Set(flow, "scrollSpeed", new Vector2(0f, -0.25f));
            GameObject beam = Part(root.transform, "Huzme", Tube(), Hot(), false);
            LavKit.Set(beam.AddComponent<LavaFlow>(), "scrollSpeed", new Vector2(0.4f, -2.2f));
            ParticleSystem splash = Splash(root.transform, "Sicrama", 0.8f, 0);
            ParticleSystem.MainModule main = splash.main;
            main.loop = true;
            ParticleSystem.EmissionModule em = splash.emission;
            em.rateOverTime = 90f;
            SetAll(s, ("mark", mark), ("lava", lava.transform), ("beam", beam.transform), ("splash", splash), ("glow", LavaGlow(root.transform, 26f, 8f)),
                ("near", near), ("far", far), ("halfWidth", half));
            return SavePrefab(root).GetComponent<LavaStream>();
        }

        private static GameObject SavePrefab(GameObject root)
        {
            Directory.CreateDirectory(AttackFolder);
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, AttackFolder + root.name + ".prefab");
            Object.DestroyImmediate(root);
            return asset;
        }

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, bool shadows)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.SetActive(false);
            return go;
        }

        private static Light LavaGlow(Transform parent, float intensity, float range)
        {
            GameObject go = new GameObject("Isik");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.8f;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.42f, 0.12f);
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        // odadaki lavın dokusuyla: top kabuklu ve sönük yerli, hüzme daha parlak
        private static Material Molten() { return Textured("LavTopu", new Color(2.9f, 2.2f, 1.9f)); }
        private static Material Hot() { return Textured("LavAkkor", new Color(5.5f, 3.6f, 2.6f)); }

        private static Material Textured(string name, Color emission)
        {
            Material m = ArtGen.Mat(name, Color.white, 0.4f, 0f, emission);
            Texture lava = LoadMaterial("LavAkinti").GetTexture("_BaseMap");
            m.SetTexture("_BaseMap", lava);
            m.SetTexture("_EmissionMap", lava);
            return m;
        }

        private static Material LoadMaterial(string name)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/" + name + ".mat");
            if (m == null)
                throw new InvalidOperationException("Malzeme yok: " + name + " (önce Oda 2 sahnesi kurulmalı)");
            return m;
        }

        // ---------------- parçacıklar ----------------

        private static ParticleSystem Sparks(Transform parent, string name, float radius, float size, float life)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life, life * 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.35f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.18f), new Color(1f, 0.28f, 0.05f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = 200;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            ParticleSystem.SizeOverLifetimeModule shrink = ps.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = LoadMaterial("LavKivilcim");
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return ps;
        }

        // yere çarpınca yukarı ve yana sıçrayan lav damlaları; burst 0 ise sürekli akış için
        private static ParticleSystem Splash(Transform parent, string name, float radius, short burst)
        {
            ParticleSystem ps = Sparks(parent, name, 0.3f, 0.3f + radius * 0.14f, 0.35f);
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.duration = 0.5f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f + radius, 3.5f + radius * 1.6f);
            main.gravityModifier = 1.4f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = radius * 0.35f;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            if (burst > 0)
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, burst) });
            return ps;
        }

        // ---------------- meshler ----------------

        // ortası pivotta, 1 m çapında yontma kütle
        private static Mesh Lump(int seed)
        {
            Mesh m = ArtGen.Rock(seed, 0.5f, Vector3.one, 0.2f, 2, 1f);
            Vector3 c = m.bounds.center;
            Vector3[] v = m.vertices.Select(p => p - c).ToArray();
            m.vertices = v;
            m.uv = v.Select(p => new Vector2(p.x + p.y * 0.4f, p.z + p.y * 0.6f) * 0.35f).ToArray();
            m.RecalculateBounds();
            return ArtGen.SaveMesh(m, GolemFolder + "LavKutlesi_" + seed + ".asset");
        }

        // z ekseninde 0…1, çapı 1 m olan boru
        private static Mesh Tube()
        {
            const int n = 10;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector3 p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f;
                v.Add(p * 0.7f);
                v.Add(p + Vector3.forward);
                uv.Add(new Vector2((float)i / n * 0.25f, 0f));
                uv.Add(new Vector2((float)i / n * 0.25f, 1f));
                if (i == n) break;
                int k = i * 2;
                t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
            Mesh m = new Mesh { name = "LavBorusu" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            if (Vector3.Dot(m.normals[0], v[0]) < 0f) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            m.RecalculateBounds();
            return ArtGen.SaveMesh(m, GolemFolder + "LavBorusu.asset");
        }

        // z ekseninde 0…1, kenarları dalgalı yatay lav şeridi
        private static Mesh LavaStrip(float half)
        {
            const int n = 48;
            System.Random r = new System.Random(905);
            Vector3[] v = new Vector3[(n + 1) * 2];
            Vector2[] uv = new Vector2[v.Length];
            List<int> t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float z = (float)i / n, end = Mathf.Min(1f, Mathf.Min(i, n - i) / 2.5f + 0.35f);   // uçları yuvarlak
                v[i * 2] = new Vector3(-half * end * (0.8f + (float)r.NextDouble() * 0.2f), 0f, z);
                v[i * 2 + 1] = new Vector3(half * end * (0.8f + (float)r.NextDouble() * 0.2f), 0f, z);
                for (int k = 0; k < 2; k++)
                    uv[i * 2 + k] = new Vector2(v[i * 2 + k].x / 5f, z * 2f);
                if (i < n)
                    t.AddRange(new[] { i * 2, i * 2 + 2, i * 2 + 1, i * 2 + 1, i * 2 + 2, i * 2 + 3 });
            }
            Mesh m = new Mesh { name = "LavSeridi", vertices = v, uv = uv };
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        // dışbükey alanın (x, z) içi
        private static Mesh Fan(List<Vector2> poly)
        {
            List<int> t = new List<int>();
            for (int i = 1; i + 1 < poly.Count; i++)
                t.AddRange(new[] { 0, i, i + 1 });
            return Flat("VurusAlani", poly, t);
        }

        // dışbükey alanın kenarından içeri MarkLine kalınlığında çizgi; hasar alanı çizginin dış kenarıdır
        private static Mesh Outline(List<Vector2> poly)
        {
            int n = poly.Count;
            List<Vector2> v = new List<Vector2>(poly);
            Vector2 mid = poly.Aggregate(Vector2.zero, (a, b) => a + b) / n;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Inward(poly[(i + n - 1) % n], poly[i], mid), b = Inward(poly[i], poly[(i + 1) % n], mid);
                Vector2 bis = (a + b).normalized;
                v.Add(poly[i] + bis * (MarkLine / Mathf.Max(0.3f, Vector2.Dot(bis, a))));
            }
            List<int> t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int k = (i + 1) % n;
                t.AddRange(new[] { i, k, n + i, n + i, k, n + k });
            }
            return Flat("VurusCizgisi", v, t);
        }

        private static Vector2 Inward(Vector2 a, Vector2 b, Vector2 mid)
        {
            Vector2 d = (b - a).normalized, nrm = new Vector2(-d.y, d.x);
            return Vector2.Dot(mid - a, nrm) >= 0f ? nrm : -nrm;
        }

        private static Mesh Flat(string name, List<Vector2> points, List<int> t)
        {
            // yukarı baksın
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector2 a = points[t[i]], b = points[t[i + 1]] - a, c = points[t[i + 2]] - a;
                if (b.x * c.y - b.y * c.x > 0f)
                    (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            Mesh m = new Mesh { name = name, vertices = points.Select(p => new Vector3(p.x, 0f, p.y)).ToArray() };
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------------- yardımcılar ----------------

        private static void SetAll(Object target, params (string field, object value)[] fields)
        {
            foreach ((string field, object value) in fields)
                ArenaSceneBuilder.SetField(target, field, value);
        }

        private static Transform Find(GameObject root, string name)
        {
            Transform t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (t == null)
                throw new InvalidOperationException(root.name + " içinde " + name + " yok.");
            return t;
        }

        private static void RequireClips(GameObject root, StoneGolemSpec spec, params string[] clips)
        {
            Animation anim = root.GetComponentInChildren<Animation>();
            foreach (string c in clips)
                if (anim.GetClip(c) == null)
                    throw new InvalidOperationException(spec.Model + " içinde " + c + " klibi yok.");
        }
    }
}
