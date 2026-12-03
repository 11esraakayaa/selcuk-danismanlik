using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Web.Controllers
{
    // =====================================================================
    //  DANIŞMAN İZİNLERİ
    //  • Danışman: kendi izin / görevlendirmesini girer, vekil danışman seçer.
    //  • Bölüm başkanı: bölümündeki tüm danışmanların izinlerini görür ve girer.
    //  Öğrenci, danışmanı izindeyken ana sayfasında izin bitişini ve vekili görür.
    // =====================================================================
    [Authorize(Roles = Roller.Danisman + "," + Roller.BolumBaskani)]
    public class IzinlerController : Controller
    {
        private readonly BilgiIslemApiIstemcisi _api;
        private readonly DanismanlikVeriServisi _db;
        private readonly Denetim _denetim;

        public IzinlerController(BilgiIslemApiIstemcisi api, DanismanlikVeriServisi db, Denetim denetim)
        {
            _api = api;
            _db = db;
            _denetim = denetim;
        }

        private bool BolumBaskani => User.Rol() == Roller.BolumBaskani;

        public async Task<IActionResult> Index()
        {
            var birim = User.BirimKod();
            return View(new IzinlerSayfa
            {
                Izinler = await _db.Izinler(birim, BolumBaskani ? null : User.Kimlik()),
                Personeller = (await _api.BirimPersoneli(birim)).OrderBy(p => p.Ad).ToList(),
                BolumBaskani = BolumBaskani,
                BenimSicilNo = User.Kimlik(),
                SayfaAdresi = "/Izinler"
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(string? sicilNo, DateTime? baslangic, DateTime? bitis, string? tur, string? aciklama, string? vekilSicilNo)
        {
            var birim = User.BirimKod();
            sicilNo = BolumBaskani && !string.IsNullOrWhiteSpace(sicilNo) ? sicilNo : User.Kimlik();

            var personeller = await _api.BirimPersoneli(birim);
            var hedef = personeller.FirstOrDefault(p => p.SicilNo == sicilNo);
            if (hedef == null || !Yetki.IzinGirebilir(User.Rol(), User.Kimlik(), birim, sicilNo, birim))
                return Hata("Bu personel için izin giremezsiniz.");
            if (baslangic == null || bitis == null) return Hata("Başlangıç ve bitiş tarihlerini giriniz.");
            if (!string.IsNullOrWhiteSpace(vekilSicilNo) && (vekilSicilNo == sicilNo || personeller.All(p => p.SicilNo != vekilSicilNo)))
                return Hata("Vekil danışman bölümünüzden ve izinli kişiden farklı biri olmalıdır.");

            try
            {
                await _db.IzinEkle(new DanismanIzni
                {
                    SicilNo = sicilNo,
                    BirimKod = birim,
                    Baslangic = baslangic.Value.Date,
                    Bitis = bitis.Value.Date,
                    Tur = tur ?? string.Empty,
                    Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim()[..Math.Min(300, aciklama.Trim().Length)],
                    VekilSicilNo = string.IsNullOrWhiteSpace(vekilSicilNo) ? null : vekilSicilNo,
                    KaydedenSicilNo = User.Kimlik(),
                    KaydedenAdSoyad = User.AdSoyad()
                });
            }
            catch (IslemHatasi ex)
            {
                return Hata(ex.Message);
            }

            await _denetim.Kaydet("İzin kaydı eklendi", null, $"{hedef.TamAd}: {baslangic:dd.MM.yyyy}-{bitis:dd.MM.yyyy}");
            TempData["Basari"] = "İzin kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var izin = await _db.IzinGetir(id);
            if (izin == null || !Yetki.IzinGirebilir(User.Rol(), User.Kimlik(), User.BirimKod(), izin.SicilNo, izin.BirimKod))
                return Hata("Bu izin kaydını silemezsiniz.");

            await _db.IzinSil(id);
            await _denetim.Kaydet("İzin kaydı silindi", null, $"{izin.SicilNo}: {izin.Baslangic:dd.MM.yyyy}-{izin.Bitis:dd.MM.yyyy}");
            TempData["Basari"] = "İzin kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private IActionResult Hata(string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Index));
        }
    }
}
