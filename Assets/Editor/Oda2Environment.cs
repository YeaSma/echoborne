using System;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Aşama 0, Oda 2: kor/lav mağarası. B mobları burada doğar; boss C odaya dağılmış taşlar
    // hâlinde bekler, sonra toplanıp dirilir. Oyun alanı bazalt bir ada: arkada lav nehri ve
    // şelale, sağda lav kanalı, solda duvar dibinde dar lav yarığı ve Oda 1'den inen merdiven
    // (StairGate: oyuncu girince kapanır, boss ölünce açılır), önde alçak kayalar (kamera önden baktığı için).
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

        // merdiven: yarığın üstünden geçip sol duvarın içine çıkar. Oyuncu başında başlar, Entry'den odaya girer
        private const float StairZ = -3f, StairWidth = 3.2f, StepRise = 0.3f, StepRun = 0.6f;
        private const int Steps = 12;
        private const float StairTop = Steps * StepRise;
        public static readonly Vector3 PlayerSpawn = new Vector3(-22.6f, StairTop, StairZ);
        public static readonly Vector3 Entry = new Vector3(-11f, 0f, StairZ);

        // büyük dekorun kapladığı alanlar (x, z, yarıçap): B'nin doğma noktası bunlardan kaçınacak
        public static readonly Vector3[] Obstacles =
        {
            new Vector3(-11.5f, 8.5f, 2.6f), new Vector3(11.8f, 9.2f, 2.2f),       // arka köşe sütun öbekleri
            new Vector3(11.5f, -11.5f, 1.8f), new Vector3(-11.8f, -9.5f, 1.5f),    // ön köşe sütunları
            new Vector3(-13.6f, 4.6f, 3.2f),                                        // soldaki katlı, lav akan kaya
            new Vector3(4.5f, -10.2f, 4.1f),                                        // lav havuzu
        };

        // sağ önde zemine oyulmuş lav havuzu; ortasında iki katlı kaya (Emre'nin çizimi, 2026-12-13)
        private static readonly LavKit.PoolShape Pool = new LavKit.PoolShape
        {
            Center = new Vector3(4.5f, 0f, -10.2f), RadiusX = 3.8f, RadiusZ = 3.1f, Wobble = 0.1f, Phase = 2.2f,
        };

        // boss C'nin dirildiği yer: arka orta
        public static readonly Vector3 BossSpot = new Vector3(0f, 0f, 5f);

        // boss C'nin taşlarının yattığı yerler (x, z, boyut, dönüş). Uyanınca bunlardan toplanır (Golem.scatter).
        public static readonly Vector4[] CStones =
        {
            new Vector4(-7.5f, 7.2f, 1.0f, 20f), new Vector4(-3f, 9f, 0.8f, 140f), new Vector4(2f, 7.8f, 1.1f, 260f),
            new Vector4(6.6f, 8.8f, 0.75f, 75f), new Vector4(8.8f, 4.6f, 0.9f, 200f), new Vector4(-9.2f, 1.8f, 0.7f, 310f),
            new Vector4(-4.6f, 4f, 0.6f, 95f), new Vector4(4f, 4.2f, 0.65f, 170f), new Vector4(7.2f, -4.4f, 0.7f, 30f),
            new Vector4(-5.2f, -6.8f, 0.6f, 240f), new Vector4(-1.6f, -10.6f, 0.55f, 120f),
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
            BuildRubble(root, rng);
            BuildEmbers(root);
            LavKit.Volume();
            ArrowBounds.Apply("Oda2");
        }

        // Zemin çatlaklarının yandığı yerler: lav kıyısına yaklaştıkça ve C'nin taşlarının dibinde.
        // C'nin taşları zemini ısıtır: oyuncu uyuyan boss'un nerede olduğunu çatlaklardan sezer.
        private static float FloorHeat(float x, float z)
        {
            float toLava = Mathf.Min(BankZ - z, Mathf.Min(RightBankX - x, x - LeftBankX));
            toLava = Mathf.Min(toLava, Mathf.Max(0f, Pool.Distance(x, z)) * 1.5f); // havuzun çevresi daha dar yanar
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
            // sol sınır, ortasında merdivenin genişliği kadar boşluk; boşluğu StairGate'in kapısı kapatır
            float stairFront = StairZ - StairWidth * 0.5f, stairBack = StairZ + StairWidth * 0.5f;
            float z0 = zc - zl * 0.5f, z1 = zc + zl * 0.5f;
            Box(col, "Sinir Sol On", new Vector3(-HalfX - 0.5f, 1.5f, (z0 + stairFront) * 0.5f), new Vector3(1f, 3f, stairFront - z0));
            Box(col, "Sinir Sol Arka", new Vector3(-HalfX - 0.5f, 1.5f, (z1 + stairBack) * 0.5f), new Vector3(1f, 3f, z1 - stairBack));
            // merdivenin eğimi, sahanlığı ve yan duvarları
            float rampLength = Steps * StepRun, slope = Mathf.Atan2(StairTop, rampLength);
            float footX = LeftBankX + 0.3f;   // eğim basamakların ortasından geçsin
            Vector3 up = new Vector3(Mathf.Sin(slope), Mathf.Cos(slope), 0f);
            GameObject ramp = Box(col, "Merdiven Egimi", new Vector3(footX - rampLength * 0.5f, StairTop * 0.5f, StairZ) - up * 0.5f,
                new Vector3(rampLength / Mathf.Cos(slope), 1f, StairWidth));
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, -slope * Mathf.Rad2Deg);
            float topEnd = -25.4f, topStart = footX - rampLength;
            Box(col, "Merdiven Sahanligi", new Vector3((topStart + topEnd) * 0.5f, StairTop - 0.5f, StairZ), new Vector3(topStart - topEnd + 0.1f, 1f, StairWidth));
            float sideX = (-HalfX + topEnd) * 0.5f, sideW = -HalfX - topEnd;
            Box(col, "Merdiven Yan On", new Vector3(sideX, 4.5f, stairFront - 0.3f), new Vector3(sideW, 9f, 0.6f));
            Box(col, "Merdiven Yan Arka", new Vector3(sideX, 4.5f, stairBack + 0.3f), new Vector3(sideW, 9f, 0.6f));
            Box(col, "Merdiven Sonu", new Vector3(topEnd - 0.3f, StairTop + 2f, StairZ), new Vector3(0.6f, 6f, StairWidth));
            Box(col, "Sinir Sag (lav kanali)", new Vector3(HalfX + 0.5f, 1.5f, zc), new Vector3(1f, 3f, zl));
        }

        // ---------------- zemin ve lav ----------------

        private static void BuildGround(GameObject root)
        {
            GameObject g = new GameObject("Zemin");
            g.transform.SetParent(root.transform, false);
            LavKit.FloorWithPool(g, LeftBankX, RightBankX, -20f, BankZ, Pool, "Oda2Zemin");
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
                if (z > -6.5f && z < 0.5f) continue;   // merdiven buradan geçiyor
                LavKit.Rock(g, "Batik Kaya", r.Next(LavKit.RockCount), new Vector3(LeftBankX - 0.25f - (float)r.NextDouble() * 0.7f, LavaY - 0.12f, z), 0.4f + (float)r.NextDouble() * 0.5f, (float)r.NextDouble() * 360f, false);
            }
            GameObject pool = LavKit.SunkenPool(g, Pool, LavaY, 61);
            LavKit.Tier(pool, "Havuz Kayasi Alt", new Vector3(4.6f, LavaY - 0.2f, -10.4f), 2.7f, 1.95f, 1.5f, 62, false);
            LavKit.Tier(pool, "Havuz Kayasi Ust", new Vector3(5.2f, 0.95f, -10.2f), 1.3f, 1f, 1.1f, 63, false);
            LavKit.LedgeRocks(pool, new Vector3(4.6f, 1.15f, -10.4f), 1.95f, 1.35f, 130f, 250f, 4, 0.5f, 73);
            LavKit.LedgeRocks(pool, new Vector3(4.6f, LavaY, -10.4f), 2.75f, 2f, 0f, 360f, 9, 0.7f, 74);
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
            // sol: duvar; z −5,6 … −0,4 arasında Oda 1'den inen merdiven
            for (float z = -18f; z <= 19f; z += 3.2f)
            {
                if (z > -7.5f && z < 1.5f) continue;
                float t = Mathf.InverseLerp(-18f, 19f, z);
                float h = Mathf.Lerp(2f, 5.5f, t) + (float)r.NextDouble() * 1.5f;
                LavKit.Cliff(g, "Sol " + n, n, new Vector3((z > 1.5f && z < 10f ? -20f : -17.4f) - (float)r.NextDouble() * 0.8f, 0f, z + (float)(r.NextDouble() - 0.5)), 3.8f, h, (float)r.NextDouble() * 360f, 0.6f);
                n++;
            }
            // tünelin iki yan duvarı ve üstü kapatan kaya
            for (int i = 0; i < 3; i++)
            {
                LavKit.Cliff(g, "Tunel Sag " + i, i, new Vector3(-17.6f - i * 3f, 0f, -7.2f), 3.4f, 4f + i * 0.5f, i * 70f, 0.6f);
                LavKit.Cliff(g, "Tunel Sol " + i, i + 2, new Vector3(-17.6f - i * 3f, 0f, 1.2f), 3.4f, 4.4f + i * 0.5f, i * 50f + 20f, 0.6f);
            }
            // merdivenin başındaki ağız: iki yanı ve üstü kaya, içi karanlık
            LavKit.Cliff(g, "Tunel Ustu", 4, new Vector3(-26f, StairTop + 3.1f, StairZ), 5.5f, 3f, 90f, 0f);
            LavKit.Cliff(g, "Agiz On", 1, new Vector3(-25.8f, StairTop - 1f, StairZ - 2.9f), 2.8f, 4.6f, 40f, 0f);
            LavKit.Cliff(g, "Agiz Arka", 3, new Vector3(-25.8f, StairTop - 1f, StairZ + 2.9f), 2.8f, 5f, 110f, 0f);
            LavKit.Stairs(g, new Vector3(LeftBankX, 0f, StairZ), Steps, StepRise, StepRun, StairWidth, 6, 80);
            Random c = new Random(97);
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
            LavKit.LavaLight(g, "Merdiven Isigi", new Vector3(-19.5f, 5.2f, StairZ), 7f, 8f);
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
            // merdivenin ayağını çerçeveleyen iki sütun
            LavKit.BasaltCluster(g, "Tunel Sutunu 1", new Vector3(-15.4f, 0f, -6.2f), 0.45f, 3.4f, 3, 75, true);
            LavKit.BasaltCluster(g, "Tunel Sutunu 2", new Vector3(-15.4f, 0f, 0.2f), 0.45f, 3.1f, 3, 76, true);
            BuildLavaRock(g);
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
                if (Mathf.Abs(z - StairZ) < StairWidth * 0.5f + 0.3f) continue;   // merdivenin ayağı açık
                LavKit.Rock(g, "Yarik Kiyi Tasi", r.Next(LavKit.RockCount), new Vector3(LeftBankX + 0.1f + (float)(r.NextDouble() - 0.5) * 0.6f, -0.18f, z), s, (float)r.NextDouble() * 360f, false);
            }
        }

        // solda üç katlı büyük kaya: tepesindeki gölden taşan lav basamaklardan inip yarığa dökülür
        private static void BuildLavaRock(GameObject parent)
        {
            GameObject g = new GameObject("Katli Lav Kayasi");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = new Vector3(-15f, 0f, 6f);
            g.transform.localRotation = Quaternion.LookRotation(new Vector3(-0.6f, 0f, 0.8f)); // akış odaya ve kameraya bakar
            LavKit.Tier(g, "Sol Kaya Alt", new Vector3(0f, -0.5f, 0f), 3.3f, 2.9f, 1.9f, 64, true);
            LavKit.Tier(g, "Sol Kaya Orta", new Vector3(0.3f, 1.2f, 0.6f), 2.4f, 2f, 1.8f, 65, false);
            LavKit.Tier(g, "Sol Kaya Ust", new Vector3(-0.1f, 2.8f, 1.1f), 1.6f, 1.3f, 1.9f, 66, false);
            // kırıklar akıntının geçtiği önü (-90°) boş bırakır
            LavKit.LedgeRocks(g, new Vector3(0f, 1.35f, 0.1f), 2.4f, 2.1f, -62f, 60f, 5, 0.9f, 67);
            LavKit.LedgeRocks(g, new Vector3(0f, 1.35f, 0.1f), 2.4f, 2.1f, 150f, 242f, 4, 1.0f, 68);
            LavKit.LedgeRocks(g, new Vector3(0.3f, 2.95f, 0.7f), 1.75f, 1.45f, -55f, 30f, 3, 0.75f, 69);
            LavKit.LedgeRocks(g, new Vector3(0.3f, 2.95f, 0.7f), 1.75f, 1.45f, 170f, 238f, 3, 0.75f, 70);
            LavKit.LedgeRocks(g, new Vector3(0f, 0f, 0f), 3.3f, 3f, -60f, 10f, 4, 1.1f, 71);
            LavKit.LedgeRocks(g, new Vector3(-0.5f, 0f, -3.3f), 1.5f, 1.1f, 200f, 350f, 6, 0.45f, 72);
            LavKit.TierFall(g, 0f, 0.9f, 1.5f, 4.76f, "SolKayaAkinti");
            LavKit.LavaPatch(g, "Tepe Golu", new Vector3(-0.1f, 4.75f, 1.15f), 0.9f, 20f, 1);
            LavKit.LavaPatch(g, "Dip Golu", new Vector3(-0.5f, 0.03f, -3.3f), 1.5f, 40f, 2);
            // dipteki göle basılmaz
            CapsuleCollider block = new GameObject("Sinir (dip golu)").AddComponent<CapsuleCollider>();
            block.transform.SetParent(g.transform, false);
            block.transform.localPosition = new Vector3(-0.4f, 1.5f, -3.2f);
            block.radius = 1.25f;
            block.height = 6f;
            LavKit.LavaLight(g, "Akinti Isigi", new Vector3(0f, 2.4f, -3.6f), 14f, 8f);
            LavKit.LavaLight(g, "Tepe Isigi", new Vector3(0f, 5.8f, 0.6f), 6f, 5f);
            LavKit.Embers(g, "Akinti Kivilcimlari", new Vector3(0f, 0.2f, -3f), new Vector2(2f, 1.4f), 9f, 1f);
        }

        // Merdivenin kapısı: ayağına düşen kaya yığını, görünmez duvar ve boss ölünce yanan gün ışığı.
        public static StairGate BuildStairGate()
        {
            GameObject g = new GameObject("Merdiven Kapisi");
            GameObject wall = Box(g, "Kapi Duvari", new Vector3(-HalfX - 0.5f, 1.5f, StairZ), new Vector3(1f, 3f, StairWidth + 0.2f));
            // (yarıktan uzaklık, yükseklik payı, z, boy): altta iki sıra, üstte üç kaya
            float[,] pile =
            {
                { 0.5f, 0f, -1.15f, 1.5f }, { 0.4f, 0f, 0.05f, 1.35f }, { 0.55f, 0f, 1.2f, 1.6f },
                { 1.7f, 0f, -1.1f, 1.7f }, { 1.6f, 0f, 0.15f, 1.6f }, { 1.75f, 0f, 1.15f, 1.5f },
                { 1.0f, 0.9f, -0.6f, 1.3f }, { 1.1f, 0.95f, 0.65f, 1.4f }, { 1.6f, 1.5f, 0.05f, 1.1f },
            };
            Random r = new Random(97);
            Transform[] rocks = new Transform[pile.GetLength(0)];
            for (int i = 0; i < rocks.Length; i++)
            {
                float stair = pile[i, 0] / StepRun * StepRise;
                GameObject rock = LavKit.Rock(g, "Kapi Kayasi " + i, r.Next(LavKit.RockCount),
                    new Vector3(LeftBankX - pile[i, 0], stair + pile[i, 1] - 0.1f, StairZ + pile[i, 2]), pile[i, 3], (float)r.NextDouble() * 360f, false);
                rock.isStatic = false;   // oyunda düşer ve çöker
                rocks[i] = rock.transform;
            }
            Light day = new GameObject("Cikis Isigi").AddComponent<Light>();
            day.transform.SetParent(g.transform, false);
            day.transform.localPosition = new Vector3(-23.6f, StairTop + 2.4f, StairZ);
            day.type = LightType.Point;
            day.color = new Color(0.72f, 0.85f, 1f);
            day.intensity = 34f;
            day.range = 13f;
            day.shadows = LightShadows.None;

            StairGate gate = g.AddComponent<StairGate>();
            ArenaSceneBuilder.SetField(gate, "rocks", rocks);
            ArenaSceneBuilder.SetField(gate, "blocker", wall.GetComponent<BoxCollider>());
            ArenaSceneBuilder.SetField(gate, "exitLight", day);
            SerializedObject so = new SerializedObject(gate);
            so.FindProperty("entry").vector3Value = Entry;
            so.ApplyModifiedPropertiesWithoutUndo();
            return gate;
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
            return Near(p, Entry, 2f);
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

        private static GameObject Box(GameObject parent, string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            BoxCollider c = go.AddComponent<BoxCollider>();
            c.size = size;
            go.isStatic = true;
            return go;
        }
    }
}
