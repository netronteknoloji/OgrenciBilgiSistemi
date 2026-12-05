using Microsoft.EntityFrameworkCore;
using OgrenciBilgiSistemi.Models;

namespace OgrenciBilgiSistemi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // true iken global soft-delete filtreleri bypass edilir (silinmişleri de getirir).
        public bool IncludeDeleted { get; set; } = false;

        public DbSet<BirimModel> Birimler { get; set; }
        public DbSet<KullaniciModel> Kullanicilar { get; set; }
        public DbSet<OgrenciModel> Ogrenciler { get; set; }
        public DbSet<VeliProfilModel> VeliProfiller { get; set; }
        public DbSet<OgrenciDetayModel> OgrenciDetaylar { get; set; }
        public DbSet<KitapModel> Kitaplar { get; set; }
        public DbSet<KitapDetayModel> KitapDetaylar { get; set; }
        public DbSet<CihazModel> Cihazlar { get; set; }
        public DbSet<MenuOgeModel> MenuOgeler { get; set; }
        public DbSet<KullaniciMenuModel> KullaniciMenuOgeler { get; set; }
        public DbSet<OgrenciAidatModel> OgrenciAidatlar { get; set; }
        public DbSet<OgrenciAidatTarifeModel> OgrenciAidatTarifeler { get; set; }
        public DbSet<OgrenciAidatOdemeModel> OgrenciAidatOdemeler { get; set; }
        public DbSet<OgrenciYemekModel> OgrenciYemekler { get; set; }
        public DbSet<OgrenciYemekTarifeModel> OgrenciYemekTarifeler { get; set; }
        public DbSet<OgrenciYemekOdemeModel> OgrenciYemekOdemeler { get; set; }
        public DbSet<ZiyaretciModel> Ziyaretciler { get; set; }
        public DbSet<SinifYoklamaModel> SinifYoklamalar { get; set; }
        public DbSet<SinifYoklamaDersKaydiModel> SinifYoklamaDersKayitlari { get; set; }
        public DbSet<DersProgramiModel> DersProgramlari { get; set; }

        public DbSet<ServisProfilModel> ServisProfiller { get; set; }
        public DbSet<OgretmenProfilModel> OgretmenProfiller { get; set; }
        public DbSet<ServisYoklamaModel> ServisYoklamalar { get; set; }

        public DbSet<RandevuModel> Randevular { get; set; }
        public DbSet<OgretmenRandevuModel> OgretmenRandevular { get; set; }
        public DbSet<BildirimModel> Bildirimler { get; set; }
        public DbSet<DuyuruModel> Duyurular { get; set; }
        public DbSet<DuyuruOkumaModel> DuyuruOkumalari { get; set; }
        public DbSet<SmsGonderimGecmisiModel> SmsGonderimGecmisleri { get; set; }
        public DbSet<BildirimCihaziModel> BildirimCihazlari { get; set; }
        public DbSet<GonderimKuyruguModel> GonderimKuyrugu { get; set; }
        public DbSet<CihazSenkronKuyruguModel> CihazSenkronKuyrugu { get; set; }
        public DbSet<RefreshTokenModel> RefreshTokenlar { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =========================
            // GLOBAL QUERY FILTER
            // =========================
            modelBuilder.Entity<OgrenciModel>()
                .HasQueryFilter(o => !o.IsDeleted || IncludeDeleted);

            // =========================
            // OGRENCI <-> KULLANICI/OGRETMEN (optional)
            // =========================
            modelBuilder.Entity<KullaniciModel>()
                .HasMany(k => k.Ogrenciler)
                .WithOne(o => o.Ogretmen)
                .HasForeignKey(o => o.OgretmenId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OgrenciModel>()
                .HasOne(o => o.Veli)
                .WithMany()
                .HasForeignKey(o => o.VeliId)
                .OnDelete(DeleteBehavior.Restrict);

            // =========================
            // OGRENCI <-> BIRIM (optional)
            // =========================
            modelBuilder.Entity<OgrenciModel>()
                .HasOne(o => o.Birim)
                .WithMany(b => b.Ogrenciler)
                .HasForeignKey(o => o.BirimId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // =========================
            // OGRENCI DETAYLAR
            // =========================
            modelBuilder.Entity<OgrenciDetayModel>()
                .HasOne(d => d.Ogrenci)
                .WithMany(o => o.OgrenciDetaylar)
                .HasForeignKey(d => d.OgrenciId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OgrenciDetayModel>()
                .HasOne(d => d.Cihaz)
                .WithMany()
                .HasForeignKey(d => d.CihazId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OgrenciDetayModel>()
                .HasQueryFilter(d => !d.Ogrenci.IsDeleted || IncludeDeleted);

            // COALESCE(GTarih, CTarih) ile yapılan tarih filtre/sıralamaları için (raporlar, mobil liste, SMS taraması).
            // SQL Server, sorgudaki aynı COALESCE ifadesini bu kolonla eşleştirip indeksi kullanır.
            modelBuilder.Entity<OgrenciDetayModel>(e =>
            {
                e.Property(d => d.OlayZamani)
                 .HasComputedColumnSql("COALESCE([OgrenciGTarih],[OgrenciCTarih])", stored: true);

                e.HasIndex(d => d.OlayZamani)
                 // Tarama sorgusu tablo okumadan karşılansın (SMS bayrağı ve tarihler dahil)
                 .IncludeProperties(d => new { d.OgrenciId, d.IstasyonTipi, d.OgrenciSmsGonderildi, d.OgrenciGTarih, d.OgrenciCTarih })
                 .HasDatabaseName("IX_OgrenciDetaylar_OlayZamani");

                e.HasIndex(d => new { d.OgrenciId, d.OlayZamani })
                 .HasDatabaseName("IX_OgrenciDetaylar_OgrenciId_OlayZamani");
            });

            // =========================
            // KITAP DETAY (matching filter + ilişkiyi netleştir)
            // =========================
            modelBuilder.Entity<KitapDetayModel>()
                .HasOne(k => k.Ogrenci)
                .WithMany() // Ogrenci tarafında ayrı koleksiyon yok
                .HasForeignKey(k => k.OgrenciId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            modelBuilder.Entity<KitapDetayModel>()
                .HasOne(k => k.Kitap)
                .WithMany()
                .HasForeignKey(k => k.KitapId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            modelBuilder.Entity<KitapDetayModel>()
                .HasQueryFilter(k => !k.Ogrenci.IsDeleted || IncludeDeleted);

            // =========================
            // YEMEK: KAYIT (required -> Ogrenci)
            // =========================
            modelBuilder.Entity<OgrenciYemekModel>(b =>
            {
                b.HasOne(y => y.Ogrenci)
                 .WithMany(o => o.OgrenciYemekler)
                 .HasForeignKey(y => y.OgrenciId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                b.HasIndex(y => new { y.OgrenciId, y.Yil, y.Ay }).IsUnique();
            });

            modelBuilder.Entity<OgrenciYemekModel>()
                .HasQueryFilter(y => !y.Ogrenci.IsDeleted || IncludeDeleted);

            // =========================
            // YEMEK: TARIFE (required -> Ogrenci)
            // =========================
            modelBuilder.Entity<OgrenciYemekTarifeModel>(e =>
            {
                e.HasOne(t => t.Ogrenci)
                 .WithMany()
                 .HasForeignKey(t => t.OgrenciId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                e.HasIndex(x => new { x.OgrenciId, x.Yil }).IsUnique();
            });

            modelBuilder.Entity<OgrenciYemekTarifeModel>()
                .HasQueryFilter(t => !t.Ogrenci.IsDeleted || IncludeDeleted);

            // =========================
            // YEMEK: ODEME (required -> Ogrenci)
            // =========================
            modelBuilder.Entity<OgrenciYemekOdemeModel>(e =>
            {
                e.HasOne(p => p.Ogrenci)
                 .WithMany()
                 .HasForeignKey(p => p.OgrenciId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                e.HasIndex(x => new { x.OgrenciId, x.Yil, x.Ay }); // gerekirse .IsUnique()
            });

            modelBuilder.Entity<OgrenciYemekOdemeModel>()
                .HasQueryFilter(p => (!p.IsDeleted || IncludeDeleted) && (!p.Ogrenci.IsDeleted || IncludeDeleted));

            // =========================
            // AIDAT: KAYIT (required -> Ogrenci)
            // =========================
            modelBuilder.Entity<OgrenciAidatModel>(e =>
            {
                e.HasOne(a => a.Ogrenci)
                 .WithMany(o => o.OgrenciAidatlar)
                 .HasForeignKey(a => a.OgrenciId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                e.HasIndex(x => new { x.OgrenciId, x.BaslangicYil }).IsUnique();

                e.ToTable(tb =>
                {
                    tb.HasCheckConstraint("CK_Aidat_BaslangicYil", "[BaslangicYil] BETWEEN 2000 AND 2100");
                    tb.HasCheckConstraint("CK_Aidat_Pozitif", "[Borc] IS NULL OR [Borc] >= 0");
                });
            });

            modelBuilder.Entity<OgrenciAidatModel>()
                .HasQueryFilter(a => !a.Ogrenci.IsDeleted || IncludeDeleted);

            // =========================
            // AIDAT: ODEME (required -> Aidat -> Ogrenci)
            // =========================
            modelBuilder.Entity<OgrenciAidatOdemeModel>(e =>
            {
                e.HasOne(x => x.OgrenciAidat)
                 .WithMany(a => a.Odemeler)
                 .HasForeignKey(x => x.OgrenciAidatId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                e.HasIndex(x => new { x.OgrenciAidatId, x.OdemeTarihi });

                e.ToTable(tb =>
                {
                    tb.HasCheckConstraint("CK_AidatOdeme_Tutar_Pozitif", "[Tutar] > 0 OR [IsDeleted] = 1");
                });
            });

            modelBuilder.Entity<OgrenciAidatOdemeModel>()
                .HasQueryFilter(x => (!x.IsDeleted || IncludeDeleted) && (!x.OgrenciAidat.Ogrenci.IsDeleted || IncludeDeleted));

            // =========================
            // AIDAT: TARIFE (global)
            // =========================
            modelBuilder.Entity<OgrenciAidatTarifeModel>(e =>
            {
                e.ToTable(tb =>
                {
                    tb.HasCheckConstraint("CK_Tarife_BaslangicYil", "[BaslangicYil] BETWEEN 2000 AND 2100");
                    tb.HasCheckConstraint("CK_Tarife_Tutar", "[Tutar] >= 0");
                });
            });

            // =========================
            // OGRENCI <-> KULLANICI/SERVIS (optional)
            // =========================            
            modelBuilder.Entity<OgrenciModel>()
                .HasOne(o => o.ServisKullanici)
                .WithMany()
                .HasForeignKey(o => o.ServisId)
                .OnDelete(DeleteBehavior.Restrict); 

            // =========================
            // KULLANICI <-> VELIPROFIL (1:1)
            // =========================
            modelBuilder.Entity<VeliProfilModel>()
                .HasKey(v => v.KullaniciId);

            modelBuilder.Entity<KullaniciModel>()
                .HasOne(k => k.VeliProfil)
                .WithOne(v => v.Kullanici)
                .HasForeignKey<VeliProfilModel>(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            // =========================
            // KULLANICI <-> SERVISPROFIL (1:1)
            // =========================
            modelBuilder.Entity<ServisProfilModel>()
                .HasKey(s => s.KullaniciId);

            modelBuilder.Entity<KullaniciModel>()
                .HasOne(k => k.ServisProfil)
                .WithOne(s => s.Kullanici)
                .HasForeignKey<ServisProfilModel>(s => s.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            // =========================
            // KULLANICI <-> OGRETMENPROFIL (1:1)
            // =========================
            modelBuilder.Entity<OgretmenProfilModel>()
                .HasKey(o => o.KullaniciId);

            modelBuilder.Entity<KullaniciModel>()
                .HasOne(k => k.OgretmenProfil)
                .WithOne(o => o.Kullanici)
                .HasForeignKey<OgretmenProfilModel>(o => o.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            // =========================
            // OGRETMENPROFIL <-> BIRIM (optional)
            // =========================
            modelBuilder.Entity<OgretmenProfilModel>()
                .HasOne(o => o.Birim)
                .WithMany()
                .HasForeignKey(o => o.BirimId)
                .OnDelete(DeleteBehavior.SetNull);

            // =========================
            // ZIYARETCI <-> KULLANICI (optional)
            // =========================
            modelBuilder.Entity<ZiyaretciModel>()
                .HasOne(z => z.Kullanici)
                .WithMany(k => k.Ziyaretciler)
                .HasForeignKey(z => z.KullaniciId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ZiyaretciModel>()
                .HasOne(z => z.Cihaz)
                .WithMany()
                .HasForeignKey(z => z.CihazId)
                .OnDelete(DeleteBehavior.SetNull);

            // =========================
            // SINIF YOKLAMA
            // =========================
            modelBuilder.Entity<SinifYoklamaModel>(e =>
            {
                // Günlük yoklama SMS taraması tarih aralığıyla çalışır
                e.HasIndex(y => y.OlusturulmaTarihi)
                 .IncludeProperties(y => new { y.OgrenciId, y.SmsDurumu, y.Ders1, y.Ders2, y.Ders3, y.Ders4, y.Ders5, y.Ders6, y.Ders7, y.Ders8 })
                 .HasDatabaseName("IX_SinifYoklamalar_OlusturulmaTarihi");

                e.HasOne(sy => sy.Ogrenci)
                 .WithMany(o => o.SinifYoklamalar)
                 .HasForeignKey(sy => sy.OgrenciId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                e.HasOne(sy => sy.Kullanici)
                 .WithMany(k => k.SinifYoklamalar)
                 .HasForeignKey(sy => sy.KullaniciId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                e.HasIndex(sy => new { sy.OgrenciId, sy.OlusturulmaTarihi });
            });

            modelBuilder.Entity<SinifYoklamaModel>()
                .HasQueryFilter(sy => !sy.Ogrenci.IsDeleted || IncludeDeleted);

            // Ders bazında yoklamayı kimin aldığı (yazan: API TopluYoklamaKaydetAsync)
            modelBuilder.Entity<SinifYoklamaDersKaydiModel>(e =>
            {
                e.HasIndex(x => new { x.BirimId, x.Tarih, x.DersNo }).IsUnique();
                e.HasIndex(x => x.Tarih);

                e.HasOne(x => x.Birim)
                 .WithMany()
                 .HasForeignKey(x => x.BirimId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.Kullanici)
                 .WithMany()
                 .HasForeignKey(x => x.KullaniciId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.ToTable(tb => tb.HasCheckConstraint("CK_SinifYoklamaDersKaydi_DersNo", "[DersNo] BETWEEN 1 AND 8"));
            });

            // Haftalık ders programı (yoklama almayan öğretmen takibi)
            modelBuilder.Entity<DersProgramiModel>(e =>
            {
                e.HasIndex(x => new { x.BirimId, x.Gun, x.DersNo }).IsUnique();

                e.HasOne(x => x.Birim)
                 .WithMany()
                 .HasForeignKey(x => x.BirimId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.Kullanici)
                 .WithMany()
                 .HasForeignKey(x => x.KullaniciId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.ToTable(tb =>
                {
                    tb.HasCheckConstraint("CK_DersProgrami_Gun", "[Gun] BETWEEN 1 AND 7");
                    tb.HasCheckConstraint("CK_DersProgrami_DersNo", "[DersNo] BETWEEN 1 AND 8");
                });
            });

            // =========================
            // SERVIS YOKLAMA
            // =========================
            modelBuilder.Entity<ServisYoklamaModel>(e =>
            {
                e.HasIndex(y => y.OlusturulmaTarihi)
                 .HasDatabaseName("IX_ServisYoklamalar_OlusturulmaTarihi");

                e.HasOne(sy => sy.Ogrenci)
                 .WithMany(o => o.ServisYoklamalar)
                 .HasForeignKey(sy => sy.OgrenciId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                e.HasOne(sy => sy.Kullanici)
                 .WithMany(k => k.ServisYoklamalar)
                 .HasForeignKey(sy => sy.KullaniciId)
                 .OnDelete(DeleteBehavior.Restrict)
                 .IsRequired();

                e.HasIndex(sy => new { sy.KullaniciId, sy.OgrenciId, sy.Periyot, sy.OlusturulmaTarihi });
            });

            modelBuilder.Entity<ServisYoklamaModel>()
                .HasQueryFilter(sy => !sy.Ogrenci.IsDeleted || IncludeDeleted);

            // =========================
            // UNIQUE INDEKSLER
            // =========================

            // Öğrenci numarası — her numara yalnızca bir öğrenciye ait olabilir
            modelBuilder.Entity<OgrenciModel>()
                .HasIndex(o => o.OgrenciNo)
                .HasDatabaseName("IX_Ogrenciler_OgrenciNo");

            // Kart numarası — bir kart birden fazla öğrenciye atanamaz
            // Boş/null değerler benzersizlik kapsamı dışında tutulur
            modelBuilder.Entity<OgrenciModel>()
                .HasIndex(o => o.OgrenciKartNo)
                .IsUnique()
                .HasFilter("[OgrenciKartNo] IS NOT NULL AND [OgrenciKartNo] != ''")
                .HasDatabaseName("UX_Ogrenciler_OgrenciKartNo");

            // Kullanıcı adı — aktif kullanıcılar arasında benzersiz (giriş bu alanla yapılır)
            modelBuilder.Entity<KullaniciModel>()
                .HasIndex(k => k.KullaniciAdi)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("IX_Kullanicilar_KullaniciAdi");

            modelBuilder.Entity<KullaniciModel>()
                .HasIndex(k => k.Telefon)
                .HasFilter("[Telefon] IS NOT NULL AND [Telefon] != ''")
                .HasDatabaseName("IX_Kullanicilar_Telefon");

            // =========================
            // RANDEVU
            // =========================

            modelBuilder.Entity<RandevuModel>()
                .HasOne(r => r.Ogretmen)
                .WithMany()
                .HasForeignKey(r => r.OgretmenKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RandevuModel>()
                .HasOne(r => r.Veli)
                .WithMany()
                .HasForeignKey(r => r.VeliKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RandevuModel>()
                .HasOne(r => r.Ogrenci)
                .WithMany()
                .HasForeignKey(r => r.OgrenciId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RandevuModel>()
                .HasQueryFilter(r => !r.IsDeleted);

            modelBuilder.Entity<RandevuModel>()
                .HasIndex(r => r.RandevuTarihi)
                .HasDatabaseName("IX_Randevular_Tarih");

            modelBuilder.Entity<RandevuModel>()
                .HasIndex(r => new { r.OgretmenKullaniciId, r.RandevuTarihi })
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("IX_Randevular_OgretmenTarih");

            // =========================
            // OGRETMEN RANDEVU TAKVIM
            // =========================

            modelBuilder.Entity<OgretmenRandevuModel>()
                .HasOne(m => m.Ogretmen)
                .WithMany()
                .HasForeignKey(m => m.OgretmenKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OgretmenRandevuModel>()
                .HasQueryFilter(m => !m.IsDeleted);

            modelBuilder.Entity<OgretmenRandevuModel>()
                .HasIndex(m => new { m.OgretmenKullaniciId, m.Tarih, m.BaslangicSaati })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_OgretmenRandevular_Slot");

            // =========================
            // BILDIRIM
            // =========================

            // Bildirim listesi alıcıya göre süzülüp tarihe göre sıralanır
            modelBuilder.Entity<BildirimModel>()
                .HasIndex(b => new { b.AliciKullaniciId, b.OlusturulmaTarihi })
                .HasDatabaseName("IX_Bildirimler_Alici_Tarih");

            modelBuilder.Entity<BildirimModel>()
                .HasOne(b => b.Alici)
                .WithMany()
                .HasForeignKey(b => b.AliciKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BildirimModel>()
                .HasOne(b => b.Randevu)
                .WithMany()
                .HasForeignKey(b => b.RandevuId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BildirimModel>()
                .HasQueryFilter(b => !b.IsDeleted);

            modelBuilder.Entity<BildirimModel>()
                .HasIndex(b => new { b.AliciKullaniciId, b.Okundu })
                .HasDatabaseName("IX_Bildirimler_Alici_Okundu");

            // =========================
            // DUYURU
            // =========================

            modelBuilder.Entity<DuyuruModel>()
                .HasOne(d => d.Olusturan)
                .WithMany()
                .HasForeignKey(d => d.OlusturanKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DuyuruModel>()
                .HasQueryFilter(d => !d.IsDeleted);

            modelBuilder.Entity<DuyuruModel>()
                .HasIndex(d => d.OlusturulmaTarihi)
                .HasDatabaseName("IX_Duyurular_Tarih");

            modelBuilder.Entity<DuyuruModel>()
                .HasIndex(d => d.OlusturanKullaniciId)
                .HasDatabaseName("IX_Duyurular_Olusturan");

            // =========================
            // DUYURU OKUMA
            // =========================

            modelBuilder.Entity<DuyuruOkumaModel>()
                .HasOne(o => o.Duyuru)
                .WithMany()
                .HasForeignKey(o => o.DuyuruId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DuyuruOkumaModel>()
                .HasOne(o => o.Kullanici)
                .WithMany()
                .HasForeignKey(o => o.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            // DuyuruOkuma kayıtları duyuru soft-delete'inden bağımsız olarak korunur.
            // o => true: EF Core'un navigation-filter tutarsızlık uyarısını (10622) bastırır.
            modelBuilder.Entity<DuyuruOkumaModel>()
                .HasQueryFilter(o => true);

            // Aynı (DuyuruId, KullaniciId) için tek satır — idempotent okundu işareti
            modelBuilder.Entity<DuyuruOkumaModel>()
                .HasIndex(o => new { o.DuyuruId, o.KullaniciId })
                .IsUnique()
                .HasDatabaseName("IX_DuyuruOkumalar_Duyuru_Kullanici_Unique");

            modelBuilder.Entity<DuyuruOkumaModel>()
                .HasIndex(o => o.KullaniciId)
                .HasDatabaseName("IX_DuyuruOkumalar_Kullanici");

            // =========================
            // SMS GONDERIM GECMISI
            // =========================
            modelBuilder.Entity<SmsGonderimGecmisiModel>(e =>
            {
                e.HasOne(g => g.Ogrenci)
                 .WithMany()
                 .HasForeignKey(g => g.OgrenciId)
                 .OnDelete(DeleteBehavior.SetNull)
                 .IsRequired(false);

                // Bir öğrencinin SMS geçmişi sorguları
                e.HasIndex(g => new { g.OgrenciId, g.GonderimZamani })
                 .HasDatabaseName("IX_SmsGonderimGecmisi_Ogrenci_Zaman");

                // Tip + tarih bazlı raporlama
                e.HasIndex(g => new { g.Tip, g.GonderimZamani })
                 .HasDatabaseName("IX_SmsGonderimGecmisi_Tip_Zaman");
            });

            // =========================
            // GONDERIM KUYRUGU (SMS + push outbox)
            // =========================
            modelBuilder.Entity<GonderimKuyruguModel>(e =>
            {
                e.Property(k => k.Kanal).HasConversion<byte>();
                e.Property(k => k.Durum).HasConversion<byte>();

                e.HasOne(k => k.Bildirim)
                 .WithMany()
                 .HasForeignKey(k => k.BildirimId)
                 .OnDelete(DeleteBehavior.NoAction)
                 .IsRequired(false);

                // Aynı kaynak (geçiş/yoklama) ikinci kez kuyruğa alınamaz
                e.HasIndex(k => k.TekilAnahtar)
                 .IsUnique()
                 .HasFilter("[TekilAnahtar] IS NOT NULL")
                 .HasDatabaseName("UX_GonderimKuyrugu_TekilAnahtar");

                // Bir bildirimin push'u tek kez kuyruğa alınır
                e.HasIndex(k => k.BildirimId)
                 .IsUnique()
                 .HasFilter("[BildirimId] IS NOT NULL")
                 .HasDatabaseName("UX_GonderimKuyrugu_BildirimId");

                // Gönderici: bekleyen/kilidi düşmüş satırları alır
                e.HasIndex(k => new { k.Durum, k.SonrakiDeneme })
                 .HasDatabaseName("IX_GonderimKuyrugu_Durum_SonrakiDeneme");
            });

            // =========================
            // CIHAZ SENKRON KUYRUGU (öğrenci ↔ ZKTeco outbox)
            // =========================
            modelBuilder.Entity<CihazSenkronKuyruguModel>(e =>
            {
                e.Property(k => k.Durum).HasConversion<byte>();
                e.Property(k => k.SonIslem).HasConversion<byte>();

                e.HasOne<CihazModel>()
                 .WithMany()
                 .HasForeignKey(k => k.CihazId)
                 .OnDelete(DeleteBehavior.NoAction);

                e.HasOne<OgrenciModel>()
                 .WithMany()
                 .HasForeignKey(k => k.OgrenciId)
                 .OnDelete(DeleteBehavior.NoAction);

                // Aynı cihaz + öğrenci için tek bekleyen satır (işlenirken gelen değişiklik yeni satır açar)
                e.HasIndex(k => new { k.CihazId, k.OgrenciId })
                 .IsUnique()
                 .HasFilter("[Durum] = 0")
                 .HasDatabaseName("UX_CihazSenkronKuyrugu_Bekleyen");

                // İşleyici: bekleyen/kilidi düşmüş satırları alır
                e.HasIndex(k => new { k.Durum, k.SonrakiDeneme })
                 .HasDatabaseName("IX_CihazSenkronKuyrugu_Durum_SonrakiDeneme");

                // Panel: cihaz başına özet
                e.HasIndex(k => new { k.CihazId, k.Durum })
                 .HasDatabaseName("IX_CihazSenkronKuyrugu_Cihaz_Durum");
            });

            // =========================
            // REFRESH TOKEN (mobil API oturumları)
            // =========================
            modelBuilder.Entity<RefreshTokenModel>(e =>
            {
                e.HasIndex(r => r.TokenHash)
                 .IsUnique()
                 .HasDatabaseName("UX_RefreshTokenlar_TokenHash");

                // Şifre değişikliği/pasife alma: kullanıcının tüm oturumları iptal
                e.HasIndex(r => r.KullaniciId)
                 .HasDatabaseName("IX_RefreshTokenlar_KullaniciId");

                // Çıkış: yalnızca o cihazın oturumu iptal
                e.HasIndex(r => r.OturumId)
                 .HasDatabaseName("IX_RefreshTokenlar_OturumId");
            });

            // =========================
            // BILDIRIM CIHAZI
            // =========================
            modelBuilder.Entity<BildirimCihaziModel>(e =>
            {
                e.HasOne(p => p.Kullanici)
                 .WithMany()
                 .HasForeignKey(p => p.KullaniciId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasIndex(p => p.FcmToken)
                 .IsUnique()
                 .HasFilter("[IsDeleted] = 0")
                 .HasDatabaseName("UX_BildirimCihazlari_FcmToken_Aktif");

                e.HasIndex(p => new { p.KullaniciId, p.IsDeleted })
                 .HasDatabaseName("IX_BildirimCihazlari_Kullanici_Aktif");
            });

            // =========================
            // PERFORMANS INDEKSLERI
            // =========================

            // Rol bazlı yetkilendirme sorgularında kullanılır
            modelBuilder.Entity<KullaniciModel>()
                .HasIndex(k => k.Rol)
                .HasDatabaseName("IX_Kullanicilar_Rol");

            // Sınıfa göre öğrenci filtreleme sorgularında kullanılır
            modelBuilder.Entity<OgrenciModel>()
                .HasIndex(o => o.BirimId)
                .HasDatabaseName("IX_Ogrenciler_BirimId");

            // =========================
            // KULLANICI-MENU (M:N)
            // =========================
            modelBuilder.Entity<KullaniciMenuModel>()
                .HasKey(x => new { x.KullaniciId, x.MenuOgeId });

            modelBuilder.Entity<KullaniciMenuModel>()
                .HasOne(x => x.Kullanici)
                .WithMany(k => k.KullaniciMenuler)
                .HasForeignKey(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<KullaniciMenuModel>()
                .HasOne(x => x.MenuOge)
                .WithMany(m => m.KullaniciMenuler)
                .HasForeignKey(x => x.MenuOgeId)
                .OnDelete(DeleteBehavior.Restrict);

            // *** KÖPRÜYE SEED YOK *** (FK hatası yaşamamak için)
            // Kullanıcı-menü atamalarını UI veya Program.cs'de runtime olarak ekleyebilirsin.

            // =========================
            // MENU HİYERARŞİSİ + SEED
            // =========================
            modelBuilder.Entity<MenuOgeModel>()
                .HasOne(m => m.AnaMenu)
                .WithMany(m => m.AltMenuler)
                .HasForeignKey(m => m.AnaMenuId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MenuOgeModel>()
                .HasIndex(m => new { m.AnaMenuId, m.Sirala });

            modelBuilder.Entity<MenuOgeModel>().HasData(
                new MenuOgeModel { Id = 1, Baslik = "Ana Sayfa", Controller = "Home", Action = "Index", AnaMenuId = null, Sirala = 1 },
                new MenuOgeModel { Id = 2, Baslik = "Öğretmenler", Controller = null, Action = null, AnaMenuId = null, Sirala = 2 },
                new MenuOgeModel { Id = 3, Baslik = "Birim İşlemleri", Controller = "Birimler", Action = "Index", AnaMenuId = 2, Sirala = 1 },
                new MenuOgeModel { Id = 4, Baslik = "Öğretmen İşlemleri", Controller = "Ogretmenler", Action = "Index", AnaMenuId = 2, Sirala = 2 },
                new MenuOgeModel { Id = 5, Baslik = "Öğrenciler", Controller = null, Action = null, AnaMenuId = null, Sirala = 3 },
                new MenuOgeModel { Id = 6, Baslik = "Öğrenci İşlemleri", Controller = "Ogrenciler", Action = "Index", AnaMenuId = 5, Sirala = 1 },
                new MenuOgeModel { Id = 7, Baslik = "Aidat İşlemleri", Controller = "Aidat", Action = "Index", AnaMenuId = 5, Sirala = 2 },
                new MenuOgeModel { Id = 8, Baslik = "Yemekhane İşlemleri", Controller = "Yemekhane", Action = "Index", AnaMenuId = 5, Sirala = 3 },
                new MenuOgeModel { Id = 9, Baslik = "Ziyaretçiler", Controller = null, Action = null, AnaMenuId = null, Sirala = 4 },
                new MenuOgeModel { Id = 10, Baslik = "Ziyaretçi İşlemleri", Controller = "Ziyaretciler", Action = "Index", AnaMenuId = 9, Sirala = 1 },
                new MenuOgeModel { Id = 11, Baslik = "Kullanıcılar", Controller = null, Action = null, AnaMenuId = null, Sirala = 5 },
                new MenuOgeModel { Id = 12, Baslik = "Kullanıcı İşlemleri", Controller = "Kullanicilar", Action = "Index", AnaMenuId = 11, Sirala = 1 },
                new MenuOgeModel { Id = 13, Baslik = "Kitaplar", Controller = null, Action = null, AnaMenuId = null, Sirala = 6 },
                new MenuOgeModel { Id = 14, Baslik = "Kitap İşlemleri", Controller = "Kitaplar", Action = "Index", AnaMenuId = 13, Sirala = 1 },
                new MenuOgeModel { Id = 15, Baslik = "Kitap Hareketleri", Controller = "KitapDetaylar", Action = "Index", AnaMenuId = 13, Sirala = 2 },
                new MenuOgeModel { Id = 16, Baslik = "Cihazlar", Controller = null, Action = null, AnaMenuId = null, Sirala = 7 },
                new MenuOgeModel { Id = 17, Baslik = "Cihaz İşlemleri", Controller = "Cihazlar", Action = "Index", AnaMenuId = 16, Sirala = 1 },
                new MenuOgeModel { Id = 18, Baslik = "Raporlar", Controller = null, Action = null, AnaMenuId = null, Sirala = 8 },
                new MenuOgeModel { Id = 19, Baslik = "Öğrenci Giriş Çıkış Raporları", Controller = "OgrenciGirisCikis", Action = "Detay", AnaMenuId = 18, Sirala = 1 },
                new MenuOgeModel { Id = 20, Baslik = "Öğrenci Veli Raporu", Controller = "Ogrenciler", Action = "OgrenciVeliRapor", AnaMenuId = 18, Sirala = 2 },
                new MenuOgeModel { Id = 21, Baslik = "Öğrenci Aidat Raporu", Controller = "Aidat", Action = "AidatRapor", AnaMenuId = 18, Sirala = 3 },
                new MenuOgeModel { Id = 22, Baslik = "Öğrenci Ziyaretçi Raporu", Controller = "Ziyaretciler", Action = "ZiyaretciRapor", AnaMenuId = 18, Sirala = 4 },
                new MenuOgeModel { Id = 23, Baslik = "Öğrenci Yemek Raporu", Controller = "Yemekhane", Action = "YemekRapor", AnaMenuId = 18, Sirala = 5 },
                new MenuOgeModel { Id = 24, Baslik = "Kart Oku", Controller = null, Action = null, AnaMenuId = null, Sirala = 9 },
                new MenuOgeModel { Id = 25, Baslik = "Kart Okuma Ekranı", Controller = "KartOku", Action = "Index", AnaMenuId = 24, Sirala = 1 },
                new MenuOgeModel { Id = 26, Baslik = "Servisler", Controller = null, Action = null, AnaMenuId = null, Sirala = 10 },
                new MenuOgeModel { Id = 27, Baslik = "Servis İşlemleri", Controller = "Servisler", Action = "Index", AnaMenuId = 26, Sirala = 1 },
                new MenuOgeModel { Id = 28, Baslik = "Veliler", Controller = null, Action = null, AnaMenuId = null, Sirala = 11 },
                new MenuOgeModel { Id = 29, Baslik = "Veli İşlemleri", Controller = "Veliler", Action = "Index", AnaMenuId = 28, Sirala = 1 },
                new MenuOgeModel { Id = 30, Baslik = "Randevular", Controller = null, Action = null, AnaMenuId = null, Sirala = 12 },
                new MenuOgeModel { Id = 31, Baslik = "Randevu Listesi", Controller = "Randevular", Action = "Index", AnaMenuId = 30, Sirala = 1 },
                new MenuOgeModel { Id = 32, Baslik = "Öğretmen Randevu Takvimi", Controller = "OgretmenRandevu", Action = "Index", AnaMenuId = 30, Sirala = 2 },
                new MenuOgeModel { Id = 33, Baslik = "Duyurular", Controller = null, Action = null, AnaMenuId = null, Sirala = 13 },
                new MenuOgeModel { Id = 34, Baslik = "Duyuru İşlemleri", Controller = "Duyurular", Action = "Index", AnaMenuId = 33, Sirala = 1 },
                new MenuOgeModel { Id = 35, Baslik = "Servis Şoför Raporu", Controller = "ServisRapor", Action = "Index", AnaMenuId = 18, Sirala = 6 },
                new MenuOgeModel { Id = 36, Baslik = "Ders Programı", Controller = "DersProgrami", Action = "Index", AnaMenuId = 2, Sirala = 3 }
            );
        }
    }
}