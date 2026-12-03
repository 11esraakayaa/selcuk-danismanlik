using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using SelcukDanismanlik_Guncel.Web.Models.Api;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // Okul servisine ulaşılamadığında fırlatılır; ApiHataMiddleware kullanıcıya düzgün bir sayfa gösterir
    public class ApiBaglantiHatasi : Exception
    {
        public ApiBaglantiHatasi(string mesaj, Exception? ic = null) : base(mesaj, ic) { }
    }

    // Servis istekleri sınırladığında (429) fırlatılır
    public class CokFazlaDenemeHatasi : Exception
    {
        public CokFazlaDenemeHatasi() : base("Çok fazla giriş denemesi.") { }
    }

    // =====================================================================
    //  OKUL SERVİSİ İSTEMCİSİ  (Selçuk Üniversitesi Test API)
    //  Adres: appsettings.json → OkulServisi:BaseUrl  (https://tf.selcuk.edu.tr/testapi/)
    //  Okul bilgileri yalnızca bu sınıf üzerinden ve SALT OKUNUR alınır:
    //    GET  /birimler                       → birimler
    //    GET  /birim/{birimkod}/personel      → birimdeki personel (sicil, unvan, ad soyad)
    //    GET  /danisman/{sicil}/ogrenciler    → danışmanın öğrencileri
    //    GET  /ogrenci/{ogrenci_no}           → tek öğrenci (+ danışmanı)
    //    POST /hesap/dogrula                  → e-posta + şifre → dogrulandi: true / false
    //  Servisin vermediği iki bilgi yapılandırmadan gelir:
    //    • Personel e-postası → sicil no   (OkulServisi:PersonelEpostalari)
    //    • Bölüm başkanları                 (OkulServisi:BolumBaskanlari)
    // =====================================================================
    public class BilgiIslemApiIstemcisi
    {
        public const string BolumBaskaniGorevi = "Bölüm Başkanı";

        private readonly HttpClient _http;
        private readonly IMemoryCache _onbellek;
        private readonly IConfiguration _ayar;

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private static readonly TimeSpan OnbellekSuresi = TimeSpan.FromMinutes(2);
        private static readonly CultureInfo Tr = new("tr-TR");

        public BilgiIslemApiIstemcisi(HttpClient http, IMemoryCache onbellek, IConfiguration ayar)
        {
            _http = http;
            _onbellek = onbellek;
            _ayar = ayar;
        }

        private static string E(string s) => Uri.EscapeDataString(s);

        // =================== GİRİŞ DOĞRULAMA ===================
        // Servis yalnızca dogrulandi: true / false döner; şifre bu sistemde hiç tutulmaz.
        public async Task<bool> HesapDogrula(string eposta, string sifre)
        {
            // Gövde Content-Length ile (parçalı değil) gönderilir; şifre adres çubuğuna hiç yazılmaz
            var govde = JsonSerializer.Serialize(new { eposta, sifre });
            using var cevap = await Calistir(() => _http.PostAsync("hesap/dogrula", new StringContent(govde, Encoding.UTF8, "application/json")));
            if (cevap.StatusCode == HttpStatusCode.TooManyRequests) throw new CokFazlaDenemeHatasi();
            if (!cevap.IsSuccessStatusCode) return false;
            var sonuc = await cevap.Content.ReadFromJsonAsync<ServisHesapDogrulama>(Json);
            return sonuc?.Dogrulandi == true;
        }

        // =================== BİRİMLER ===================
        public async Task<List<BirimBilgi>> Birimler() =>
            (await Getir<List<ServisBirim>>("birimler") ?? new())
                .Select(b => new BirimBilgi { BirimKod = b.BirimKod, BirimAdi = b.BirimAdi ?? b.BirimKod, Fakulte = b.Fakulte ?? string.Empty, PersonelSayisi = b.PersonelSayisi })
                .ToList();

        public async Task<BirimBilgi?> BirimGetir(string birimKod) => (await Birimler()).FirstOrDefault(b => b.BirimKod == birimKod);

        // Birim kodu → personel (sicil no, unvan, ad soyad)
        public async Task<List<PersonelOzet>> BirimPersoneli(string birimKod)
        {
            if (!VeriStandartlari.BirimKodGecerli(birimKod)) return new();
            var cevap = await Getir<ServisBirimPersoneli>($"birim/{E(birimKod)}/personel");
            return cevap?.Personel.Select(p => PersonelOzetOlustur(p, birimKod)).ToList() ?? new();
        }

        // =================== PERSONEL ===================
        // Servis sicil ile tek personel döndürmez: tüm birimlerin personel listesinden bulunur
        public async Task<PersonelDetay?> PersonelGetir(string sicilNo)
        {
            if (!VeriStandartlari.SicilNoGecerli(sicilNo)) return null;
            return (await PersonelDizini()).TryGetValue(sicilNo, out var p) ? p : null;
        }

        // Giriş yapan personelin e-postasından sicil numarası bulunur
        public async Task<PersonelDetay?> PersonelBul(string eposta)
        {
            eposta = eposta.Trim().ToLowerInvariant();
            var dizin = await PersonelDizini();

            // 1) Yapılandırmadaki eşleşme (test verilerindeki "Bağlı kayıt" sütunu)
            var eslesmeler = _ayar.GetSection("OkulServisi:PersonelEpostalari").GetChildren()
                .ToDictionary(c => c.Key.Trim().ToLowerInvariant(), c => c.Value ?? string.Empty);
            PersonelDetay? bulunan = null;
            if (eslesmeler.TryGetValue(eposta, out var sicil)) dizin.TryGetValue(sicil, out bulunan);

            // 2) Listede yoksa: ad baş harfi + soyad (ör. ekaraca → Ecrin Karaca). Tek kişiye uyuyorsa kabul edilir.
            if (bulunan == null)
            {
                var yerel = eposta.Split('@')[0];
                var adaylar = dizin.Values.Where(p => EpostaAdi(p.AdSoyad) == yerel).ToList();
                if (adaylar.Count == 1) bulunan = adaylar[0];
            }
            if (bulunan == null) return null;

            return new PersonelDetay
            {
                SicilNo = bulunan.SicilNo, Unvan = bulunan.Unvan, AdSoyad = bulunan.AdSoyad, UnvanAdSoyad = bulunan.UnvanAdSoyad,
                IdariGorev = bulunan.IdariGorev, BirimKod = bulunan.BirimKod, BirimAdi = bulunan.BirimAdi, Fakulte = bulunan.Fakulte,
                Eposta = eposta
            };
        }

        // sicil → personel (tüm birimler, birim bilgisiyle). Önbellekte tutulur.
        private async Task<Dictionary<string, PersonelDetay>> PersonelDizini()
        {
            const string anahtar = "personel-dizini";
            if (_onbellek.TryGetValue(anahtar, out Dictionary<string, PersonelDetay>? kayitli) && kayitli != null) return kayitli;

            var dizin = new Dictionary<string, PersonelDetay>();
            foreach (var b in await Birimler())
            {
                foreach (var p in await BirimPersoneli(b.BirimKod))
                {
                    dizin[p.SicilNo] = new PersonelDetay
                    {
                        SicilNo = p.SicilNo, Unvan = p.Unvan, AdSoyad = p.AdSoyad, UnvanAdSoyad = p.UnvanAdSoyad, IdariGorev = p.IdariGorev,
                        BirimKod = b.BirimKod, BirimAdi = b.BirimAdi, Fakulte = b.Fakulte
                    };
                }
            }
            _onbellek.Set(anahtar, dizin, OnbellekSuresi);
            return dizin;
        }

        // =================== ÖĞRENCİLER ===================
        public async Task<OgrenciDetay?> OgrenciGetir(string ogrenciNo)
        {
            if (!VeriStandartlari.OgrenciNoGecerli(ogrenciNo)) return null;
            var o = await Getir<ServisOgrenciDetay>($"ogrenci/{E(ogrenciNo)}");
            if (o == null) return null;

            PersonelOzet? danisman = null;
            if (!string.IsNullOrWhiteSpace(o.DanismanSicil))
                danisman = await PersonelGetir(o.DanismanSicil) ?? new PersonelOzet { SicilNo = o.DanismanSicil, UnvanAdSoyad = o.Danisman ?? o.DanismanSicil };
            return await OgrenciOlustur(o, danisman);
        }

        // Sicil no → danışmanlıktaki öğrenciler
        public async Task<List<OgrenciDetay>> DanismanOgrencileri(string sicilNo)
        {
            if (!VeriStandartlari.SicilNoGecerli(sicilNo)) return new();
            var cevap = await Getir<ServisDanismanOgrencileri>($"danisman/{E(sicilNo)}/ogrenciler");
            if (cevap == null) return new();

            var danisman = await PersonelGetir(cevap.DanismanSicil)
                           ?? new PersonelOzet { SicilNo = cevap.DanismanSicil, UnvanAdSoyad = cevap.Danisman ?? cevap.DanismanSicil };
            var liste = new List<OgrenciDetay>();
            foreach (var o in cevap.Ogrenciler) liste.Add(await OgrenciOlustur(o, danisman));
            return liste;
        }

        // Bölümün öğrencileri: servis bu listeyi doğrudan vermez. Bölüm personelinin her birinin
        // danışmanlık listesi alınır ve öğrencinin kendi bölümüne göre süzülür.
        public async Task<List<OgrenciDetay>> BirimOgrencileri(string birimKod)
        {
            // İstekler sırayla gönderilir (okul servisi yorulmasın); sonuçlar önbellekte tutulur
            var liste = new List<OgrenciDetay>();
            foreach (var p in await BirimPersoneli(birimKod)) liste.AddRange(await DanismanOgrencileri(p.SicilNo));
            return liste
                .Where(o => o.BirimKod == birimKod)
                .GroupBy(o => o.OgrenciNo).Select(g => g.First())
                .ToList();
        }

        // =================== Dönüştürme ===================
        private async Task<OgrenciDetay> OgrenciOlustur(ServisOgrenci o, PersonelOzet? danisman)
        {
            var birimler = await Birimler();
            var birim = birimler.FirstOrDefault(b => Ayni(b.BirimAdi, o.Bolum))
                        ?? birimler.FirstOrDefault(b => Ayni(b.BirimAdi.Replace(" Bölümü", ""), o.Bolum.Replace(" Bölümü", "")));
            return new OgrenciDetay
            {
                OgrenciNo = o.OgrenciNo,
                AdSoyad = o.AdSoyad.Trim(),
                Fakulte = o.Fakulte,
                Bolum = o.Bolum,
                BirimKod = birim?.BirimKod ?? string.Empty,
                Sinif = o.Sinif,
                Gano = o.Gano == 0 && o.Sinif <= 1 ? null : o.Gano,
                MezunOlabilir = o.MezunOlabilir,
                OgrenciDurumu = o.OgrenimDurumu,
                Uyruk = string.IsNullOrWhiteSpace(o.Uyruk) ? null : o.Uyruk,
                DanismanSicilNo = danisman?.SicilNo,
                Danisman = danisman
            };
        }

        private PersonelOzet PersonelOzetOlustur(ServisPersonel p, string birimKod) => new()
        {
            SicilNo = p.Sicil,
            Unvan = p.Unvan,
            AdSoyad = p.AdSoyad,
            UnvanAdSoyad = p.UnvanAdSoyad,
            IdariGorev = _ayar[$"OkulServisi:BolumBaskanlari:{birimKod}"] == p.Sicil ? BolumBaskaniGorevi : null
        };

        private static bool Ayni(string? a, string? b) =>
            a != null && b != null && string.Compare(a.Trim(), b.Trim(), Tr, CompareOptions.IgnoreCase) == 0;

        // "Ecrin Karaca" → "ekaraca"
        internal static string EpostaAdi(string adSoyad)
        {
            var kelimeler = adSoyad.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (kelimeler.Length < 2) return string.Empty;
            var ham = kelimeler[0][..1] + kelimeler[^1];
            var sb = new StringBuilder();
            foreach (var c in ham.ToLower(Tr))
            {
                sb.Append(c switch { 'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u', _ => c });
            }
            return sb.ToString();
        }

        // =================== Ortak yardımcılar ===================
        private async Task<T?> Getir<T>(string yol) where T : class
        {
            if (_onbellek.TryGetValue(yol, out T? kayitli) && kayitli != null) return kayitli;

            HttpResponseMessage? ilk = null;
            try
            {
                ilk = await Calistir(() => _http.GetAsync(yol));
            }
            catch (ApiBaglantiHatasi ex) when (ex.InnerException is HttpRequestException)
            {
                await Task.Delay(300);      // anlık bağlantı kopmasında bir kez daha denenir
            }
            using var cevap = ilk ?? await Calistir(() => _http.GetAsync(yol));
            if (cevap.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity) return null;
            if (!cevap.IsSuccessStatusCode)
                throw new ApiBaglantiHatasi($"Okul servisi hata döndürdü ({(int)cevap.StatusCode}).");

            var veri = await cevap.Content.ReadFromJsonAsync<T>(Json);
            if (veri != null) _onbellek.Set(yol, veri, OnbellekSuresi);
            return veri;
        }

        private static async Task<HttpResponseMessage> Calistir(Func<Task<HttpResponseMessage>> istek)
        {
            try
            {
                var cevap = await istek();
                if (cevap.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    throw new ApiBaglantiHatasi("Okul servisi isteği reddetti (yetki). appsettings.json → OkulServisi ayarlarını kontrol edin.");
                return cevap;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new ApiBaglantiHatasi("Okul servisine (Selçuk Üniversitesi Test API) ulaşılamıyor.", ex);
            }
        }
    }
}
