using System.IO;
using System.Text;
using Echoborne.AI;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Bütün golemlerin (A, B, C) paylaştığı tek DQN beyni. Statiktir: sahne değişse, golem ölse de öğrendiği kalır.
    // Ortak beyin, aynı anda farklı uzaklıklardaki golemlerin zıt deneyimlerini birlikte öğrenir (Emre, 2026-12-14).
    public static class GolemBrainHub
    {
        // ayarlar (Lab'daki rakip ajanla aynı aileden)
        public const float LearningRate = 0.002f;
        public const float Gamma = 0.97f;
        public const float EpsilonMin = 0.05f;
        public const float EpsilonDecay = 0.9995f;   // karar başına; 4 golemle eğitimsiz modda ~3 dakikada 0,1'e iner
        public const int BatchSize = 32;
        public const int Memory = 50000;
        public const int TargetEvery = 500;
        public const string EmbeddedResource = "AI/golem";   // Assets/Resources/AI/golem.bytes
        private const float SaveEvery = 60f;
        public const string FromEmbedded = "gömülü model";
        public const string FromSession = "bu oturumun ağı";
        public const string FromNothing = "yeni (rastgele)";

        private static DQNAgent agent;
        private static DQNAgent session;   // eğitimli modun bu süreçteki ağı: menüden yeniden seçilince sürer; Reset ve süreç başı siler
        private static AiMode mode = DefaultMode();
        private static float nextSave;
        private static readonly Sink sink = new Sink();

        public static bool Learn = true;            // oyun sırasında öğrenir (iki modda da)
        public static bool Exploit;                 // ölçüm için: keşif kapalı
        public static string SavePathOverride;      // eğitim sahnesi kaydı Lab'a yazar; null ise persistentDataPath
        public static string LoadedFrom { get; private set; }
        public static readonly BrainStats Stats = new BrainStats();

        public static AiMode Mode
        {
            get { return mode; }
            set { if (value != mode) { SaveNow(); mode = value; agent = null; } }
        }

        public static IExperienceSink Experience { get { return sink; } }

        public static DQNAgent Agent
        {
            get
            {
                if (agent == null)
                    agent = Create(mode);
                return agent;
            }
        }

        public static bool HasEmbeddedModel { get { return Resources.Load<TextAsset>(EmbeddedResource) != null; } }

        private static AiMode DefaultMode() { return AiMode.Untrained; }

        // Okuma sırası ModelStore'da: eğitimli mod önce bu süreçteki ağını, yoksa gömülü modeli alır; diskteki kayıt okunmaz.
        private static DQNAgent Create(AiMode m)
        {
            nextSave = Time.unscaledTime + SaveEvery;
            DQNAgent a = null;
            LoadedFrom = FromNothing;
            foreach (ModelSource source in ModelStore.ReadOrder(m))
            {
                if (source == ModelSource.Session && session != null)
                {
                    LoadedFrom = FromSession;
                    return session;
                }
                if (source == ModelSource.Embedded)
                {
                    TextAsset t = Resources.Load<TextAsset>(EmbeddedResource);
                    a = NewAgent();
                    if (t != null && a.TryLoad(t.bytes))
                    {
                        LoadedFrom = FromEmbedded;
                        break;
                    }
                    a = null;
                }
            }
            if (a == null)
            {
                a = NewAgent();
                if (m == AiMode.Trained)
                    Debug.LogWarning("Eğitimli mod: model bulunamadı, ağ rastgele başlıyor.");
            }
            if (m == AiMode.Trained)
                session = a;
            return a;
        }

        private static DQNAgent NewAgent()
        {
            return new DQNAgent(GolemObservation.Size, GolemLayout.ActionCount, GolemLayout.Hidden, LearningRate, Gamma,
                ModelStore.UntrainedEpsilon, EpsilonMin, EpsilonDecay, BatchSize, Memory, TargetEvery);
        }

        public static string WritePath(AiMode m)
        {
            return SavePathOverride ?? ModelStore.WritePath(Application.persistentDataPath, m);
        }

        public static int Act(float[] state, out bool random)
        {
            float[] q;
            return Agent.Act(state, Exploit, out q, out random);
        }

        // her karardan sonra bir kez: keşif azalır, bellekten bir mini-batch öğrenilir
        public static void AfterDecision()
        {
            DQNAgent a = Agent;
            if (!Learn)
                return;
            a.DecayEpsilon();
            a.Replay();
            if (Time.unscaledTime >= nextSave)
                SaveNow();
        }

        public static void SaveNow()
        {
            if (agent == null || !Learn)
                return;
            nextSave = Time.unscaledTime + SaveEvery;
            try { agent.Save(WritePath(mode)); }
            catch (IOException e) { Debug.LogWarning("Beyin kaydedilemedi: " + e.Message); }
        }

        // Ana menüden yeni oyun: eldeki ağ kendi modunun kaydına yazılır, seçilen modla yeni koşu başlar. Eğitimli modun bu
        // süreçteki ağı korunur (oyun açıkken oyuncunun öğrettiği kalır); eğitimsiz mod her seferinde rastgele başlar.
        public static void NewRun(AiMode m)
        {
            SaveNow();
            mode = m;
            agent = null;
            Stats.Clear();
        }

        // eğitim ve testler için: beyni, eğitimli modun bu süreçteki ağını ve sayaçları sıfırlar (oyun yeni açılmış gibi)
        public static void Reset(AiMode m)
        {
            mode = m;
            agent = null;
            session = null;
            Stats.Clear();
        }

        public static string Summary()
        {
            if (agent == null)
                return "Yapay zekâ: " + (mode == AiMode.Trained ? "eğitimli" : "eğitimsiz") + " (henüz karar yok)";
            return "Yapay zekâ: " + (mode == AiMode.Trained ? "eğitimli" : "eğitimsiz") + " · ε " + agent.epsilon.ToString("0.00") +
                " · karar " + Stats.Decisions + " · isabet " + Stats.TotalHits + "/" + Stats.TotalCasts;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            agent = null;
            session = null;   // her açılış gömülü modelden (alan yeniden yüklenmese de)
            mode = DefaultMode();
            Learn = true;
            Exploit = false;
            SavePathOverride = null;
            Stats.Clear();
            Application.quitting -= SaveNow;
            Application.quitting += SaveNow;
        }

        private sealed class Sink : IExperienceSink
        {
            public void Remember(float[] s, int a, float r, float[] s2, bool done)
            {
                Agent.Remember(s, a, r, s2, done);
                Stats.Transitions++;
                Stats.RewardSum += r;
            }
        }
    }

    // Ölçüm ve ekran için sayaçlar: yuva başına seçim, isabet, ıska, boşa giden aksiyon.
    public class BrainStats
    {
        public int Decisions, RandomDecisions, Transitions, LeadDecisions, ChainDecisions;
        public float RewardSum, DamageDealt;
        public readonly int[] Chosen = new int[GolemLayout.ActionCount];
        public readonly int[] Casts = new int[GolemLayout.SlotCount];
        public readonly int[] HitCasts = new int[GolemLayout.SlotCount];
        public readonly int[] Wasted = new int[GolemLayout.SlotCount];

        public int TotalCasts { get { int n = 0; foreach (int c in Casts) n += c; return n; } }
        public int TotalHits { get { int n = 0; foreach (int c in HitCasts) n += c; return n; } }

        public void Clear()
        {
            Decisions = RandomDecisions = Transitions = LeadDecisions = ChainDecisions = 0;
            RewardSum = DamageDealt = 0f;
            System.Array.Clear(Chosen, 0, Chosen.Length);
            System.Array.Clear(Casts, 0, Casts.Length);
            System.Array.Clear(HitCasts, 0, HitCasts.Length);
            System.Array.Clear(Wasted, 0, Wasted.Length);
        }

        public string Describe()
        {
            var sb = new StringBuilder();
            sb.Append("karar ").Append(Decisions).Append(" (rastgele ").Append(RandomDecisions).Append("), hasar ").Append(DamageDealt.ToString("0"));
            for (int k = 0; k < GolemLayout.SlotCount; k++)
                sb.Append(" | y").Append(k).Append(" ").Append(HitCasts[k]).Append("/").Append(Casts[k]).Append(" boşa ").Append(Wasted[k]);
            return sb.ToString();
        }
    }
}
