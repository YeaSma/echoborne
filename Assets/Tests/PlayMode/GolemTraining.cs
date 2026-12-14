using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using Echoborne.AI;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Ön eğitim ve ölçüm. Normal test koşusunda atlanır (Explicit); adıyla çağrılır:
    //   Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode
    //         -testFilter Echoborne.Tests.GolemTraining.Egit   (ya da .Olc)
    // Ortam değişkenleri: ECHO_OUT (çıktı klasörü), ECHO_MINUTES (eğitimin oyun dakikası), ECHO_SEED.
    // Eğitim gerçek odalarda, gerçek saldırılarla yapılır (Emre: "var olmayan sistemler üzerinden doğrulama yapamayız").
    // Sıra A → B → C: önce Oda 1'de A yakın dövüşü öğrenir, sonra Oda 2'de B dalgaları ve boss C dönüşümlü gelir.
    [Explicit, Category("Egitim")]
    public class GolemTraining
    {
        private const float Frame = 1f / 30f;

        private static string Out { get { return Environment.GetEnvironmentVariable("ECHO_OUT") ?? Path.Combine(Application.temporaryCachePath, "egitim"); } }
        private static float Minutes { get { return Env("ECHO_MINUTES", 60f); } }
        private static int Seed { get { return (int)Env("ECHO_SEED", 1f); } }

        private static float Env(string name, float fallback)
        {
            string v = Environment.GetEnvironmentVariable(name);
            float f;
            return v != null && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : fallback;
        }

        private enum Stage { A, B, C }

        private PlayerController player;
        private TrainerBot bot;
        private GolemSpawner spawner;
        private BossAwakening flow;
        private StreamWriter csv;
        private float trainedMinutes;

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.captureDeltaTime = 0f;
            GolemBrainHub.SavePathOverride = null;
            GolemBrainHub.Exploit = false;
            GolemBrainHub.Learn = true;
            if (csv != null) { csv.Dispose(); csv = null; }
            yield return null;
        }

        [UnityTest, Timeout(int.MaxValue)]
        public IEnumerator Egit()
        {
            Directory.CreateDirectory(Out);
            string model = Path.Combine(Out, "golem.bytes");
            GolemBrainHub.Reset(AiMode.Untrained);
            GolemBrainHub.SavePathOverride = model;
            if (Environment.GetEnvironmentVariable("ECHO_RESUME") == "1" && GolemBrainHub.Agent.TryLoad(model))
                Debug.Log("Eğitim kaldığı yerden sürüyor: ε " + GolemBrainHub.Agent.epsilon);
            // oyundaki eğitimsiz mod keşfi ~3 dakikada söndürür (öğrenme görünsün diye); ön eğitimde B ve C'nin uzak
            // saldırıları da denensin diye yavaş söner: ~40 oyun dakikasında 0,1
            GolemBrainHub.Agent.epsilonDecay = Env("ECHO_DECAY", 0.99985f);
            csv = new StreamWriter(Path.Combine(Out, "egitim.csv"), true, new UTF8Encoding(false));
            csv.WriteLine("asama,oyun_dk,epsilon,karar,rastgele,gecis,odul,hasar,kayip,y0,y0_isabet,y1,y1_isabet,y2,y2_isabet,y3,y3_isabet,bosa,oyuncu_olum,bos_sn");

            float budget = Minutes;
            int round = 0;
            // ilk %15 yalnız A: yakın dövüş önce
            while (trainedMinutes < budget * 0.15f)
                yield return Episode(Stage.A, 3f, Seed + round++);
            while (trainedMinutes < budget)
            {
                yield return Episode(Stage.A, 2f, Seed + round++);
                yield return Episode(Stage.B, 4f, Seed + round++);
                yield return Episode(Stage.C, 4f, Seed + round++);
                yield return Episode(Stage.C, 4f, Seed + round++);   // C bölümleri kısa kalıyordu (bot boss'u 1–2 dk'da öldürüyordu)
                GolemBrainHub.SaveNow();
                File.Copy(model, Path.Combine(Out, "golem_" + Mathf.RoundToInt(trainedMinutes) + "dk.bytes"), true);
            }
            GolemBrainHub.SaveNow();
            Debug.Log("Eğitim bitti: " + trainedMinutes.ToString("0") + " oyun dakikası, model " + model);
        }

        // Eğitilmiş ağ (keşif kapalı) ile rastgele politikanın aynı bota verdiği hasar. Öğrenme kapalı.
        [UnityTest, Timeout(int.MaxValue)]
        public IEnumerator Olc()
        {
            Directory.CreateDirectory(Out);
            string model = Environment.GetEnvironmentVariable("ECHO_MODEL") ?? Path.Combine(Out, "golem.bytes");
            float minutes = Env("ECHO_MEASURE_MINUTES", 6f);
            var report = new StringBuilder("politika,asama,oyun_dk,hasar_dk,saldiri,isabetli,isabet_orani,bosa_orani");
            for (int k = 0; k < GolemLayout.SlotCount; k++)
                report.Append(",y").Append(k).Append("_secim,y").Append(k).Append("_basladi,y").Append(k).Append("_isabet,y").Append(k).Append("_bosa");
            report.Append('\n');
            bool[] policies = Environment.GetEnvironmentVariable("ECHO_ONLY_TRAINED") == "1" ? new[] { true } : new[] { true, false };
            foreach (bool trained in policies)
            {
                // karışık bot üç aşamada; ayrıca Emre'nin gördüğü durumlar: yerinde duran ve 3–6 m'de bekleyen oyuncu
                var cases = new (Stage stage, TrainerBot.Style? style)[]
                {
                    (Stage.A, null), (Stage.B, null), (Stage.C, null),
                    (Stage.A, TrainerBot.Style.Stand), (Stage.A, TrainerBot.Style.Hold), (Stage.B, TrainerBot.Style.Hold),
                };
                foreach (var c in cases)
                {
                    Stage stage = c.stage;
                    GolemBrainHub.Reset(AiMode.Untrained);
                    GolemBrainHub.Learn = false;
                    if (trained)
                    {
                        Assert.IsTrue(GolemBrainHub.Agent.TryLoad(model), "Model yüklenemedi: " + model);
                        GolemBrainHub.Exploit = true;
                    }
                    else
                    {
                        GolemBrainHub.Exploit = false;
                        GolemBrainHub.Agent.epsilon = 1f;
                    }
                    float start = trainedMinutes;
                    for (int i = 0; trainedMinutes - start < minutes; i++)
                        yield return Episode(stage, Mathf.Min(3f, minutes), 1000 + i, log: false, style: c.style);   // iki politika aynı bot tohumlarıyla
                    BrainStats s = GolemBrainHub.Stats;
                    float dk = trainedMinutes - start;
                    int casts = s.TotalCasts, hits = s.TotalHits, wasted = 0;
                    foreach (int w in s.Wasted) wasted += w;
                    report.Append(trained ? "egitimli" : "rastgele").Append(',').Append(stage)
                        .Append(c.style.HasValue ? "-" + c.style.Value : "").Append(',')
                        .Append(F(dk)).Append(',').Append(F(s.DamageDealt / Mathf.Max(0.01f, dk))).Append(',')
                        .Append(casts).Append(',').Append(hits).Append(',').Append(F(hits / Mathf.Max(1f, casts))).Append(',')
                        .Append(F(wasted / Mathf.Max(1f, s.Decisions)));
                    for (int k = 0; k < GolemLayout.SlotCount; k++)
                        report.Append(',').Append(s.Chosen[GolemLayout.ActionOf(k)]).Append(',').Append(s.Casts[k])
                            .Append(',').Append(s.HitCasts[k]).Append(',').Append(s.Wasted[k]);
                    report.Append('\n');
                }
            }
            File.WriteAllText(Path.Combine(Out, "olcum.csv"), report.ToString(), new UTF8Encoding(false));
            Debug.Log("Ölçüm:\n" + report);
        }

        private static string F(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        // Bir bölüm: sahneyi baştan yükler, bot oyuncuyu sürer, süre dolunca ya da oda temizlenince biter.
        private IEnumerator Episode(Stage stage, float minutes, int seed, bool log = true, TrainerBot.Style? style = null)
        {
            Time.captureDeltaTime = 0f;
            yield return SceneManager.LoadSceneAsync(stage == Stage.A ? "Arena" : "Oda2", LoadSceneMode.Single);
            yield return null;
            if (log)
                GolemBrainHub.Stats.Clear();
            player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            player.SetInput(player.gameObject.AddComponent<ScriptedPlayerInput>());
            bot = player.gameObject.AddComponent<TrainerBot>();
            bot.Seed = seed;
            bot.DodgeChance = 0.15f + 0.35f * (float)new System.Random(seed * 7919).NextDouble();   // insan her saldırıdan kaçmaz
            if (style.HasValue)
            {
                bot.Mixed = false;
                bot.Fixed = style.Value;
            }
            if (log && stage == Stage.C && seed % 2 == 0)
                bot.Attacks = false;   // boss ölmesin, bölüm boyunca öğrensin
            if (stage == Stage.A)
                bot.DistantWeight = 0f;   // A'nın tek saldırısı yakın: kaçan oyuncu ona "yere vurma işe yaramaz" öğretir
            else
                bot.DistantWeight = Env("ECHO_DISTANT", 0.8f);   // B ve C'nin uzak saldırıları ancak uzak oyuncuyla öğrenilir
            // yeni kit ilk kez gelince keşif yeniden açılır: A'dan kalan düşük ε ile yeni yuvalar hiç denenmiyordu
            if (log && !seen[(int)stage])
            {
                seen[(int)stage] = true;
                if (stage != Stage.A)
                    GolemBrainHub.Agent.epsilon = Mathf.Max(GolemBrainHub.Agent.epsilon, Env("ECHO_REEXPLORE", 0.6f));
            }
            deaths = 0;
            idle = 0f;
            player.Health.Died += CountDeath;
            spawner = UnityEngine.Object.FindAnyObjectByType<GolemSpawner>();
            flow = UnityEngine.Object.FindAnyObjectByType<BossAwakening>();
            StairGate gate = UnityEngine.Object.FindAnyObjectByType<StairGate>();
            if (gate != null)
                gate.enabled = false;
            Golem boss = flow != null ? flow.Boss : null;
            if (stage == Stage.B || stage == Stage.A)
            {
                if (stage == Stage.B)
                    Teleport(new Vector3(-11f, 0f, -3f));
                spawner.AutoRun = true;
                spawner.Hold = false;
            }
            else
            {
                spawner.AutoRun = false;
                boss.Wake();
                Teleport(boss.transform.position + new Vector3(0f, 0f, -7f));
            }
            Time.captureDeltaTime = Frame;

            float start = Time.time, end = start + minutes * 60f;
            while (Time.time < end)
            {
                if (stage == Stage.C && boss != null && boss.Health.IsDead)
                    break;
                if (stage != Stage.C && spawner.TotalSpawned >= spawner.WaveTotal && spawner.Alive.Count == 0)
                    break;
                if (player.Health.IsDead || !AnyActiveGolem())
                    idle += Time.deltaTime;
                yield return null;
            }
            player.Health.Died -= CountDeath;
            float played = (Time.time - start) / 60f;
            trainedMinutes += played;
            Time.captureDeltaTime = 0f;
            if (log)
                Log(stage, played);
        }

        private readonly bool[] seen = new bool[3];
        private int deaths;
        private float idle;   // oyuncu ölü ya da savaşan golem yok: eğitime yaramayan süre

        private void CountDeath() { deaths++; }

        private static bool AnyActiveGolem()
        {
            var all = Damageable.All;
            for (int i = 0; i < all.Count; i++)
            {
                Golem g;
                if (!all[i].IsDead && all[i].TryGetComponent(out g) && g.IsActive)
                    return true;
            }
            return false;
        }

        private void Log(Stage stage, float played)
        {
            BrainStats s = GolemBrainHub.Stats;
            DQNAgent a = GolemBrainHub.Agent;
            int wasted = 0;
            foreach (int w in s.Wasted) wasted += w;
            var line = new StringBuilder();
            line.Append(stage).Append(',').Append(F(trainedMinutes)).Append(',').Append(F(a.epsilon)).Append(',')
                .Append(s.Decisions).Append(',').Append(s.RandomDecisions).Append(',').Append(s.Transitions).Append(',')
                .Append(F(s.RewardSum)).Append(',').Append(F(s.DamageDealt)).Append(',').Append(F(a.lastLoss));
            for (int k = 0; k < GolemLayout.SlotCount; k++)
                line.Append(',').Append(s.Casts[k]).Append(',').Append(s.HitCasts[k]);
            line.Append(',').Append(wasted).Append(',').Append(deaths).Append(',').Append(F(idle));
            csv.WriteLine(line.ToString());
            csv.Flush();
            Debug.Log("Eğitim " + stage + " " + F(played) + " dk: " + s.Describe());
        }

        private void Teleport(Vector3 at)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = at;
            cc.enabled = true;
        }
    }
}
