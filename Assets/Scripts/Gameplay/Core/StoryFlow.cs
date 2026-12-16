using System;

namespace Echoborne.Gameplay
{
    // Siyah ekrandaki yazı: satırlar sırayla belirir. Kendi hızında ilerler; oyuncu isterse sıradakini çağırır ya da
    // tümünü geçer. Son satırdan sonra oyuncunun onayını bekler.
    public class StoryFlow
    {
        private readonly float fade, pace;
        private readonly float[] age;      // satır başladığından beri geçen süre; başlamadıysa -1

        public int Started { get; private set; }
        public bool AllStarted { get { return Started == age.Length; } }
        public bool Done { get; private set; }

        // fade: bir satırın belirme süresi, pace: iki satır arası (sn)
        public StoryFlow(int lines, float fade, float pace)
        {
            if (lines < 1) throw new ArgumentOutOfRangeException(nameof(lines));
            this.fade = fade;
            this.pace = pace;
            age = new float[lines];
            for (int i = 0; i < lines; i++)
                age[i] = -1f;
            Begin();
        }

        private void Begin() { age[Started++] = 0f; }

        public float Shown(int line) { return age[line] < 0f ? 0f : Math.Min(1f, age[line] / fade); }

        public void Tick(float dt)
        {
            if (Done)
                return;
            for (int i = 0; i < Started; i++)
                age[i] += dt;
            if (!AllStarted && age[Started - 1] >= pace)
                Begin();
        }

        // tık: görünmekte olan satır tamamlanır, sıradaki başlar; son satır okunur hâle geldiyse biter
        public void Next()
        {
            if (Done)
                return;
            bool read = age[Started - 1] >= fade;
            for (int i = 0; i < Started; i++)
                age[i] = Math.Max(age[i], fade);
            if (!AllStarted)
                Begin();
            else if (read)
                Done = true;
        }

        public void Skip() { Done = true; }
    }

    // Öğretici sayfaları: yalnız ileri gidilir, son sayfadan sonra biter.
    public class PageFlow
    {
        public int Count { get; }
        public int Page { get; private set; }
        public bool Last { get { return Page == Count - 1; } }
        public bool Done { get; private set; }

        public PageFlow(int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            Count = count;
        }

        public void Next()
        {
            if (Last)
                Done = true;
            else
                Page++;
        }
    }

    // Basılı tutma: yeterince uzun basılınca bir kez olur, bırakınca geri boşalır.
    public class HoldGesture
    {
        private readonly float time;
        private bool fired;

        public float Progress { get; private set; }      // 0..1

        public HoldGesture(float time) { this.time = time; }

        public bool Tick(bool held, float dt)
        {
            Progress = held ? Math.Min(1f, Progress + dt / time) : Math.Max(0f, Progress - dt / time * 3f);
            if (!held)
                fired = false;
            if (Progress < 1f || fired)
                return false;
            fired = true;
            return true;
        }
    }
}
