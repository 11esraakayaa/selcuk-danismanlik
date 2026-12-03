using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Web.Controllers
{
    // =====================================================================
    //  ÖĞRENCİ SAYFALARI
    //  Okul servisinden gelen bilgiler (ad, no, bölüm, sınıf, GANO, danışman,
    //  öğrenim durumu, mezuniyet) sadece GÖRÜNTÜLENİR. Öğrenci yalnızca kendi girdiği
    //  bilgileri (Bilgilerim, Burs Bilgilerim) değiştirebilir.
    //  Sağlık bilgileri yalnızca AÇIK RIZA ile kaydedilir ve şifreli saklanır.
    // =====================================================================
    [Authorize(Roles = Roller.Ogrenci)]
    public class OgrenciController : Controller
    {
        private readonly BilgiIslemApiIstemcisi _api;
        private readonly DanismanlikVeriServisi _db;
        private readonly OgrenciVeriServisi _veri;
        private readonly FotoServisi _foto;
        private readonly Denetim _denetim;

        public OgrenciController(BilgiIslemApiIstemcisi api, DanismanlikVeriServisi db, OgrenciVeriServisi veri, FotoServisi foto, Denetim denetim)
        {
            _api = api;
            _db = db;
            _veri = veri;
            _foto = foto;
            _denetim = denetim;
        }

        // Öğrenci no ASLA formdan alınmaz; her zaman oturumdaki kimlik kullanılır
        private string OgrenciNo => User.Kimlik();

        // ===================== ANA SAYFA =====================
        public async Task<IActionResult> Index()
        {
            var ogrenci = await _api.OgrenciGetir(OgrenciNo);
            if (ogrenci == null) return RedirectToAction("Index", "Giris");

            var izin = ogrenci.DanismanSicilNo == null ? null : await _db.AktifIzin(ogrenci.DanismanSicilNo);
            return View(new OgrenciAnaSayfa
            {
                Kart = await _veri.KartOlustur(ogrenci),
                Danisman = ogrenci.DanismanSicilNo == null ? null : await _api.PersonelGetir(ogrenci.DanismanSicilNo),
                DanismanIzni = izin,
                VekilDanisman = izin?.VekilSicilNo == null ? null : await _api.PersonelGetir(izin.VekilSicilNo),
                Foto = _foto.OgrenciFoto(OgrenciNo)
            });
        }

        // ===================== BİLGİLERİM (iletişim, sağlık, acil durum) =====================
        public async Task<IActionResult> Bilgilerim()
        {
            ViewBag.Ogrenci = await _api.OgrenciGetir(OgrenciNo);
            return View(await _db.FormGetir(OgrenciNo) ?? new OgrenciBilgiFormu { OgrenciNo = OgrenciNo });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Bilgilerim(OgrenciBilgiFormu gelen)
        {
            var hatalar = new List<string>();
            var telefon = VeriStandartlari.TelefonE164(gelen.Telefon);
            var acilTelefon = VeriStandartlari.TelefonE164(gelen.AcilKisiTelefon);
            if (!string.IsNullOrWhiteSpace(gelen.Telefon) && telefon == null) hatalar.Add("Telefon numarası geçersiz (ör. 0555 123 45 67 veya +90 555 123 45 67).");
            if (!string.IsNullOrWhiteSpace(gelen.AcilKisiTelefon) && acilTelefon == null) hatalar.Add("Acil durum telefonu geçersiz.");
            if (gelen.EngelOrani is < 0 or > 100) hatalar.Add("Engel oranı 0-100 arasında olmalı.");
            if (gelen.IkametAdres?.Length > 250) hatalar.Add("Adres en fazla 250 karakter olabilir.");
            Secim(hatalar, gelen.IkametIl, Secenekler.Iller, "İkamet ettiği şehir");
            Secim(hatalar, gelen.EngelDurumu, Secenekler.Engel, "Engel durumu");
            Secim(hatalar, gelen.KanGrubu, Secenekler.KanGrubu, "Kan grubu");

            if (hatalar.Count > 0)
            {
                TempData["Hata"] = string.Join(" ", hatalar);
                gelen.OgrenciNo = OgrenciNo;
                ViewBag.Ogrenci = await _api.OgrenciGetir(OgrenciNo);
                return View(gelen);
            }

            // Mevcut formun burs kısmı korunur, sadece bu sayfanın alanları güncellenir
            var form = await _db.FormGetir(OgrenciNo) ?? new OgrenciBilgiFormu { OgrenciNo = OgrenciNo };
            form.Telefon = telefon;
            form.IkametIl = Kirp(gelen.IkametIl);
            form.IkametAdres = Kirp(gelen.IkametAdres);
            form.AcilKisiAdSoyad = Kirp(gelen.AcilKisiAdSoyad);
            form.AcilKisiYakinlik = Kirp(gelen.AcilKisiYakinlik);
            form.AcilKisiTelefon = acilTelefon;

            // KVKK md. 6: sağlık verisi yalnızca açık rıza ile işlenir. Rıza geri alınırsa veriler silinir.
            if (gelen.SaglikRizasi)
            {
                if (!form.SaglikRizasi) form.SaglikRizaTarihi = DateTime.Now;
                form.SaglikRizasi = true;
                form.EngelDurumu = Kirp(gelen.EngelDurumu);
                form.EngelOrani = Secenekler.ResmiEngelli(gelen.EngelDurumu) ? gelen.EngelOrani : null;
                form.EngelAciklama = gelen.EngelDurumu is null or "Yok" ? null : Kirp(gelen.EngelAciklama);
                form.KanGrubu = Kirp(gelen.KanGrubu);
                form.KronikHastalik = Kirp(gelen.KronikHastalik);
            }
            else
            {
                form.SaglikRizasi = false;
                form.SaglikRizaTarihi = null;
                form.EngelDurumu = form.EngelAciklama = form.KanGrubu = form.KronikHastalik = null;
                form.EngelOrani = null;
            }

            await _db.FormKaydet(OgrenciNo, form);
            TempData["Basari"] = gelen.SaglikRizasi || !HasSaglik(gelen)
                ? "Bilgileriniz kaydedildi."
                : "Bilgileriniz kaydedildi. Açık rıza verilmediği için sağlık bilgileri kaydedilmedi.";
            return RedirectToAction(nameof(Bilgilerim));
        }

        private static bool HasSaglik(OgrenciBilgiFormu f) =>
            !string.IsNullOrWhiteSpace(f.KanGrubu) || !string.IsNullOrWhiteSpace(f.KronikHastalik) ||
            (!string.IsNullOrWhiteSpace(f.EngelDurumu) && f.EngelDurumu != "Yok");

        // ===================== BURS BİLGİLERİM (Genel Burs Değerlendirme Formu) =====================
        public async Task<IActionResult> BursBilgilerim()
        {
            var ogrenci = await _api.OgrenciGetir(OgrenciNo);
            if (ogrenci == null) return RedirectToAction("Index", "Giris");

            ViewBag.Kart = await _veri.KartOlustur(ogrenci);
            return View(await _db.FormGetir(OgrenciNo) ?? new OgrenciBilgiFormu { OgrenciNo = OgrenciNo });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> BursBilgilerim(OgrenciBilgiFormu gelen)
        {
            var hatalar = new List<string>();
            if (!gelen.BeyanOnay) hatalar.Add("Bilgilerin doğruluğunu beyan etmeniz gerekir.");
            if (gelen.AileBireySayisi is < 1 or > 30) hatalar.Add("Ailedeki birey sayısı 1-30 arasında olmalı.");
            if (gelen.AylikAileGeliri is < 0 or > 10_000_000) hatalar.Add("Aylık aile geliri geçersiz.");
            if (gelen.KardesSayisi is < 0 or > 20) hatalar.Add("Kardeş sayısı 0-20 arasında olmalı.");
            if (gelen.UniversitedeOkuyanKardes is < 0 or > 20 || gelen.OrtaogretimdeOkuyanKardes is < 0 or > 20) hatalar.Add("Okuyan kardeş sayısı geçersiz.");
            if (gelen.KardesSayisi.HasValue && (gelen.UniversitedeOkuyanKardes ?? 0) + (gelen.OrtaogretimdeOkuyanKardes ?? 0) > gelen.KardesSayisi)
                hatalar.Add("Okuyan kardeş sayısı, toplam kardeş sayısından fazla olamaz.");
            Secim(hatalar, gelen.AileIkametIl, Secenekler.Iller, "Ailenin yaşadığı il");
            Secim(hatalar, gelen.AileKonutu, Secenekler.AileKonutu, "Ailenin oturduğu ev");
            Secim(hatalar, gelen.AnneBabaDurumu, Secenekler.AnneBabaDurumu, "Anne-baba durumu");
            Secim(hatalar, gelen.SehitGaziYakinligi, Secenekler.SehitGazi, "Şehit / gazi yakınlığı");
            Secim(hatalar, gelen.Barinma, Secenekler.Barinma, "Barınma");
            Secim(hatalar, gelen.CalismaDurumu, Secenekler.Calisma, "Çalışma durumu");

            if (hatalar.Count > 0)
            {
                TempData["Hata"] = string.Join(" ", hatalar);
                return RedirectToAction(nameof(BursBilgilerim));
            }

            // Mevcut formun kişisel kısmı korunur, sadece burs alanları güncellenir
            var form = await _db.FormGetir(OgrenciNo) ?? new OgrenciBilgiFormu { OgrenciNo = OgrenciNo };
            form.AileIkametIl = Kirp(gelen.AileIkametIl);
            form.AileBireySayisi = gelen.AileBireySayisi;
            form.AylikAileGeliri = gelen.AylikAileGeliri;
            form.AileKonutu = Kirp(gelen.AileKonutu);
            form.AnneBabaDurumu = Kirp(gelen.AnneBabaDurumu);
            form.SehitGaziYakinligi = Kirp(gelen.SehitGaziYakinligi);
            form.AiledeEngelliBirey = gelen.AiledeEngelliBirey;
            form.KardesSayisi = gelen.KardesSayisi;
            form.UniversitedeOkuyanKardes = gelen.UniversitedeOkuyanKardes;
            form.OrtaogretimdeOkuyanKardes = gelen.OrtaogretimdeOkuyanKardes;
            form.AnneMeslek = Kirp(gelen.AnneMeslek);
            form.BabaMeslek = Kirp(gelen.BabaMeslek);
            form.Barinma = Kirp(gelen.Barinma);
            form.CalismaDurumu = Kirp(gelen.CalismaDurumu);
            form.MilliSporcu = gelen.MilliSporcu;
            form.Afetzede = gelen.Afetzede;
            form.BirdenFazlaGayrimenkulVeyaArac = gelen.BirdenFazlaGayrimenkulVeyaArac;
            form.BeyanOnay = true;

            await _db.FormKaydet(OgrenciNo, form);
            TempData["Basari"] = "Burs bilgileriniz kaydedildi.";
            return RedirectToAction(nameof(BursBilgilerim));
        }

        // KYK Bursu / KYK Öğrenim Kredisi: alıyorum / almıyorum + aylık miktar
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> StandartBursKaydet(string bursTuru, bool aliyor, decimal? aylikTutar)
        {
            if (!Secenekler.StandartBurslar.Contains(bursTuru)) return BadRequest();

            var burslar = await _db.Burslar(OgrenciNo);
            var mevcut = burslar.FirstOrDefault(b => b.BursTuru == bursTuru);

            if (!aliyor)
            {
                if (mevcut != null) await _db.BursSil(mevcut.Id, OgrenciNo);
                TempData["Basari"] = $"{bursTuru} kaydı kaldırıldı.";
                return Redirect("/Ogrenci/BursBilgilerim#burslar");
            }

            if (aylikTutar is null or <= 0 or > 100000)
            {
                TempData["Hata"] = "Aylık miktarı 1 ile 100.000 ₺ arasında giriniz.";
                return Redirect("/Ogrenci/BursBilgilerim#burslar");
            }

            var diger = bursTuru == Secenekler.KykBursu ? Secenekler.KykKredisi : Secenekler.KykBursu;
            if (burslar.Any(b => b.BursTuru == diger))
            {
                TempData["Hata"] = $"{Secenekler.KykBursu} ve {Secenekler.KykKredisi} aynı anda alınamaz. Önce {diger} kaydını kaldırın.";
                return Redirect("/Ogrenci/BursBilgilerim#burslar");
            }

            if (mevcut == null)
                await _db.BursEkle(new OgrenciBurs { OgrenciNo = OgrenciNo, BursTuru = bursTuru, KurumAdi = "KYK", AylikTutar = aylikTutar.Value });
            else
                await _db.BursGuncelle(mevcut.Id, OgrenciNo, aylikTutar.Value, mevcut.KurumAdi);

            TempData["Basari"] = $"{bursTuru} kaydedildi.";
            return Redirect("/Ogrenci/BursBilgilerim#burslar");
        }

        // Diğer burslar: miktar zorunlu, kurum adı isteğe bağlı
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DigerBursEkle(decimal? aylikTutar, string? kurumAdi)
        {
            if (aylikTutar is null or <= 0 or > 100000)
            {
                TempData["Hata"] = "Aylık miktarı 1 ile 100.000 ₺ arasında giriniz.";
                return Redirect("/Ogrenci/BursBilgilerim#burslar");
            }

            var burslar = await _db.Burslar(OgrenciNo);
            if (burslar.Count(b => b.BursTuru == Secenekler.DigerBurs) >= 5)
            {
                TempData["Hata"] = "En fazla 5 ek burs girebilirsiniz.";
                return Redirect("/Ogrenci/BursBilgilerim#burslar");
            }

            kurumAdi = Kirp(kurumAdi);
            await _db.BursEkle(new OgrenciBurs
            {
                OgrenciNo = OgrenciNo,
                BursTuru = Secenekler.DigerBurs,
                KurumAdi = kurumAdi?.Length > 100 ? kurumAdi[..100] : kurumAdi,
                AylikTutar = aylikTutar.Value
            });

            TempData["Basari"] = "Burs eklendi.";
            return Redirect("/Ogrenci/BursBilgilerim#burslar");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> BursSil(int id)
        {
            try
            {
                await _db.BursSil(id, OgrenciNo);     // yalnızca bu öğrencinin kaydı silinir
                TempData["Basari"] = "Burs kaydı silindi.";
            }
            catch (IslemHatasi ex)
            {
                TempData["Hata"] = ex.Message;
            }
            return Redirect("/Ogrenci/BursBilgilerim#burslar");
        }

        // ===================== FOTOĞRAF (yükle / kamerayla çek) =====================
        public IActionResult Fotograf()
        {
            ViewBag.Foto = _foto.OgrenciFoto(OgrenciNo);
            ViewBag.Yuklenmis = _foto.YuklenmisVar(OgrenciNo);
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<IActionResult> Fotograf(IFormFile? foto, bool kvkkOnay)
        {
            if (!kvkkOnay)
            {
                TempData["Hata"] = "Fotoğrafınızın danışmanınız ve bölüm başkanlığı tarafından görülebileceğini onaylamanız gerekir.";
                return RedirectToAction(nameof(Fotograf));
            }
            if (foto == null || foto.Length == 0)
            {
                TempData["Hata"] = "Bir fotoğraf seçiniz veya kamerayla çekiniz.";
                return RedirectToAction(nameof(Fotograf));
            }
            await using var akis = foto.OpenReadStream();
            var hata = await _foto.Kaydet(OgrenciNo, akis, foto.Length);      // öğrenci no oturumdan
            if (hata != null)
            {
                TempData["Hata"] = hata;
                return RedirectToAction(nameof(Fotograf));
            }
            await _denetim.Kaydet("Fotoğraf yüklendi", OgrenciNo, $"{foto.Length / 1024} KB");
            TempData["Basari"] = "Fotoğrafınız güncellendi.";
            return RedirectToAction(nameof(Fotograf));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> FotografSil()
        {
            _foto.Sil(OgrenciNo);
            await _denetim.Kaydet("Fotoğraf silindi", OgrenciNo);
            TempData["Basari"] = "Yüklediğiniz fotoğraf silindi.";
            return RedirectToAction(nameof(Fotograf));
        }

        // ===================== DANIŞMAN BİLGİLERİ =====================
        public async Task<IActionResult> Danismanim()
        {
            var ogrenci = await _api.OgrenciGetir(OgrenciNo);
            var danisman = ogrenci?.DanismanSicilNo == null ? null : await _api.PersonelGetir(ogrenci.DanismanSicilNo);
            var izin = danisman == null ? null : await _db.AktifIzin(danisman.SicilNo);
            ViewBag.Foto = danisman == null ? null : _foto.PersonelFoto(danisman.SicilNo, danisman.Eposta);
            ViewBag.Izin = izin;
            ViewBag.Vekil = izin?.VekilSicilNo == null ? null : await _api.PersonelGetir(izin.VekilSicilNo);
            if (danisman != null)
            {
                var (ofis, saatler) = await _db.Ofis(danisman.SicilNo);
                ViewBag.Ofis = new OfisSayfa { SicilNo = danisman.SicilNo, Ofis = ofis, Saatler = saatler };
            }
            if (izin?.VekilSicilNo != null)
            {
                var (vOfis, vSaatler) = await _db.Ofis(izin.VekilSicilNo);
                ViewBag.VekilOfis = new OfisSayfa { SicilNo = izin.VekilSicilNo, Ofis = vOfis, Saatler = vSaatler };
            }
            return View(danisman);
        }

        // ---------------- Yardımcılar ----------------
        private static string? Kirp(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static void Secim(List<string> h, string? deger, string[] liste, string ad)
        {
            if (!string.IsNullOrWhiteSpace(deger) && !liste.Contains(deger)) h.Add($"{ad} için geçersiz seçim.");
        }
    }
}
