using System;
using System.Numerics;
using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Gameplay.Tests
{
    public class WalkGridTests
    {
        // 20 x 20 m boş oda; wall(p) true ise orası kapalı
        private static WalkGrid Room(Func<Vector2, bool> wall)
        {
            return new WalkGrid(new Vector2(-10f, -10f), 0.5f, 40, 40, p => !wall(p));
        }

        // küçük adımlarla yürür; kapalı yere basarsa test düşer. Döner: yürünen yol (m)
        private static float Walk(WalkGrid grid, ref Vector2 p, Vector2 target, float stop)
        {
            float walked = 0f;
            for (int i = 0; i < 2000 && Vector2.Distance(p, target) > stop; i++)
            {
                Assert.True(grid.Next(p, target, out Vector2 next));
                Vector2 d = next - p;
                if (d.Length() < 1e-4f)
                    break;
                float step = Math.Min(0.05f, d.Length());
                p += d / d.Length() * step;
                walked += step;
                Assert.True(grid.IsOpen(p), "kapalı yere bastı: " + p);
            }
            return walked;
        }

        [Fact]
        public void Yol_aciksa_dogrudan_hedefe()
        {
            WalkGrid grid = Room(p => false);
            Vector2 target = new Vector2(7.3f, -4.1f);
            Assert.True(grid.Next(new Vector2(-8f, 3f), target, out Vector2 next));
            Assert.Equal(target, next);
        }

        [Fact]
        public void Havuzun_cevresinden_dolasir()
        {
            WalkGrid grid = Room(p => p.Length() < 4f);
            Vector2 p = new Vector2(-8f, 0.2f), target = new Vector2(8f, 0.1f);
            float walked = Walk(grid, ref p, target, 0.3f);
            Assert.True(Vector2.Distance(p, target) <= 0.3f, "hedefe varamadı: " + p);
            Assert.InRange(walked, 16f, 21f);   // dolaşır ama gereksiz uzatmaz
        }

        [Fact]
        public void Cikmaza_girmez_uzun_yoldan_gider()
        {
            // ağzı hedefin tersine bakan U biçimli duvar: düz yürüyen içinde kalır
            WalkGrid grid = Room(p => (p.X > 2f && p.X < 3f && Math.Abs(p.Y) < 5f) || (p.X > -3f && p.X < 3f && Math.Abs(Math.Abs(p.Y) - 5f) < 0.5f));
            Vector2 p = new Vector2(0f, 0f), target = new Vector2(7f, 0f);
            Walk(grid, ref p, target, 0.3f);
            Assert.True(Vector2.Distance(p, target) <= 0.3f, "çıkmazda kaldı: " + p);
        }

        [Fact]
        public void Duvardaki_hedefe_en_yakin_yere_gider()
        {
            // oyuncu, golemin sığmadığı kıyıda (x > 6) duruyor
            WalkGrid grid = Room(p => p.X > 6f);
            Vector2 p = new Vector2(-5f, 0f), target = new Vector2(7f, 2f);
            Walk(grid, ref p, target, 0.3f);
            Assert.InRange(Vector2.Distance(p, target), 0.9f, 1.8f);
        }

        [Fact]
        public void Engele_gomulu_baslayan_once_aciga_cikar()
        {
            WalkGrid grid = Room(p => p.Length() < 3f);
            Vector2 p = new Vector2(-2.8f, 0f);
            Assert.False(grid.IsOpen(p));
            Assert.True(grid.Next(p, new Vector2(8f, 0f), out Vector2 next));
            Assert.True(grid.IsOpen(next));
            Assert.True(Vector2.Distance(p, next) < 1f);
        }

        [Fact]
        public void Yurunecek_yer_yoksa_false()
        {
            Assert.False(Room(p => true).Next(Vector2.Zero, Vector2.One, out _));
        }
    }
}
