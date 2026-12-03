using System.Globalization;
using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Models.Api;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // Üniversite otomasyonundan gelen öğrenci bilgilerini, danışmanlık
    // servislerinden gelen form ve burslarla birleştirir (ikisi de web servisten).
    // Dinamik filtreleme bu birleşik veri üzerinde yapılır.
    public class OgrenciVeriServisi
    {
        private readonly DanismanlikVeriServisi _veri;
        private readonly BursPuanServisi _bursPuan;

        public OgrenciVeriServisi(DanismanlikVeriServisi veri, BursPuanServisi bursPuan)
        {
            _veri = veri;
            _bursPuan = bursPuan;
        }

        public async Task<List<OgrenciKart>> KartlariOlustur(IEnumerable<OgrenciDetay> ogrenciler)
        {
            var liste = ogrenciler.ToList();

            // Form, burs, not sayısı ve takip bilgisi danışmanlık veritabanından tek seferde gelir
            var veri = await _veri.Sorgu(liste.Select(o => o.OgrenciNo));
            var formlar = veri.Formlar.ToDictionary(f => f.OgrenciNo);
            var burslar = veri.Burslar.ToLookup(b => b.OgrenciNo);

            var kartlar = new List<OgrenciKart>();
            foreach (var o in liste)
            {
                var hesaplayici = await _bursPuan.HesaplayiciGetir(o.BirimKod);     // öğrencinin kendi bölümünün ayarları
                var kart = new OgrenciKart
                {
                    Api = o,
                    Form = formlar.GetValueOrDefault(o.OgrenciNo),
                    Burslar = burslar[o.OgrenciNo].OrderBy(b => b.Id).ToList(),
                    AsgariUcret = hesaplayici.AsgariUcret,
                    AsgariUcretTuru = hesaplayici.AsgariUcretTuru,
                    NotSayisi = veri.NotSayilari.GetValueOrDefault(o.OgrenciNo),
                    Takip = veri.Takipler.GetValueOrDefault(o.OgrenciNo)
                };
                kart.Puan = hesaplayici.Hesapla(kart);
                kartlar.Add(kart);
            }
            return kartlar;
        }

        public async Task<OgrenciKart> KartOlustur(OgrenciDetay ogrenci) =>
            (await KartlariOlustur(new[] { ogrenci })).First();

        // --------------------------- DİNAMİK FİLTRELEME ---------------------------
        public static List<OgrenciKart> Filtrele(IEnumerable<OgrenciKart> kartlar, OgrenciFiltre f)
        {
            var q = kartlar;

            if (!string.IsNullOrWhiteSpace(f.Arama))
            {
                var a = f.Arama.Trim().ToLower(Tr);
                q = q.Where(k => k.AdSoyad.ToLower(Tr).Contains(a) || k.OgrenciNo.Contains(a));
            }

            // Akademik (API)
            if (!string.IsNullOrWhiteSpace(f.Bolum)) q = q.Where(k => k.Api.BirimKod == f.Bolum);
            if (f.Sinif.HasValue) q = q.Where(k => k.Api.Sinif == f.Sinif);
            if (f.GanoMin.HasValue) q = q.Where(k => k.Api.Gano >= f.GanoMin);
            if (f.GanoMax.HasValue) q = q.Where(k => k.Api.Gano <= f.GanoMax);
            q = f.Mezun switch
            {
                "Olabilir" => q.Where(k => k.Api.MezunOlabilir),
                "Olamaz" => q.Where(k => !k.Api.MezunOlabilir),
                _ => q
            };
            if (!string.IsNullOrWhiteSpace(f.Durum)) q = q.Where(k => k.Api.OgrenciDurumu == f.Durum);
            if (!string.IsNullOrWhiteSpace(f.Uyruk))
                q = f.Uyruk == "Yabanci"
                    ? q.Where(k => k.Api.Uyruk != null && k.Api.Uyruk != "T.C.")
                    : q.Where(k => Esit(k.Api.Uyruk, f.Uyruk));

            // Bilgi formu
            if (!string.IsNullOrWhiteSpace(f.IkametIl)) q = q.Where(k => Esit(k.Form?.IkametIl, f.IkametIl));
            if (!string.IsNullOrWhiteSpace(f.AileIl)) q = q.Where(k => Esit(k.Form?.AileIkametIl, f.AileIl));
            if (f.GelirOraniMax.HasValue) q = q.Where(k => k.GelirOrani != null && k.GelirOrani <= f.GelirOraniMax);
            if (!string.IsNullOrWhiteSpace(f.AileKonutu)) q = q.Where(k => k.Form?.AileKonutu == f.AileKonutu);
            if (!string.IsNullOrWhiteSpace(f.AnneBaba)) q = q.Where(k => k.Form?.AnneBabaDurumu == f.AnneBaba);
            if (!string.IsNullOrWhiteSpace(f.SehitGazi))
                q = f.SehitGazi == "Yakini"
                    ? q.Where(k => Secenekler.SehitGaziYakini(k.Form?.SehitGaziYakinligi))
                    : q.Where(k => k.Form?.SehitGaziYakinligi == f.SehitGazi);
            q = f.Engel switch
            {
                "Resmi" => q.Where(k => Secenekler.ResmiEngelli(k.Form?.EngelDurumu)),
                "GayriResmi" => q.Where(k => Secenekler.GayriResmiEngelli(k.Form?.EngelDurumu)),
                "Herhangi" => q.Where(k => Secenekler.ResmiEngelli(k.Form?.EngelDurumu) || Secenekler.GayriResmiEngelli(k.Form?.EngelDurumu)),
                "Yok" => q.Where(k => k.Form?.EngelDurumu == "Yok"),
                _ => q
            };
            if (f.AiledeEngelli == "Evet") q = q.Where(k => k.Form?.AiledeEngelliBirey == true);
            if (f.Rahatsizlik == "Var") q = q.Where(k => !string.IsNullOrWhiteSpace(k.Form?.KronikHastalik));
            if (!string.IsNullOrWhiteSpace(f.KanGrubu)) q = q.Where(k => k.Form?.KanGrubu == f.KanGrubu);
            if (!string.IsNullOrWhiteSpace(f.Barinma)) q = q.Where(k => k.Form?.Barinma == f.Barinma);
            if (!string.IsNullOrWhiteSpace(f.Calisma)) q = q.Where(k => k.Form?.CalismaDurumu == f.Calisma);
            q = f.Form switch
            {
                "Dolduran" => q.Where(k => k.FormDolduruldu),
                "Eksik" => q.Where(k => !k.FormDolduruldu),
                _ => q
            };

            // Burs
            q = f.Burs switch
            {
                null or "" => q,
                "Alan" => q.Where(k => k.BursAliyor),
                "Almayan" => q.Where(k => !k.BursAliyor),
                _ => q.Where(k => k.Burslar.Any(b => b.BursTuru == f.Burs))
            };
            if (f.BursTutarMin.HasValue) q = q.Where(k => k.AylikBursToplami >= f.BursTutarMin);
            if (f.BursPuaniMin.HasValue) q = q.Where(k => k.Puan != null && k.Puan.Puan >= f.BursPuaniMin);
            if (f.Oncelikli == "Evet") q = q.Where(k => k.Puan?.Oncelikli == true);
            q = f.Elenen switch
            {
                "Evet" => q.Where(k => k.Puan?.Elendi == true),
                "Hayir" => q.Where(k => k.Puan != null && !k.Puan.Elendi),
                _ => q
            };

            // Özel durum / danışman
            if (f.OzelDurum == "Var") q = q.Where(k => k.OzelDurumlar.Count > 0);
            if (!string.IsNullOrWhiteSpace(f.Danisman))
                q = f.Danisman == "Yok"
                    ? q.Where(k => k.Api.DanismanSicilNo == null)
                    : q.Where(k => k.Api.DanismanSicilNo == f.Danisman);

            if (f.Takip == "Evet") q = q.Where(k => k.Takip != null);

            // Gelişmiş koşullar (alan · koşul · değer)
            q = KosulFiltresi.Uygula(q, KosulFiltresi.Coz(f.Kosul));

            // Sıralama
            q = f.Siralama switch
            {
                "Gano" => q.OrderByDescending(k => k.Api.Gano ?? -1),
                "Puan" => q.OrderByDescending(k => k.Puan?.Toplam ?? -1),
                "Gelir" => q.OrderBy(k => k.GelirOrani ?? decimal.MaxValue),
                "Sinif" => q.OrderByDescending(k => k.Api.Sinif).ThenBy(k => k.AdSoyad, StringComparer.Create(Tr, true)),
                _ => q.OrderBy(k => k.AdSoyad, StringComparer.Create(Tr, true))
            };

            return q.ToList();
        }

        private static readonly CultureInfo Tr = new("tr-TR");

        private static bool Esit(string? a, string? b) =>
            a != null && b != null && string.Compare(a.Trim(), b.Trim(), Tr, CompareOptions.IgnoreCase) == 0;
    }
}
