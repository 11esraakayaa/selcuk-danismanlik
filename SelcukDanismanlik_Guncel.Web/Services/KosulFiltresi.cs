using System.Globalization;
using SelcukDanismanlik_Guncel.Web.Models;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // =====================================================================
    //  GELİŞMİŞ DİNAMİK FİLTRE: ALAN · KOŞUL · DEĞER
    //  Her alan için çalışır; istenen kadar koşul "VE" ile birleştirilir.
    //  Adres çubuğunda tek parametre: Kosul=alan~op~deger|alan~op~deger
    //  Ör: GANO > 3,5 ve uyruk T.C. → Kosul=Gano~bu~3.5|Uyruk~esit~T.C.
    // =====================================================================
    public static class KosulFiltresi
    {
        public enum Tur { Metin, Sayi, EvetHayir }

        public record Alan(string Ad, string Etiket, Tur Tur, Func<OgrenciKart, object?> Deger, string[]? Secenekler = null);

        public record Kosul(string Alan, string Op, string Deger);

        public static readonly (string Kod, string Yazi)[] Operatorler =
        {
            ("esit", "="), ("esitdegil", "≠"), ("icerir", "içerir"),
            ("bu", ">"), ("bue", "≥"), ("ku", "<"), ("kue", "≤"),
            ("dolu", "dolu"), ("bos", "boş")
        };

        private static readonly string[] EvetHayir = { "Evet", "Hayır" };

        public static readonly List<Alan> Alanlar = new()
        {
            // Okul servisi
            new("OgrenciNo", "Öğrenci no", Tur.Metin, k => k.OgrenciNo),
            new("Ad", "Ad", Tur.Metin, k => k.Api.Ad),
            new("Soyad", "Soyad", Tur.Metin, k => k.Api.Soyad),
            new("Sinif", "Sınıf", Tur.Sayi, k => k.Api.Sinif),
            new("Gano", "GANO", Tur.Sayi, k => k.Api.Gano),
            new("MezunOlabilir", "Mezun olabilir", Tur.EvetHayir, k => k.Api.MezunOlabilir, EvetHayir),
            new("Uyruk", "Uyruk", Tur.Metin, k => k.Api.Uyruk),
            new("Durum", "Öğrenim durumu", Tur.Metin, k => k.Api.OgrenciDurumu, Models.Secenekler.OgrenimDurumlari),
            new("Danisman", "Danışman", Tur.Metin, k => k.Api.Danisman?.TamAd),
            // Bilgi formu
            new("IkametIl", "Yaşadığı il", Tur.Metin, k => k.Form?.IkametIl, Models.Secenekler.Iller),
            new("AileIl", "Ailenin ili", Tur.Metin, k => k.Form?.AileIkametIl, Models.Secenekler.Iller),
            new("AileBirey", "Ailedeki birey sayısı", Tur.Sayi, k => k.Form?.AileBireySayisi),
            new("AileGeliri", "Aylık aile geliri (₺)", Tur.Sayi, k => k.Form?.AylikAileGeliri),
            new("KisiBasiGelir", "Kişi başı gelir (₺)", Tur.Sayi, k => k.KisiBasiGelir),
            new("GelirOrani", "Kişi başı gelir / asgari ücret (%)", Tur.Sayi, k => k.GelirOrani),
            new("AileKonutu", "Aile konutu", Tur.Metin, k => k.Form?.AileKonutu, Models.Secenekler.AileKonutu),
            new("AnneBaba", "Anne-baba durumu", Tur.Metin, k => k.Form?.AnneBabaDurumu, Models.Secenekler.AnneBabaDurumu),
            new("SehitGazi", "Şehit / gazi yakınlığı", Tur.Metin, k => k.Form?.SehitGaziYakinligi, Models.Secenekler.SehitGazi),
            new("Kardes", "Kardeş sayısı", Tur.Sayi, k => k.Form?.KardesSayisi),
            new("Barinma", "Barınma", Tur.Metin, k => k.Form?.Barinma, Models.Secenekler.Barinma),
            new("Calisma", "Çalışma durumu", Tur.Metin, k => k.Form?.CalismaDurumu, Models.Secenekler.Calisma),
            new("Engel", "Engel durumu", Tur.Metin, k => k.Form?.EngelDurumu, Models.Secenekler.Engel),
            new("EngelOrani", "Engel oranı (%)", Tur.Sayi, k => k.Form?.EngelOrani),
            new("KanGrubu", "Kan grubu", Tur.Metin, k => k.Form?.KanGrubu, Models.Secenekler.KanGrubu),
            new("Rahatsizlik", "Kronik rahatsızlık", Tur.Metin, k => k.Form?.KronikHastalik),
            new("MilliSporcu", "Milli sporcu", Tur.EvetHayir, k => k.Form?.MilliSporcu, EvetHayir),
            new("Afetzede", "Afetzede", Tur.EvetHayir, k => k.Form?.Afetzede, EvetHayir),
            new("FormDoluluk", "Bilgi formu doluluk (%)", Tur.Sayi, k => k.FormDolulukYuzdesi),
            // Burs
            new("BursSayisi", "Burs sayısı", Tur.Sayi, k => k.Burslar.Count),
            new("BursToplami", "Aylık burs toplamı (₺)", Tur.Sayi, k => k.AylikBursToplami),
            new("BursPuani", "Burs puanı", Tur.Sayi, k => k.Puan?.Puan),
            new("Oncelikli", "Öncelikli grup", Tur.EvetHayir, k => k.Puan?.Oncelikli, EvetHayir),
            new("Elendi", "Ön elemeye takıldı", Tur.EvetHayir, k => k.Puan?.Elendi, EvetHayir),
            // Danışmanlık
            new("NotSayisi", "Not sayısı", Tur.Sayi, k => k.NotSayisi),
            new("Takipte", "Öncelikli takipte", Tur.EvetHayir, k => k.Takip != null, EvetHayir),
        };

        public static Alan? AlanBul(string ad) => Alanlar.FirstOrDefault(a => a.Ad == ad);

        public static List<Kosul> Coz(string? metin)
        {
            var l = new List<Kosul>();
            if (string.IsNullOrWhiteSpace(metin)) return l;
            foreach (var parca in metin.Split('|', StringSplitOptions.RemoveEmptyEntries).Take(20))
            {
                var p = parca.Split('~');
                if (p.Length < 2 || AlanBul(p[0]) == null || Operatorler.All(o => o.Kod != p[1])) continue;
                l.Add(new Kosul(p[0], p[1], p.Length > 2 ? string.Join("~", p.Skip(2)).Trim() : string.Empty));
            }
            return l;
        }

        public static string Yazi(Kosul k)
        {
            var alan = AlanBul(k.Alan)!;
            var op = Operatorler.First(o => o.Kod == k.Op).Yazi;
            return k.Op is "dolu" or "bos" ? $"{alan.Etiket} {op}" : $"{alan.Etiket} {op} {k.Deger}";
        }

        public static IEnumerable<OgrenciKart> Uygula(IEnumerable<OgrenciKart> kartlar, IEnumerable<Kosul> kosullar)
        {
            foreach (var k in kosullar)
            {
                var alan = AlanBul(k.Alan);
                if (alan == null) continue;
                var kosul = k;
                kartlar = kartlar.Where(kart => Saglar(alan, alan.Deger(kart), kosul)).ToList();
            }
            return kartlar;
        }

        private static readonly CultureInfo Tr = new("tr-TR");

        internal static bool Saglar(Alan alan, object? deger, Kosul k)
        {
            var bos = deger == null || (deger is string s && string.IsNullOrWhiteSpace(s));
            if (k.Op == "bos") return bos;
            if (k.Op == "dolu") return !bos;

            switch (alan.Tur)
            {
                case Tur.EvetHayir:
                {
                    var b = deger as bool? ?? false;
                    var istenen = k.Deger.Equals("Evet", StringComparison.OrdinalIgnoreCase) || k.Deger == "true";
                    return k.Op == "esitdegil" ? b != istenen : b == istenen;
                }
                case Tur.Sayi:
                {
                    if (bos) return k.Op == "esitdegil";
                    var d = Convert.ToDecimal(deger, CultureInfo.InvariantCulture);
                    if (!decimal.TryParse(k.Deger.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var h)) return false;
                    return k.Op switch
                    {
                        "esit" => d == h, "esitdegil" => d != h,
                        "bu" => d > h, "bue" => d >= h, "ku" => d < h, "kue" => d <= h,
                        "icerir" => d.ToString(CultureInfo.InvariantCulture).Contains(k.Deger),
                        _ => false
                    };
                }
                default:
                {
                    var m = bos ? string.Empty : deger!.ToString()!.Trim();
                    var h = k.Deger.Trim();
                    var karsilastirma = string.Compare(m, h, Tr, CompareOptions.IgnoreCase);
                    return k.Op switch
                    {
                        "esit" => !bos && karsilastirma == 0,
                        "esitdegil" => karsilastirma != 0,
                        "icerir" => !bos && Tr.CompareInfo.IndexOf(m, h, CompareOptions.IgnoreCase) >= 0,
                        "bu" => !bos && karsilastirma > 0, "bue" => !bos && karsilastirma >= 0,
                        "ku" => !bos && karsilastirma < 0, "kue" => !bos && karsilastirma <= 0,
                        _ => false
                    };
                }
            }
        }
    }
}
