using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Models.Api;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Web.Controllers
{
    // =====================================================================
    //  ÖĞRENCİ PROFİLİ: Bir öğrencinin bilgileri tek sayfada.
    //  - Danışman: sadece ŞU AN danışmanı olduğu öğrenciyi görür; not ve
    //    görüşme kaydı (tür, tarih, durum) düşer, öncelikli takibe alır.
    //    Danışman değiştiğinde notlar öğrenciyle birlikte yeni danışmana geçer;
    //    eski danışman artık göremez. Her notta yazan danışmanın adı yazar.
    //  - Bölüm başkanı: yalnızca KENDİ bölümünün öğrencilerini görüntüler;
    //    not içeriklerini göremez, değişiklik yapamaz.
    //  - Öğrenci: sadece kendi bilgi formunun çıktısını alabilir.
    //  Her görüntüleme / dışa aktarma erişim kaydına (KVKK) yazılır.
    // =====================================================================
    [Authorize]
    public class OgrenciDosyasiController : Controller
    {
        private readonly BilgiIslemApiIstemcisi _api;
        private readonly OgrenciVeriServisi _veri;
        private readonly DanismanlikVeriServisi _db;
        private readonly FotoServisi _foto;
        private readonly Denetim _denetim;

        public OgrenciDosyasiController(BilgiIslemApiIstemcisi api, OgrenciVeriServisi veri, DanismanlikVeriServisi db, FotoServisi foto, Denetim denetim)
        {
            _api = api;
            _veri = veri;
            _db = db;
            _foto = foto;
            _denetim = denetim;
        }

        // Yetki kontrolü: kullanıcı bu öğrenciyi görebilir mi? (kurallar Yetki sınıfında)
        private async Task<OgrenciDetay?> YetkiliOgrenci(string? ogrenciNo)
        {
            if (!VeriStandartlari.OgrenciNoGecerli(ogrenciNo)) return null;
            var ogrenci = await _api.OgrenciGetir(ogrenciNo!);
            if (ogrenci == null) return null;
            return Yetki.OgrenciyiGorebilir(User.Rol(), User.Kimlik(), User.BirimKod(), ogrenci) ? ogrenci : null;
        }

        private IActionResult Profil(string no, string bolum = "notlar") => Redirect($"/OgrenciDosyasi/Detay/{no}#{bolum}");

        // ===================== PROFİL =====================
        [Authorize(Roles = Roller.Danisman + "," + Roller.BolumBaskani)]
        public async Task<IActionResult> Detay(string id)
        {
            var ogrenci = await YetkiliOgrenci(id);
            if (ogrenci == null) return NotFound();

            var notGorur = Yetki.NotlariGorebilir(User.Rol(), User.Kimlik(), ogrenci);
            var kart = await _veri.KartOlustur(ogrenci);
            await _denetim.Kaydet("Öğrenci profili görüntülendi", ogrenci.OgrenciNo, birimKod: ogrenci.BirimKod);

            return View(new OgrenciDosyaSayfa
            {
                Kart = kart,
                DanismanGorunumu = notGorur,
                BolumBaskaniGorunumu = User.Rol() == Roller.BolumBaskani,
                OgrenciFoto = _foto.OgrenciFoto(ogrenci.OgrenciNo),
                BenimSicilNo = User.Kimlik(),
                Notlar = notGorur ? await _db.Notlar(ogrenci.OgrenciNo) : new List<DanismanNotu>(),
                NotSayisi = kart.NotSayisi,
                DanismanIzni = ogrenci.DanismanSicilNo == null ? null : await _db.AktifIzin(ogrenci.DanismanSicilNo)
            });
        }

        // ===================== NOT / GÖRÜŞME KAYDI (danışman) =====================
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Danisman)]
        public async Task<IActionResult> NotEkle(string ogrenciNo, string kategori, string icerik, string? gorusmeTuru, DateTime? gorusmeTarihi, string? gorusmeDurumu)
        {
            var ogrenci = await YetkiliOgrenci(ogrenciNo);
            if (ogrenci == null || !Yetki.NotlariGorebilir(User.Rol(), User.Kimlik(), ogrenci)) return NotFound();

            icerik = (icerik ?? string.Empty).Trim();
            if (icerik.Length < 3 || icerik.Length > 3000)
            {
                TempData["Hata"] = "Not 3-3000 karakter arasında olmalıdır.";
                return Profil(ogrenci.OgrenciNo);
            }

            var tur = Secenekler.GorusmeTurleri.Contains(gorusmeTuru) ? gorusmeTuru : null;
            var durum = tur == null ? null
                : Secenekler.GorusmeDurumlari.Contains(gorusmeDurumu) ? gorusmeDurumu
                : gorusmeTarihi > DateTime.Now ? Secenekler.GorusmePlanlandi : Secenekler.GorusmeTamamlandi;
            if (tur != null && gorusmeTarihi == null) gorusmeTarihi = DateTime.Now;
            if (gorusmeTarihi is { } t && (t < DateTime.Today.AddYears(-5) || t > DateTime.Today.AddYears(1)))
            {
                TempData["Hata"] = "Görüşme tarihi geçersiz.";
                return Profil(ogrenci.OgrenciNo);
            }

            await _db.NotEkle(new DanismanNotu
            {
                OgrenciNo = ogrenci.OgrenciNo,
                YazanSicilNo = User.Kimlik(),
                YazanAdSoyad = User.AdSoyad(),          // Not, yazan danışmanın adıyla kaydedilir
                Kategori = Secenekler.NotKategorileri.Contains(kategori) ? kategori : "Diğer",
                Icerik = icerik,
                GorusmeTuru = tur,
                GorusmeTarihi = tur == null ? null : gorusmeTarihi,
                GorusmeDurumu = durum
            });
            await _denetim.Kaydet(tur == null ? "Not eklendi" : "Görüşme kaydı eklendi", ogrenci.OgrenciNo, durum, ogrenci.BirimKod);

            TempData["Basari"] = tur == null ? "Not kaydedildi." : $"Görüşme kaydedildi ({durum}).";
            return Profil(ogrenci.OgrenciNo);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Danisman)]
        public async Task<IActionResult> NotDurum(int id, string ogrenciNo, string durum)
        {
            var ogrenci = await YetkiliOgrenci(ogrenciNo);
            var not = await _db.NotGetir(id);
            if (ogrenci == null || not == null || not.OgrenciNo != ogrenci.OgrenciNo) return NotFound();
            if (!Yetki.NotuDegistirebilir(User.Kimlik(), ogrenci, not.YazanSicilNo))
            {
                TempData["Hata"] = "Yalnızca kendi yazdığınız görüşmeleri güncelleyebilirsiniz.";
                return Profil(ogrenci.OgrenciNo);
            }

            try
            {
                await _db.NotDurumGuncelle(id, User.Kimlik(), durum);
                TempData["Basari"] = $"Görüşme durumu: {durum}.";
            }
            catch (IslemHatasi ex)
            {
                TempData["Hata"] = ex.Message;
            }
            return Profil(ogrenci.OgrenciNo);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Danisman)]
        public async Task<IActionResult> NotSil(int id, string ogrenciNo)
        {
            var ogrenci = await YetkiliOgrenci(ogrenciNo);
            var not = await _db.NotGetir(id);
            if (ogrenci == null || not == null || not.OgrenciNo != ogrenci.OgrenciNo) return NotFound();
            if (!Yetki.NotuDegistirebilir(User.Kimlik(), ogrenci, not.YazanSicilNo))
            {
                TempData["Hata"] = "Yalnızca kendi yazdığınız notları silebilirsiniz.";
                return Profil(ogrenci.OgrenciNo);
            }

            await _db.NotSil(id, User.Kimlik());
            await _denetim.Kaydet("Not silindi", ogrenci.OgrenciNo, birimKod: ogrenci.BirimKod);
            TempData["Basari"] = "Not silindi.";
            return Profil(ogrenci.OgrenciNo);
        }

        // ===================== ÖNCELİKLİ TAKİP (danışman) =====================
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Danisman)]
        public async Task<IActionResult> Takip(string ogrenciNo, string? neden)
        {
            var ogrenci = await YetkiliOgrenci(ogrenciNo);
            if (ogrenci == null || !Yetki.NotlariGorebilir(User.Rol(), User.Kimlik(), ogrenci)) return NotFound();

            await _db.TakipAyarla(ogrenci.OgrenciNo, User.Kimlik(), neden);
            await _denetim.Kaydet(string.IsNullOrWhiteSpace(neden) ? "Takipten çıkarıldı" : "Öncelikli takibe alındı", ogrenci.OgrenciNo, neden, ogrenci.BirimKod);
            TempData["Basari"] = string.IsNullOrWhiteSpace(neden) ? "Öğrenci takipten çıkarıldı." : "Öğrenci öncelikli takibe alındı.";
            return Profil(ogrenci.OgrenciNo, "ust");
        }

        // ===================== EXCEL: bu öğrencinin notları =====================
        [Authorize(Roles = Roller.Danisman)]
        public async Task<IActionResult> NotlarExcel(string id)
        {
            var ogrenci = await YetkiliOgrenci(id);
            if (ogrenci == null || !Yetki.NotlariGorebilir(User.Rol(), User.Kimlik(), ogrenci)) return NotFound();

            await _denetim.Kaydet("Excel: öğrenci notları", ogrenci.OgrenciNo, birimKod: ogrenci.BirimKod);
            var excel = ExcelRaporlari.Notlar(new ExcelOlusturucu(), await _db.Notlar(ogrenci.OgrenciNo), _ => ogrenci.AdSoyad);
            return File(excel.Olustur(), ExcelOlusturucu.IcerikTuru, ExcelRaporlari.DosyaAdi($"Notlar_{ogrenci.OgrenciNo}"));
        }

        // ===================== EXCEL: öğrenci bilgi formu =====================
        public async Task<IActionResult> BilgiFormuExcel(string id)
        {
            var ogrenci = await YetkiliOgrenci(id);
            if (ogrenci == null) return NotFound();

            await _denetim.Kaydet("Excel: bilgi formu", ogrenci.OgrenciNo, birimKod: ogrenci.BirimKod);
            var excel = ExcelRaporlari.BilgiFormu(new ExcelOlusturucu(), await _veri.KartOlustur(ogrenci));
            return File(excel.Olustur(), ExcelOlusturucu.IcerikTuru, ExcelRaporlari.DosyaAdi($"BilgiFormu_{ogrenci.OgrenciNo}"));
        }

        // ===================== YAZDIRILABİLİR BİLGİ FORMU =====================
        public async Task<IActionResult> Cikti(string id)
        {
            var ogrenci = await YetkiliOgrenci(id);
            if (ogrenci == null) return NotFound();

            await _denetim.Kaydet("Bilgi formu çıktısı", ogrenci.OgrenciNo, birimKod: ogrenci.BirimKod);
            ViewBag.Foto = _foto.OgrenciFoto(ogrenci.OgrenciNo);
            ViewBag.Yazdiran = User.AdSoyad();
            return View(await _veri.KartOlustur(ogrenci));
        }
    }
}
