using System;
using UnityEngine;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Aşama 0, Oda 2: kor/lav mağarası. B mobları burada doğar; boss C odaya dağılmış taşlar
    // hâlinde bekler, sonra toplanıp dirilir. Oyun alanı bazalt bir ada: arkada lav nehri ve
    // şelale, sağda lav kanalı, solda duvar dibinde dar lav yarığı ve Oda 1'den gelen, oyuncu
    // geçince çöken tünel ağzı, önde alçak kayalar (kamera önden baktığı için).
    // Çarpışma görünmez kutularla yapılır; görünmez sınırların hepsi lav kıyısına denk gelir.
    public static class Oda2Environment
    {
        public const float HalfX = 14f;        // oyun alanı x: -14 … 14
        public const float Front = -14f;       // oyun alanı z: -14 … 11
        public const float Back = 11f;
        private const float BankZ = 11.6f;     // zeminin lav nehrine indiği kıyı
        private const float RightBankX = 14.6f; // zeminin sağdaki lav kanalına indiği kıyı
        private const float LeftBankX = -14.6f; // zeminin soldaki lav yarığına indiği kıyı
        private const float LavaY = -0.4f;

        public static readonly Vector3 PlayerSpawn = new Vector3(-11f, 0f, -3f);

        // büyük dekorun kapladığı alanlar (x, z, yarıçap): B'nin doğma noktası bunlardan kaçınacak
        public static readonly Vector3[] Obstacles =
        {
            new Vector3(-11.5f, 8.5f, 2.6f), new Vector3(11.8f, 9.2f, 2.2f),       // arka köşe sütun öbekleri
            new Vector3(11.5f, -11.5f, 1.8f), new Vector3(-11.8f, -9.5f, 1.5f),    // ön köşe sütunları
            new Vector3(-12.6f, 3.6f, 1.6f),                                        // sol kaya öbeği
        };

        // boss C'nin dağılmış taşları (x, z, boyut, dönüş). Uyanınca bunlar toplanır.
        public static readonly Vector4[] CStones =
        {
            new Vector4(-7.5f, 7.2f, 1.0f, 20f), new Vector4(-3f, 9f, 0.8f, 140f), new Vector4(2f, 7.8f, 1.1f, 260f),
            new Vector4(6.6f, 8.8f, 0.75f, 75f), new Vector4(8.8f, 4.6f, 0.9f, 200f), new Vector4(-9.2f, 1.8f, 0.7f, 310f),
            new Vector4(-4.6f, 4f, 0.6f, 95f), new Vector4(4f, 4.2f, 0.65f, 170f), new Vector4(7.2f, -4.4f, 0.7f, 30f),
            new Vector4(-5.2f, -6.8f, 0.6f, 240f), new Vector4(1.2f, -9.6f, 0.55f, 120f),
        };

        public static void Build()
        {
            LavKit.Prepare(FloorHeat);
            GameObject root = new GameObject("Oda 2");
            Random rng = new Random(23);

            BuildColliders(root);
            LavKit.Lighting();
            BuildGround(root);
            BuildLava(root);
            BuildCaveWalls(root, rng);
            BuildLights(root);
            BuildLandmarks(root);
            BuildCStones(root);
            BuildRubble(root, rng);
            BuildEmbers(root);
            LavKit.Volume();
        }

        // Zemin çatlaklarının yandığı yerler: lav kıyısına yaklaştıkça ve C'nin taşlarının dibinde.
        // C'nin taşları zemini ısıtır: oyuncu uyuyan boss'un nerede olduğunu çatlaklardan sezer.
        private static float FloorHeat(float x, float z)
        {
            float toLava = Mathf.Min(BankZ - z, Mathf.Min(RightBankX - x, x - LeftBankX));
            float heat = Mathf.Clamp01(1f - (toLava - 0.4f) / 4f);
            foreach (Vector4 c in CStones)
            {
                float d = Mathf.Sqrt((x - c.x) * (x - c.x) + (z - c.y) * (z - c.y));
                heat = Mathf.Max(heat, Mathf.Clamp01(1f - (d - c.z * 0.5f) / (1.6f + c.z)) * 0.9f);
            }
            return heat;
        }

        // ---------------- çarpışma ----------------

        private static void BuildColliders(GameObject root)
        {
            GameObject col = new GameObject("Carpisma");
            col.transform.SetParent(root.transform, false);
            float w = HalfX * 2f + 4f;
            float zc = (Front + Back) * 0.5f, zl = Back - Front + 4f;
            Box(col, "Zemin", new Vector3(0f, -0.5f, zc), new Vector3(w, 1f, zl));
            Box(col, "Sinir Arka (lav nehri)", new Vector3(0f, 1.5f, Back + 0.5f), new Vector3(w, 3f, 1f));
            Box(col, "Sinir On", new Vector3(0f, 1.5f, Front - 0.5f), new Vector3(w, 3f, 1f));
            Box(col, "Sinir Sol", new Vector3(-HalfX - 0.5f, 1.5f, zc), new Vector3(1f, 3f, zl));
            Box(col, "Sinir Sag (lav kanali)", new Vector3(HalfX + 0.5f, 1.5f, zc), new Vector3(1f, 3f, zl));
        }

        // ---------------- zemin ve lav ----------------

        private static void BuildGround(GameObject root)
        {
            GameObject g = new GameObject("Zemin");
            g.transform.SetParent(root.transform, false);
            LavKit.Floor(g, LeftBankX, RightBankX, -20f, BankZ, "Oda2Zemin");
            LavKit.Bank(g, "Kiyi Arka", new Vector3(LeftBankX, 0f, BankZ), new Vector3(RightBankX, 0f, BankZ), 0.7f, "Oda2KiyiArka");
            LavKit.Bank(g, "Kiyi Sag", new Vector3(RightBankX, 0f, BankZ), new Vector3(RightBankX, 0f, -20f), 0.7f, "Oda2KiyiSag");
            LavKit.Bank(g, "Kiyi Sol", new Vector3(LeftBankX, 0f, -20f), new Vector3(LeftBankX, 0f, BankZ), 0.7f, "Oda2KiyiSol");
        }

        private static void BuildLava(GameObject root)
        {
            GameObject g = new GameObject("Lav");
            g.transform.SetParent(root.transform, false);
            // arkada soldan sağa akan nehir, sağda nehre dökülen kanal
            // uçlar yan uçurumların arkasında kalır
            LavKit.LavaSurface(g, "Lav Nehri", -20.5f, 23f, BankZ, 21f, LavaY, new Vector2(0.012f, 0.003f), "Oda2LavNehri");
            LavKit.LavaSurface(g, "Lav Kanali", RightBankX, 21f, -20f, BankZ, LavaY, new Vector2(0.003f, -0.011f), "Oda2LavKanali");
            // sol duvar dibinde dar yarık: sınır burada da lavın kıyısı, nehre bağlanır
            LavKit.LavaSurface(g, "Lav Yarigi", -18.5f, LeftBankX, -20f, BankZ, LavaY, new Vector2(-0.002f, 0.009f), "Oda2LavYarigi");
            // kıyı boyunca lavın içine düşmüş, yarı batık kayalar: düz kıyı çizgisini kırar
            Random r = new Random(91);
            for (float x = -20f; x < RightBankX + 1f; x += 0.9f + (float)r.NextDouble() * 1.6f)
                LavKit.Rock(g, "Batik Kaya", r.Next(LavKit.RockCount), new Vector3(x, LavaY - 0.12f, BankZ + 0.25f + (float)r.NextDouble() * 0.9f), 0.45f + (float)r.NextDouble() * 0.6f, (float)r.NextDouble() * 360f, false);
            for (float z = -19f; z < BankZ; z += 0.9f + (float)r.NextDouble() * 1.6f)
                LavKit.Rock(g, "Batik Kaya", r.Next(LavKit.RockCount), new Vector3(RightBankX + 0.25f + (float)r.NextDouble() * 0.9f, LavaY - 0.12f, z), 0.45f + (float)r.NextDouble() * 0.6f, (float)r.NextDouble() * 360f, false);
            for (float z = -19f; z < BankZ; z += 1.1f + (float)r.NextDouble() * 1.8f)
            {
                if (z > -6.5f && z < 0.5f) continue;   // tünel ağzında çöküntü var
                LavKit.Rock(g, "Batik Kaya", r.Next(LavKit.RockCount), new Vector3(LeftBankX - 0.25f - (float)r.NextDouble() * 0.7f, LavaY - 0.12f, z), 0.4f + (float)r.NextDouble() * 0.5f, (float)r.NextDouble() * 360f, false);
            }
            // arka duvardan dökülen şelale
            LavKit.LavaFall(g, new Vector3(4f, 0f, 18.6f), 2.6f, 7.5f, LavaY);
        }

        // ---------------- mağara duvarları ----------------

        private static void BuildCaveWalls(GameObject root, Random r)
        {
            GameObject g = new GameObject("Magara Duvarlari");
            g.transform.SetParent(root.transform, false);
            int n = 0;
            // arka: lav nehrinin ardında iki sıra yüksek kaya
            for (float x = -26f; x <= 26f; x += 3.4f)
            {
                float jitter = (float)(r.NextDouble() - 0.5) * 1.2f;
                LavKit.Cliff(g, "Arka Ic " + n, n, new Vector3(x + jitter, LavaY, 20.6f + (float)r.NextDouble() * 0.8f), 3.6f + (float)r.NextDouble(), 4.5f + (float)r.NextDouble() * 2.5f, (float)r.NextDouble() * 360f, 1f);
                LavKit.Cliff(g, "Arka Dis " + n, n + 2, new Vector3(x + 1.7f, LavaY, 23.5f + (float)r.NextDouble()), 4.5f, 8f + (float)r.NextDouble() * 3f, (float)r.NextDouble() * 360f, 1f);
                n++;
            }
            // sağ: kanalın ardında, öne doğru alçalan kayalar
            for (float z = -18f; z <= 19f; z += 3.2f)
            {
                float t = Mathf.InverseLerp(-18f, 19f, z);
                float h = Mathf.Lerp(2.2f, 6f, t) + (float)r.NextDouble() * 1.5f;
                LavKit.Cliff(g, "Sag " + n, n, new Vector3(21.6f + (float)r.NextDouble() * 0.8f, LavaY, z + (float)(r.NextDouble() - 0.5)), 3.8f, h, (float)r.NextDouble() * 360f, 1f);
                n++;
            }
            // sol: duvar; z −5,6 … −0,4 arasında Oda 1'e açılan tünel ağzı
            for (float z = -18f; z <= 19f; z += 3.2f)
            {
                if (z > -7.5f && z < 1.5f) continue;
                float t = Mathf.InverseLerp(-18f, 19f, z);
                float h = Mathf.Lerp(2f, 5.5f, t) + (float)r.NextDouble() * 1.5f;
                LavKit.Cliff(g, "Sol " + n, n, new Vector3(-17.4f - (float)r.NextDouble() * 0.8f, 0f, z + (float)(r.NextDouble() - 0.5)), 3.8f, h, (float)r.NextDouble() * 360f, 0.6f);
                n++;
            }
            // tünelin iki yan duvarı ve üstü kapatan kaya
            for (int i = 0; i < 3; i++)
            {
                LavKit.Cliff(g, "Tunel Sag " + i, i, new Vector3(-17.6f - i * 3f, 0f, -7.2f), 3.4f, 4f + i * 0.5f, i * 70f, 0.6f);
                LavKit.Cliff(g, "Tunel Sol " + i, i + 2, new Vector3(-17.6f - i * 3f, 0f, 1.2f), 3.4f, 4.4f + i * 0.5f, i * 50f + 20f, 0.6f);
            }
            LavKit.Cliff(g, "Tunel Ustu", 4, new Vector3(-21.5f, 3.2f, -3f), 5f, 3f, 90f, 0f);
            // oyuncu girince tünel ağzı çöker: yarığın içine yığılmış iri kayalar ağzı kapatır
            Random c = new Random(97);
            for (int i = 0; i < 6; i++)
            {
                float z = -5.6f + i * 1.05f;
                LavKit.Rock(g, "Cokuntu Taban " + i, c.Next(LavKit.RockCount), new Vector3(-16.4f - (float)c.NextDouble() * 0.6f, LavaY - 0.2f, z), 1.5f + (float)c.NextDouble() * 0.6f, (float)c.NextDouble() * 360f, false);
                LavKit.Rock(g, "Cokuntu Arka " + i, c.Next(LavKit.RockCount), new Vector3(-17.8f - (float)c.NextDouble() * 0.6f, LavaY - 0.2f, z + 0.4f), 1.8f + (float)c.NextDouble() * 0.6f, (float)c.NextDouble() * 360f, false);
            }
            for (int i = 0; i < 4; i++)
                LavKit.Rock(g, "Cokuntu Ust " + i, c.Next(LavKit.RockCount), new Vector3(-17.2f - (float)c.NextDouble() * 0.5f, 0.7f + (float)c.NextDouble() * 0.5f, -5f + i * 1.5f), 1.2f + (float)c.NextDouble() * 0.5f, (float)c.NextDouble() * 360f, false);
            // kıyıya sekmiş birkaç parça
            for (int i = 0; i < 5; i++)
                LavKit.Rock(g, "Cokuntu Parca " + i, c.Next(LavKit.RockCount), new Vector3(-13.9f + (float)c.NextDouble() * 1.2f, 0f, -5.5f + (float)c.NextDouble() * 5f), 0.18f + (float)c.NextDouble() * 0.2f, (float)c.NextDouble() * 360f, false);
            // ön: kamerayı kapatmayan alçak kayalar
            for (float x = -22f; x <= 20f; x += 2.6f)
            {
                LavKit.Cliff(g, "On " + n, n, new Vector3(x + (float)(r.NextDouble() - 0.5), 0f, -16.4f - (float)r.NextDouble() * 0.8f), 2.8f + (float)r.NextDouble(), 0.7f + (float)r.NextDouble() * 0.9f, (float)r.NextDouble() * 360f, 0.4f);
                n++;
            }
        }

        // ---------------- ışık ----------------

        private static void BuildLights(GameObject root)
        {
            GameObject g = new GameObject("Isiklar");
            g.transform.SetParent(root.transform, false);
            // lav nehri ve kanalı ortamı aşağıdan ısıtır
            // nehrin üstünde, kıyı ile uçurum arasında: hem zemini hem uçurum yüzünü aydınlatır
            foreach (float x in new[] { -20f, -11f, -2f, 11f, 20f })
                LavKit.LavaLight(g, "Nehir Isigi", new Vector3(x, 1.4f, 16f), 22f, 13f);
            foreach (float z in new[] { -12f, -3f, 6f })
                LavKit.LavaLight(g, "Kanal Isigi", new Vector3(18.2f, 1.2f, z), 15f, 10f);
            LavKit.LavaLight(g, "Tunel Isigi", new Vector3(-21f, 1.4f, -3f), 4f, 7f);
            LavKit.LavaLight(g, "Giris Isigi", new Vector3(-12.5f, 3f, -3f), 7f, 9f);
            // sol yarık: sol uçurumu ve çöken tünel ağzını aşağıdan aydınlatır
            foreach (float z in new[] { -13f, -3f, 6f })
                LavKit.LavaLight(g, "Yarik Isigi", new Vector3(-15.9f, 0.8f, z), 9f, 7f);

            // tavandaki baca: savaşın döndüğü orta alanı sıcak bir ışıkla aydınlatır
            GameObject vent = new GameObject("Baca Isigi");
            vent.transform.SetParent(g.transform, false);
            vent.transform.localPosition = new Vector3(0f, 11f, -1f);
            vent.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Light s = vent.AddComponent<Light>();
            s.type = LightType.Spot;
            s.color = new Color(1f, 0.8f, 0.64f);
            s.intensity = 70f;
            s.range = 15f;
            s.spotAngle = 78f;
            s.innerSpotAngle = 30f;
            s.shadows = LightShadows.Soft;
        }

        // ---------------- büyük dekor ----------------

        // ağırlık kenarlarda; orta alan savaş ve C'nin taşları için boş kalır
        private static void BuildLandmarks(GameObject root)
        {
            GameObject g = new GameObject("Dekor");
            g.transform.SetParent(root.transform, false);
            LavKit.BasaltCluster(g, "Bazalt Sol Arka", new Vector3(-11.5f, 0f, 8.5f), 0.48f, 4.6f, 10, 71, true);
            LavKit.BasaltCluster(g, "Bazalt Sag Arka", new Vector3(11.8f, 0f, 9.2f), 0.45f, 3.8f, 7, 72, true);
            LavKit.BasaltCluster(g, "Bazalt Sag On", new Vector3(11.5f, 0f, -11.5f), 0.42f, 2.2f, 5, 73, true);
            LavKit.BasaltCluster(g, "Bazalt Sol On", new Vector3(-11.8f, 0f, -9.5f), 0.4f, 1.6f, 4, 74, true);
            // tünel ağzını çerçeveleyen iki sütun
            LavKit.BasaltCluster(g, "Tunel Sutunu 1", new Vector3(-15.4f, 0f, -6.2f), 0.45f, 3.4f, 3, 75, true);
            LavKit.BasaltCluster(g, "Tunel Sutunu 2", new Vector3(-15.4f, 0f, 0.2f), 0.45f, 3.1f, 3, 76, true);
            // sol duvar dibinde iri kaya öbeği
            LavKit.Rock(g, "Sol Iri 1", 2, new Vector3(-12.9f, 0f, 3.9f), 1.6f, 30f, true);
            LavKit.Rock(g, "Sol Iri 2", 5, new Vector3(-11.6f, 0f, 2.9f), 1.0f, 150f, true);
            LavKit.Rock(g, "Sol Iri 3", 7, new Vector3(-13.6f, 0f, 2.2f), 0.8f, 260f, false);
            // nehir kıyısında kıyı taşları: lavın önünde kara siluet
            Random r = new Random(81);
            // sık ve yarı gömülü: kıyının düz kenarını kırar
            for (float x = -24f; x < RightBankX + 0.5f; x += 0.6f + (float)r.NextDouble() * 0.8f)
            {
                float s = 0.4f + (float)r.NextDouble() * 0.7f;
                LavKit.Rock(g, "Kiyi Tasi", r.Next(LavKit.RockCount), new Vector3(x, -0.18f, BankZ - 0.1f + (float)(r.NextDouble() - 0.5) * 0.6f), s, (float)r.NextDouble() * 360f, false);
            }
            for (float z = -19f; z < BankZ; z += 0.6f + (float)r.NextDouble() * 0.8f)
            {
                float s = 0.4f + (float)r.NextDouble() * 0.65f;
                LavKit.Rock(g, "Kanal Kiyi Tasi", r.Next(LavKit.RockCount), new Vector3(RightBankX - 0.1f + (float)(r.NextDouble() - 0.5) * 0.6f, -0.18f, z), s, (float)r.NextDouble() * 360f, false);
            }
            for (float z = -19f; z < BankZ; z += 0.6f + (float)r.NextDouble() * 0.8f)
            {
                float s = 0.4f + (float)r.NextDouble() * 0.65f;
                LavKit.Rock(g, "Yarik Kiyi Tasi", r.Next(LavKit.RockCount), new Vector3(LeftBankX + 0.1f + (float)(r.NextDouble() - 0.5) * 0.6f, -0.18f, z), s, (float)r.NextDouble() * 360f, false);
            }
        }

        private static void BuildCStones(GameObject root)
        {
            GameObject g = new GameObject("Boss C Taslari");
            g.transform.SetParent(root.transform, false);
            for (int i = 0; i < CStones.Length; i++)
                LavKit.CStone(g, i, new Vector3(CStones[i].x, 0f, CStones[i].y), CStones[i].z, CStones[i].w);
        }

        private static void BuildRubble(GameObject root, Random r)
        {
            GameObject g = new GameObject("Moloz");
            g.transform.SetParent(root.transform, false);
            int placed = 0, embers = 0, guard = 0;
            while ((placed < 90 || embers < 22) && guard++ < 4000)
            {
                Vector3 p;
                double pick = r.NextDouble();
                float inset = 0.25f + (float)r.NextDouble() * 1.4f;
                float alongX = -HalfX + 0.4f + (float)r.NextDouble() * (HalfX * 2f - 0.8f);
                float alongZ = Front + 0.4f + (float)r.NextDouble() * (Back - Front - 0.8f);
                if (pick < 0.25) p = new Vector3(-HalfX + inset, 0f, alongZ);
                else if (pick < 0.45) p = new Vector3(HalfX - inset, 0f, alongZ);
                else if (pick < 0.65) p = new Vector3(alongX, 0f, Back - inset);
                else if (pick < 0.72) p = new Vector3(alongX, 0f, Front + inset);
                else p = new Vector3(alongX, 0f, alongZ);
                if (Blocked(p)) continue;
                if (embers < 22 && r.NextDouble() < 0.25)
                {
                    LavKit.Ember(g, embers++, p, 0.08f + (float)r.NextDouble() * 0.12f, (float)r.NextDouble() * 360f);
                    continue;
                }
                if (placed >= 90) continue;
                float size = 0.12f + (float)Math.Pow(r.NextDouble(), 2.2) * 0.4f;
                LavKit.Rock(g, "Kirinti " + placed, r.Next(LavKit.RockCount), p, size, (float)r.NextDouble() * 360f, false);
                placed++;
            }
        }

        // kırıntılar büyük dekora, C'nin taşlarına ve oyuncunun giriş alanına düşmesin
        private static bool Blocked(Vector3 p)
        {
            foreach (Vector3 o in Obstacles)
                if (Near(p, new Vector3(o.x, 0f, o.y), o.z)) return true;
            foreach (Vector4 c in CStones)
                if (Near(p, new Vector3(c.x, 0f, c.y), c.z * 1.4f)) return true;
            return Near(p, PlayerSpawn, 2f);
        }

        private static bool Near(Vector3 a, Vector3 b, float r) { return (a - b).sqrMagnitude < r * r; }

        private static void BuildEmbers(GameObject root)
        {
            GameObject g = new GameObject("Kivilcimlar");
            g.transform.SetParent(root.transform, false);
            LavKit.Embers(g, "Nehir Kivilcimlari", new Vector3(0f, LavaY + 0.1f, 15.5f), new Vector2(46f, 6f), 45f, 1.3f);
            LavKit.Embers(g, "Kanal Kivilcimlari", new Vector3(17.6f, LavaY + 0.1f, -3f), new Vector2(5f, 26f), 14f, 1.1f);
            LavKit.Embers(g, "Yarik Kivilcimlari", new Vector3(-16.3f, LavaY + 0.1f, -4f), new Vector2(2.6f, 30f), 10f, 1f);
            LavKit.Embers(g, "Oda Kivilcimlari", new Vector3(0f, 0.4f, -1.5f), new Vector2(HalfX * 2f, Back - Front), 5f, 0.4f);
        }

        private static void Box(GameObject parent, string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            BoxCollider c = go.AddComponent<BoxCollider>();
            c.size = size;
            go.isStatic = true;
        }
    }
}
