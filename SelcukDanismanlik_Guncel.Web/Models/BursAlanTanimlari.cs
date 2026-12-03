namespace SelcukDanismanlik_Guncel.Web.Models
{
    // =====================================================================
    //  BURS DEĞERLENDİRME MODELİ (Genel Burs Değerlendirme Formu'na göre)
    //
    //  100 puan üzerinden:
    //    A. Kişi başı gelir (asgari ücrete oranlanır) ...... 40
    //    B. Aile ve sosyal durum ............................ 20
    //    C. Barınma (aile + öğrenci) ........................ 15
    //    D. Okuyan kardeş ................................... 10
    //    E. Öğrencinin gelir / burs durumu .................. 10
    //    F. Akademik başarı (AGNO) ..........................  5
    //  + Öncelikli gruplar için ek puan (devlet korumasında
    //    büyüyen, %40+ engelli, milli sporcu, afetzede)
    //  - Ön eleme: birden fazla gayrimenkul/araç beyanı
    //    (disiplin ve öğrenim süresi bilgisi okul servisinde bulunmadığından kullanılmaz)
    //
    //  Buradaki puanlar VARSAYILAN değerlerdir. Gerçek puanlar, tavanlar ve
    //  çarpanlar veritabanında tutulur ve bölüm başkanlığı Ayarlar'dan değiştirir.
    // =====================================================================

    public class BursKalemTanimi
    {
        public string Kod { get; init; } = string.Empty;
        public string Etiket { get; init; } = string.Empty;
        public int VarsayilanPuan { get; init; }
        public int? VarsayilanAltTavan { get; init; }
        public bool Carpan { get; init; }          // true: "her biri için" puan (adet × puan)
    }

    // Hesaplamada kullanılan güncel puanlar
    public class BursHesapBaglami
    {
        public Dictionary<string, (int Puan, int? AltTavan)> Puanlar { get; init; } = new();
        public decimal AsgariUcret { get; init; }

        public int P(string kod) => Puanlar.TryGetValue(kod, out var x) ? x.Puan : 0;
        public int? T(string kod) => Puanlar.TryGetValue(kod, out var x) ? x.AltTavan : null;
    }

    public class BursAlanTanimi
    {
        public string Alan { get; init; } = string.Empty;
        public string Harf { get; init; } = string.Empty;
        public string Baslik { get; init; } = string.Empty;
        public string Aciklama { get; init; } = string.Empty;
        public string Tur { get; init; } = "Puan";        // Puan / Ek / Eleme
        public int VarsayilanTavan { get; init; }
        public List<BursKalemTanimi> Kalemler { get; init; } = new();

        // Puan alanları: (puan, öğrencinin durumu)
        public Func<OgrenciKart, BursHesapBaglami, (int Puan, string Deger)> Hesapla { get; init; } = (_, _) => (0, "");

        // Ek puan ve eleme alanları: tetiklenen kalemlerin kodları
        public Func<OgrenciKart, List<string>> Tetikleyenler { get; init; } = _ => new();
    }

    public static class BursAlanTanimlari
    {
        public static readonly List<BursAlanTanimi> Hepsi = new()
        {
            // ---------------- A. KİŞİ BAŞI GELİR ----------------
            new()
            {
                Alan = "Gelir", Harf = "A", Baslik = "Kişi başına düşen gelir", VarsayilanTavan = 40,
                Aciklama = "Aylık net aile geliri ÷ ailedeki birey sayısı, bölümün seçtiği (brüt/net) asgari ücrete oranlanır.",
                Kalemler = new()
                {
                    new() { Kod = "G25", Etiket = "Asgari ücretin %25'inden az", VarsayilanPuan = 40 },
                    new() { Kod = "G40", Etiket = "Asgari ücretin %25 – %40'ı", VarsayilanPuan = 30 },
                    new() { Kod = "G60", Etiket = "Asgari ücretin %41 – %60'ı", VarsayilanPuan = 20 },
                    new() { Kod = "G80", Etiket = "Asgari ücretin %61 – %80'i", VarsayilanPuan = 10 },
                    new() { Kod = "G80U", Etiket = "Asgari ücretin %80'inden fazla", VarsayilanPuan = 0 }
                },
                Hesapla = (k, b) =>
                {
                    var f = k.Form;
                    if (f?.AylikAileGeliri == null || f.AileBireySayisi is null or <= 0 || b.AsgariUcret <= 0)
                        return (0, "Gelir / birey sayısı bilgisi eksik");

                    var kisiBasi = f.AylikAileGeliri.Value / f.AileBireySayisi.Value;
                    var oran = kisiBasi / b.AsgariUcret * 100;
                    var kod = oran < 25 ? "G25" : oran <= 40 ? "G40" : oran <= 60 ? "G60" : oran <= 80 ? "G80" : "G80U";
                    return (b.P(kod), $"Kişi başı {kisiBasi:N0} ₺ · asgari ücretin %{oran:0}'i");
                }
            },

            // ---------------- B. AİLE VE SOSYAL DURUM ----------------
            new()
            {
                Alan = "AileSosyal", Harf = "B", Baslik = "Aile ve sosyal durum", VarsayilanTavan = 20,
                Aciklama = "Anne-baba durumu + ailede bakıma muhtaç birey (toplam tavanı aşamaz).",
                Kalemler = new()
                {
                    new() { Kod = "IKISI", Etiket = "Anne ve baba vefat etmiş / devlet korumasında büyümüş", VarsayilanPuan = 20 },
                    new() { Kod = "BIRI", Etiket = "Anne veya baba vefat etmiş", VarsayilanPuan = 12 },
                    new() { Kod = "AYRI", Etiket = "Anne-baba boşanmış / ayrı yaşıyor", VarsayilanPuan = 8 },
                    new() { Kod = "ENGELLI", Etiket = "Ailede %40+ engelli veya bakıma muhtaç hasta birey var", VarsayilanPuan = 8 },
                    new() { Kod = "BIRLIKTE", Etiket = "Anne ve baba sağ, birlikte", VarsayilanPuan = 0 }
                },
                Hesapla = (k, b) =>
                {
                    var f = k.Form;
                    if (f == null) return (0, "Bilgi yok");
                    var kod = f.AnneBabaDurumu switch
                    {
                        Secenekler.AbIkisiVefat or Secenekler.AbDevletKorumasi => "IKISI",
                        Secenekler.AbBiriVefat => "BIRI",
                        Secenekler.AbAyri => "AYRI",
                        _ => "BIRLIKTE"
                    };
                    var puan = b.P(kod) + (f.AiledeEngelliBirey ? b.P("ENGELLI") : 0);
                    var deger = (f.AnneBabaDurumu ?? "Belirtilmemiş") + (f.AiledeEngelliBirey ? " + ailede bakıma muhtaç birey" : "");
                    return (puan, deger);
                }
            },

            // ---------------- C. BARINMA ----------------
            new()
            {
                Alan = "Barinma", Harf = "C", Baslik = "Barınma ve ikamet", VarsayilanTavan = 15,
                Aciklama = "Ailenin konutu ile öğrencinin kaldığı yer ayrı ayrı puanlanır.",
                Kalemler = new()
                {
                    new() { Kod = "AILEKIRA", Etiket = "Ailesi kirada oturuyor", VarsayilanPuan = 6 },
                    new() { Kod = "OZEL", Etiket = "Öğrenci özel yurtta / öğrenci evinde kalıyor", VarsayilanPuan = 9 },
                    new() { Kod = "KYK", Etiket = "Öğrenci KYK / devlet yurdunda kalıyor", VarsayilanPuan = 5 },
                    new() { Kod = "AILE", Etiket = "Öğrenci ailesinin / akrabasının yanında", VarsayilanPuan = 0 }
                },
                Hesapla = (k, b) =>
                {
                    var f = k.Form;
                    if (f == null) return (0, "Bilgi yok");
                    var aile = f.AileKonutu == "Kira" ? b.P("AILEKIRA") : 0;
                    var ogrenci = f.Barinma switch
                    {
                        Secenekler.BarOzelYurt or Secenekler.BarOgrenciEvi => b.P("OZEL"),
                        Secenekler.BarKyk => b.P("KYK"),
                        _ => b.P("AILE")
                    };
                    return (aile + ogrenci, $"Aile: {f.AileKonutu ?? "?"} · Öğrenci: {f.Barinma ?? "?"}");
                }
            },

            // ---------------- D. OKUYAN KARDEŞ ----------------
            new()
            {
                Alan = "Kardes", Harf = "D", Baslik = "Okuyan kardeş sayısı", VarsayilanTavan = 10,
                Aciklama = "Kardeş başına puan × kardeş sayısı (her satırın kendi alt tavanı var).",
                Kalemler = new()
                {
                    new() { Kod = "UNI", Etiket = "Üniversitede okuyan her kardeş için", VarsayilanPuan = 4, VarsayilanAltTavan = 8, Carpan = true },
                    new() { Kod = "ORTA", Etiket = "İlk / ortaöğretimde okuyan her kardeş için", VarsayilanPuan = 2, VarsayilanAltTavan = 6, Carpan = true }
                },
                Hesapla = (k, b) =>
                {
                    var f = k.Form;
                    if (f == null) return (0, "Bilgi yok");
                    int Hesap(string kod, int? adet)
                    {
                        var p = (adet ?? 0) * b.P(kod);
                        var t = b.T(kod);
                        return t.HasValue ? Math.Min(p, t.Value) : p;
                    }
                    var puan = Hesap("UNI", f.UniversitedeOkuyanKardes) + Hesap("ORTA", f.OrtaogretimdeOkuyanKardes);
                    return (puan, $"Üniversitede {f.UniversitedeOkuyanKardes ?? 0}, ilk/ortaöğretimde {f.OrtaogretimdeOkuyanKardes ?? 0}");
                }
            },

            // ---------------- E. ÖĞRENCİNİN GELİR / BURS DURUMU ----------------
            new()
            {
                Alan = "OgrenciGelir", Harf = "E", Baslik = "Öğrencinin gelir ve burs durumu", VarsayilanTavan = 10,
                Aciklama = "Birden fazla durum varsa en düşük puan geçerlidir.",
                Kalemler = new()
                {
                    new() { Kod = "YOK", Etiket = "Burs almıyor ve çalışmıyor", VarsayilanPuan = 10 },
                    new() { Kod = "KREDI", Etiket = "Sadece KYK öğrenim kredisi (geri ödemeli) alıyor", VarsayilanPuan = 7 },
                    new() { Kod = "KISMI", Etiket = "Kısmi zamanlı (part-time) çalışıyor", VarsayilanPuan = 5 },
                    new() { Kod = "BURS", Etiket = "KYK bursu veya karşılıksız burs alıyor", VarsayilanPuan = 2 },
                    new() { Kod = "TAM", Etiket = "Sigortalı tam zamanlı çalışıyor", VarsayilanPuan = 0 }
                },
                Hesapla = (k, b) =>
                {
                    var durumlar = new List<(string Kod, string Ad)>();
                    if (k.Form?.CalismaDurumu == Secenekler.CalTam) durumlar.Add(("TAM", "Tam zamanlı çalışıyor"));
                    if (k.Burslar.Any(x => x.BursTuru != Secenekler.KykKredisi)) durumlar.Add(("BURS", "Karşılıksız burs alıyor"));
                    if (k.Form?.CalismaDurumu == Secenekler.CalKismi) durumlar.Add(("KISMI", "Part-time çalışıyor"));
                    if (k.Burslar.Any(x => x.BursTuru == Secenekler.KykKredisi)) durumlar.Add(("KREDI", "KYK kredisi alıyor"));
                    if (durumlar.Count == 0) durumlar.Add(("YOK", "Burs almıyor, çalışmıyor"));

                    var secilen = durumlar.OrderBy(d => b.P(d.Kod)).First();
                    return (b.P(secilen.Kod), string.Join(" + ", durumlar.Select(d => d.Ad)));
                }
            },

            // ---------------- F. AKADEMİK BAŞARI ----------------
            new()
            {
                Alan = "Agno", Harf = "F", Baslik = "Akademik başarı (AGNO)", VarsayilanTavan = 5,
                Aciklama = "API'den gelen GANO'ya göre otomatik belirlenir.",
                Kalemler = new()
                {
                    new() { Kod = "A300", Etiket = "AGNO 3,00 – 4,00 (veya 1. sınıf yeni kayıt)", VarsayilanPuan = 5 },
                    new() { Kod = "A250", Etiket = "AGNO 2,50 – 2,99", VarsayilanPuan = 3 },
                    new() { Kod = "A200", Etiket = "AGNO 2,00 – 2,49", VarsayilanPuan = 1 },
                    new() { Kod = "A000", Etiket = "AGNO 2,00 altı", VarsayilanPuan = 0 }
                },
                Hesapla = (k, b) =>
                {
                    var g = k.Api.Gano;
                    var kod = g == null || g >= 3.00m ? "A300" : g >= 2.50m ? "A250" : g >= 2.00m ? "A200" : "A000";
                    return (b.P(kod), g == null ? "Yeni kayıt (GANO yok)" : $"GANO {g:0.00}");
                }
            },

            // ---------------- ÖNCELİKLİ GRUPLAR (EK PUAN) ----------------
            new()
            {
                Alan = "Oncelik", Harf = "+", Baslik = "Öncelikli gruplar (ek puan)", Tur = "Ek", VarsayilanTavan = 0,
                Aciklama = "Bu gruplardan birine giren öğrenci, 100 üzerinden puanına ek puan alır.",
                Kalemler = new()
                {
                    new() { Kod = "EK", Etiket = "Öncelikli gruba girenlere eklenecek puan", VarsayilanPuan = 20 }
                },
                Tetikleyenler = k =>
                {
                    var f = k.Form;
                    var l = new List<string>();
                    if (f == null) return l;
                    if (f.AnneBabaDurumu == Secenekler.AbDevletKorumasi) l.Add("Devlet korumasında büyümüş");
                    if (Secenekler.ResmiEngelli(f.EngelDurumu) && (f.EngelOrani ?? 0) >= 40) l.Add($"%{f.EngelOrani} engelli");
                    if (f.MilliSporcu) l.Add("Milli sporcu");
                    if (Secenekler.SehitGaziYakini(f.SehitGaziYakinligi)) l.Add(f.SehitGaziYakinligi!);
                    if (f.Afetzede) l.Add("Afetzede (son 1 yıl)");
                    return l;
                }
            },

            // ---------------- ÖN ELEME ----------------
            new()
            {
                Alan = "OnEleme", Harf = "×", Baslik = "Ön eleme kriterleri", Tur = "Eleme", VarsayilanTavan = 0,
                Aciklama = "İşaretli kriterlere takılan öğrenci puanlansa da sıralamaya alınmaz.",
                Kalemler = new()
                {
                    new() { Kod = "VARLIK", Etiket = "Ailede birden fazla gayrimenkul / ticari veya lüks araç", VarsayilanPuan = 1 }
                },
                Tetikleyenler = k =>
                {
                    var l = new List<string>();
                    if (k.Form?.BirdenFazlaGayrimenkulVeyaArac == true) l.Add("VARLIK");
                    return l;
                }
            }
        };

        public static BursAlanTanimi? Bul(string alan) => Hepsi.FirstOrDefault(t => t.Alan == alan);
    }
}
