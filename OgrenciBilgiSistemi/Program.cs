using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using OgrenciBilgiSistemi.Abstractions;
using OgrenciBilgiSistemi.Infrastructure;
using OgrenciBilgiSistemi.Infrastructure.FileStorage;
using OgrenciBilgiSistemi.Data;
using OgrenciBilgiSistemi.Hubs;
using OgrenciBilgiSistemi.Shared.Models;
using OgrenciBilgiSistemi.Shared.Services;
using OgrenciBilgiSistemi.Sms;
using OgrenciBilgiSistemi.Push;
using OgrenciBilgiSistemi.Services.BackgroundServices;
using OgrenciBilgiSistemi.Services.Implementations;
using OgrenciBilgiSistemi.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);
var env = builder.Environment;

// --------------------
// Multi-tenant yapılandırma
// --------------------
var okullar = builder.Configuration.GetSection("Okullar").Get<List<OkulBilgiAyari>>();
if (okullar is null || okullar.Count == 0)
    throw new InvalidOperationException("Okullar yapılandırılmamış. appsettings.json içinde Okullar bölümünü ekleyin.");

builder.Services.Configure<List<OkulBilgiAyari>>(builder.Configuration.GetSection("Okullar"));
builder.Services.Configure<KartOkumaAyarlari>(builder.Configuration.GetSection("KartOkuma"));
builder.Services.AddSingleton<OkulYapilandirmaServisi>();
builder.Services.AddScoped<TenantBaglami>();
builder.Services.AddSingleton<TenantKapsamFabrikasi>();

// --------------------
// DbContext — per-request connection string (pool kullanılamaz)
// Tenant yoksa sağlayıcı yapılandırılmaz: DbContext ilk kullanımda hata verir (başka okula düşmez).
// İstek dışı işler (arka plan, Task.Run) kapsamı TenantKapsamFabrikasi ile açmalıdır.
// --------------------
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var tenantBaglami = serviceProvider.GetRequiredService<TenantBaglami>();
    if (!string.IsNullOrEmpty(tenantBaglami.ConnectionString))
    {
        options.UseSqlServer(tenantBaglami.ConnectionString, sql =>
            sql.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null));
    }
});

// --------------------
// MVC + Global Authorize + Menu Yetki + Tenant Zorunlu
// --------------------
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AuthorizeFilter());
    o.Filters.Add(typeof(MenuYetkiFilter));
    o.Filters.Add(typeof(TenantZorunluFilter));
});

// --------------------
// Session (Genel Admin okul seçimi için)
// --------------------
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// --------------------
// HttpContext erişimi (servis katmanında kullanıcı bilgilerine erişim için)
// --------------------
builder.Services.AddHttpContextAccessor();

// --------------------
// App services
// --------------------
builder.Services.AddScoped<IAidatService, AidatService>();
builder.Services.AddScoped<IGecisService, GecisService>();
builder.Services.AddSingleton<IZKTecoService, ZKTecoService>();
builder.Services.AddScoped<IKartOkuService, KartOkuService>();
builder.Services.AddScoped<IGecisKarariService, GecisKarariService>();
builder.Services.AddScoped<IYemekhaneService, YemekhaneService>();
builder.Services.AddScoped<ICihazService, CihazService>();
// Öğrenci ↔ ZKTeco senkronu (outbox): üretici kuyruğa ekler, CihazSenkronIsleyici cihaza yazar
builder.Services.AddScoped<ICihazSenkronService, CihazSenkronService>();
builder.Services.AddSingleton<CihazSenkronTetikleyici>();
builder.Services.AddScoped<IOgrenciService, OgrenciService>();
builder.Services.AddScoped<IVeliProfilService, VeliProfilService>();
builder.Services.AddScoped<IServisProfilService, ServisProfilService>();
builder.Services.AddScoped<IOgretmenProfilService, OgretmenProfilService>();
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<IBirimService, BirimService>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IZiyaretciService, ZiyaretciService>();
builder.Services.AddScoped<IKitapService, KitapService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IOgretmenRandevuService, OgretmenRandevuService>();
builder.Services.AddScoped<IBildirimService, BildirimService>();
builder.Services.AddScoped<IDuyuruService, DuyuruService>();
builder.Services.AddScoped<IKitapDetayService, KitapDetayService>();
builder.Services.AddScoped<IKullaniciService, KullaniciService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IKimlikDogrulamaService, KimlikDogrulamaService>();
builder.Services.AddScoped<IGecisRaporService, GecisRaporService>();
builder.Services.AddScoped<IDersProgramiService, DersProgramiService>();
builder.Services.AddScoped<IServisRaporService, ServisRaporService>();

// SMS
builder.Services.AddSmsAltyapisi(builder.Configuration);
builder.Services.AddScoped<IGonderimKuyruguService, GonderimKuyruguService>();
builder.Services.AddSingleton<KuyrukTetikleyici>();

// Push (FCM)
builder.Services.AddPushAltyapisi(builder.Configuration);
builder.Services.AddScoped<IBildirimTokenDeposu, EfBildirimTokenDeposu>();

// Hosted services
builder.Services.AddHostedService<KartOkumaOlayIsleyiciService>();
builder.Services.AddHostedService<ZkBaglantiIzleyiciHostedService>();
builder.Services.AddHostedService<YemekhanePollingService>();
builder.Services.AddHostedService<GonderimKuyruguIsleyici>();
builder.Services.AddHostedService<CihazSenkronIsleyici>();
builder.Services.AddHostedService<RandevuArkaPlanService>();
builder.Services.AddHostedService<BildirimCihaziTemizlemeService>();

// SignalR + Cache + TimeProvider
builder.Services.AddSignalR();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<GirisDenemeSayaci>();

// Cookie Auth
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Hesaplar/Giris";
        o.AccessDeniedPath = "/Hesaplar/YetkisizGiris";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.IsEssential = true;
        // Pasife alınan / rolü değişen kullanıcının oturumu en geç 5 dakikada kapanır
        o.Events.OnValidatePrincipal = OturumDogrulayici.DogrulaAsync;
    });

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("AdminOnly", p => p.RequireRole("Admin", "GenelAdmin"));
    o.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// FirebaseApp.DefaultInstance'ı bir kez başlat (uygulama başlangıcı)
PushAltyapiExtensions.FirebaseUygulamasiniBaslat(
    app.Configuration,
    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("PushAltyapi"));

// --------------------
// Middleware
// --------------------
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Tenant çözümleyici: cookie claim veya session'daki okulKodu'ndan connection string belirler
app.UseMiddleware<MvcTenantCozumleyiciMiddleware>();

// --------------------
// Endpoints
// --------------------
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Hesaplar}/{action=Giris}/{id?}");

app.MapHub<KartOkuHub>("/kartOkuHub");

app.MapGet("/keep-alive", () => Results.Ok())
   .RequireAuthorization();

app.Run();
