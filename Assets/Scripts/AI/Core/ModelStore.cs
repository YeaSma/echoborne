using System.Collections.Generic;
using System.IO;

namespace Echoborne.AI
{
    // Ana menüdeki seçim. İki mod da aynı ağ türünü kullanır ve oyun sırasında öğrenir (hocanın şartı).
    public enum AiMode
    {
        Untrained,   // eğitimsiz: rastgele başlar
        Trained      // eğitimli: oyun her açılışta gömülü ön eğitimli modelden başlar
    }

    public enum ModelSource
    {
        Session,     // bu süreçte bellekte yaşayan ağ: oyun açıkken menüden yeniden seçilince öğrendikleriyle sürer
        Embedded     // oyuna gömülü model (salt okunur)
    }

    // Hangi model nereden okunur, nereye yazılır. Kurallar:
    //  - eğitimsiz mod hiçbir modeli okumaz, her başlangıçta rastgele ağ kurar; yalnız kendi klasörüne yazar, eğitimli klasöre asla;
    //  - eğitimli mod önce bu süreçteki ağını, yoksa (oyun yeni açıldıysa) gömülü modeli okur; diskteki kayıt okunmaz
    //    (Emre, 2026-12-16: her açılış ön eğitimli modelden, oyun açıkken oyuncunun öğrettiği kalır);
    //  - kayıt dosyası yalnız yazılır (inceleme ve dışa aktarma için); gömülü modele hiçbir mod yazmaz
    //    (yazma yolu hep persistentDataPath altındadır).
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
                ? new[] { ModelSource.Session, ModelSource.Embedded }
                : new ModelSource[0];
        }

        // Eğitimsiz modda başlangıç keşfi tam rastgeledir; eğitimli modda modelin kendi epsilon'u kullanılır.
        public const float UntrainedEpsilon = 1f;
    }
}
