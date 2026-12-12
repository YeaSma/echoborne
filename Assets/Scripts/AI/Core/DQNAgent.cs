using System;
using System.Collections.Generic;
using System.IO;

namespace Echoborne.AI
{
    public class DQNAgent
    {
        public readonly int stateSize;
        public readonly int actionSize;
        public float gamma;
        public float epsilon;
        public float epsilonMin;
        public float epsilonDecay;
        public int batchSize;
        public int targetUpdateEvery;

        public readonly DenseNetwork model;
        public readonly DenseNetwork targetModel;
        public readonly ReplayBuffer memory;

        public int totalSteps;
        public int totalEpisodes;
        public float lastLoss;

        private readonly Random rng;
        private readonly List<Experience> batch = new List<Experience>();

        // seed verilirse ağırlıklar, keşif ve örnekleme tekrarlanabilir olur (testler için)
        public DQNAgent(int stateSize, int actionSize, int[] hiddenLayers, float learningRate,
            float gamma, float epsilon, float epsilonMin, float epsilonDecay,
            int batchSize, int memoryCapacity, int targetUpdateEvery, int? seed = null)
        {
            this.stateSize = stateSize;
            this.actionSize = actionSize;
            this.gamma = gamma;
            this.epsilon = epsilon;
            this.epsilonMin = epsilonMin;
            this.epsilonDecay = epsilonDecay;
            this.batchSize = batchSize;
            this.targetUpdateEvery = targetUpdateEvery;

            rng = seed.HasValue ? new Random(seed.Value) : new Random();

            int[] layerSizes = new int[hiddenLayers.Length + 2];
            layerSizes[0] = stateSize;
            for (int i = 0; i < hiddenLayers.Length; i++)
                layerSizes[i + 1] = hiddenLayers[i];
            layerSizes[layerSizes.Length - 1] = actionSize;

            model = new DenseNetwork(layerSizes, learningRate, rng);
            targetModel = new DenseNetwork(layerSizes, learningRate, rng);
            targetModel.CopyFrom(model);
            memory = new ReplayBuffer(memoryCapacity, rng);
        }

        // epsilon-greedy aksiyon seçimi; forceExploit keşfi kapatır
        public int Act(float[] state, bool forceExploit, out float[] qValues, out bool isRandom)
        {
            qValues = model.Predict(state);

            if (!forceExploit && rng.NextDouble() < epsilon)
            {
                isRandom = true;
                return rng.Next(actionSize);
            }

            isRandom = false;
            return ArgMax(qValues);
        }

        public static int ArgMax(float[] values)
        {
            int best = 0;
            for (int i = 1; i < values.Length; i++)
                if (values[i] > values[best])
                    best = i;
            return best;
        }

        public void Remember(float[] state, int action, float reward, float[] nextState, bool done)
        {
            memory.Push(state, action, reward, nextState, done);
        }

        //   mini-batch eğitimi:
        //   hedef Q(s, a) = ödül + gamma * max_a' Q_hedef(s', a')   (bölüm bitmediyse)
        //   hedef Q(s, a) = ödül                                    (bölüm bittiyse)
        public float Replay()
        {
            if (memory.Count < batchSize)
                return 0f;

            memory.Sample(batchSize, batch);
            DenseNetwork nextModel = targetUpdateEvery > 0 ? targetModel : model;
            float totalLoss = 0f;

            for (int b = 0; b < batch.Count; b++)
            {
                Experience exp = batch[b];
                float[] targetQ = model.Predict(exp.state);

                if (exp.done)
                {
                    targetQ[exp.action] = exp.reward;
                }
                else
                {
                    float[] nextQ = nextModel.Predict(exp.nextState);
                    float maxNextQ = nextQ[ArgMax(nextQ)];
                    float rawTarget = exp.reward + gamma * maxNextQ;
                    // hedefi [-50, 50] aralığında tut: pozitif geri besleme kaçağını önler
                    targetQ[exp.action] = Math.Max(-50f, Math.Min(50f, rawTarget));
                }

                totalLoss += model.TrainSample(exp.state, targetQ);
            }

            lastLoss = totalLoss / batch.Count;
            totalSteps++;

            if (targetUpdateEvery > 0 && totalSteps % targetUpdateEvery == 0)
                targetModel.CopyFrom(model);

            return lastLoss;
        }

        public void DecayEpsilon()
        {
            if (epsilon > epsilonMin)
                epsilon = Math.Max(epsilonMin, epsilon * epsilonDecay);
        }

        public void EndEpisode()
        {
            totalEpisodes++;
        }

        // ---------------- kaydetme / yükleme ----------------
        // Dosya: sürüm, katman boyutları, ağırlıklar+bias'lar, epsilon, adım ve bölüm sayısı.
        // Yükleme önce geçici ağa okur; boyut tutmaz ya da dosya yarımsa mevcut ağa dokunmaz.

        private const int FileVersion = 1;

        public void Save(Stream stream)
        {
            using (BinaryWriter w = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                w.Write(FileVersion);
                int[] sizes = model.layerSizes;
                w.Write(sizes.Length);
                for (int i = 0; i < sizes.Length; i++)
                    w.Write(sizes[i]);

                for (int l = 0; l < model.weights.Length; l++)
                {
                    for (int k = 0; k < model.weights[l].Length; k++)
                        w.Write(model.weights[l][k]);
                    for (int k = 0; k < model.biases[l].Length; k++)
                        w.Write(model.biases[l][k]);
                }

                w.Write(epsilon);
                w.Write(totalSteps);
                w.Write(totalEpisodes);
            }
        }

        public byte[] SaveToBytes()
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Save(ms);
                return ms.ToArray();
            }
        }

        // önce .tmp dosyasına yazar, sonra yer değiştirir: yazma yarıda kalırsa eski dosya bozulmaz
        public void Save(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string tempPath = path + ".tmp";
            using (FileStream fs = File.Open(tempPath, FileMode.Create))
                Save(fs);

            if (File.Exists(path))
                File.Delete(path);
            File.Move(tempPath, path);
        }

        public bool TryLoad(Stream stream)
        {
            try
            {
                using (BinaryReader r = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
                {
                    if (r.ReadInt32() != FileVersion)
                        return false;

                    int n = r.ReadInt32();
                    if (n != model.layerSizes.Length)
                        return false;
                    int[] sizes = new int[n];
                    for (int i = 0; i < n; i++)
                        sizes[i] = r.ReadInt32();
                    if (!model.SameShape(sizes))
                        return false;

                    DenseNetwork loaded = new DenseNetwork(sizes, model.learningRate, rng);
                    for (int l = 0; l < loaded.weights.Length; l++)
                    {
                        for (int k = 0; k < loaded.weights[l].Length; k++)
                            loaded.weights[l][k] = r.ReadSingle();
                        for (int k = 0; k < loaded.biases[l].Length; k++)
                            loaded.biases[l][k] = r.ReadSingle();
                    }

                    float loadedEpsilon = r.ReadSingle();
                    int loadedSteps = r.ReadInt32();
                    int loadedEpisodes = r.ReadInt32();

                    model.CopyFrom(loaded);
                    targetModel.CopyFrom(loaded);
                    epsilon = loadedEpsilon;
                    totalSteps = loadedSteps;
                    totalEpisodes = loadedEpisodes;
                }
            }
            catch (IOException) // EndOfStreamException dahil: yarım dosya
            {
                return false;
            }

            return true;
        }

        // Unity'de oyuna gömülü model TextAsset.bytes olarak gelir
        public bool TryLoad(byte[] data)
        {
            if (data == null)
                return false;
            using (MemoryStream ms = new MemoryStream(data, false))
                return TryLoad(ms);
        }

        public bool TryLoad(string path)
        {
            if (!File.Exists(path))
                return false;
            using (FileStream fs = File.OpenRead(path))
                return TryLoad(fs);
        }
    }
}
