using Microsoft.EntityFrameworkCore;
using OgrenciBilgiSistemi.Data;
using OgrenciBilgiSistemi.Models;
using OgrenciBilgiSistemi.Services.Interfaces;
using OgrenciBilgiSistemi.Shared.Kurallar;
using OgrenciBilgiSistemi.ViewModels;

namespace OgrenciBilgiSistemi.Services.Implementations
{
    public class GecisRaporService : IGecisRaporService
    {
        private readonly AppDbContext _db;
        public GecisRaporService(AppDbContext db) { _db = db; }

        // --- Genel listeler (Detay action) ---

        public async Task<SayfalanmisListeModel<OgrenciDetayModel>> GecisListeleAsync(
            string? sortOrder, string? search, DateTime? startDate, DateTime? endDate,
            IstasyonTipi? istasyon, int page, CancellationToken ct = default)
        {
            var q = GecisSorgusu(search, startDate, endDate, istasyon);

            q = sortOrder switch
            {
                "AdSoyad" => q.OrderBy(x => x.Ogrenci!.OgrenciAdSoyad).ThenBy(x => x.Ogrenci!.OgrenciNo),
                "AdSoyad_desc" => q.OrderByDescending(x => x.Ogrenci!.OgrenciAdSoyad).ThenBy(x => x.Ogrenci!.OgrenciNo),
                "No" => q.OrderBy(x => x.Ogrenci!.OgrenciNo).ThenBy(x => x.Ogrenci!.OgrenciAdSoyad),
                "No_desc" => q.OrderByDescending(x => x.Ogrenci!.OgrenciNo).ThenBy(x => x.Ogrenci!.OgrenciAdSoyad),
                "Tarih" => q.OrderBy(x => (x.OgrenciGTarih ?? x.OgrenciCTarih)).ThenBy(x => x.OgrenciDetayId),
                "Tarih_desc" => q.OrderByDescending(x => (x.OgrenciGTarih ?? x.OgrenciCTarih)).ThenByDescending(x => x.OgrenciDetayId),
                _ => q.OrderByDescending(x => (x.OgrenciGTarih ?? x.OgrenciCTarih)).ThenByDescending(x => x.OgrenciDetayId)
            };

            return await SayfalanmisListeModel<OgrenciDetayModel>.CreateAsync(q, page, 50, ct);
        }

        // --- Sınıf yoklaması (sınıf + gün) ---

        public async Task<List<SinifGunOzetiVm>> SinifGunOzetleriAsync(DateTime tarih, CancellationToken ct = default)
        {
            var gun = tarih.Date;

            var siniflar = await _db.Birimler.AsNoTracking()
                .Where(b => b.BirimSinifMi && !b.IsDeleted)
                .OrderBy(b => b.BirimAd)
                .Select(b => new SinifGunOzetiVm
                {
                    BirimId = b.BirimId,
                    BirimAd = b.BirimAd,
                    OgrenciSayisi = b.Ogrenciler.Count(o => !o.IsDeleted)
                })
                .ToListAsync(ct);

            var alinanlar = await GunAlinanDerslerAsync(gun, ct);
            foreach (var s in siniflar)
                s.AlinanDersSayisi = alinanlar.TryGetValue(s.BirimId, out var d) ? d.Count : 0;

            return siniflar;
        }

        public async Task<SinifGunYoklamaVm?> SinifGunYoklamasiAsync(int birimId, DateTime tarih, CancellationToken ct = default)
        {
            var gun = tarih.Date;
            var ertesiGun = gun.AddDays(1);

            var birimAd = await _db.Birimler.AsNoTracking()
                .Where(b => b.BirimId == birimId)
                .Select(b => b.BirimAd)
                .FirstOrDefaultAsync(ct);
            if (birimAd is null) return null;

            var ogrenciler = await _db.Ogrenciler.AsNoTracking()
                .Where(o => o.BirimId == birimId)
                .OrderBy(o => o.OgrenciNo).ThenBy(o => o.OgrenciAdSoyad)
                .Select(o => new SinifOgrenciYoklamaVm
                {
                    OgrenciId = o.OgrenciId,
                    OgrenciNo = o.OgrenciNo,
                    OgrenciAdSoyad = o.OgrenciAdSoyad
                })
                .ToListAsync(ct);

            var ogrenciIdler = ogrenciler.Select(o => o.OgrenciId).ToList();
            var gunSatirlari = await _db.SinifYoklamalar.AsNoTracking()
                .Where(y => ogrenciIdler.Contains(y.OgrenciId)
                         && y.OlusturulmaTarihi >= gun && y.OlusturulmaTarihi < ertesiGun)
                .Select(y => new { y.OgrenciId, y.Ders1, y.Ders2, y.Ders3, y.Ders4, y.Ders5, y.Ders6, y.Ders7, y.Ders8 })
                .ToListAsync(ct);

            // API öğrenci başına günde tek satır yazar (MERGE); yine de birden fazlaysa ilk dolu değer alınır.
            var satirlar = gunSatirlari.GroupBy(y => y.OgrenciId).ToDictionary(g => g.Key, g => g.ToList());
            foreach (var o in ogrenciler)
            {
                if (!satirlar.TryGetValue(o.OgrenciId, out var liste)) continue;
                for (int i = 0; i < SinifGunYoklamaVm.DersSayisi; i++)
                    o.Dersler[i] = liste.Select(y => DersDegeri(y.Ders1, y.Ders2, y.Ders3, y.Ders4, y.Ders5, y.Ders6, y.Ders7, y.Ders8, i))
                                        .FirstOrDefault(d => d.HasValue);
            }

            var dersKayitlari = await _db.SinifYoklamaDersKayitlari.AsNoTracking()
                .Where(k => k.BirimId == birimId && k.Tarih == gun)
                .Select(k => new { k.DersNo, k.Kullanici.KullaniciAdi, Saat = k.GuncellenmeTarihi ?? k.KayitTarihi })
                .ToListAsync(ct);

            var isoGun = (byte)YoklamaTakipKurallari.IsoGun(gun);
            var program = await _db.DersProgramlari.AsNoTracking()
                .Where(p => p.BirimId == birimId && p.Gun == isoGun)
                .Select(p => new { p.DersNo, p.Kullanici.KullaniciAdi })
                .ToListAsync(ct);

            var vm = new SinifGunYoklamaVm { BirimId = birimId, BirimAd = birimAd, Tarih = gun, Ogrenciler = ogrenciler };
            for (int i = 0; i < SinifGunYoklamaVm.DersSayisi; i++)
            {
                var kayit = dersKayitlari.FirstOrDefault(k => k.DersNo == i + 1);
                vm.Dersler.Add(new SinifDersDurumuVm
                {
                    DersNo = i + 1,
                    // Ders kaydı tablosundan önceki günlerde yalnızca öğrenci satırları vardır: öğretmen bilinmez.
                    Alindi = kayit != null || ogrenciler.Any(o => o.Dersler[i].HasValue),
                    OgretmenAdi = kayit?.KullaniciAdi,
                    Saat = kayit?.Saat,
                    SorumluOgretmenAdi = program.FirstOrDefault(p => p.DersNo == i + 1)?.KullaniciAdi
                });
            }

            return vm;
        }

        public async Task<List<AlinmayanDersVm>> AlinmayanDerslerAsync(DateTime tarih, CancellationToken ct = default)
        {
            var gun = tarih.Date;
            var isoGun = (byte)YoklamaTakipKurallari.IsoGun(gun);

            var program = await _db.DersProgramlari.AsNoTracking()
                .Where(p => p.Gun == isoGun && p.Birim.BirimSinifMi && !p.Birim.IsDeleted)
                .Select(p => new { p.BirimId, p.DersNo, p.KullaniciId, p.Birim.BirimAd, p.Kullanici.KullaniciAdi })
                .ToListAsync(ct);
            if (program.Count == 0) return new List<AlinmayanDersVm>();

            var alinanlar = await GunAlinanDerslerAsync(gun, ct);
            var alinmayanlar = YoklamaTakipKurallari.AlinmayanDersler(
                program.Select(p => (p.BirimId, (int)p.DersNo, p.KullaniciId)), alinanlar);

            var adlar = program.ToDictionary(p => (p.BirimId, (int)p.DersNo));
            return alinmayanlar
                .Select(a =>
                {
                    var p = adlar[(a.BirimId, a.DersNo)];
                    return new AlinmayanDersVm
                    {
                        KullaniciId = a.KullaniciId,
                        OgretmenAdi = p.KullaniciAdi,
                        BirimId = a.BirimId,
                        BirimAd = p.BirimAd,
                        DersNo = a.DersNo
                    };
                })
                .OrderBy(a => a.OgretmenAdi).ThenBy(a => a.BirimAd).ThenBy(a => a.DersNo)
                .ToList();
        }

        public async Task<bool> DersProgramiVarMiAsync(CancellationToken ct = default)
            => await _db.DersProgramlari.AnyAsync(p => p.Birim.BirimSinifMi && !p.Birim.IsDeleted, ct);

        // Gün içinde sınıf başına yoklaması alınan ders numaraları (ders kaydı + öğrenci satırları).
        private async Task<Dictionary<int, HashSet<int>>> GunAlinanDerslerAsync(DateTime gun, CancellationToken ct)
        {
            var ertesiGun = gun.AddDays(1);
            var sonuc = new Dictionary<int, HashSet<int>>();

            void Ekle(int birim, int dersNo)
            {
                if (!sonuc.TryGetValue(birim, out var set)) sonuc[birim] = set = new HashSet<int>();
                set.Add(dersNo);
            }

            var kayitlar = await _db.SinifYoklamaDersKayitlari.AsNoTracking()
                .Where(k => k.Tarih == gun)
                .Select(k => new { k.BirimId, k.DersNo })
                .ToListAsync(ct);
            foreach (var k in kayitlar) Ekle(k.BirimId, k.DersNo);

            var satirlar = await _db.SinifYoklamalar.AsNoTracking()
                .Where(y => y.OlusturulmaTarihi >= gun && y.OlusturulmaTarihi < ertesiGun
                         && y.Ogrenci.BirimId != null)
                .Select(y => new { BirimId = y.Ogrenci.BirimId!.Value, y.Ders1, y.Ders2, y.Ders3, y.Ders4, y.Ders5, y.Ders6, y.Ders7, y.Ders8 })
                .ToListAsync(ct);
            foreach (var y in satirlar)
                for (int i = 0; i < SinifGunYoklamaVm.DersSayisi; i++)
                    if (DersDegeri(y.Ders1, y.Ders2, y.Ders3, y.Ders4, y.Ders5, y.Ders6, y.Ders7, y.Ders8, i).HasValue)
                        Ekle(y.BirimId, i + 1);

            return sonuc;
        }

        private static int? DersDegeri(int? d1, int? d2, int? d3, int? d4, int? d5, int? d6, int? d7, int? d8, int index)
            => index switch { 0 => d1, 1 => d2, 2 => d3, 3 => d4, 4 => d5, 5 => d6, 6 => d7, 7 => d8, _ => null };

        // --- Genel Excel (DetayExcel action) ---

        public async Task<List<OgrenciDetayModel>> TumGecislerGetirAsync(
            string? search, DateTime? startDate, DateTime? endDate, IstasyonTipi? istasyon, CancellationToken ct = default)
        {
            return await GecisSorgusu(search, startDate, endDate, istasyon)
                .OrderByDescending(l => l.OgrenciCTarih ?? l.OgrenciGTarih)
                .ToListAsync(ct);
        }

        // --- Tek öğrenci (GirisCikisDetay + DetayExportToExcel) ---

        public async Task<OgrenciModel?> OgrenciBulAsync(int ogrenciId, CancellationToken ct = default)
        {
            return await _db.Ogrenciler
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OgrenciId == ogrenciId, ct);
        }

        public async Task<SayfalanmisListeModel<OgrenciGirisCikisVm>> OgrenciGecisListeleAsync(
            int ogrenciId, DateTime? startDate, DateTime? endDate, IstasyonTipi? istasyon, int page, CancellationToken ct = default)
        {
            var q = _db.OgrenciDetaylar
                .AsNoTracking()
                .Include(d => d.Cihaz)
                .Include(d => d.Ogrenci)
                .Where(d => d.OgrenciId == ogrenciId);

            var hasStart = startDate.HasValue;
            var hasEnd = endDate.HasValue;
            var s = startDate?.Date;
            var eExclusive = endDate?.Date.AddDays(1);

            if (hasStart && hasEnd)
                q = q.Where(d =>
                    (d.OgrenciGTarih.HasValue && d.OgrenciGTarih.Value >= s!.Value && d.OgrenciGTarih.Value < eExclusive!.Value) ||
                    (d.OgrenciCTarih.HasValue && d.OgrenciCTarih.Value >= s!.Value && d.OgrenciCTarih.Value < eExclusive!.Value));
            else if (hasStart)
                q = q.Where(d =>
                    (d.OgrenciGTarih.HasValue && d.OgrenciGTarih.Value >= s!.Value) ||
                    (d.OgrenciCTarih.HasValue && d.OgrenciCTarih.Value >= s!.Value));
            else if (hasEnd)
                q = q.Where(d =>
                    (d.OgrenciGTarih.HasValue && d.OgrenciGTarih.Value < eExclusive!.Value) ||
                    (d.OgrenciCTarih.HasValue && d.OgrenciCTarih.Value < eExclusive!.Value));

            if (istasyon.HasValue)
                q = q.Where(d => d.Cihaz != null && d.Cihaz.IstasyonTipi == istasyon.Value);

            q = q.Where(d => d.OgrenciGTarih.HasValue || d.OgrenciCTarih.HasValue);

            q = q
                .OrderByDescending(d => (d.OgrenciGTarih ?? d.OgrenciCTarih)!.Value.Date)
                .ThenBy(d =>
                    1 + _db.OgrenciDetaylar
                        .Where(x =>
                            x.OgrenciId == d.OgrenciId &&
                            x.OgrenciGTarih.HasValue &&
                            EF.Functions.DateDiffDay(
                                x.OgrenciGTarih.Value,
                                (d.OgrenciGTarih ?? d.OgrenciCTarih)!.Value) == 0 &&
                            x.OgrenciGTarih.Value > (d.OgrenciGTarih ?? d.OgrenciCTarih)!.Value
                        )
                        .Count()
                )
                .ThenByDescending(d => d.OgrenciGTarih.HasValue)
                .ThenByDescending(d => d.OgrenciGTarih ?? d.OgrenciCTarih)
                .ThenByDescending(d => d.OgrenciDetayId);

            var proj = q.Select(h => new OgrenciGirisCikisVm
            {
                OgrenciDetayId = h.OgrenciDetayId,
                OgrenciAdSoyad = h.Ogrenci != null ? h.Ogrenci.OgrenciAdSoyad : "Bilinmiyor",
                OgrenciKartNo = h.Ogrenci != null ? h.Ogrenci.OgrenciKartNo ?? "-" : "-",
                OgrenciGTarih = h.OgrenciGTarih,
                OgrenciCTarih = h.OgrenciCTarih,
                OgrenciGecisTipi = h.OgrenciGecisTipi ?? string.Empty,
                IstasyonTipi = h.IstasyonTipi
            });

            return await SayfalanmisListeModel<OgrenciGirisCikisVm>.CreateAsync(proj, page, 25, ct);
        }

        public async Task<List<SinifYoklamaModel>> OgrenciSinifYoklamaListeleAsync(
            int ogrenciId, DateTime? startDate, DateTime? endDate, CancellationToken ct = default)
        {
            return await OgrenciSinifYoklamaSorgusu(ogrenciId, startDate, endDate)
                .OrderByDescending(x => x.OlusturulmaTarihi)
                .ToListAsync(ct);
        }

        public async Task<List<ServisYoklamaModel>> OgrenciServisYoklamaListeleAsync(
            int ogrenciId, DateTime? startDate, DateTime? endDate, CancellationToken ct = default)
        {
            return await OgrenciServisYoklamaSorgusu(ogrenciId, startDate, endDate)
                .OrderByDescending(x => x.OlusturulmaTarihi)
                .ToListAsync(ct);
        }

        public async Task<List<OgrenciDetayModel>> OgrenciGecislerGetirAsync(
            int ogrenciId, DateTime? startDate, DateTime? endDate, IstasyonTipi? istasyon, CancellationToken ct = default)
        {
            var q = _db.OgrenciDetaylar
                .AsNoTracking()
                .Include(d => d.Cihaz)
                .Where(d => d.OgrenciId == ogrenciId);

            if (startDate.HasValue)
            {
                var sv = startDate.Value.Date;
                q = q.Where(d =>
                    (d.OgrenciGTarih.HasValue && d.OgrenciGTarih.Value >= sv) ||
                    (d.OgrenciCTarih.HasValue && d.OgrenciCTarih.Value >= sv));
            }
            if (endDate.HasValue)
            {
                var ev = endDate.Value.Date.AddDays(1);
                q = q.Where(d =>
                    (d.OgrenciGTarih.HasValue && d.OgrenciGTarih.Value < ev) ||
                    (d.OgrenciCTarih.HasValue && d.OgrenciCTarih.Value < ev));
            }
            if (istasyon.HasValue)
                q = q.Where(d => d.Cihaz != null && d.Cihaz.IstasyonTipi == istasyon.Value);

            return await q.OrderByDescending(d => d.OgrenciGTarih ?? d.OgrenciCTarih).ToListAsync(ct);
        }

        // --- Özel sorgular ---

        private IQueryable<OgrenciDetayModel> GecisSorgusu(
            string? search, DateTime? startDate, DateTime? endDate, IstasyonTipi? istasyon)
        {
            var q = _db.OgrenciDetaylar
                .AsNoTracking()
                .Include(x => x.Ogrenci).ThenInclude(o => o.Birim)
                .Include(x => x.Cihaz)
                .AsQueryable();

            if (startDate.HasValue)
            {
                var sv = startDate.Value.Date;
                q = q.Where(x => (x.OgrenciGTarih ?? x.OgrenciCTarih) >= sv);
            }
            if (endDate.HasValue)
            {
                var ev = endDate.Value.Date.AddDays(1);
                q = q.Where(x => (x.OgrenciGTarih ?? x.OgrenciCTarih) < ev);
            }
            if (istasyon.HasValue)
                q = q.Where(x => x.IstasyonTipi == istasyon.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                if (int.TryParse(s, out var no))
                {
                    q = q.Where(x =>
                        (x.Ogrenci != null && x.Ogrenci.OgrenciNo == no) ||
                        (x.Ogrenci != null && x.Ogrenci.OgrenciKartNo != null && (
                            x.Ogrenci.OgrenciKartNo == s ||
                            EF.Functions.Like(x.Ogrenci.OgrenciKartNo, $"%{s}%")
                        )) ||
                        (x.Ogrenci != null && x.Ogrenci.OgrenciAdSoyad != null && (
                            EF.Functions.Like(EF.Functions.Collate(x.Ogrenci.OgrenciAdSoyad, "Turkish_100_CI_AI"), $"%{s}%") ||
                            EF.Functions.Like(EF.Functions.Collate(x.Ogrenci.OgrenciAdSoyad, "Latin1_General_CI_AI"), $"%{s}%")
                        )));
                }
                else
                {
                    q = q.Where(x =>
                        x.Ogrenci != null && (
                            (x.Ogrenci.OgrenciAdSoyad != null && (
                                EF.Functions.Like(EF.Functions.Collate(x.Ogrenci.OgrenciAdSoyad, "Turkish_100_CI_AI"), $"%{s}%") ||
                                EF.Functions.Like(EF.Functions.Collate(x.Ogrenci.OgrenciAdSoyad, "Latin1_General_CI_AI"), $"%{s}%")
                            )) ||
                            (x.Ogrenci.OgrenciKartNo != null &&
                                EF.Functions.Like(x.Ogrenci.OgrenciKartNo, $"%{s}%"))
                        )
                    );
                }
            }

            return q;
        }

        private IQueryable<SinifYoklamaModel> OgrenciSinifYoklamaSorgusu(
            int ogrenciId, DateTime? startDate, DateTime? endDate)
        {
            var q = _db.SinifYoklamalar
                .AsNoTracking()
                .Include(x => x.Kullanici)
                .Where(x => x.OgrenciId == ogrenciId);

            if (startDate.HasValue)
            {
                var sv = startDate.Value.Date;
                q = q.Where(x => x.OlusturulmaTarihi >= sv);
            }
            if (endDate.HasValue)
            {
                var ev = endDate.Value.Date.AddDays(1);
                q = q.Where(x => x.OlusturulmaTarihi < ev);
            }
            return q;
        }

        private IQueryable<ServisYoklamaModel> OgrenciServisYoklamaSorgusu(
            int ogrenciId, DateTime? startDate, DateTime? endDate)
        {
            var q = _db.ServisYoklamalar
                .AsNoTracking()
                .Include(x => x.Kullanici)
                .Where(x => x.OgrenciId == ogrenciId);

            if (startDate.HasValue)
            {
                var sv = startDate.Value.Date;
                q = q.Where(x => x.OlusturulmaTarihi >= sv);
            }
            if (endDate.HasValue)
            {
                var ev = endDate.Value.Date.AddDays(1);
                q = q.Where(x => x.OlusturulmaTarihi < ev);
            }
            return q;
        }
    }
}
