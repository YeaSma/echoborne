using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class FlareCurveTests
    {
        [Fact]
        public void Parlama_yukselir_durur_ve_yatisir()
        {
            Assert.Equal(0f, FlareCurve.Level(0f, 2f));
            Assert.InRange(FlareCurve.Level(0.16f, 2f), 0.3f, 0.7f);
            Assert.Equal(1f, FlareCurve.Level(0.6f, 2f), 3);
            Assert.InRange(FlareCurve.Level(1.45f, 2f), 0.3f, 0.7f);
            Assert.Equal(0f, FlareCurve.Level(2f, 2f));
        }

        [Theory]
        [InlineData(1f, 0f)]
        [InlineData(1f, -1f)]
        [InlineData(-1f, 2f)]
        public void Gecersiz_sure_parlatmaz(float time, float duration)
        {
            Assert.Equal(0f, FlareCurve.Level(time, duration));
        }
    }
}
