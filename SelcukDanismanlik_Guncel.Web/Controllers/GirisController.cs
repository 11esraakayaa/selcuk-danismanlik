using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Web.Controllers
{
    // =====================================================================
    //  TEK GİRİŞ: Herkes aynı ekrandan okul e-postası ve şifresiyle girer.
    //  E-posta + şifre okul servisine gönderilir (POST /hesap/dogrula → true / false).
    //  Rol:
    //    @ogr.selcuk.edu.tr → Öğrenci (e-postanın baş kısmı öğrenci numarasıdır)
    //    personel, bölüm başkanı olarak tanımlı → Bölüm Başkanı (tek tuşla danışman görünümü)
    //    diğer personel → Danışman
    //  - Şifre bu sistemde HİÇ tutulmaz; servis yalnızca true/false döner.
    //  - Kapalı hesaplar (servisteki "Aktif = Hayır") servisten false döner, giremez.
    //  - Hatalı denemeler kişi (e-posta + IP) bazında sınırlanır (GirisKorumasi).
    //  - Hata mesajı e-postanın mı şifrenin mi yanlış olduğunu söylemez.
    // =====================================================================
    public class GirisController : Controller
    {
        private const string HataliMesaj = "E-posta adresi veya şifre hatalı.";
        private const string YogunMesaj = "Giriş servisi şu anda yoğun. Lütfen birkaç saniye sonra tekrar deneyiniz.";
        private const string OgrenciAlanAdi = "@ogr.selcuk.edu.tr";

        private readonly BilgiIslemApiIstemcisi _api;
        private readonly GirisKorumasi _koruma;
        private readonly IConfiguration _ayar;

        public GirisController(BilgiIslemApiIstemcisi api, GirisKorumasi koruma, IConfiguration ayar)
        {
            _api = api;
            _koruma = koruma;
            _ayar = ayar;
        }

        private string Ip => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor";

        // Sistemin hizmet verdiği bölümler (varsayılan: Bilgisayar Mühendisliği 033001)
        private string[] Kapsam => _ayar.GetSection("Kapsam:BirimKodlari").Get<string[]>() ?? Array.Empty<string>();
        private bool KapsamdaMi(string birimKod) => Kapsam.Length == 0 || Kapsam.Contains(birimKod);

        [HttpGet]
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true) return Redirect(AnaSayfa(User.Rol()));
            return View(new GirisFormModel());
        }

        // Eski ayrı giriş adresleri tek girişe yönlenir
        [HttpGet] public IActionResult Ogrenci() => RedirectToAction(nameof(Index));
        [HttpGet] public IActionResult Personel() => RedirectToAction(nameof(Index));
        [HttpGet] public IActionResult Yonetici() => RedirectToAction(nameof(Index));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string? eposta, string? sifre)
        {
            var model = new GirisFormModel { Eposta = eposta };
            if (string.IsNullOrWhiteSpace(eposta) || string.IsNullOrWhiteSpace(sifre)) return Hatali(model, "E-posta ve şifre giriniz.");
            eposta = eposta.Trim().ToLowerInvariant();
            if (eposta.Length > 150 || sifre.Length > 128 || !eposta.Contains('@')) return Hatali(model, HataliMesaj);

            if (_koruma.KalanBekleme(eposta, Ip) is { } kalan) return Hatali(model, GirisKorumasi.BeklemeMesaji(kalan));

            var ogrenciMi = eposta.EndsWith(OgrenciAlanAdi, StringComparison.Ordinal);
            bool dogru;
            try
            {
                dogru = await _api.HesapDogrula(eposta, sifre);
            }
            catch (CokFazlaDenemeHatasi)
            {
                return Hatali(model, YogunMesaj);       // Kişinin hatası değil: sayaç artırılmaz
            }

            if (!dogru)
            {
                _koruma.HataliDeneme(eposta, Ip);
                var bekleme = _koruma.KalanBekleme(eposta, Ip);
                return Hatali(model, bekleme == null ? HataliMesaj : HataliMesaj + " " + GirisKorumasi.BeklemeMesaji(bekleme.Value));
            }
            _koruma.BasariliGiris(eposta, Ip);

            if (ogrenciMi)
            {
                var o = await _api.OgrenciGetir(eposta[..^OgrenciAlanAdi.Length]);
                if (o == null || o.OgrenciDurumu == "Pasif") return Hatali(model, HataliMesaj);
                if (!KapsamdaMi(o.BirimKod)) return Hatali(model, KapsamDisiMesaj());

                await OturumAc(o.OgrenciNo, o.AdSoyad, Roller.Ogrenci, Roller.Ogrenci, o.BirimKod, o.Bolum, o.Fakulte, o.Eposta);
                return Basarili(model, "/Ogrenci");
            }

            // Okul servisi e-postadan sicil vermez: eşleştirme OkulServisi:PersonelEpostalari ayarındadır
            var p = await _api.PersonelBul(eposta);
            if (p == null) return Hatali(model, "Hesabınız doğrulandı ancak personel kaydınızla eşleştirilemedi. Lütfen bölüm sekreterliğine başvurunuz.");
            if (!KapsamdaMi(p.BirimKod)) return Hatali(model, KapsamDisiMesaj());

            // Bölüm başkanı görevi servis tarafından verilmediği için OkulServisi:BolumBaskanlari ayarından gelir
            var rol = p.IdariGorev == Roller.BolumBaskaniGorevi ? Roller.BolumBaskani : Roller.Danisman;
            await OturumAc(p.SicilNo, p.TamAd, rol, rol, p.BirimKod, p.BirimAdi, p.Fakulte, eposta);
            return Basarili(model, AnaSayfa(rol));
        }

        // ---------------- Bölüm başkanı ⇄ danışman görünümü ----------------
        [HttpPost, ValidateAntiForgeryToken, Authorize]
        public async Task<IActionResult> RolDegistir()
        {
            if (!User.BolumBaskaniMi()) return Forbid();

            var hedef = User.Rol() == Roller.BolumBaskani ? Roller.Danisman : Roller.BolumBaskani;
            if (hedef == Roller.BolumBaskani)
            {
                // Bölüm başkanı görünümüne dönerken görev yeniden doğrulanır
                var p = await _api.PersonelGetir(User.Kimlik());
                if (p == null || p.IdariGorev != Roller.BolumBaskaniGorevi)
                {
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return RedirectToAction(nameof(Index));
                }
            }

            var claims = User.Claims.Where(c => c.Type != ClaimTypes.Role).Append(new Claim(ClaimTypes.Role, hedef));
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

            TempData["Basari"] = hedef == Roller.Danisman
                ? "Danışman görünümüne geçtiniz. Kendi öğrencilerinize not düşebilirsiniz."
                : "Bölüm başkanı görünümüne döndünüz.";
            return Redirect(AnaSayfa(hedef));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Index));
        }

        // Yetkisiz sayfa: kullanıcının kendi ana sayfasına döner
        public IActionResult Yetkisiz()
        {
            if (User.Identity?.IsAuthenticated != true) return RedirectToAction(nameof(Index));
            TempData["Hata"] = User.BolumBaskaniMi() && User.Rol() == Roller.Danisman
                ? "Bu sayfa bölüm başkanı görünümündedir. Üst bardaki düğmeyle geçiş yapabilirsiniz."
                : "Bu sayfayı görüntüleme yetkiniz yok.";
            return Redirect(AnaSayfa(User.Rol()));
        }

        // ---------------- Yardımcılar ----------------
        private async Task OturumAc(string kimlik, string adSoyad, string rol, string asilRol, string birimKod, string birimAdi, string fakulte, string eposta)
        {
            var simdi = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, kimlik),
                new(ClaimTypes.Name, kimlik),
                new(ClaimTypes.Email, eposta),
                new("AdSoyad", adSoyad),
                new(ClaimTypes.Role, rol),
                new(Roller.AsilRolClaim, asilRol),
                new("BirimKod", birimKod),
                new("BirimAdi", birimAdi),
                new("Fakulte", fakulte),
                new(OturumDogrulayici.GirisZamaniClaim, simdi),
                new(OturumDogrulayici.SonKontrolClaim, simdi)
            };

            // Önceki oturum kapatılır, yeni oturum açılır (oturum sabitleme saldırısına karşı)
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        }

        private string KapsamDisiMesaj() =>
            $"Bu sistem şu anda yalnızca {_ayar["Kapsam:Aciklama"] ?? "tanımlı bölümler"} için hizmet vermektedir.";

        public static string AnaSayfa(string rol) => rol switch
        {
            Roller.Ogrenci => "/Ogrenci",
            Roller.BolumBaskani => "/Yonetici",
            _ => "/Danisman"
        };

        private IActionResult Hatali(GirisFormModel model, string mesaj)
        {
            model.Hatali = true;
            model.Mesaj = mesaj;
            return View("Index", model);
        }

        private IActionResult Basarili(GirisFormModel model, string adres)
        {
            model.Basarili = true;
            model.YonlendirmeUrl = adres;
            return View("Index", model);
        }
    }
}
