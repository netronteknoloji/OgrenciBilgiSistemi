using Microsoft.AspNetCore.Mvc.Rendering;

namespace OgrenciBilgiSistemi.Services.Interfaces
{
    public interface IDersProgramiService
    {
        /// <summary>Sınıfın haftalık programı: (Gun, DersNo) → öğretmen KullaniciId.</summary>
        Task<Dictionary<(int Gun, int DersNo), int>> ProgramGetirAsync(int birimId, CancellationToken ct = default);

        /// <summary>Programa atanabilecek aktif öğretmenler.</summary>
        Task<List<SelectListItem>> OgretmenSecenekleriAsync(CancellationToken ct = default);

        /// <summary>
        /// Sınıfın programını verilen hücrelerle değiştirir (boş hücre = satır yok).
        /// Aktif öğretmen olmayan Id veya geçersiz gün/ders varsa ArgumentException.
        /// </summary>
        Task KaydetAsync(int birimId, IEnumerable<(int Gun, int DersNo, int KullaniciId)> hucreler, CancellationToken ct = default);
    }
}
