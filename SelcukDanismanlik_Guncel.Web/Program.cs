using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;
using SelcukDanismanlik_Guncel.Web.Data;
using SelcukDanismanlik_Guncel.Web.Services;
using SelcukOrtak;

// =====================================================================
//  SELÇUK ÜNİVERSİTESİ - ÖĞRENCİ DANIŞMANLIK SİSTEMİ (2. SUNUCU)
//   • Okul bilgileri (öğrenci, personel, birim, danışman, GANO, mezuniyet):
//     okul servisinden (Selçuk Üniversitesi Test API · 1. sunucu) SALT OKUNUR alınır.
//   • Danışmanlık verileri (bilgi formu, burs, not/görüşme, izin, takip,
//     erişim kaydı, bölüm ayarları): bu sitenin KENDİ veritabanında.
//   • Kullanıcı / şifre tutulmaz: giriş okul servisindeki doğrulamayla yapılır.
//   • Roller: Öğrenci, Danışman, Bölüm Başkanı (tek tuşla danışman görünümü).
// =====================================================================

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

// Türkçe karakterler sayfa kaynağında &#x131; gibi kodlanmasın
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// ---------------- Okul servisi (salt okunur) ----------------
// Adres: appsettings.json → OkulServisi:BaseUrl (https://tf.selcuk.edu.tr/testapi/)
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<BilgiIslemApiIstemcisi>(client =>
{
    var adres = builder.Configuration["OkulServisi:BaseUrl"] ?? "https://tf.selcuk.edu.tr/testapi/";
    client.BaseAddress = new Uri(adres.EndsWith('/') ? adres : adres + "/");
    var anahtar = builder.Configuration["OkulServisi:ApiAnahtari"];
    if (!string.IsNullOrWhiteSpace(anahtar)) client.DefaultRequestHeaders.Add("X-Api-Key", anahtar);   // servis isterse
    client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("OkulServisi:ZamanAsimiSaniye", 20));
});

// ---------------- Danışmanlık veritabanı (bu sitenin kendi verisi) ----------------
builder.Services.AddSingleton(SaglikSifreleme.Base64Anahtardan(builder.Configuration["Sifreleme:SaglikAnahtari"]));
builder.Services.AddDbContext<DanismanlikDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DanismanlikDb"),
        sql => sql.EnableRetryOnFailure(3)));

builder.Services.AddScoped<DanismanlikVeriServisi>();
builder.Services.AddScoped<BursPuanServisi>();
builder.Services.AddScoped<OgrenciVeriServisi>();
builder.Services.AddScoped<Denetim>();
builder.Services.AddSingleton<FotoServisi>();
builder.Services.AddSingleton<GirisKorumasi>();

// Oturum çerezlerini imzalayan anahtarlar kalıcı klasörde (Docker birimi) tutulur
var anahtarKlasoru = builder.Configuration["Guvenlik:AnahtarKlasoru"];
if (!string.IsNullOrWhiteSpace(anahtarKlasoru))
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(anahtarKlasoru))
        .SetApplicationName("SelcukDanismanlik_Guncel");
}

var httpsZorunlu = builder.Configuration.GetValue<bool>("Guvenlik:HttpsZorunlu");

// Çerez tabanlı oturum (JavaScript ile okunamaz, başka sitelerden gönderilemez)
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Giris";
        options.AccessDeniedPath = "/Giris/Yetkisiz";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
        options.Cookie.Name = "SelcukDanismanlik_Guncel.Oturum";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = httpsZorunlu ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        options.Events.OnValidatePrincipal = OturumDogrulayici.Dogrula;
    });

builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = "SelcukDanismanlik_Guncel.Form";
    o.Cookie.SecurePolicy = httpsZorunlu ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddHealthChecks().AddDbContextCheck<DanismanlikDbContext>("danismanlik-db");

var app = builder.Build();

// İlk açılışta (Docker) veritabanı yoksa kurulur; açık metin sağlık verileri şifrelenir
if (app.Configuration.GetValue<bool>("Veritabani:OtomatikKur"))
{
    await VeritabaniKurulumu.GerekirseKur(
        app.Configuration.GetConnectionString("DanismanlikDb")!,
        Path.Combine(AppContext.BaseDirectory, "SQL", "DanismanlikVeritabani.sql"),
        app.Logger);
}
// Eski kurulumlarda sonradan eklenen sütunlar (ör. şehit / gazi yakınlığı) tamamlanır
try
{
    using var kapsam = app.Services.CreateScope();
    await kapsam.ServiceProvider.GetRequiredService<DanismanlikDbContext>().EksikSutunlariEkle();
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Veritabanı sütun kontrolü yapılamadı (veritabanı hazır değil olabilir).");
}
if (app.Configuration.GetValue("Veritabani:SaglikVerileriniSifrele", true))
{
    try
    {
        using var kapsam = app.Services.CreateScope();
        var sayi = await kapsam.ServiceProvider.GetRequiredService<DanismanlikDbContext>().AcikSaglikVerileriniSifrele();
        if (sayi > 0) app.Logger.LogInformation("{Sayi} bilgi formundaki sağlık verisi şifrelendi.", sayi);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Sağlık verisi şifreleme adımı çalıştırılamadı (veritabanı hazır değil olabilir).");
    }
}

if (httpsZorunlu)
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Güvenlik başlıkları
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "same-origin";
    h["Permissions-Policy"] = "camera=(self), microphone=(), geolocation=()";
    h["Content-Security-Policy"] =
        "default-src 'self'; img-src 'self' data: blob:; media-src 'self' blob:; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com; script-src 'self' 'unsafe-inline'; frame-ancestors 'none'; form-action 'self'; base-uri 'self'";
    await next();
});

app.UseMiddleware<ApiHataMiddleware>();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/saglik");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Giris}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
