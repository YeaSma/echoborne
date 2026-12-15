using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    // Oyun döngüsü: ruh ışığının çizelgesi, köydeki karşılama, boss kayasının açılışı
    public class LoopCoreTests
    {
        [Fact]
        public void Gidiste_isik_govdeyi_ortmeden_govde_kaybolmaz()
        {
            for (float t = 0f; t <= SpiritFade.LeaveTime + 0.2f; t += 0.01f)
            {
                LightPose p = SpiritFade.Leave(t);
                if (!p.BodyShown)
                    Assert.True(t >= SpiritFade.Covered, "gövde ışık örtmeden kayboldu: " + t);
                // kaybolduğu an ışık gövdeyi tam örter
                if (t >= SpiritFade.Covered && t < SpiritFade.Covered + 0.05f)
                {
                    Assert.True(p.Size >= 1f, "ışık örtmüyor: " + p.Size);
                    Assert.Equal(1f, p.Alpha, 3);
                }
                Assert.InRange(p.Screen, 0f, 1f);
            }
        }

        [Fact]
        public void Gidis_koldan_kucuk_baslar_ekran_aydinlikta_biter()
        {
            LightPose start = SpiritFade.Leave(0f), end = SpiritFade.Leave(SpiritFade.LeaveTime);
            Assert.True(start.BodyShown);
            Assert.InRange(start.Size, 0.05f, 0.2f);
            Assert.Equal(0f, start.Screen);
            Assert.Equal(0f, start.BodyGlow);
            Assert.False(end.BodyShown);
            Assert.Equal(1f, end.Screen, 3);
            Assert.True(end.Size < 0.2f, "ışık çekilmedi");
            Assert.True(end.Lift > 0.5f, "ışık yukarı çekilmeli");
            // ekran ışık çekilmeye başladıktan sonra aydınlanır
            Assert.Equal(0f, SpiritFade.Leave(SpiritFade.Grow + SpiritFade.Hold).Screen);
        }

        [Fact]
        public void Geliste_oyuncu_isik_ortunce_belirir_isik_soner()
        {
            Assert.False(SpiritFade.Arrive(0f).BodyShown);
            Assert.Equal(1f, SpiritFade.Arrive(0f).Screen, 3);
            Assert.Equal(0f, SpiritFade.Arrive(SpiritFade.Clear).Screen, 3);
            Assert.Equal(0f, SpiritFade.Arrive(SpiritFade.Descend - 0.01f).Size);
            LightPose appear = SpiritFade.Arrive(SpiritFade.Appear);
            Assert.True(appear.BodyShown);
            Assert.True(appear.Size >= 1f && appear.Alpha > 0.99f, "oyuncu ışık örtmeden belirdi");
            LightPose before = SpiritFade.Arrive(SpiritFade.Appear - 0.01f);
            Assert.False(before.BodyShown);
            LightPose end = SpiritFade.Arrive(SpiritFade.ArriveTime);
            Assert.True(end.BodyShown);
            Assert.Equal(0f, end.Alpha, 3);
            Assert.Equal(0f, end.BodyGlow, 3);
            // ışık kayanın parlaması doruktan inerken iner, oyuncu parlama bitmeden belirir
            Assert.InRange(SpiritFade.Descend, SpiritFade.FlareAt + SpiritFade.FlareTime * FlareCurve.Hold * 0.8f, SpiritFade.FlareAt + SpiritFade.FlareTime);
            Assert.True(SpiritFade.Appear < SpiritFade.FlareAt + SpiritFade.FlareTime);
        }

        [Fact]
        public void Tek_halka_isikla_dogar_ve_genisleyip_biter()
        {
            Assert.Equal(0f, SpiritFade.Leave(0f).Ring);
            Assert.InRange(SpiritFade.Leave(SpiritFade.Grow * 0.5f).Ring, 0.1f, 0.9f);
            Assert.True(SpiritFade.Leave(0.6f).Ring > SpiritFade.Leave(0.3f).Ring);
            Assert.Equal(0f, SpiritFade.Leave(SpiritFade.LeaveTime).Ring);
            Assert.Equal(0f, SpiritFade.Arrive(SpiritFade.Descend - 0.01f).Ring);
            Assert.True(SpiritFade.Arrive(SpiritFade.Appear).Ring > 0f);
            Assert.Equal(0f, SpiritFade.Arrive(SpiritFade.ArriveTime).Ring);
        }

        [Fact]
        public void Gelis_gidisin_tersidir_isik_kesintisiz_buyur()
        {
            float last = 0f;
            for (float t = SpiritFade.Descend; t < SpiritFade.Appear; t += 0.01f)
            {
                float s = SpiritFade.Arrive(t).Size;
                Assert.True(s >= last - 1e-4f, "ışık inerken küçüldü: " + t);
                last = s;
            }
        }

        [Theory]
        [InlineData(1, "ilk_olum")]
        [InlineData(2, "olum_a")]
        [InlineData(3, "olum_b")]
        [InlineData(5, "olum_d")]
        [InlineData(6, "olum_a")]
        public void Olunce_sirasi_gelen_konusma(int deaths, string section)
        {
            Assert.Equal(section, ArrivalScript.Dialogue(ArrivalReason.Died, deaths));
        }

        [Fact]
        public void Boss_sonrasi_konusma_ve_bir_kez_tesekkur()
        {
            Assert.Equal("boss", ArrivalScript.Dialogue(ArrivalReason.BossDown, 3));
            Assert.Null(ArrivalScript.Dialogue(ArrivalReason.None, 3));
            Assert.True(ArrivalScript.Thanks(ArrivalReason.BossDown, 1));
            Assert.False(ArrivalScript.Thanks(ArrivalReason.BossDown, 2));
            Assert.False(ArrivalScript.Thanks(ArrivalReason.Died, 1));
        }

        [Fact]
        public void Gercek_ilerlemeyle_ilk_olum_sonra_sirayla()
        {
            RunProgress p = new RunProgress();
            p.Died();
            Assert.Equal("ilk_olum", ArrivalScript.Dialogue(p.TakeArrival(), p.Deaths));
            p.Died();
            Assert.Equal("olum_a", ArrivalScript.Dialogue(p.TakeArrival(), p.Deaths));
            p.BossDown();
            Assert.Equal("boss", ArrivalScript.Dialogue(p.TakeArrival(), p.Deaths));
            Assert.True(ArrivalScript.Thanks(ArrivalReason.BossDown, p.BossKills));
        }

        [Fact]
        public void Kaya_once_bekler_sarsilir_sonra_acilir()
        {
            Assert.Equal(RockStage.Waiting, RockBreak.Stage(0f));
            Assert.Equal(RockStage.Waiting, RockBreak.Stage(RockBreak.Delay - 0.01f));
            Assert.Equal(RockStage.Shaking, RockBreak.Stage(RockBreak.Delay));
            Assert.Equal(RockStage.Revealed, RockBreak.Stage(RockBreak.TouchAt));
            Assert.Equal(0f, RockBreak.Tremble(RockBreak.Delay - 0.01f));
            Assert.True(RockBreak.Tremble(RockBreak.BurstAt - 0.01f) > RockBreak.Tremble(RockBreak.Delay + 0.1f), "sarsıntı artmalı");
            Assert.Equal(0f, RockBreak.Tremble(RockBreak.BurstAt));
            Assert.Equal(0f, RockBreak.Crack(RockBreak.Delay));
            Assert.Equal(1f, RockBreak.Crack(RockBreak.BurstAt - 0.001f), 2);
            Assert.Equal(0f, RockBreak.Crack(RockBreak.BurstAt + 1f));
            Assert.Equal(0f, RockBreak.Rise(RockBreak.BurstAt - 0.2f));
            Assert.Equal(1f, RockBreak.Rise(RockBreak.BurstAt + RockBreak.RiseTime));
            Assert.True(RockBreak.FlareAt > RockBreak.BurstAt && RockBreak.TouchAt > RockBreak.FlareAt);
            Assert.True(RockBreak.Looking(RockBreak.Delay) && RockBreak.Looking(RockBreak.TouchAt) && !RockBreak.Looking(0f));
        }
    }
}
