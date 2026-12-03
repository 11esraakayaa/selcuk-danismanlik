using System.Security.Claims;
using SelcukDanismanlik_Guncel.Web.Models;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // ---------- Rol adları ----------
    // Üç rol vardır: Öğrenci, Danışman, Bölüm Başkanı.
    // Bölüm başkanı tek tuşla kendi danışman görünümüne geçer ("AsilRol" claim'i bölüm başkanı kalır).
    public static class Roller
    {
        public const string Ogrenci = "Ogrenci";
        public const string Danisman = "Danisman";
        public const string BolumBaskani = "BolumBaskani";

        public const string AsilRolClaim = "AsilRol";
        public const string BolumBaskaniGorevi = "Bölüm Başkanı";
    }

    // ---------- Oturumdaki kullanıcı bilgileri (çerezdeki claim'ler) ----------
    public static class KullaniciBilgisi
    {
        // Öğrenci için öğrenci no, personel için sicil no
        public static string Kimlik(this ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        public static string AdSoyad(this ClaimsPrincipal u) => u.FindFirstValue("AdSoyad") ?? string.Empty;
        public static string BirimKod(this ClaimsPrincipal u) => u.FindFirstValue("BirimKod") ?? string.Empty;
        public static string BirimAdi(this ClaimsPrincipal u) => u.FindFirstValue("BirimAdi") ?? string.Empty;
        public static string Fakulte(this ClaimsPrincipal u) => u.FindFirstValue("Fakulte") ?? string.Empty;
        public static string Eposta(this ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        public static string Rol(this ClaimsPrincipal u) =>
            u.IsInRole(Roller.Ogrenci) ? Roller.Ogrenci :
            u.IsInRole(Roller.BolumBaskani) ? Roller.BolumBaskani :
            Roller.Danisman;

        // Asıl rolü bölüm başkanı olan kullanıcı (o an danışman görünümünde olsa da)
        public static bool BolumBaskaniMi(this ClaimsPrincipal u) => u.FindFirstValue(Roller.AsilRolClaim) == Roller.BolumBaskani;

        public static string RolYazisi(this ClaimsPrincipal u) => u.Rol() switch
        {
            Roller.Ogrenci => "Öğrenci",
            Roller.BolumBaskani => "Bölüm Başkanı",
            _ => u.BolumBaskaniMi() ? "Bölüm Başkanı · Danışman görünümü" : "Akademik Danışman"
        };
    }

    // ---------- Fotoğraflar ----------
    //  Öğrenci:  yüklenen fotoğraf (aşağıda) yoksa wwwroot/images/ogrenciler/{ogrenciNo}.jpg
    //  Personel: wwwroot/images/personel/{sicilNo}.jpg  veya  wwwroot/images/danismanlar/{e-posta adı}.jpg (ör. ekaraca.jpg)
    // =====================================================================
    //  FOTOĞRAFLAR
    //  • Öğrencinin YÜKLEDİĞİ / kamerayla ÇEKTİĞİ fotoğraf wwwroot DIŞINDA
    //    ("Foto:YuklemeKlasoru", varsayılan App_Data/fotograflar) saklanır ve
    //    yalnızca yetki kontrolünden geçen /Foto/Ogrenci/{no} adresinden verilir.
    //  • Yüklenmiş fotoğraf yoksa wwwroot'taki demo fotoğrafı kullanılır.
    //  • Yalnızca JPEG / PNG (dosya imzası kontrol edilir), en fazla 2 MB.
    // =====================================================================
    public class FotoServisi
    {
        public const long EnBuyukBoyut = 2 * 1024 * 1024;
        private static readonly byte[] JpegImza = { 0xFF, 0xD8, 0xFF };
        private static readonly byte[] PngImza = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private readonly string _kok;
        private readonly string _yukleme;

        public FotoServisi(IWebHostEnvironment env, IConfiguration cfg)
        {
            _kok = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var k = cfg["Foto:YuklemeKlasoru"];
            _yukleme = Path.Combine(string.IsNullOrWhiteSpace(k) ? Path.Combine(env.ContentRootPath, "App_Data", "fotograflar") : k, "ogrenciler");
        }

        public string? OgrenciFoto(string ogrenciNo)
        {
            var y = YuklenmisFoto(ogrenciNo);
            if (y != null) return $"/Foto/Ogrenci/{ogrenciNo}?v={File.GetLastWriteTimeUtc(y.Value.Yol).Ticks}";
            return Bul("ogrenciler", ogrenciNo);
        }

        public string? PersonelFoto(string sicilNo, string? eposta = null) =>
            Bul("personel", sicilNo) ?? (eposta == null ? null : Bul("danismanlar", eposta.Split('@')[0]));

        public bool YuklenmisVar(string ogrenciNo) => YuklenmisFoto(ogrenciNo) != null;

        public (string Yol, string Tur)? YuklenmisFoto(string ogrenciNo)
        {
            if (!VeriStandartlari.OgrenciNoGecerli(ogrenciNo)) return null;
            foreach (var (uzanti, tur) in new[] { (".jpg", "image/jpeg"), (".png", "image/png") })
            {
                var yol = Path.Combine(_yukleme, ogrenciNo + uzanti);
                if (File.Exists(yol)) return (yol, tur);
            }
            return null;
        }

        // Dosya imzasına bakar (uzantıya / tarayıcının söylediği türe güvenilmez)
        public static string? TurBelirle(ReadOnlySpan<byte> veri) =>
            veri.StartsWith(JpegImza) ? ".jpg" : veri.StartsWith(PngImza) ? ".png" : null;

        public async Task<string?> Kaydet(string ogrenciNo, Stream akis, long boyut)
        {
            if (!VeriStandartlari.OgrenciNoGecerli(ogrenciNo)) return "Geçersiz öğrenci numarası.";
            if (boyut <= 0) return "Dosya boş.";
            if (boyut > EnBuyukBoyut) return "Fotoğraf en fazla 2 MB olabilir.";

            using var ms = new MemoryStream();
            await akis.CopyToAsync(ms);
            if (ms.Length > EnBuyukBoyut) return "Fotoğraf en fazla 2 MB olabilir.";
            var uzanti = TurBelirle(ms.GetBuffer().AsSpan(0, (int)ms.Length));
            if (uzanti == null) return "Yalnızca JPG veya PNG fotoğraf yüklenebilir.";

            Directory.CreateDirectory(_yukleme);
            Sil(ogrenciNo);
            var gecici = Path.Combine(_yukleme, $"{ogrenciNo}.{Guid.NewGuid():N}.tmp");
            await File.WriteAllBytesAsync(gecici, ms.ToArray());
            File.Move(gecici, Path.Combine(_yukleme, ogrenciNo + uzanti), overwrite: true);
            return null;
        }

        public void Sil(string ogrenciNo)
        {
            if (!VeriStandartlari.OgrenciNoGecerli(ogrenciNo)) return;
            foreach (var uzanti in new[] { ".jpg", ".png" })
            {
                var yol = Path.Combine(_yukleme, ogrenciNo + uzanti);
                if (File.Exists(yol)) File.Delete(yol);
            }
        }
        private string? Bul(string klasor, string ad)
        {
            if (string.IsNullOrEmpty(ad) || ad.Any(c => !char.IsLetterOrDigit(c) && c != '.' && c != '_')) return null;
            if (ad.Contains("..")) return null;
            foreach (var uzanti in new[] { ".jpg", ".jpeg", ".png" })
            {
                if (File.Exists(Path.Combine(_kok, "images", klasor, ad + uzanti)))
                    return $"/images/{klasor}/{ad}{uzanti}";
            }
            return null;
        }

        public static string BasHarfler(string adSoyad)
        {
            var kelimeler = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(k => !k.EndsWith(".") && k != "Üyesi")
                .ToList();
            return kelimeler.Count switch
            {
                0 => "?",
                1 => kelimeler[0][..1],
                _ => kelimeler.First()[..1] + kelimeler.Last()[..1]
            };
        }
    }

    // ---------- Excel raporları ----------
    public static class ExcelRaporlari
    {
        public static ExcelOlusturucu OgrenciListesi(ExcelOlusturucu excel, string sayfaAdi, IEnumerable<OgrenciKart> kartlar, bool danismanSutunu)
        {
            var liste = kartlar.ToList();

            // API bir bilgiyi hiç göndermiyorsa (ör. uyruk) o sütun Excel'e de yazılmaz
            var uyrukVar = liste.Any(k => k.Api.Uyruk != null);

            var sutunlar = new List<(string Baslik, Func<OgrenciKart, object?> Deger)>
            {
                ("Öğrenci No", k => k.OgrenciNo), ("Ad", k => k.Api.Ad), ("Soyad", k => k.Api.Soyad),
                ("Fakülte", k => k.Api.Fakulte), ("Bölüm", k => k.Api.Bolum), ("Sınıf", k => k.Api.Sinif),
                ("GANO", k => k.Api.Gano), ("Mezun Olabilir", k => k.Api.MezunOlabilir),
                ("Öğrenim Durumu", k => k.Api.OgrenciDurumu)
            };
            if (danismanSutunu)
            {
                sutunlar.Add(("Danışman", k => k.Api.Danisman?.TamAd ?? "Atanmamış"));
            }
            if (uyrukVar) sutunlar.Add(("Uyruk", k => k.Api.Uyruk));
            sutunlar.AddRange(new (string, Func<OgrenciKart, object?>)[]
            {
                ("Telefon (E.164)", k => k.Form?.Telefon), ("Yaşadığı İl", k => k.Form?.IkametIl),
                ("İl Kodu", k => VeriStandartlari.IlKodu(k.Form?.IkametIl)),
                ("Ailenin Yaşadığı İl", k => k.Form?.AileIkametIl), ("Aile İl Kodu", k => VeriStandartlari.IlKodu(k.Form?.AileIkametIl)), ("Ailedeki Birey", k => k.Form?.AileBireySayisi),
                ("Aylık Aile Geliri (₺)", k => k.Form?.AylikAileGeliri), ("Kişi Başı Gelir (₺)", k => k.KisiBasiGelir),
                ("Kişi Başı / Asgari Ücret (%)", k => k.GelirOrani), ("Aile Konutu", k => k.Form?.AileKonutu),
                ("Anne-Baba Durumu", k => k.Form?.AnneBabaDurumu), ("Şehit / Gazi Yakınlığı", k => k.Form?.SehitGaziYakinligi),
                ("Ailede Bakıma Muhtaç Birey", k => k.Form?.AiledeEngelliBirey),
                ("Kardeş", k => k.Form?.KardesSayisi), ("Üniversitede Okuyan Kardeş", k => k.Form?.UniversitedeOkuyanKardes),
                ("İlk/Ortaöğretimde Okuyan Kardeş", k => k.Form?.OrtaogretimdeOkuyanKardes),
                ("Barınma", k => k.Form?.Barinma),
                ("Çalışma Durumu", k => k.Form?.CalismaDurumu), ("Engel Durumu", k => k.Form?.EngelDurumu),
                ("Engel Oranı (%)", k => k.Form?.EngelOrani), ("Engel Açıklaması", k => k.Form?.EngelAciklama),
                ("Kan Grubu", k => k.Form?.KanGrubu), ("Rahatsızlık / Kronik Hastalık", k => k.Form?.KronikHastalik),
                ("Milli Sporcu", k => k.Form?.MilliSporcu), ("Afetzede", k => k.Form?.Afetzede),
                ("Burslar", k => string.Join(", ", k.Burslar.Select(b => $"{b.BursTuru}{(b.KurumAdi != null ? " (" + b.KurumAdi + ")" : "")}: {b.AylikTutar:N0} ₺"))),
                ("Aylık Burs Toplamı (₺)", k => k.AylikBursToplami),
                ("Burs Puanı (100)", k => k.Puan?.Puan), ("Öncelik Ek Puanı", k => k.Puan?.EkPuan),
                ("Öncelikli Takip", k => k.Takip?.Neden),
                ("Öncelik Nedeni", k => k.Puan == null ? null : string.Join(", ", k.Puan.OncelikNedenleri)),
                ("Ön Eleme", k => k.Puan == null ? null : string.Join(", ", k.Puan.ElemeNedenleri)),
                ("Özel Durumlar", k => string.Join(" | ", k.OzelDurumlar.Select(o => $"{o.Tur}: {o.Aciklama}"))),
                ("Bilgi Formu", k => k.FormDolduruldu ? $"Dolu (%{k.FormDolulukYuzdesi})" : "Doldurulmadı")
            });

            return excel.SayfaEkle(sayfaAdi, sutunlar.Select(s => s.Baslik).ToArray(),
                liste.Select(k => sutunlar.Select(s => s.Deger(k)).ToArray()));
        }

        public static ExcelOlusturucu Notlar(ExcelOlusturucu excel, IEnumerable<DanismanNotu> notlar, Func<string, string> ogrenciAdi, string? guncelDanismanSicil = null)
        {
            return excel.SayfaEkle("Danışman Notları",
                new[] { "Görüşme Tarihi", "Kayıt Tarihi", "Öğrenci No", "Öğrenci", "Kategori", "Görüşme Türü", "Durum", "Not", "Notu Yazan Danışman", "Yazan Sicil No" },
                notlar.Select(n => new object?[]
                {
                    n.GorusmeTarihi, n.OlusturmaTarihi, n.OgrenciNo, ogrenciAdi(n.OgrenciNo), n.Kategori, n.GorusmeTuru, n.GorusmeDurumu,
                    n.Icerik, n.YazanAdSoyad, n.YazanSicilNo
                }));
        }

        // Tek öğrencinin bilgi formu: iki sütunlu (Alan / Değer). API'nin göndermediği alanlar yazılmaz.
        public static ExcelOlusturucu BilgiFormu(ExcelOlusturucu excel, OgrenciKart k)
        {
            var f = k.Form;
            var s = new List<object?[]>();
            void E(string a, object? d) => s.Add(new[] { a, d });

            E("— OKUL SERVİSİ (Selçuk Üniversitesi Test API) —", null);
            E("Öğrenci No", k.OgrenciNo); E("Ad Soyad", k.AdSoyad); E("Fakülte", k.Api.Fakulte); E("Bölüm", k.Api.Bolum);
            E("Sınıf", k.Api.Sinif); E("GANO", k.Api.Gano); E("Mezun Olabilir", k.Api.MezunOlabilir);
            E("Öğrenim Durumu", k.Api.OgrenciDurumu);
            if (k.Api.Uyruk != null) E("Uyruk", k.Api.Uyruk);
            E("Danışman", k.Api.Danisman?.TamAd ?? "Atanmamış");

            E("— ÖĞRENCİ BİLGİ FORMU (öğrenci beyanı) —", null);
            E("Telefon", f?.Telefon); E("Yaşadığı İl", f?.IkametIl); E("Adres", f?.IkametAdres);
            E("Ailenin Yaşadığı İl", f?.AileIkametIl); E("Ailedeki Birey Sayısı", f?.AileBireySayisi);
            E("Aylık Net Aile Geliri (₺)", f?.AylikAileGeliri); E("Kişi Başı Gelir (₺)", k.KisiBasiGelir);
            E($"Kişi Başı / {k.AsgariUcretTuru} Asgari Ücret (%)", k.GelirOrani); E("Aile Konutu", f?.AileKonutu);
            E("Anne-Baba Durumu", f?.AnneBabaDurumu); E("Şehit / Gazi Yakınlığı", f?.SehitGaziYakinligi);
            E("Ailede %40+ Engelli / Bakıma Muhtaç Birey", f?.AiledeEngelliBirey);
            E("Kardeş Sayısı", f?.KardesSayisi); E("Üniversitede Okuyan Kardeş", f?.UniversitedeOkuyanKardes);
            E("İlk/Ortaöğretimde Okuyan Kardeş", f?.OrtaogretimdeOkuyanKardes);
            E("Anne Mesleği", f?.AnneMeslek); E("Baba Mesleği", f?.BabaMeslek);
            E("Barınma", f?.Barinma); E("Çalışma Durumu", f?.CalismaDurumu);
            E("Engel Durumu", f?.EngelDurumu); E("Engel Oranı (%)", f?.EngelOrani); E("Engel Açıklaması", f?.EngelAciklama);
            E("Kan Grubu", f?.KanGrubu); E("Rahatsızlık / Kronik Hastalık", f?.KronikHastalik);
            E("Milli Sporcu", f?.MilliSporcu); E("Son 1 Yılda Afetzede", f?.Afetzede);
            E("Ailede Birden Fazla Gayrimenkul / Araç", f?.BirdenFazlaGayrimenkulVeyaArac);
            E("Acil Durum Kişisi", f == null ? null : $"{f.AcilKisiAdSoyad} ({f.AcilKisiYakinlik}) {f.AcilKisiTelefon}".Trim());
            E("Form Güncelleme Tarihi", f?.GuncellemeTarihi);

            E("— BURSLAR —", null);
            if (k.Burslar.Count == 0) E("Burs", "Burs almıyor");
            foreach (var b in k.Burslar) E($"{b.BursTuru}{(b.KurumAdi != null ? " – " + b.KurumAdi : "")} (aylık ₺)", b.AylikTutar);
            E("Aylık Burs Toplamı (₺)", k.AylikBursToplami);

            E("— BURS DEĞERLENDİRME —", null);
            if (k.Puan == null) E("Burs Puanı", "Hesaplanmadı (form eksik)");
            else
            {
                foreach (var p in k.Puan.Kalemler) E($"{p.Harf}. {p.Baslik}", $"{p.Puan} / {p.Tavan} · {p.Deger}");
                E("Burs Puanı (100)", k.Puan.Puan);
                if (k.Puan.Oncelikli) E("Öncelik Ek Puanı", $"{k.Puan.EkPuan} ({string.Join(", ", k.Puan.OncelikNedenleri)})");
                if (k.Puan.Elendi) E("Ön Eleme", string.Join(", ", k.Puan.ElemeNedenleri));
            }

            return excel.SayfaEkle("Bilgi Formu", new[] { "Alan", "Değer" }, s);
        }

        public static string DosyaAdi(string on) => $"{on}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
    }
}
