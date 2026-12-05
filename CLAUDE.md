# CLAUDE.md - OgrenciBilgiSistemi

Multi-tenant okul yönetim sistemi. Web paneli + REST API + MAUI mobil. Her okul ayrı SQL DB. ZKTeco kart okuyucu entegrasyonu.

## Çözüm (7 proje)

```
OgrenciBilgiSistemi/         → MVC paneli (EF Core, ZKTeco, SignalR)
OgrenciBilgiSistemi.Api/     → REST API (JWT, ham SQL)
OgrenciBilgiSistemi.Mobil/   → MAUI (Android + iOS)
OgrenciBilgiSistemi.Shared/  → Ortak modeller, saf kurallar (TenantBaglami, OkulBilgiAyari, Kurallar/)
OgrenciBilgiSistemi.Sms/     → SMS (ilksms.com)
OgrenciBilgiSistemi.Push/    → FCM push bildirimleri
OgrenciBilgiSistemi.Tests/   → Shared kurallarının birim testleri (DB/COM yok)
```

Her projenin (Push ve Tests hariç) **kendi CLAUDE.md**'si vardır — detaylar oradadır.

## Bağımlılık Grafiği

```
MVC, Api  → Shared, Sms, Push
Mobil     → Shared (HTTP üzerinden Api'ye)
```

**MVC ↔ API arasında doğrudan referans YOK.** Aynı DB'yi paylaşırlar.

## MVC vs API

| | MVC | API |
|---|---|---|
| Auth | Cookie | JWT Bearer |
| Tenant | Cookie/Session | JWT `okulKodu` claim |
| DB | EF Core | Raw `SqlClient` |
| Authorize | Global FallbackPolicy | FallbackPolicy (kimlik zorunlu) + `[Authorize]`/`[AllowAnonymous]` |
| Background svc | 7 | 1 |

## Multi-Tenancy

- Tenant listesi: `appsettings.json` → `Okullar[]`.
- DbContext **per-request connection string** alır. Tenant yoksa DB'ye bağlanmaz ("ilk okul" fallback'i yok).
- İstek dışı işler (arka plan servisi, `Task.Run`) kapsamı `TenantKapsamFabrikasi` ile açar: `Olustur(okulKodu)` veya `HerOkulIcinAsync(...)`. Çıplak `IServiceScopeFactory.CreateScope()` ile DB'ye erişme.
- Migration sadece MVC'de; deploy için idempotent script üretip her DB'de çalıştır.

## Genel Yasaklar

- ❌ MVC ↔ API `ProjectReference` ile bağlama.
- ❌ API'de EF Core, MVC'de raw SQL.
- ❌ `DbContextPool` / `AddDbContextPool`.
- ❌ Tenant context olmadan DB sorgusu.
- ❌ ZKTeco çağrısını MVC dışından yapma.
- ❌ MVC için Any CPU / x64 build (ZKTeco COM 32-bit → **x86 zorunlu**).
- ❌ Soft delete'li entity'leri (`RandevuModel`, `OgretmenRandevuModel`, `BildirimModel`, `DuyuruModel`) `Remove()` ile silme → `IsDeleted = true`.
- ❌ Hassas veri (TC, şifre, kart UID, JWT secret, telefon, SMS içeriği) loglama veya commit.
- ❌ JWT secret'ı versiyona giren config'e yazma → env variable.
- ❌ Mobil'de hassas veriyi `Preferences`'a koyma → `SecureStorage`.

## Konfigürasyon

`Okullar[]`, `SmsAyarlari` ve `GenelAdmin` MVC + API'de aynı (üçü de duplicated, her iki backend de okur).

| Sadece | Anahtar |
|---|---|
| API | `Jwt`, `Cors:AllowedOrigins`, `MvcWwwRootPath` |
| Mobil | `KayitSunucuUrl` (embedded resource) |

## Komutlar

```bash
# Derle (MVC dahil; zkemkeeper interop Lib/ altında, COM kaydı gerekmez)
dotnet build OgrenciBilgiSistemi/OgrenciBilgiSistemi.csproj
dotnet build OgrenciBilgiSistemi.Api/OgrenciBilgiSistemi.Api.csproj

# Test (saf kurallar; DB/COM gerekmez)
dotnet test OgrenciBilgiSistemi.Tests/OgrenciBilgiSistemi.Tests.csproj

# Çalıştır
dotnet run --project OgrenciBilgiSistemi/OgrenciBilgiSistemi.csproj
dotnet run --project OgrenciBilgiSistemi.Api/OgrenciBilgiSistemi.Api.csproj
dotnet build OgrenciBilgiSistemi.Mobil -t:Run -f net10.0-android

# Migration (sadece MVC)
dotnet ef migrations add <Isim> --project OgrenciBilgiSistemi/OgrenciBilgiSistemi.csproj
dotnet ef database update --project OgrenciBilgiSistemi/OgrenciBilgiSistemi.csproj
dotnet ef migrations script --idempotent --project OgrenciBilgiSistemi/OgrenciBilgiSistemi.csproj
```

## Naming

- Entity: `*Model` · Service: `I*Service`/`*Service` · View: `*View` · Hub/Filter/Middleware: aynı suffix
- DbSet/tablo: çoğul Türkçe (`Ogrenciler`)
- Kod dili: Türkçe (sınıf, method, namespace dahil)

## Dağıtım

- MVC + API → tek IIS, **x86 app pool**. API, MVC'nin `wwwroot/uploads`'unu serve eder.
- Mobil → Google Play / App Store, API'ye HTTPS.
- Her okul için ayrı SQL Server DB.

## Önemli Davranışlar

- **`AppDbContext.IncludeDeleted`** flag'i çoğu entity'de global query filter'ı kontrol eder. Pasif öğrenci raporu için `true` yap.
- **Profil tabloları** (`VeliProfilModel`, `ServisProfilModel`, `OgretmenProfilModel`): PK = `KullaniciId`.
- **Menu seed**: 36 menü (Id 1-36), yeni eklerken Id 37'den başla.
- **Elle SQL betiği** (`OgrenciBilgiSistemi/Scripts/`) yazılırsa `__EFMigrationsHistory` kaydını da eklemeli; yoksa sonraki idempotent migration betiği aynı adımı tekrar dener. Türkçe karakter içeren betiği `sqlcmd -f 65001` ile çalıştır (yoksa veri bozuk yazılır).
- **Sınıf yoklaması takibi:** API her ders yoklamasında `SinifYoklamaDersKayitlari`'na (sınıf, gün, ders → kim aldı) yazar; "kim almalıydı" MVC'deki haftalık `DersProgramlari`'ndan (Öğretmenler > Ders Programı) okunur. Alınmayan ders kuralı: `Shared/Kurallar/YoklamaTakipKurallari` (ders saati yok; geçmiş günler güncel programa göre).
- **CI**: `.github/workflows/backend-ci.yml` → MVC + API build ve güvenlik açıklı paket kapısı (Mobil: `codemagic.yaml`).
- **SMS + push = outbox (`GonderimKuyrugu` tablosu).** Üretici yalnızca kuyruğa ekler (kaynak bayrağıyla aynı transaction'da, `TekilAnahtar` unique); doğrudan `ISmsService.Gonder` / `IPushBildirimGonderici` çağırma, `Task.Run` ile gönderme. MVC: `IGonderimKuyruguService` + `KuyrukTetikleyici`; API: `IYoklamaSmsBildirimService` (yoklama), `BildirimService` (push). Gönderim/tekrar deneme yalnızca MVC'deki `GonderimKuyruguIsleyici`'de (API'nin eklediği satırlar dahil) → MVC app pool çalışır olmalı (AlwaysRunning). Kurallar: `Shared/Kurallar/GonderimKuyruguKurallari`.
- **Kart okuma kuralları** (öğle çıkışı/dönüşü, yemekhane izni/limiti) tek yerde: `Shared/Kurallar/GecisKurallari` (saf, testli). USB (`KartOkuController`) ve ZKTeco (`KartOkumaOlayIsleyiciService`) yolu `IGecisKarariService` + `GecisKilidi` üzerinden aynı kararı kullanır; kural değişikliği yalnızca orada ve testlerde yapılır.
- **Öğrenci ↔ ZKTeco cihaz senkronu = outbox (`CihazSenkronKuyrugu`).** Öğrenciyi/yemek hakkını değiştiren kod yalnızca `ICihazSenkronService.KuyrugaEkleAsync` çağırır (aynı transaction'da) ve commit sonrası `Tetikle()`; cihaza yazma/silme yalnızca MVC'deki `CihazSenkronIsleyici`'de. Satır "öğrenciyi cihazla eşitle" demektir: kim hangi cihazda olur → `Shared/Kurallar/CihazSenkronKurallari.CihazdaOlmaliMi` (ana kapı: aktif öğrenci; yemekhane: + bu ay yemek hakkı). **Yemek hakkının tek tanımı** MVC `Services/Implementations/YemekHakki.HakkiOlanlar` (o ayın `OgrenciYemekler.Aktif` kaydı; ödeme hak vermez) — kart okuma, cihaz senkronu ve yemekhane log okuma bunu kullanır. Ay başı otomatik eşitleme yok: Yemekhane sayfası "Cihazla Eşitle" elle basılır. Aynı ZKTeco cihazına aynı anda tek bağlantı: `ZkCihazKilidi` + `IZKTecoService.CihazBaglantisiAcAsync` (cihaz ikinci SDK oturumunu -307 ile reddeder; olay bağlantısı ödünç verilir, ayrı `Connect_Net` açılmaz). Cihazdaki kullanıcı Id = `OgrenciId`.
- **Kart no** kaydederken ve okuturken `Shared/Helpers/KartNo.Normalize` (MVC + API).
- **Roller:** Panel = Admin, Öğretmen, GenelAdmin (Veli/Servis panele giremez, yalnızca mobil). Panel yetkisi menü ataması ile; çok menülü controller'larda action → menü eşlemesi `Infrastructure/MenuIslemHaritasi` (rapor menüsü işlem ekranını açmaz). Panel oturumu `OturumDogrulayici` ile ≤5 dk'da güncellenir; giriş ile aynı kuralı `Shared/Kurallar/PanelOturumKurallari`'ndan alır, önbelleği başarılı girişte ve kullanıcı güncelle/silde `OturumDogrulayici.OnbellegiTemizle` ile silinir. Öğretmenin tüm sınıflara erişimi bilinçli kuraldır. Randevu durum geçişleri `Shared/Kurallar/RandevuDurumKurallari`.
- **Mobil oturum (refresh token)** okul DB'sindeki `RefreshTokenlar` tablosunda (şeması MVC migration'ında, okuyup yazan yalnızca API). Eski kayıtları MVC `BildirimCihaziTemizlemeService` siler.

## İlk Bakış Sırası

1. `docs/audit/AUDIT.md`
2. `OgrenciBilgiSistemi/Data/AppDbContext.cs`
3. Her iki `Program.cs`
4. İlgili projenin `CLAUDE.md`'si
