using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Web.Controllers
{
    // =====================================================================
    //  AKADEMİK DANIŞMAN SAYFALARI
    //  Öğrenci listesi okul servisinden gelir: sicil no → danışmanlıktaki öğrenciler.
    //  Danışman resmi bilgileri değiştiremez; öğrencilerine not / görüşme kaydı düşer.
    //  Bölüm başkanı da "danışman görünümüne" geçince bu sayfaları kullanır.
    //  Eski danışman, artık danışmanı olmadığı öğrencinin notlarını GÖREMEZ.
    // =====================================================================
    [Authorize(Roles = Roller.Danisman)]
    public class DanismanController : Controller
    {
        private readonly BilgiIslemApiIstemcisi _api;
        private readonly OgrenciVeriServisi _veri;
        private readonly DanismanlikVeriServisi _db;
        private readonly FotoServisi _foto;
        private readonly Denetim _denetim;

        public DanismanController(BilgiIslemApiIstemcisi api, OgrenciVeriServisi veri, DanismanlikVeriServisi db, FotoServisi foto, Denetim denetim)
        {
            _api = api;
            _veri = veri;
            _db = db;
            _foto = foto;
            _denetim = denetim;
        }

        private string SicilNo => User.Kimlik();

        private async Task<List<OgrenciKart>> Ogrencilerim() =>
            await _veri.KartlariOlustur(await _api.DanismanOgrencileri(SicilNo));

        // ===================== ANA SAYFA =====================
        public async Task<IActionResult> Index()
        {
            var personel = await _api.PersonelGetir(SicilNo);
            var kartlar = await Ogrencilerim();
            var adlar = kartlar.ToDictionary(k => k.OgrenciNo, k => k.AdSoyad);

            var planli = await _db.PlanliGorusmeler(adlar.Keys);

            return View(new DanismanAnaSayfa
            {
                Personel = personel,
                Foto = _foto.PersonelFoto(SicilNo, personel?.Eposta),
                Kartlar = kartlar,
                ToplamNot = kartlar.Sum(k => k.NotSayisi),
                PlanliGorusmeler = planli.Select(n => (n, adlar.GetValueOrDefault(n.OgrenciNo) ?? n.OgrenciNo)).ToList(),
                AktifIzin = await _db.AktifIzin(SicilNo),
                BolumBaskaniOlarak = User.BolumBaskaniMi()
            });
        }

        // ===================== ÖĞRENCİLERİM (dinamik filtre) =====================
        public async Task<IActionResult> Ogrenciler([FromQuery] OgrenciFiltre filtre)
        {
            var kartlar = await Ogrencilerim();

            return View("~/Views/Shared/OgrenciListesi.cshtml", new OgrenciListeSayfa
            {
                TumKartlar = kartlar,
                Kartlar = OgrenciVeriServisi.Filtrele(kartlar, filtre),
                Filtre = filtre,
                Baslik = "Öğrencilerim",
                AltBaslik = "Danışmanlığını yaptığınız öğrenciler",
                SayfaAdresi = "/Danisman/Ogrenciler",
                ExcelAdresi = "/Danisman/OgrencilerExcel"
            });
        }

        public async Task<IActionResult> OgrencilerExcel([FromQuery] OgrenciFiltre filtre)
        {
            var kartlar = OgrenciVeriServisi.Filtrele(await Ogrencilerim(), filtre);
            await _denetim.Kaydet("Excel: öğrenci listesi", null, $"{kartlar.Count} öğrenci");
            var excel = ExcelRaporlari.OgrenciListesi(new ExcelOlusturucu(), "Öğrencilerim", kartlar, danismanSutunu: false);
            return File(excel.Olustur(), ExcelOlusturucu.IcerikTuru, ExcelRaporlari.DosyaAdi("Ogrencilerim"));
        }

        // ===================== OFİS VE GÖRÜŞME SAATLERİ =====================
        public async Task<IActionResult> Ofisim()
        {
            var (ofis, saatler) = await _db.Ofis(SicilNo);
            return View(new OfisSayfa { SicilNo = SicilNo, Ofis = ofis, Saatler = saatler, Duzenlenebilir = true });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Ofisim(DanismanOfisi gelen)
        {
            static string? K(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, max)];
            var dahili = K(gelen.DahiliTelefon, 10);
            if (dahili != null && !dahili.All(char.IsDigit))
            {
                TempData["Hata"] = "Dahili telefon yalnızca rakamlardan oluşmalıdır.";
                return RedirectToAction(nameof(Ofisim));
            }
            await _db.OfisKaydet(SicilNo, User.BirimKod(), new DanismanOfisi
            {
                Bina = K(gelen.Bina, 80), Kat = K(gelen.Kat, 20), OdaNo = K(gelen.OdaNo, 20),
                DahiliTelefon = dahili, Aciklama = K(gelen.Aciklama, 300)
            });
            await _denetim.Kaydet("Ofis bilgisi güncellendi", null);
            TempData["Basari"] = "Ofis bilgileriniz kaydedildi.";
            return RedirectToAction(nameof(Ofisim));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> OfisSaatiEkle(byte gun, TimeSpan? baslangic, TimeSpan? bitis, string? aciklama)
        {
            if (baslangic == null || bitis == null)
            {
                TempData["Hata"] = "Başlangıç ve bitiş saati giriniz.";
                return Redirect("/Danisman/Ofisim#saatler");
            }
            try
            {
                await _db.OfisSaatiEkle(new OfisSaati
                {
                    SicilNo = SicilNo, Gun = gun, Baslangic = baslangic.Value, Bitis = bitis.Value,
                    Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim()[..Math.Min(aciklama.Trim().Length, 100)]
                });
                await _denetim.Kaydet("Görüşme saati eklendi", null, $"{OfisKurallari.GunAdi(gun)} {OfisKurallari.Saat(baslangic.Value)}-{OfisKurallari.Saat(bitis.Value)}");
                TempData["Basari"] = "Görüşme saati eklendi.";
            }
            catch (IslemHatasi ex)
            {
                TempData["Hata"] = ex.Message;
            }
            return Redirect("/Danisman/Ofisim#saatler");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> OfisSaatiSil(int id)
        {
            try
            {
                await _db.OfisSaatiSil(id, SicilNo);      // yalnızca kendi saati
                await _denetim.Kaydet("Görüşme saati silindi", null);
                TempData["Basari"] = "Görüşme saati silindi.";
            }
            catch (IslemHatasi ex)
            {
                TempData["Hata"] = ex.Message;
            }
            return Redirect("/Danisman/Ofisim#saatler");
        }

        // Şu anki öğrencilerim hakkındaki tüm notlar → Excel (önceki danışmanların notları dahil, yazan adıyla)
        public async Task<IActionResult> NotlarExcel()
        {
            var ogrenciler = await _api.DanismanOgrencileri(SicilNo);
            var notlar = await _db.NotlarToplu(ogrenciler.Select(o => o.OgrenciNo));

            string Ad(string no) => ogrenciler.FirstOrDefault(o => o.OgrenciNo == no)?.AdSoyad ?? no;

            await _denetim.Kaydet("Excel: danışman notları", null, $"{notlar.Count} not");
            var excel = ExcelRaporlari.Notlar(new ExcelOlusturucu(),
                notlar.OrderBy(n => Ad(n.OgrenciNo)).ThenByDescending(n => n.GorusmeTarihi ?? n.OlusturmaTarihi), Ad);
            return File(excel.Olustur(), ExcelOlusturucu.IcerikTuru, ExcelRaporlari.DosyaAdi("Danisman_Notlari"));
        }
    }
}
