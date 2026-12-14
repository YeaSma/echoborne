using System.Collections.Generic;
using System.IO;

namespace Echoborne.AI
{
    // Ana menüdeki seçim. İki mod da aynı ağ türünü kullanır ve oyun sırasında öğrenir (hocanın şartı).
    public enum AiMode
    {
        Untrained,   // eğitimsiz: rastgele başlar
        Trained      // eğitimli: oyuna gömülü ön eğitimli modelden başlar
    }

    public enum ModelSource
    {
        Saved,       // kullanıcının cihazındaki kayıt (persistentDataPath altında, modun kendi klasörü)
        Embedded     // oyuna gömülü model (salt okunur)
    }

    // Hangi model nereden okunur, nereye yazılır. Kurallar:
    //  - eğitimsiz mod hiçbir modeli okumaz, yalnız kendi klasörüne yazar; eğitimli klasöre asla yazmaz;
    //  - eğitimli mod önce kendi kaydını, yoksa gömülü modeli okur;
    //  - gömülü modele hiçbir mod yazmaz (yazma yolu hep persistentDataPath altındadır).
    public static class ModelStore
    {
        public const string FileName = "golem.bytes";
        public const string TrainedFolder = "egitimli";
        public const string UntrainedFolder = "egitimsiz";

        public static string Folder(AiMode mode)
        {
            return mode == AiMode.Trained ? TrainedFolder : UntrainedFolder;
        }

        public static string WritePath(string dataRoot, AiMode mode)
        {
            return Path.Combine(dataRoot, Folder(mode), FileName);
        }

        public static IReadOnlyList<ModelSource> ReadOrder(AiMode mode)
        {
            return mode == AiMode.Trained
                ? new[] { ModelSource.Saved, ModelSource.Embedded }
                : new ModelSource[0];
        }

        // Eğitimsiz modda başlangıç keşfi tam rastgeledir; eğitimli modda modelin kendi epsilon'u kullanılır.
        public const float UntrainedEpsilon = 1f;
    }
}
