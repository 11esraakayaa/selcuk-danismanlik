using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Models.Api;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Web.Controllers
{
    // =====================================================================
    //  BÖLÜM BAŞKANI SAYFALARI — görüntüleme (view) modu
    //  Yalnızca KENDİ bölümünün (birim kodu) öğrencilerini ve danışmanlarını
    //  görür. Kimin danışmanı kim, hangi danışman izinde, öğrencilerin özel
    //  durumları burada görünür. Danışman ataması / resmi bilgiler okul
    //  sisteminde değişir, burada değiştirilmez.
    //  Asgari ücret okul servisinde bulunmadığı için elle girilir.
    //  Ayar yetkisi (yalnızca kendi bölümü için): burs kriterleri + asgari ücret.
    //  Ayrıca bölümdeki erişim kayıtlarını (KVKK) inceler.
    // =====================================================================
    [Authorize(Roles = Roller.BolumBaskani)]
    public class YoneticiController : Controller
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly BilgiIslemApiIstemcisi _api;
        private readonly OgrenciVeriServisi _veri;
        private readonly DanismanlikVeriServisi _db;
        private readonly BursPuanServisi _bursPuan;
        private readonly Denetim _denetim;

        public YoneticiController(BilgiIslemApiIstemcisi api, OgrenciVeriServisi veri, DanismanlikVeriServisi db, BursPuanServisi bursPuan, Denetim denetim)
        {
            _api = api;
            _veri = veri;
            _db = db;
            _bursPuan = bursPuan;
            _denetim = denetim;
        }

        private string Birim => User.BirimKod();

        private async Task<List<OgrenciKart>> Ogrenciler() =>
            await _veri.KartlariOlustur(await _api.BirimOgrencileri(Birim));

        private async Task<List<PersonelOzet>> Personeller() =>
            (await _api.BirimPersoneli(Birim)).OrderBy(p => p.Ad, StringComparer.Create(Tr, false)).ToList();

        // ===================== ANA SAYFA: bölüm özeti =====================
        public async Task<IActionResult> Index()
        {
            return View(new YoneticiAnaSayfa
            {
                Bolum = User.BirimAdi(),
                BirimKod = Birim,
                Kartlar = await Ogrenciler(),
                Personeller = await Personeller(),
                AktifIzinler = await _db.AktifIzinler(Birim),
                AsgariUcret = (await _bursPuan.AyarlariGetir(Birim)).AsgariUcret
            });
        }

        // ===================== ÖĞRENCİLER (dinamik filtre) =====================
        public async Task<IActionResult> Ogrenciler([FromQuery] OgrenciFiltre filtre)
        {
            var kartlar = await Ogrenciler();

            return View("~/Views/Shared/OgrenciListesi.cshtml", new OgrenciListeSayfa
            {
                TumKartlar = kartlar,
                Kartlar = OgrenciVeriServisi.Filtrele(kartlar, filtre),
                Filtre = filtre,
                Personeller = await Personeller(),
                Baslik = "Bölüm Öğrencileri",
                AltBaslik = $"{User.BirimAdi()} · görüntüleme modu",
                SayfaAdresi = "/Yonetici/Ogrenciler",
                ExcelAdresi = "/Yonetici/OgrencilerExcel",
                YoneticiGorunumu = true
            });
        }

        public async Task<IActionResult> OgrencilerExcel([FromQuery] OgrenciFiltre filtre)
        {
            var kartlar = OgrenciVeriServisi.Filtrele(await Ogrenciler(), filtre);
            await _denetim.Kaydet("Excel: bölüm öğrenci listesi", null, $"{kartlar.Count} öğrenci");
            var excel = ExcelRaporlari.OgrenciListesi(new ExcelOlusturucu(), "Öğrenciler", kartlar, danismanSutunu: true);
            return File(excel.Olustur(), ExcelOlusturucu.IcerikTuru, ExcelRaporlari.DosyaAdi("Bolum_Ogrencileri"));
        }

        // ===================== DANIŞMANLAR =====================
        public async Task<IActionResult> Danismanlar(string? arama, string? durum)
        {
            var personeller = await Personeller();
            var kartlar = await Ogrenciler();
            var izinler = await _db.AktifIzinler(Birim);
            var ofisler = await _db.OfislerToplu(personeller.Select(p => p.SicilNo));

            var satirlar = personeller.Select(p =>
            {
                var ogr = kartlar.Where(k => k.Api.DanismanSicilNo == p.SicilNo).ToList();
                var ganolar = ogr.Where(k => k.Api.Gano.HasValue).Select(k => k.Api.Gano!.Value).ToList();
                return new DanismanSatiri
                {
                    Personel = p,
                    OgrenciSayisi = ogr.Count,
                    OrtalamaGano = ganolar.Count > 0 ? Math.Round(ganolar.Average(), 2) : null,
                    MezunOlabilir = ogr.Count(k => k.Api.MezunOlabilir),
                    AktifIzin = izinler.GetValueOrDefault(p.SicilNo),
                    Ofis = ofisler.GetValueOrDefault(p.SicilNo).Ofis,
                    OfisSaatleri = ofisler.GetValueOrDefault(p.SicilNo).Saatler ?? new()
                };
            });

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var a = arama.Trim().ToLower(Tr);
                satirlar = satirlar.Where(s => s.Personel.TamAd.ToLower(Tr).Contains(a) || s.Personel.SicilNo.Contains(a));
            }
            satirlar = durum switch
            {
                "Danisman" => satirlar.Where(s => s.OgrenciSayisi > 0),
                "Izinli" => satirlar.Where(s => s.AktifIzin != null),
                _ => satirlar
            };

            return View(new DanismanlarSayfa { Satirlar = satirlar.ToList(), Arama = arama, Durum = durum });
        }

        // ===================== ERİŞİM KAYITLARI (KVKK) =====================
        public async Task<IActionResult> ErisimKayitlari(string? ogrenciNo)
        {
            if (!string.IsNullOrWhiteSpace(ogrenciNo) && !VeriStandartlari.OgrenciNoGecerli(ogrenciNo.Trim())) ogrenciNo = null;
            return View(new ErisimSayfa
            {
                OgrenciNo = ogrenciNo?.Trim(),
                Kayitlar = await _db.ErisimKayitlari(Birim, string.IsNullOrWhiteSpace(ogrenciNo) ? null : ogrenciNo.Trim())
            });
        }

        // ===================== AYARLAR: asgari ücret + burs kriterleri (bölüme özel) =====================
        public async Task<IActionResult> Ayarlar() => View(await _bursPuan.AyarlariGetir(Birim));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AsgariUcret(decimal? tutar, string? tur)
        {
            if (!BursPuanServisi.TurGecerli(tur))
            {
                TempData["Hata"] = "Asgari ücret türü Brüt veya Net olmalıdır.";
                return RedirectToAction(nameof(Ayarlar));
            }
            if (tutar is null or < 1000 or > 1_000_000)
            {
                TempData["Hata"] = $"Geçerli bir {tur!.ToLower(Tr)} asgari ücret giriniz.";
                return RedirectToAction(nameof(Ayarlar));
            }
            await _bursPuan.AsgariUcretKaydet(Birim, tutar.Value, tur!, "Manuel", User.AdSoyad());
            await _denetim.Kaydet("Ayar: asgari ücret", null, $"{tur} {tutar.Value.ToString("N2", Tr)}");
            TempData["Basari"] = $"{tur} asgari ücret kaydedildi.";
            return RedirectToAction(nameof(Ayarlar));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Kriterler(List<BursKriterAlanSatiri> alanlar)
        {
            await _bursPuan.KriterleriKaydet(Birim, alanlar);
            await _denetim.Kaydet("Ayar: burs kriterleri", null);
            TempData["Basari"] = "Burs değerlendirme kriterleri kaydedildi.";
            return RedirectToAction(nameof(Ayarlar));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> VarsayilanaDon()
        {
            await _bursPuan.VarsayilanaDon(Birim);
            await _denetim.Kaydet("Ayar: kriterler varsayılana döndü", null);
            TempData["Basari"] = "Kriterler formdaki varsayılan değerlere döndürüldü.";
            return RedirectToAction(nameof(Ayarlar));
        }
    }
}
