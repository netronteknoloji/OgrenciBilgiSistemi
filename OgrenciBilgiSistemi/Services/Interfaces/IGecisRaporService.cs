using OgrenciBilgiSistemi.Models;
using OgrenciBilgiSistemi.ViewModels;

namespace OgrenciBilgiSistemi.Services.Interfaces
{
    public interface IGecisRaporService
    {
        // Genel listeler (Detay action)
        Task<SayfalanmisListeModel<OgrenciDetayModel>> GecisListeleAsync(
            string? sortOrder, string? search, DateTime? startDate, DateTime? endDate,
            IstasyonTipi? istasyon, int page, CancellationToken ct = default);

        // Sınıf yoklaması (sınıf + gün)
        Task<List<SinifGunOzetiVm>> SinifGunOzetleriAsync(DateTime tarih, CancellationToken ct = default);
        Task<SinifGunYoklamaVm?> SinifGunYoklamasiAsync(int birimId, DateTime tarih, CancellationToken ct = default);

        /// <summary>Ders programına göre o gün yoklaması alınmamış dersler (aktif sınıflar).</summary>
        Task<List<AlinmayanDersVm>> AlinmayanDerslerAsync(DateTime tarih, CancellationToken ct = default);

        /// <summary>Aktif sınıflar için hiç ders programı girilmiş mi.</summary>
        Task<bool> DersProgramiVarMiAsync(CancellationToken ct = default);

        // Genel Excel (DetayExcel action)
        Task<List<OgrenciDetayModel>> TumGecislerGetirAsync(
            string? search, DateTime? startDate, DateTime? endDate, IstasyonTipi? istasyon, CancellationToken ct = default);

        // Tek öğrenci (GirisCikisDetay + DetayExportToExcel)
        Task<OgrenciModel?> OgrenciBulAsync(int ogrenciId, CancellationToken ct = default);
        Task<SayfalanmisListeModel<OgrenciGirisCikisVm>> OgrenciGecisListeleAsync(
            int ogrenciId, DateTime? startDate, DateTime? endDate, IstasyonTipi? istasyon, int page, CancellationToken ct = default);
        Task<List<SinifYoklamaModel>> OgrenciSinifYoklamaListeleAsync(
            int ogrenciId, DateTime? startDate, DateTime? endDate, CancellationToken ct = default);
        Task<List<ServisYoklamaModel>> OgrenciServisYoklamaListeleAsync(
            int ogrenciId, DateTime? startDate, DateTime? endDate, CancellationToken ct = default);
        Task<List<OgrenciDetayModel>> OgrenciGecislerGetirAsync(
            int ogrenciId, DateTime? startDate, DateTime? endDate, IstasyonTipi? istasyon, CancellationToken ct = default);
    }
}
