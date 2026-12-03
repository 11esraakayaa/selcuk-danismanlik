using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using SelcukDanismanlik_Guncel.Web.Models;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // =====================================================================
    //  OTURUM DOĞRULAMA
    //  Rol ve kimlik çerezde taşınır; ancak 5 dakikada bir okul servisine
    //  yeniden sorulur: öğrenci kaydı silindiyse / pasifleştiyse, personel
    //  bölümden ayrıldıysa veya bölüm başkanlığı görevi bittiyse oturum kapanır.
    //  Kayan süre (30 dk) kullanım oldukça yenilenir; oturum en fazla 10 saat sürer.
    // =====================================================================
    public static class OturumDogrulayici
    {
        public const string SonKontrolClaim = "SonKontrol";
        public const string GirisZamaniClaim = "GirisZamani";
        public static readonly TimeSpan KontrolAraligi = TimeSpan.FromMinutes(5);
        public static readonly TimeSpan EnUzunOturum = TimeSpan.FromHours(10);

        public static async Task Dogrula(CookieValidatePrincipalContext ctx)
        {
            var u = ctx.Principal;
            if (u?.Identity?.IsAuthenticated != true) return;
            var simdi = DateTimeOffset.UtcNow;

            if (Zaman(u, GirisZamaniClaim) is { } giris && simdi - giris > EnUzunOturum)
            {
                await Reddet(ctx);
                return;
            }
            if (Zaman(u, SonKontrolClaim) is { } son && simdi - son < KontrolAraligi) return;

            var api = ctx.HttpContext.RequestServices.GetRequiredService<BilgiIslemApiIstemcisi>();
            bool gecerli;
            try
            {
                if (u.Rol() == Roller.Ogrenci)
                {
                    var o = await api.OgrenciGetir(u.Kimlik());
                    gecerli = o != null && o.OgrenciDurumu != "Pasif";
                }
                else
                {
                    var p = await api.PersonelGetir(u.Kimlik());
                    gecerli = p != null && p.BirimKod == u.BirimKod()
                              && (!u.BolumBaskaniMi() || p.IdariGorev == Roller.BolumBaskaniGorevi);
                }
            }
            catch (ApiBaglantiHatasi)
            {
                return;     // Okul servisine ulaşılamıyorsa oturum düşürülmez; bir sonraki istekte yeniden denenir
            }

            if (!gecerli)
            {
                await Reddet(ctx);
                return;
            }

            var kimlik = (ClaimsIdentity)u.Identity!;
            if (kimlik.FindFirst(SonKontrolClaim) is { } eski) kimlik.RemoveClaim(eski);
            kimlik.AddClaim(new Claim(SonKontrolClaim, simdi.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)));
            ctx.ReplacePrincipal(u);
            ctx.ShouldRenew = true;
        }

        private static DateTimeOffset? Zaman(ClaimsPrincipal u, string ad) =>
            long.TryParse(u.FindFirstValue(ad), out var s) ? DateTimeOffset.FromUnixTimeSeconds(s) : null;

        private static async Task Reddet(CookieValidatePrincipalContext ctx)
        {
            ctx.RejectPrincipal();
            await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }

    // =====================================================================
    //  ERİŞİM KAYDI (KVKK): öğrenci verisine her erişim kimin, ne zaman,
    //  hangi işlemle yaptığıyla kaydedilir. Kayıt hatası işlemi durdurmaz.
    // =====================================================================
    public class Denetim
    {
        private readonly DanismanlikVeriServisi _veri;
        private readonly IHttpContextAccessor _http;
        private readonly ILogger<Denetim> _log;

        public Denetim(DanismanlikVeriServisi veri, IHttpContextAccessor http, ILogger<Denetim> log)
        {
            _veri = veri;
            _http = http;
            _log = log;
        }

        public async Task Kaydet(string islem, string? ogrenciNo, string? ayrinti = null, string? birimKod = null)
        {
            var ctx = _http.HttpContext;
            var u = ctx?.User;
            if (u?.Identity?.IsAuthenticated != true) return;
            try
            {
                await _veri.ErisimKaydet(new ErisimKaydi
                {
                    KullaniciKimlik = u.Kimlik(),
                    KullaniciAdi = u.AdSoyad(),
                    Rol = u.Rol(),
                    BirimKod = birimKod ?? u.BirimKod(),
                    Islem = islem,
                    OgrenciNo = ogrenciNo,
                    Ayrinti = ayrinti,
                    IpAdresi = ctx!.Connection.RemoteIpAddress?.ToString()
                });
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Erişim kaydı yazılamadı ({Islem}, {Ogrenci})", islem, ogrenciNo);
            }
        }
    }
}
