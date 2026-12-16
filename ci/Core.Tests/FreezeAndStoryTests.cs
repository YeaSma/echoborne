using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class FreezeAndStoryTests
    {
        [Fact]
        public void Oyun_son_sahip_birakinca_yurur()
        {
            FreezeOwners f = new FreezeOwners();
            object lesson = new object(), menu = new object();
            Assert.True(f.Hold(lesson));
            Assert.False(f.Hold(lesson));
            Assert.False(f.Hold(menu));
            Assert.False(f.Release(lesson, 5));
            Assert.True(f.Active);
            Assert.True(f.Release(menu, 9));
            Assert.False(f.Active);
            Assert.False(f.Release(menu, 10));
        }

        [Fact]
        public void Birakilan_karede_girdi_yutulur_sonrakinde_gecer()
        {
            FreezeOwners f = new FreezeOwners();
            object a = new object();
            Assert.False(f.BlocksInput(1));
            f.Hold(a);
            Assert.True(f.BlocksInput(2));
            f.Release(a, 3);
            Assert.True(f.BlocksInput(3));
            Assert.False(f.BlocksInput(4));
        }

        [Fact]
        public void Yok_olan_sahip_oyunu_asili_birakmaz()
        {
            FreezeOwners f = new FreezeOwners();
            object a = new object(), b = new object();
            f.Hold(a);
            f.Hold(b);
            Assert.False(f.Prune(o => o == a, 1));
            Assert.True(f.Prune(o => o == b, 2));
            Assert.False(f.Active);
            Assert.False(f.Prune(o => true, 3));
        }

        [Fact]
        public void Satirlar_sirayla_kendiliginden_belirir_sonda_bekler()
        {
            StoryFlow s = new StoryFlow(3, 1f, 2f);
            Assert.Equal(1, s.Started);
            Assert.Equal(0f, s.Shown(0));
            s.Tick(0.5f);
            Assert.Equal(0.5f, s.Shown(0), 3);
            Assert.Equal(0f, s.Shown(1));
            for (int i = 0; i < 100; i++)
                s.Tick(0.1f);
            Assert.True(s.AllStarted);
            Assert.Equal(1f, s.Shown(2));
            Assert.False(s.Done);
            s.Next();
            Assert.True(s.Done);
        }

        [Fact]
        public void Tik_siradaki_satiri_getirir_okunmamis_son_satiri_gecmez()
        {
            StoryFlow s = new StoryFlow(2, 1f, 5f);
            s.Next();
            Assert.Equal(2, s.Started);
            Assert.Equal(1f, s.Shown(0));
            s.Next();
            Assert.False(s.Done);
            Assert.Equal(1f, s.Shown(1));
            s.Next();
            Assert.True(s.Done);
        }

        [Fact]
        public void Yazinin_tumu_gecilebilir()
        {
            StoryFlow s = new StoryFlow(6, 1f, 5f);
            s.Skip();
            Assert.True(s.Done);
        }

        [Fact]
        public void Sayfalar_ileri_gider_sonuncudan_sonra_biter()
        {
            PageFlow p = new PageFlow(2);
            Assert.False(p.Last);
            p.Next();
            Assert.Equal(1, p.Page);
            Assert.True(p.Last);
            Assert.False(p.Done);
            p.Next();
            Assert.True(p.Done);
            Assert.Equal(1, p.Page);
        }

        [Fact]
        public void Basili_tutma_bir_kez_olur_kisa_basista_olmaz()
        {
            HoldGesture h = new HoldGesture(1f);
            Assert.False(h.Tick(true, 0.6f));
            Assert.False(h.Tick(false, 0.5f));
            Assert.Equal(0f, h.Progress);
            Assert.False(h.Tick(true, 0.6f));
            Assert.True(h.Tick(true, 0.6f));
            Assert.False(h.Tick(true, 0.6f));
        }
    }
}
