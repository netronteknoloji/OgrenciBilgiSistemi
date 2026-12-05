using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OgrenciBilgiSistemi.Data;
using OgrenciBilgiSistemi.Models;
using OgrenciBilgiSistemi.Services.Interfaces;
using OgrenciBilgiSistemi.Shared.Enums;
using OgrenciBilgiSistemi.ViewModels;

namespace OgrenciBilgiSistemi.Services.Implementations
{
    public class DersProgramiService : IDersProgramiService
    {
        private readonly AppDbContext _db;
        public DersProgramiService(AppDbContext db) { _db = db; }

        public async Task<Dictionary<(int Gun, int DersNo), int>> ProgramGetirAsync(int birimId, CancellationToken ct = default)
        {
            var satirlar = await _db.DersProgramlari.AsNoTracking()
                .Where(p => p.BirimId == birimId)
                .Select(p => new { p.Gun, p.DersNo, p.KullaniciId })
                .ToListAsync(ct);
            return satirlar.ToDictionary(p => ((int)p.Gun, (int)p.DersNo), p => p.KullaniciId);
        }

        public async Task<List<SelectListItem>> OgretmenSecenekleriAsync(CancellationToken ct = default)
            => await _db.Kullanicilar.AsNoTracking()
                .Where(k => k.Rol == KullaniciRolu.Ogretmen && !k.IsDeleted)
                .OrderBy(k => k.KullaniciAdi)
                .Select(k => new SelectListItem { Value = k.KullaniciId.ToString(), Text = k.KullaniciAdi })
                .ToListAsync(ct);

        public async Task KaydetAsync(int birimId, IEnumerable<(int Gun, int DersNo, int KullaniciId)> hucreler, CancellationToken ct = default)
        {
            var liste = hucreler.ToList();

            if (liste.Any(h => h.Gun is < 1 or > 7 || h.DersNo is < 1 or > SinifGunYoklamaVm.DersSayisi))
                throw new ArgumentException("Geçersiz gün veya ders numarası.");
            if (liste.GroupBy(h => (h.Gun, h.DersNo)).Any(g => g.Count() > 1))
                throw new ArgumentException("Aynı ders saatine birden fazla öğretmen atanamaz.");

            var ogretmenIdler = liste.Select(h => h.KullaniciId).Distinct().ToList();
            var gecerliSayi = await _db.Kullanicilar.AsNoTracking()
                .CountAsync(k => ogretmenIdler.Contains(k.KullaniciId) && k.Rol == KullaniciRolu.Ogretmen && !k.IsDeleted, ct);
            if (gecerliSayi != ogretmenIdler.Count)
                throw new ArgumentException("Programda aktif öğretmen olmayan bir kullanıcı var.");

            if (!await _db.Birimler.AnyAsync(b => b.BirimId == birimId && b.BirimSinifMi && !b.IsDeleted, ct))
                throw new ArgumentException("Sınıf bulunamadı.");

            var strategy = _db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);

                await _db.DersProgramlari.Where(p => p.BirimId == birimId).ExecuteDeleteAsync(ct);

                _db.DersProgramlari.AddRange(liste.Select(h => new DersProgramiModel
                {
                    BirimId = birimId,
                    Gun = (byte)h.Gun,
                    DersNo = (byte)h.DersNo,
                    KullaniciId = h.KullaniciId
                }));
                await _db.SaveChangesAsync(ct);

                await tx.CommitAsync(ct);
            });
        }
    }
}
