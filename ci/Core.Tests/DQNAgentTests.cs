using System;
using System.IO;
using Echoborne.AI;
using Xunit;

namespace Echoborne.AI.Tests
{
    public class DQNAgentTests
    {
        private static DQNAgent NewAgent(int state = 4, int actions = 3, int seed = 1,
            float epsilon = 1f, int batch = 8, int[] hidden = null)
        {
            return new DQNAgent(state, actions, hidden ?? new[] { 16, 16 }, 0.01f,
                0.9f, epsilon, 0.05f, 0.9f, batch, 500, 50, seed);
        }

        private static float[] Ones(int n)
        {
            float[] a = new float[n];
            for (int i = 0; i < n; i++) a[i] = 0.5f + i * 0.1f;
            return a;
        }

        [Fact]
        public void Predict_aksiyon_sayisi_kadar_Q_doner()
        {
            DQNAgent agent = NewAgent(state: 5, actions: 8);
            Assert.Equal(8, agent.model.Predict(new float[5]).Length);
        }

        [Fact]
        public void Yanlis_girdi_boyutu_hata_verir()
        {
            DQNAgent agent = NewAgent(state: 4);
            Assert.Throws<ArgumentException>(() => agent.model.Predict(new float[3]));
        }

        [Fact]
        public void Ayni_seed_ayni_agirliklari_uretir()
        {
            float[] a = NewAgent(seed: 7).model.Predict(Ones(4));
            float[] b = NewAgent(seed: 7).model.Predict(Ones(4));
            Assert.Equal(a, b);
        }

        [Fact]
        public void Kaydet_yukle_ayni_ciktiyi_verir()
        {
            DQNAgent src = NewAgent(seed: 3);
            src.epsilon = 0.42f;
            src.totalSteps = 123;
            src.totalEpisodes = 9;
            byte[] data = src.SaveToBytes();

            DQNAgent dst = NewAgent(seed: 99);
            Assert.True(dst.TryLoad(data));

            Assert.Equal(src.model.Predict(Ones(4)), dst.model.Predict(Ones(4)));
            Assert.Equal(src.model.Predict(Ones(4)), dst.targetModel.Predict(Ones(4)));
            Assert.Equal(0.42f, dst.epsilon);
            Assert.Equal(123, dst.totalSteps);
            Assert.Equal(9, dst.totalEpisodes);
        }

        [Fact]
        public void Dosyaya_kaydet_yukle_ve_tmp_kalmaz()
        {
            string dir = Path.Combine(Path.GetTempPath(), "dqn-test-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "alt", "boss.dqn");
            try
            {
                DQNAgent src = NewAgent(seed: 4);
                src.Save(path);
                src.Save(path); // üstüne yazma da çalışmalı

                DQNAgent dst = NewAgent(seed: 5);
                Assert.True(dst.TryLoad(path));
                Assert.Equal(src.model.Predict(Ones(4)), dst.model.Predict(Ones(4)));
                Assert.False(File.Exists(path + ".tmp"));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Olmayan_dosya_false_doner()
        {
            Assert.False(NewAgent().TryLoad(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".dqn")));
        }

        [Fact]
        public void Boyutu_tutmayan_model_yuklenmez_ve_agi_bozmaz()
        {
            byte[] data = NewAgent(state: 4, actions: 3, seed: 1).SaveToBytes();

            DQNAgent other = NewAgent(state: 4, actions: 8, seed: 2);
            float[] before = other.model.Predict(Ones(4));
            Assert.False(other.TryLoad(data));
            Assert.Equal(before, other.model.Predict(Ones(4)));

            DQNAgent deeper = NewAgent(hidden: new[] { 16, 16, 16 }, seed: 2);
            Assert.False(deeper.TryLoad(data));
        }

        [Fact]
        public void Yarim_dosya_yuklenmez_ve_agi_bozmaz()
        {
            byte[] full = NewAgent(seed: 1).SaveToBytes();
            byte[] half = new byte[full.Length / 2];
            Array.Copy(full, half, half.Length);

            DQNAgent agent = NewAgent(seed: 2);
            float[] before = agent.model.Predict(Ones(4));
            float epsBefore = agent.epsilon;

            Assert.False(agent.TryLoad(half));
            Assert.Equal(before, agent.model.Predict(Ones(4)));
            Assert.Equal(epsBefore, agent.epsilon);
        }

        [Fact]
        public void Bos_ya_da_null_veri_false_doner()
        {
            Assert.False(NewAgent().TryLoad(new byte[0]));
            Assert.False(NewAgent().TryLoad((byte[])null));
        }

        [Fact]
        public void Epsilon_minimumda_durur()
        {
            DQNAgent agent = NewAgent(epsilon: 1f);
            for (int i = 0; i < 200; i++) agent.DecayEpsilon();
            Assert.Equal(0.05f, agent.epsilon);
        }

        [Fact]
        public void ForceExploit_epsilon_1_iken_bile_argmax_secer()
        {
            DQNAgent agent = NewAgent(epsilon: 1f);
            for (int i = 0; i < 20; i++)
            {
                float[] q;
                bool isRandom;
                int a = agent.Act(Ones(4), true, out q, out isRandom);
                Assert.False(isRandom);
                Assert.Equal(DQNAgent.ArgMax(q), a);
            }
        }

        [Fact]
        public void Bellek_batchten_azken_egitim_yapmaz()
        {
            DQNAgent agent = NewAgent(batch: 8);
            for (int i = 0; i < 7; i++) agent.Remember(Ones(4), 0, 1f, Ones(4), true);
            Assert.Equal(0f, agent.Replay());
            Assert.Equal(0, agent.totalSteps);
        }

        [Fact]
        public void Bellek_dolunca_eskinin_ustune_yazar()
        {
            ReplayBuffer buf = new ReplayBuffer(3, new Random(1));
            for (int i = 0; i < 5; i++) buf.Push(new float[1], i, 0f, new float[1], true);
            Assert.Equal(3, buf.Count);
        }

        // İki durumlu oyuncak problem: durum A'da 0. aksiyon, durum B'de 2. aksiyon ödüllü.
        // Sabit seed'le eğitilen ajan doğru aksiyonu öğrenmeli.
        [Fact]
        public void Oyuncak_problemde_dogru_aksiyonu_ogrenir()
        {
            DQNAgent agent = new DQNAgent(2, 3, new[] { 16 }, 0.05f,
                0.9f, 1f, 0.1f, 0.995f, 16, 1000, 20, 11);
            float[] sA = { 1f, 0f };
            float[] sB = { 0f, 1f };
            Random env = new Random(5);

            for (int step = 0; step < 1500; step++)
            {
                bool isA = env.Next(2) == 0;
                float[] s = isA ? sA : sB;
                float[] q;
                bool rnd;
                int a = agent.Act(s, false, out q, out rnd);
                int good = isA ? 0 : 2;
                agent.Remember(s, a, a == good ? 1f : -0.5f, s, true);
                agent.Replay();
                agent.DecayEpsilon();
            }

            float[] qa, qb;
            bool r1, r2;
            Assert.Equal(0, agent.Act(sA, true, out qa, out r1));
            Assert.Equal(2, agent.Act(sB, true, out qb, out r2));
        }
    }
}
