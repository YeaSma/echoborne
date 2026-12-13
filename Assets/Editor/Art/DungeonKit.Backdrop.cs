using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Duvarların ötesi: arena kayaya oyulmuş bir çukur. Arka ve yanlarda duvarın ardından yükselen
    // kaya kütleleri (öne doğru alçalır, kamerayı kapatmaz), önde alçak moloz ve kaya zemin,
    // tavanın karanlığından sarkan zincirler, kayaya gömülü sönük yankı kristalleri.
    // Hepsi yalnız görüntü: çarpışma yok, statik; uzak parçalar gölge vermez.
    public static partial class DungeonKit
    {
        private const string CliffFolder = ArtGen.Folder + "/Ucurum/";
        private const int CliffCount = 6;

        public static void Backdrop(GameObject parent, float half)
        {
            GameObject root = new GameObject("Arka Plan");
            root.transform.SetParent(parent.transform, false);

            Mesh[] cliffs = new Mesh[CliffCount];
            for (int i = 0; i < CliffCount; i++)
            {
                Random r = new Random(400 + i);
                Vector3 squash = new Vector3(0.95f + (float)r.NextDouble() * 0.4f, 1.6f + (float)r.NextDouble() * 0.8f, 0.85f + (float)r.NextDouble() * 0.3f);
                cliffs[i] = ArtGen.SaveMesh(ArtGen.Rock(400 + i, 0.5f, squash, 0.24f, 4 + r.Next(3), 0.45f), CliffFolder + "Ucurum_" + i + ".asset");
            }
            Material cliffMat = ArtGen.Mat("UcurumKaya", new Color(0.15f, 0.15f, 0.165f), 0.22f);
            Material cliffWet = ArtGen.Mat("UcurumKayaIslak", new Color(0.11f, 0.11f, 0.125f), 0.55f);
            Material ground = ArtGen.Mat("DisZemin", new Color(0.07f, 0.07f, 0.08f), 0.3f);

            float back = half + WallDepth; // duvarın dış yüzü
            float ledge = -back - LedgeWidth;  // ön sahanlığın uçurum kenarı
            OuterGround(root, ground, half, ledge);
            Random rng = new Random(41);
            CliffRun(root, "Ucurum Arka", cliffs, cliffMat, cliffWet, rng, new Vector3(-back - 3f, 0f, back), new Vector3(back + 3f, 0f, back), Vector3.forward, 1f, 1f);
            CliffRun(root, "Ucurum Sol", cliffs, cliffMat, cliffWet, rng, new Vector3(-back, 0f, back), new Vector3(-back, 0f, -back), Vector3.left, 1f, 0.22f);
            CliffRun(root, "Ucurum Sag", cliffs, cliffMat, cliffWet, rng, new Vector3(back, 0f, back), new Vector3(back, 0f, -back), Vector3.right, 1f, 0.22f);
            LedgeFace(root, cliffs, cliffMat, rng, half, ledge);
            FrontRubble(root, cliffMat, cliffWet, rng, half, ledge);
            Crystals(root, half);
            Chains(root, half);
        }

        private const float LedgeWidth = 2.6f;   // ön duvarın önündeki dar kaya sahanlık
        private const float AbyssDepth = 14f;

        // Arenanın altından taşan koyu kaya zemin; önde dar bir sahanlıkta biter, ötesi karanlık uçurum.
        private static void OuterGround(GameObject parent, Material mat, float half, float ledge)
        {
            float e = half + 45f;
            FlatQuad(parent, "Dis Zemin", "DisZemin", mat, -e, e, ledge, e, -0.03f);
            Material abyss = ArtGen.Mat("UcurumDibi", new Color(0.02f, 0.02f, 0.03f), 0.1f);
            FlatQuad(parent, "Ucurum Dibi", "UcurumDibi", abyss, -e, e, -e, ledge + 1f, -AbyssDepth);
        }

        private static void FlatQuad(GameObject parent, string name, string mesh, Material mat, float x0, float x1, float z0, float z1, float y)
        {
            Mesh quad = new Mesh { name = mesh };
            quad.vertices = new[] { new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x0, 0f, z1) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            quad = ArtGen.SaveMesh(quad, CliffFolder + mesh + ".asset");
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = new Vector3(0f, y, 0f);
            g.AddComponent<MeshFilter>().sharedMesh = quad;
            MeshRenderer mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            g.isStatic = true;
        }

        // Sahanlığın uçurum yüzü: dipten kenara kadar yükselen kaya sırası, üstleri sahanlık hizasında.
        private static void LedgeFace(GameObject parent, Mesh[] cliffs, Material mat, Random r, float half, float ledge)
        {
            GameObject g = new GameObject("Sahanlik Yuzu");
            g.transform.SetParent(parent.transform, false);
            for (float x = -half - 14f; x <= half + 14f; x += 2.4f + (float)r.NextDouble() * 1.2f)
            {
                float scale = 3.4f + (float)r.NextDouble() * 1.4f;
                Mesh m = cliffs[r.Next(CliffCount)];
                // mesh boyu (birim ölçekte) ile y ölçeği: üst kenar sahanlıktan biraz aşağıda ya da hizasında kalsın
                float yScale = (AbyssDepth + (float)r.NextDouble() * 0.25f) / m.bounds.size.y;
                Vector3 p = new Vector3(x, -AbyssDepth, ledge - scale * 0.3f);
                GameObject c = Cliff(g, "Yuz", m, p, new Vector3(scale, yScale, scale * 0.8f), (float)r.NextDouble() * 360f, mat);
                c.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // Duvar boyunca iki sıra kaya: içte duvarın hemen ardında alçak omuz, dışta yükselen kütle.
        // heightFrom → heightTo: dizinin başından sonuna yükseklik çarpanı (yanlarda öne doğru alçalır).
        private static void CliffRun(GameObject parent, string name, Mesh[] cliffs, Material dry, Material wet, Random r,
            Vector3 from, Vector3 to, Vector3 outward, float heightFrom, float heightTo)
        {
            GameObject run = new GameObject(name);
            run.transform.SetParent(parent.transform, false);
            Vector3 dir = to - from;
            float length = dir.magnitude;
            dir /= length;

            // iç sıra: duvarın üstünden görünen omuz (2,5–4,5 m)
            for (float s = 0f; s <= length; s += 2.6f + (float)r.NextDouble() * 1.2f)
            {
                float t = s / length;
                float h = Mathf.Lerp(heightFrom, heightTo, t);
                float scale = Mathf.Lerp(2.2f, 3.2f, (float)r.NextDouble()) * Mathf.Lerp(0.75f, 1f, h);
                float height = scale * 2f * h; // ~ kaya boyu
                float depth = scale * 0.7f + 0.2f;
                Vector3 p = from + dir * s + outward * depth;
                GameObject c = Cliff(run, "Omuz", cliffs[r.Next(CliffCount)], p, new Vector3(scale, Mathf.Max(0.35f, height / 2f * 0.85f), scale),
                    (float)r.NextDouble() * 360f, r.NextDouble() < 0.3 ? wet : dry);
                c.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            }
            // dış sıra: yükselen kütle (6–12 m), gölge vermez
            for (float s = -1f; s <= length + 1f; s += 3.2f + (float)r.NextDouble() * 1.6f)
            {
                float t = Mathf.Clamp01(s / length);
                float h = Mathf.Lerp(heightFrom, heightTo, t);
                float scale = Mathf.Lerp(4.2f, 6.2f, (float)r.NextDouble());
                float yScale = Mathf.Lerp(3.2f, 5.6f, (float)r.NextDouble()) * h;
                float depth = scale * 0.62f + 2.6f + (float)r.NextDouble() * 1.5f;
                Vector3 p = from + dir * s + outward * depth;
                GameObject c = Cliff(run, "Kutle", cliffs[r.Next(CliffCount)], p, new Vector3(scale, Mathf.Max(0.5f, yScale), scale * 0.9f),
                    (float)r.NextDouble() * 360f, r.NextDouble() < 0.2 ? wet : dry);
                c.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // Ön taraf: kamera buradan bakar, o yüzden alçak. Kaya zemin üstünde moloz öbekleri.
        private static void FrontRubble(GameObject parent, Material dry, Material wet, Random r, float half, float ledge)
        {
            GameObject g = new GameObject("On Moloz");
            g.transform.SetParent(parent.transform, false);
            float z0 = -half - WallDepth;
            float span = z0 - ledge - 0.6f;
            for (int i = 0; i < 22; i++)
            {
                float x = -half - 6f + (float)r.NextDouble() * (half * 2f + 12f);
                float z = z0 - 0.4f - (float)r.NextDouble() * span;
                float scale = 0.4f + (float)Math.Pow(r.NextDouble(), 1.6) * 1.3f;
                GameObject c = RockMesh(g, "Moloz " + i, rocks[r.Next(rocks.Length)], new Vector3(x, 0f, z), scale, (float)r.NextDouble() * 360f, r.NextDouble() < 0.35 ? wet : dry, false);
                c.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            for (int i = 0; i < 70; i++)
            {
                float x = -half - 6f + (float)r.NextDouble() * (half * 2f + 12f);
                float z = z0 - 0.3f - (float)r.NextDouble() * span;
                float scale = 0.12f + (float)Math.Pow(r.NextDouble(), 2) * 0.35f;
                GameObject c = RockMesh(g, "Kirinti " + i, rocks[r.Next(rocks.Length)], new Vector3(x, 0f, z), scale, (float)r.NextDouble() * 360f, dry, false);
                c.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // Kayaya gömülü sönük yankı kristalleri: golemlerin mavi ışığıyla aynı köken. Duvarın hemen ardında,
        // omuz kayaların arasından çıkar; ikisinin yanında zayıf bir nokta ışık.
        private static void Crystals(GameObject parent, float half)
        {
            GameObject g = new GameObject("Yanki Kristalleri");
            g.transform.SetParent(parent.transform, false);
            Material mat = ArtGen.Mat("YankiKristal", new Color(0.14f, 0.26f, 0.5f), 0.7f, 0f, new Color(0.2f, 0.45f, 1.1f) * 0.9f);
            Mesh shard = ArtGen.SaveMesh(ArtGen.Rock(460, 0.5f, new Vector3(0.38f, 2.1f, 0.34f), 0.1f, 3, 0.5f), CliffFolder + "Kristal.asset");
            float o = half + WallDepth + 0.7f;
            Vector4[] spots =
            {
                // x, z, boy, eğim
                new Vector4(-9.5f, o + 0.4f, 1.3f, 18f), new Vector4(-8.6f, o + 0.9f, 0.8f, -12f),
                new Vector4(5.2f, o + 0.5f, 1.1f, -20f), new Vector4(13.4f, o + 1.2f, 0.9f, 25f),
                new Vector4(-o - 0.4f, 6.5f, 1.2f, 15f), new Vector4(-o - 0.9f, 7.4f, 0.7f, -25f),
                new Vector4(o + 0.5f, -4.5f, 1.0f, -15f), new Vector4(o + 0.3f, 9.8f, 0.8f, 20f),
            };
            // her noktada bir öbek: bir uzun, iki kısa kristal, farklı yönlere eğik
            Random r = new Random(77);
            for (int i = 0; i < spots.Length; i++)
            {
                Vector4 s = spots[i];
                GameObject cluster = new GameObject("Kristal Obegi " + i);
                cluster.transform.SetParent(g.transform, false);
                cluster.transform.localPosition = new Vector3(s.x, 3f, s.y);
                cluster.transform.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
                for (int k = 0; k < 3; k++)
                {
                    GameObject c = new GameObject("Kristal");
                    c.transform.SetParent(cluster.transform, false);
                    c.transform.localPosition = new Vector3((float)(r.NextDouble() - 0.5) * 0.35f, 0f, (float)(r.NextDouble() - 0.5) * 0.35f);
                    c.transform.localRotation = Quaternion.Euler(s.w + (k - 1) * 22f, k * 120f, (k - 1) * 18f);
                    c.transform.localScale = Vector3.one * s.z * (k == 0 ? 0.55f : 0.3f + (float)r.NextDouble() * 0.12f);
                    c.AddComponent<MeshFilter>().sharedMesh = shard;
                    MeshRenderer mr = c.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    c.isStatic = true;
                }
            }
            foreach (Vector3 lp in new[] { new Vector3(-9f, 3.6f, o), new Vector3(-o, 3.6f, 7f) })
            {
                GameObject lg = new GameObject("Kristal Isigi");
                lg.transform.SetParent(g.transform, false);
                lg.transform.localPosition = lp;
                Light l = lg.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.4f, 0.62f, 1f);
                l.intensity = 2.2f;
                l.range = 6f;
                l.shadows = LightShadows.None;
            }
        }

        // Tavanın karanlığından sarkan ağır zincirler: arka duvar boyunca ve yan duvarların üstünde.
        private static void Chains(GameObject parent, float half)
        {
            GameObject g = new GameObject("Zincirler");
            g.transform.SetParent(parent.transform, false);
            Material iron = ArtGen.Mat("Demir", new Color(0.1f, 0.1f, 0.11f), 0.45f, 0.7f);
            Mesh link = ArtGen.SaveMesh(ArtGen.ChainLink(0.34f, 0.2f, 0.035f), CliffFolder + "ZincirHalka.asset");
            float o = half + WallDepth * 0.5f;
            // x, z, alt uç yüksekliği
            Vector3[] hangs =
            {
                new Vector3(-11.5f, o - 0.9f, 4.8f), new Vector3(-2.2f, o - 0.7f, 6.2f), new Vector3(10.4f, o - 0.9f, 4.2f),
                new Vector3(-o + 0.8f, -6f, 5.6f), new Vector3(o - 0.8f, 2.5f, 5.0f),
            };
            for (int i = 0; i < hangs.Length; i++)
            {
                Mesh chain = ChainMesh(link, 18f - hangs[i].z, 0.34f, i);
                chain = ArtGen.SaveMesh(chain, CliffFolder + "Zincir_" + i + ".asset");
                GameObject c = new GameObject("Zincir " + i);
                c.transform.SetParent(g.transform, false);
                c.transform.localPosition = new Vector3(hangs[i].x, hangs[i].z, hangs[i].y);
                c.AddComponent<MeshFilter>().sharedMesh = chain;
                MeshRenderer mr = c.AddComponent<MeshRenderer>();
                mr.sharedMaterial = iron;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                c.isStatic = true;
            }
        }

        // halkaları üst üste dizip tek meshe birleştirir; her halka bir öncekine 90° dik
        private static Mesh ChainMesh(Mesh link, float length, float linkLength, int seed)
        {
            float step = linkLength * 0.72f;
            int count = Mathf.CeilToInt(length / step);
            List<CombineInstance> parts = new List<CombineInstance>(count);
            float twist = seed * 23f;
            for (int k = 0; k < count; k++)
            {
                Matrix4x4 m = Matrix4x4.TRS(new Vector3(0f, k * step + linkLength * 0.5f, 0f),
                    Quaternion.Euler(0f, twist + (k % 2 == 0 ? 0f : 90f), 0f), Vector3.one);
                parts.Add(new CombineInstance { mesh = link, transform = m });
            }
            Mesh chain = new Mesh { name = "Zincir_" + seed };
            chain.CombineMeshes(parts.ToArray(), true, true);
            chain.RecalculateBounds();
            return chain;
        }

        private static GameObject Cliff(GameObject parent, string name, Mesh mesh, Vector3 pos, Vector3 scale, float yaw, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }
    }
}
