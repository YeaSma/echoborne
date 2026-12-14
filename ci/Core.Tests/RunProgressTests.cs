using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class RunProgressTests
    {
        [Fact]
        public void Koye_gelis_nedeni_bir_kez_okunur()
        {
            RunProgress p = new RunProgress();
            Assert.Equal(ArrivalReason.None, p.TakeArrival());
            p.Died();
            Assert.Equal(ArrivalReason.Died, p.TakeArrival());
            Assert.Equal(ArrivalReason.None, p.TakeArrival());
            p.BossDown();
            Assert.Equal(ArrivalReason.BossDown, p.TakeArrival());
            Assert.Equal(1, p.Deaths);
            Assert.Equal(1, p.BossKills);
        }

        [Fact]
        public void Yay_olunce_kaybolmaz()
        {
            RunProgress p = new RunProgress { HasBow = true };
            p.Died();
            Assert.True(p.HasBow);
        }
    }
}
