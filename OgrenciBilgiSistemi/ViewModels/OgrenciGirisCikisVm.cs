using OgrenciBilgiSistemi.Models;

namespace OgrenciBilgiSistemi.ViewModels
{
    // Her bir hareket kaydını temsil eden view model
    public class OgrenciGirisCikisVm
    {
        public int OgrenciDetayId { get; set; }
        public string OgrenciAdSoyad { get; set; } = string.Empty;
        public string OgrenciKartNo { get; set; } = string.Empty;
        public DateTime? OgrenciGTarih { get; set; }
        public DateTime? OgrenciCTarih { get; set; }
        public string OgrenciGecisTipi { get; set; } = string.Empty;
        public IstasyonTipi IstasyonTipi { get; set; }
    }

    // Wrapper model: Öğrenci bilgilerini ve hareketlerinin sayfalı listesini içerir
    public class OgrenciGirisCikisListViewModel
    {
        public OgrenciModel Ogrenci { get; set; }
        public SayfalanmisListeModel<OgrenciGirisCikisVm> Hareketler { get; set; }
        public List<SinifYoklamaModel> SinifYoklamalar { get; set; } = new();
        public List<ServisYoklamaModel> ServisYoklamalar { get; set; } = new();
        public RaporTipi RaporTipi { get; set; } = RaporTipi.Tumu;
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string RaporTipiStr { get; set; } = "0";
    }

    // Global Detay listesi için rapor tipine göre dinamik içerikli wrapper
    public class OgrenciDetayRaporVm
    {
        public RaporTipi RaporTipi { get; set; } = RaporTipi.Tumu;
        public string? CurrentSort { get; set; }
        public string? CurrentFilter { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string RaporTipiStr { get; set; } = "0";
        public SayfalanmisListeModel<OgrenciDetayModel>? Gecisler { get; set; }

        // Sınıf yoklaması: sınıf seçilmediyse SinifOzetleri, seçildiyse SinifGunYoklama dolu
        public int? SinifId { get; set; }
        public int? SeciliDers { get; set; }  // 1-8; null = tüm dersler
        public string Tarih { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
        public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> SinifSecenekleri { get; set; } = new();
        public List<SinifGunOzetiVm>? SinifOzetleri { get; set; }
        public SinifGunYoklamaVm? SinifGunYoklama { get; set; }
        public List<AlinmayanDersVm>? AlinmayanDersler { get; set; }
        public bool DersProgramiVar { get; set; }

        // Geçiş listesinin paging bilgileri (view'da kolay kullanım için)
        public int SayfaIndeks => Gecisler?.SayfaIndeks ?? 1;
        public int ToplamSayfa => Gecisler?.ToplamSayfa ?? 1;
        public int ToplamSayi => Gecisler?.ToplamSayi ?? 0;
        public bool OncekiSayfaVar => Gecisler?.OncekiSayfaVar ?? false;
        public bool SonrakiSayfaVar => Gecisler?.SonrakiSayfaVar ?? false;
    }
}
