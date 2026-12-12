using System;

namespace Echoborne.AI
{
    // Tam bağlı (dense) ağ. Gizli katmanlarda LeakyReLU, çıkış katmanı doğrusal.
    // UnityEngine'e bağlı değildir: Unity'de de, CI'daki dotnet test'te de aynı kod çalışır.
    public class DenseNetwork
    {
        public readonly int[] layerSizes;
        public float learningRate;

        // weights[l][i * outDim + j] : l. katmanın i. girdisinden j. nörona giden ağırlık
        public readonly float[][] weights;
        public readonly float[][] biases;

        // tekrar tekrar bellek ayırmamak için ara değerler burada tutulur
        private readonly float[][] activations; // activations[0] = girdi
        private readonly float[][] zValues;     // aktivasyon öncesi toplamlar
        private readonly float[][] deltas;
        private readonly Random rng;

        public DenseNetwork(int[] layerSizes, float learningRate, Random rng)
        {
            if (layerSizes == null || layerSizes.Length < 2)
                throw new ArgumentException("En az girdi ve çıkış katmanı gerekir.", nameof(layerSizes));

            this.layerSizes = (int[])layerSizes.Clone();
            this.learningRate = learningRate;
            this.rng = rng ?? new Random();

            int layerCount = layerSizes.Length - 1;
            weights = new float[layerCount][];
            biases = new float[layerCount][];
            zValues = new float[layerCount][];
            deltas = new float[layerCount][];
            activations = new float[layerSizes.Length][];

            for (int l = 0; l < layerSizes.Length; l++)
                activations[l] = new float[layerSizes[l]];

            for (int l = 0; l < layerCount; l++)
            {
                weights[l] = new float[layerSizes[l] * layerSizes[l + 1]];
                biases[l] = new float[layerSizes[l + 1]];
                zValues[l] = new float[layerSizes[l + 1]];
                deltas[l] = new float[layerSizes[l + 1]];
            }

            RandomizeWeights();
        }

        public int InputSize { get { return layerSizes[0]; } }
        public int OutputSize { get { return layerSizes[layerSizes.Length - 1]; } }

        // ağırlıklar [-1, 1] * sqrt(2 / girdi sayısı)
        public void RandomizeWeights()
        {
            for (int l = 0; l < weights.Length; l++)
            {
                float scale = (float)Math.Sqrt(2.0 / layerSizes[l]);
                for (int k = 0; k < weights[l].Length; k++)
                    weights[l][k] = (float)(rng.NextDouble() * 2.0 - 1.0) * scale;
                for (int j = 0; j < biases[l].Length; j++)
                    biases[l][j] = 0.01f;
            }
        }

        // LeakyReLU: ölü nöron oluşmasını engeller
        private static float Activate(float x) { return x > 0f ? x : 0.01f * x; }
        private static float ActivateDerivative(float x) { return x > 0f ? 1f : 0.01f; }

        private static float Clamp(float v, float min, float max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private void Forward(float[] input)
        {
            if (input.Length != layerSizes[0])
                throw new ArgumentException("Girdi boyutu " + input.Length + ", ağ " + layerSizes[0] + " bekliyor.");

            Array.Copy(input, activations[0], layerSizes[0]);
            int layerCount = weights.Length;

            for (int l = 0; l < layerCount; l++)
            {
                int inDim = layerSizes[l];
                int outDim = layerSizes[l + 1];
                float[] w = weights[l];
                float[] b = biases[l];
                float[] aIn = activations[l];
                float[] z = zValues[l];
                float[] aOut = activations[l + 1];
                bool isLastLayer = l == layerCount - 1;

                for (int j = 0; j < outDim; j++)
                {
                    float sum = b[j];
                    for (int i = 0; i < inDim; i++)
                        sum += aIn[i] * w[i * outDim + j];

                    z[j] = sum;
                    // çıkış katmanı doğrusal: Q değerleri sınırsız olabilir
                    aOut[j] = isLastLayer ? sum : Activate(sum);
                }
            }
        }

        // verilen durum için her aksiyonun Q değeri
        public float[] Predict(float[] input)
        {
            Forward(input);
            return (float[])activations[activations.Length - 1].Clone();
        }

        // tek örnekle geri yayılım; ortalama kare hatayı döndürür
        public float TrainSample(float[] input, float[] target)
        {
            Forward(input);
            int layerCount = weights.Length;
            float[] output = activations[layerCount];

            // çıkış hatası [-1, 1] aralığına kırpılır: gradyan patlamasını önler
            float loss = 0f;
            float[] lastDelta = deltas[layerCount - 1];
            for (int i = 0; i < output.Length; i++)
            {
                float diff = output[i] - target[i];
                loss += diff * diff;
                lastDelta[i] = Clamp(diff, -1f, 1f);
            }
            loss /= output.Length;

            // hatayı gizli katmanlara geri yay
            for (int l = layerCount - 2; l >= 0; l--)
            {
                float[] nextDelta = deltas[l + 1];
                float[] w = weights[l + 1];
                int outDim = layerSizes[l + 2];
                float[] z = zValues[l];
                float[] curDelta = deltas[l];

                for (int i = 0; i < layerSizes[l + 1]; i++)
                {
                    float err = 0f;
                    for (int j = 0; j < outDim; j++)
                        err += nextDelta[j] * w[i * outDim + j];
                    curDelta[i] = err * ActivateDerivative(z[i]);
                }
            }

            // ağırlık ve bias güncellemesi
            for (int l = 0; l < layerCount; l++)
            {
                float[] aIn = activations[l];
                float[] delta = deltas[l];
                float[] w = weights[l];
                float[] b = biases[l];
                int inDim = layerSizes[l];
                int outDim = layerSizes[l + 1];

                for (int i = 0; i < inDim; i++)
                {
                    for (int j = 0; j < outDim; j++)
                    {
                        int k = i * outDim + j;
                        float grad = Clamp(delta[j] * aIn[i], -2f, 2f);
                        w[k] = Clamp(w[k] - learningRate * grad, -10f, 10f);
                    }
                }

                for (int j = 0; j < outDim; j++)
                {
                    float grad = Clamp(delta[j], -2f, 2f);
                    b[j] = Clamp(b[j] - learningRate * grad, -5f, 5f);
                }
            }

            return loss;
        }

        public bool SameShape(int[] sizes)
        {
            if (sizes == null || sizes.Length != layerSizes.Length)
                return false;
            for (int i = 0; i < sizes.Length; i++)
                if (sizes[i] != layerSizes[i])
                    return false;
            return true;
        }

        public void CopyFrom(DenseNetwork other)
        {
            if (!SameShape(other.layerSizes))
                throw new ArgumentException("Ağ boyutları tutmuyor.", nameof(other));

            for (int l = 0; l < weights.Length; l++)
            {
                Array.Copy(other.weights[l], weights[l], weights[l].Length);
                Array.Copy(other.biases[l], biases[l], biases[l].Length);
            }
        }
    }
}
