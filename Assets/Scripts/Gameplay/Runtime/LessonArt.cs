using UnityEngine;

namespace Echoborne.Gameplay
{
    // Öğreticideki karakter resimleri (Assets/Art/Ui). Arayüz koddan kurulduğu için resimlere buradan ulaşır;
    // dosyayı "Echoborne > Öğretici resimlerini çek" yazar.
    public class LessonArt : ScriptableObject
    {
        public const string Path = "OgreticiResimleri";   // Resources altında

        public Texture2D Attack, Roll, Spin, Run, Bow;

        private static LessonArt loaded;
        public static LessonArt Load() { return loaded != null ? loaded : loaded = Resources.Load<LessonArt>(Path); }
    }
}
