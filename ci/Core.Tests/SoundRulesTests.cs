using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class SoundRulesTests
    {
        [Fact]
        public void Ayni_ses_araliktan_sik_calmaz()
        {
            SoundGate g = new SoundGate(0.1f, 8);
            Assert.True(g.TryPlay(0f, 1f));
            Assert.False(g.TryPlay(0.05f, 1f));
            Assert.True(g.TryPlay(0.11f, 1f));
        }

        [Fact]
        public void On_iki_lav_topunda_en_cok_dort_kopya_calar()
        {
            SoundGate g = new SoundGate(0.07f, 4);
            int played = 0;
            for (int i = 0; i < 12; i++)
                if (g.TryPlay(i * 0.075f, 1f))
                    played++;
            Assert.Equal(4, played);
            Assert.True(g.TryPlay(1.2f, 1f));   // ilk kopya bitti, yer açıldı
        }

        [Fact]
        public void Muzik_savasta_agirlasir_olunce_cekilir()
        {
            Assert.Equal(0f, MusicMix.For(MusicMood.Calm, false).Battle);
            Assert.True(MusicMix.For(MusicMood.Battle, false).Battle > 0f);
            Assert.Equal(0f, MusicMix.For(MusicMood.Battle, false).Boss);
            Assert.True(MusicMix.For(MusicMood.Boss, false).Boss > 0f);
            MusicMix dead = MusicMix.For(MusicMood.Boss, true);
            Assert.Equal(0f, dead.Battle + dead.Boss);
            Assert.True(dead.Ambient > 0f);
        }

        [Fact]
        public void Muzik_hizli_girer_yavas_cikar_hedefi_asmaz()
        {
            float up = MusicMix.Approach(0f, 1f, 0.1f), down = 1f - MusicMix.Approach(1f, 0f, 0.1f);
            Assert.True(up > down && down > 0f);
            Assert.Equal(0.8f, MusicMix.Approach(0.79f, 0.8f, 1f), 4);
            Assert.Equal(0f, MusicMix.Approach(0.01f, 0f, 1f), 4);
        }

        [Theory]
        [InlineData(0.20f, 0.30f, true)]
        [InlineData(0.30f, 0.40f, false)]
        [InlineData(0.95f, 1.05f, false)]
        [InlineData(1.20f, 1.30f, true)]     // ikinci tur
        [InlineData(0.30f, 0.20f, true)]     // geri geri koşu
        [InlineData(-0.70f, -0.75f, true)]
        public void Adim_ayak_basinca_duyulur(float before, float after, bool step)
        {
            Assert.Equal(step, StepPhase.Crossed(before, after, 0.27f));
        }
    }
}
