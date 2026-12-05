namespace OgrenciBilgiSistemi.ViewModels
{
    // Sınıf yoklaması raporu: bir sınıfın bir günü (ders özeti + öğrenci × ders tablosu)
    public class SinifGunYoklamaVm
    {
        public const int DersSayisi = 8;

        public int BirimId { get; set; }
        public string BirimAd { get; set; } = string.Empty;
        public DateTime Tarih { get; set; }

        // Index 0 = Ders 1
        public List<SinifDersDurumuVm> Dersler { get; set; } = new();
        public List<SinifOgrenciYoklamaVm> Ogrenciler { get; set; } = new();

        public int AlinanDersSayisi => Dersler.Count(d => d.Alindi);
    }

    public class SinifDersDurumuVm
    {
        public int DersNo { get; set; }
        public bool Alindi { get; set; }

        // Yoklamayı alan öğretmen. Alındı ama null ise ders kaydı tablosundan önceki bir gündür.
        public string? OgretmenAdi { get; set; }
        public DateTime? Saat { get; set; }

        // Ders programına göre bu derse giren öğretmen (program yoksa null)
        public string? SorumluOgretmenAdi { get; set; }
    }

    // Ders programında olup o gün yoklaması alınmamış ders
    public class AlinmayanDersVm
    {
        public int KullaniciId { get; set; }
        public string OgretmenAdi { get; set; } = string.Empty;
        public int BirimId { get; set; }
        public string BirimAd { get; set; } = string.Empty;
        public int DersNo { get; set; }
    }

    public class SinifOgrenciYoklamaVm
    {
        public int OgrenciId { get; set; }
        public int OgrenciNo { get; set; }
        public string OgrenciAdSoyad { get; set; } = string.Empty;

        // Index 0 = Ders 1; null = o derste yoklama yok
        public int?[] Dersler { get; set; } = new int?[SinifGunYoklamaVm.DersSayisi];
    }

    // Sınıf seçilmeden gösterilen liste: aktif sınıflar ve o gün alınan ders sayısı
    public class SinifGunOzetiVm
    {
        public int BirimId { get; set; }
        public string BirimAd { get; set; } = string.Empty;
        public int OgrenciSayisi { get; set; }
        public int AlinanDersSayisi { get; set; }
    }
}
