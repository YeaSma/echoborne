using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class PlayerMotionTests
    {
        private static readonly SwingTiming Swing = new SwingTiming
        { ClipStart = 0.2f, ClipStrikeEnd = 0.5f, ClipEnd = 0.7f, Strike = 0.1f, Recover = 0.4f };

        [Theory]
        [InlineData(-1f, 0.2f)]
        [InlineData(0f, 0.2f)]
        [InlineData(0.05f, 0.35f)]
        [InlineData(0.1f, 0.5f)]
        [InlineData(0.3f, 0.6f)]
        [InlineData(0.5f, 0.7f)]
        [InlineData(9f, 0.7f)]
        public void Savurus_once_hizli_gecer_sonra_toparlanir(float elapsed, float clip)
        {
            Assert.Equal(clip, Swing.ClipTime(elapsed), 3);
            Assert.Equal(0.5f, Swing.Duration, 3);
        }

        [Fact]
        public void Savurus_klibi_hic_geri_sarmaz()
        {
            float last = float.MinValue;
            for (float t = 0f; t < 0.7f; t += 0.01f)
            {
                float c = Swing.ClipTime(t);
                Assert.True(c >= last - 1e-5f);
                last = c;
            }
        }

        [Theory]
        [InlineData(0f, 0f, false)]
        [InlineData(90f, 90f, false)]      // yana: bacaklar yana döner
        [InlineData(-90f, -90f, false)]
        [InlineData(180f, 0f, true)]       // geriye: bacaklar öne bakar, koşu tersten
        [InlineData(135f, -45f, true)]
        [InlineData(-135f, 45f, true)]
        [InlineData(540f, 0f, true)]
        public void Bacaklar_yurume_yonune_doner(float move, float yaw, bool back)
        {
            LegHeading h = LegHeading.From(move, false);
            Assert.Equal(yaw, h.Yaw, 3);
            Assert.Equal(back, h.Backward);
        }

        [Fact]
        public void Sinirda_ileri_geri_titremez()
        {
            Assert.False(LegHeading.From(100f, false).Backward);
            Assert.True(LegHeading.From(100f, true).Backward);
            Assert.False(LegHeading.From(70f, true).Backward);
        }
    }
}
