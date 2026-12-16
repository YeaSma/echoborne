using System;
using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class ArrowShotTests
    {
        [Fact]
        public void Ok_germe_bitince_bir_kez_cikar()
        {
            PendingShot shot = new PendingShot();
            Assert.False(shot.TryRelease(100f));
            shot.Start(10f, 0.12f);
            Assert.True(shot.Waiting);
            Assert.False(shot.TryRelease(10.1f));
            Assert.True(shot.TryRelease(10.13f));
            Assert.False(shot.TryRelease(10.2f));
            Assert.False(shot.Waiting);
        }

        [Fact]
        public void Vazgecilen_ok_cikmaz()
        {
            PendingShot shot = new PendingShot();
            shot.Start(0f, 0.1f);
            shot.Cancel();
            Assert.False(shot.TryRelease(5f));
        }

        [Fact]
        public void Ok_menzilinden_oteye_gitmez()
        {
            ArrowFlight f = new ArrowFlight(26f, 16f);
            float sum = 0f;
            for (int i = 0; i < 200 && !f.Spent; i++)
                sum += f.Step(0.05f);
            Assert.True(f.Spent);
            Assert.Equal(16f, sum, 3);
            Assert.Equal(0f, f.Step(0.05f), 3);
        }

        [Fact]
        public void Duran_zamanda_ok_ilerlemez()
        {
            ArrowFlight f = new ArrowFlight(26f, 16f);
            Assert.Equal(0f, f.Step(0f));
            Assert.False(f.Spent);
            Assert.Throws<ArgumentOutOfRangeException>(() => new ArrowFlight(0f, 1f));
        }
    }
}
