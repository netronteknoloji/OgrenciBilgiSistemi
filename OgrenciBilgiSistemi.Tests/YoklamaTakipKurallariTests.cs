using OgrenciBilgiSistemi.Shared.Kurallar;

namespace OgrenciBilgiSistemi.Tests
{
    public class YoklamaTakipKurallariTests
    {
        [Theory]
        [InlineData("2026-11-30", 1)] // Pazartesi
        [InlineData("2026-12-04", 5)] // Cuma
        [InlineData("2026-12-05", 6)] // Cumartesi
        [InlineData("2026-12-06", 7)] // Pazar
        public void Iso_gun_pazartesiden_baslar(string tarih, int beklenen)
            => Assert.Equal(beklenen, YoklamaTakipKurallari.IsoGun(DateTime.Parse(tarih)));

        [Fact]
        public void Alinan_ders_listeden_duser()
        {
            var program = new[] { (1, 1, 10), (1, 2, 11), (1, 3, 10) };
            var alinanlar = new Dictionary<int, HashSet<int>> { [1] = new() { 2 } };

            var sonuc = YoklamaTakipKurallari.AlinmayanDersler(program, alinanlar);

            Assert.Equal(new[] { (1, 1, 10), (1, 3, 10) }, sonuc);
        }

        [Fact]
        public void Programsiz_sinif_donmez_alinan_kaydi_olsa_bile()
        {
            var alinanlar = new Dictionary<int, HashSet<int>> { [5] = new() { 1, 2 } };

            Assert.Empty(YoklamaTakipKurallari.AlinmayanDersler(Array.Empty<(int, int, int)>(), alinanlar));
        }

        [Fact]
        public void Baska_sinifin_alinan_dersi_karismaz()
        {
            var program = new[] { (1, 2, 10), (2, 2, 11) };
            var alinanlar = new Dictionary<int, HashSet<int>> { [2] = new() { 2 } };

            var sonuc = YoklamaTakipKurallari.AlinmayanDersler(program, alinanlar);

            Assert.Equal(new[] { (1, 2, 10) }, sonuc);
        }
    }
}
