using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class ScreenStartTests
    {
        [Fact]
        public void Bayraksiz_acilis_yerel_tam_ekrana_doner()
        {
            Assert.True(ScreenStart.ForcesNative(false, false, new[] { "Echoborne.exe" }));
            Assert.True(ScreenStart.ForcesNative(false, false, new string[0]));
            Assert.True(ScreenStart.ForcesNative(false, false, null));
        }

        [Theory]
        [InlineData("-screen-width")]
        [InlineData("-screen-height")]
        [InlineData("-screen-fullscreen")]
        [InlineData("-popupwindow")]
        [InlineData("-window-mode")]
        [InlineData("-Screen-Width")]
        public void Ekran_isteyen_komut_satirina_dokunulmaz(string flag)
        {
            Assert.True(ScreenStart.AsksForScreen(new[] { "Echoborne.exe", flag, "1280" }));
            Assert.False(ScreenStart.ForcesNative(false, false, new[] { "Echoborne.exe", flag, "1280" }));
        }

        [Fact]
        public void Baska_bayraklar_ve_benzer_adlar_ekran_istemez()
        {
            Assert.False(ScreenStart.AsksForScreen(new[] { "Echoborne.exe", "-logFile", "a.log", "-screen-widthx", "screen-width", null }));
        }

        [Fact]
        public void Batch_ve_editor_kosusunda_ekrana_dokunulmaz()
        {
            Assert.False(ScreenStart.ForcesNative(true, false, new string[0]));
            Assert.False(ScreenStart.ForcesNative(false, true, new string[0]));
        }
    }
}
