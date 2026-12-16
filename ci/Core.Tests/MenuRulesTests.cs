using System.Collections.Generic;
using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class MenuRulesTests
    {
        private class MemoryStore : ISettingsStore
        {
            public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
            public bool Has(string key) { return Values.ContainsKey(key); }
            public float Get(string key) { return Values[key]; }
            public void Set(string key, float value) { Values[key] = value; }
        }

        [Fact]
        public void Odak_uctan_obur_uca_sarar()
        {
            MenuFocus f = new MenuFocus(3);
            Assert.Equal(0, f.Index);
            f.Move(-1);
            Assert.Equal(2, f.Index);
            f.Move(1);
            Assert.Equal(0, f.Index);
            f.Move(1);
            f.Move(1);
            Assert.Equal(2, f.Index);
        }

        [Fact]
        public void Fare_ustune_gelince_odak_gecer_disari_cikinca_kalir()
        {
            MenuFocus f = new MenuFocus(6, 1);
            Assert.True(f.Hover(4));
            Assert.Equal(4, f.Index);
            Assert.False(f.Hover(4));
            Assert.False(f.Hover(-1));
            Assert.False(f.Hover(6));
            Assert.Equal(4, f.Index);
        }

        [Fact]
        public void Kayit_yoksa_varsayilanlar()
        {
            GameSettings s = new GameSettings();
            s.Load(new MemoryStore());
            Assert.Equal(GameSettings.DefaultEffect, s.Effect);
            Assert.Equal(GameSettings.DefaultMusic, s.Music);
            Assert.True(s.Shake);
            Assert.Equal(1f, s.ShakeScale);
        }

        [Fact]
        public void Ayarlar_kaydedilip_geri_okunur()
        {
            MemoryStore store = new MemoryStore();
            GameSettings a = new GameSettings { Effect = 0.2f, Music = 0.9f, Shake = false };
            a.Save(store);
            GameSettings b = new GameSettings();
            b.Load(store);
            Assert.Equal(0.2f, b.Effect);
            Assert.Equal(0.9f, b.Music);
            Assert.False(b.Shake);
            Assert.Equal(0f, b.ShakeScale);
        }

        [Fact]
        public void Bozuk_kayit_sinira_cekilir()
        {
            MemoryStore store = new MemoryStore();
            store.Set(GameSettings.EffectKey, 4f);
            store.Set(GameSettings.MusicKey, float.NaN);
            store.Set(GameSettings.ShakeKey, 0f);
            GameSettings s = new GameSettings();
            s.Load(store);
            Assert.Equal(1f, s.Effect);
            Assert.Equal(GameSettings.DefaultMusic, s.Music);
            Assert.False(s.Shake);
            s.Effect = -1f;
            Assert.Equal(0f, s.Effect);
        }

        [Fact]
        public void Klavye_adimi_izgaraya_oturur_ve_sinirda_durur()
        {
            Assert.Equal(0.75f, GameSettings.Nudge(0.65f, 1), 4);
            Assert.Equal(0.55f, GameSettings.Nudge(0.65f, -1), 4);
            Assert.Equal(1f, GameSettings.Nudge(0.95f, 1), 4);
            Assert.Equal(0f, GameSettings.Nudge(0.03f, -1), 4);
            Assert.Equal(0.5f, GameSettings.Nudge(0.42f, 1), 4);
            Assert.Equal(1f, GameSettings.Nudge(1f, 5));
        }

        [Fact]
        public void Pause_yalniz_serbest_klavye_oyuncusunda_acilir()
        {
            PauseBlockers free = new PauseBlockers { Human = true };
            Assert.True(PauseGate.CanOpen(free));
            Assert.False(PauseGate.CanOpen(new PauseBlockers()));   // bot

            PauseBlockers b = free; b.OtherFreeze = true; Assert.False(PauseGate.CanOpen(b));
            b = free; b.OtherScreen = true; Assert.False(PauseGate.CanOpen(b));
            b = free; b.Dialogue = true; Assert.False(PauseGate.CanOpen(b));
            b = free; b.Travel = true; Assert.False(PauseGate.CanOpen(b));
            b = free; b.Arrival = true; Assert.False(PauseGate.CanOpen(b));
            b = free; b.Dead = true; Assert.False(PauseGate.CanOpen(b));
            b = free; b.PlayerHeld = true; Assert.False(PauseGate.CanOpen(b));
        }
    }
}
