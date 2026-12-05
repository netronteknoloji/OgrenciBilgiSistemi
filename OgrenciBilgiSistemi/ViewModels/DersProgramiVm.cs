using Microsoft.AspNetCore.Mvc.Rendering;

namespace OgrenciBilgiSistemi.ViewModels
{
    public class DersProgramiVm
    {
        // Ekranda gösterilen günler (ISO: 1 = Pazartesi … 5 = Cuma)
        public static readonly (int Gun, string Ad)[] Gunler =
            [(1, "Pazartesi"), (2, "Salı"), (3, "Çarşamba"), (4, "Perşembe"), (5, "Cuma")];

        public int? SinifId { get; set; }
        public string? SinifAd { get; set; }
        public List<SelectListItem> SinifSecenekleri { get; set; } = new();
        public List<SelectListItem> OgretmenSecenekleri { get; set; } = new();

        // (Gun, DersNo) → KullaniciId
        public Dictionary<(int Gun, int DersNo), int> Program { get; set; } = new();
    }

    // Form gönderimi: her hücre bir satır; KullaniciId boşsa o saat programda yok
    public class DersProgramiHucreVm
    {
        public int Gun { get; set; }
        public int DersNo { get; set; }
        public int? KullaniciId { get; set; }
    }
}
