using Microsoft.AspNetCore.Mvc;
using OgrenciBilgiSistemi.Services.Interfaces;
using OgrenciBilgiSistemi.Shared.Enums;
using OgrenciBilgiSistemi.ViewModels;

namespace OgrenciBilgiSistemi.Controllers
{
    // Haftalık ders programı: yoklama almayan öğretmen takibi için sorumlu öğretmen kaynağı
    public class DersProgramiController : Controller
    {
        private readonly IDersProgramiService _dersProgrami;
        private readonly IBirimService _birimService;
        private readonly ILogger<DersProgramiController> _logger;

        public DersProgramiController(IDersProgramiService dersProgrami, IBirimService birimService,
            ILogger<DersProgramiController> logger)
        {
            _dersProgrami = dersProgrami;
            _birimService = birimService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? sinifId, CancellationToken ct = default)
        {
            // Servisin eklediği "Tüm Sınıflar" başlığı bu ekranda anlamsız; view "Sınıf seçiniz" gösterir
            var siniflar = await _birimService.GetSelectListAsync(sinifId, sinifMi: true, filtre: BirimFiltre.Aktif, ct: ct);
            var vm = new DersProgramiVm
            {
                SinifSecenekleri = siniflar.Where(s => !string.IsNullOrEmpty(s.Value)).ToList(),
            };

            var secili = sinifId.HasValue ? vm.SinifSecenekleri.FirstOrDefault(s => s.Value == sinifId.Value.ToString()) : null;
            if (secili is not null)
            {
                vm.SinifId = sinifId;
                vm.SinifAd = secili.Text;
                vm.Program = await _dersProgrami.ProgramGetirAsync(sinifId!.Value, ct);
                vm.OgretmenSecenekleri = await _dersProgrami.OgretmenSecenekleriAsync(ct);
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kaydet(int sinifId, List<DersProgramiHucreVm> hucreler, CancellationToken ct = default)
        {
            try
            {
                var dolu = (hucreler ?? new())
                    .Where(h => h.KullaniciId.HasValue)
                    .Select(h => (h.Gun, h.DersNo, h.KullaniciId!.Value));
                await _dersProgrami.KaydetAsync(sinifId, dolu, ct);
                TempData["Success"] = "Ders programı kaydedildi.";
            }
            catch (ArgumentException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ders programı kaydedilemedi. BirimId: {BirimId}", sinifId);
                TempData["Error"] = "Ders programı kaydedilirken bir hata oluştu.";
            }

            return RedirectToAction(nameof(Index), new { sinifId });
        }
    }
}
