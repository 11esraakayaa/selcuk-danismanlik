using System.Globalization;
using SelcukDanismanlik_Guncel.Web.Models.Api;

namespace SelcukDanismanlik_Guncel.Web.Models
{
    // =====================================================================
    //  OgrenciKart: Bir öğrencinin API'den gelen resmi bilgileri ile bu
    //  sistemdeki bilgi formu, burslar ve burs puanının birleşimi.
    //  Listeler, filtreler ve Excel çıktıları bu sınıf üzerinden çalışır.
    // =====================================================================
    public class OgrenciKart
    {
        public OgrenciDetay Api { get; set; } = new();
        public OgrenciBilgiFormu? Form { get; set; }
        public List<OgrenciBurs> Burslar { get; set; } = new();
        public BursPuanSonucu? Puan { get; set; }
        public decimal AsgariUcret { get; set; }
        public string AsgariUcretTuru { get; set; } = "Brüt";
        public int NotSayisi { get; set; }
        public OgrenciTakip? Takip { get; set; }

        public string OgrenciNo => Api.OgrenciNo;
        public string AdSoyad => Api.AdSoyad;
        public bool FormDolduruldu => Form != null;
        public decimal AylikBursToplami => Burslar.Sum(b => b.AylikTutar);
        public bool BursAliyor => Burslar.Count > 0;

        public decimal? KisiBasiGelir =>
            Form?.AylikAileGeliri != null && Form.AileBireySayisi is > 0
                ? Math.Round(Form.AylikAileGeliri.Value / Form.AileBireySayisi.Value, 2)
                : null;

        // Kişi başı gelirin (bölümün seçtiği brüt/net) asgari ücrete oranı (%)
        public decimal? GelirOrani =>
            KisiBasiGelir != null && AsgariUcret > 0 ? Math.Round(KisiBasiGelir.Value / AsgariUcret * 100, 1) : null;

        // Bölüm başkanlığının izlediği özel durumlar
        public List<(string Tur, string Aciklama, string Renk)> OzelDurumlar
        {
            get
            {
                var l = new List<(string, string, string)>();
                var f = Form;
                if (Api.OgrenciDurumu is "Pasif" or "Kayıt Dondurmuş") l.Add(("Öğrenci durumu", Api.OgrenciDurumu, "turuncu"));
                if (!string.IsNullOrWhiteSpace(f?.KronikHastalik)) l.Add(("Rahatsızlık", f!.KronikHastalik!, "kirmizi"));
                if (Secenekler.ResmiEngelli(f?.EngelDurumu)) l.Add(("Engel", $"Resmi engelli %{f!.EngelOrani} · {f.EngelAciklama}", "mor"));
                if (Secenekler.GayriResmiEngelli(f?.EngelDurumu)) l.Add(("Engel", $"Gayri resmi · {f!.EngelAciklama}", "mor"));
                if (f?.AnneBabaDurumu == Secenekler.AbDevletKorumasi) l.Add(("Aile", "Devlet korumasında büyümüş", "lacivert"));
                if (Secenekler.SehitGaziYakini(f?.SehitGaziYakinligi)) l.Add(("Şehit / gazi", f!.SehitGaziYakinligi!, "lacivert"));
                if (f?.MilliSporcu == true) l.Add(("Sporcu", "Milli sporcu", "yesil"));
                if (f?.Afetzede == true) l.Add(("Afet", "Son 1 yılda afet yaşamış", "turuncu"));
                return l;
            }
        }

        // Bilgi formunun yüzde kaçı dolu?
        public int FormDolulukYuzdesi
        {
            get
            {
                if (Form == null) return 0;
                var alanlar = new object?[]
                {
                    Form.Telefon, Form.IkametIl, Form.IkametAdres, Form.AileIkametIl, Form.AileBireySayisi, Form.AylikAileGeliri,
                    Form.AileKonutu, Form.AnneBabaDurumu, Form.KardesSayisi, Form.UniversitedeOkuyanKardes, Form.OrtaogretimdeOkuyanKardes,
                    Form.Barinma, Form.CalismaDurumu, Form.EngelDurumu, Form.KanGrubu,
                    Form.AcilKisiAdSoyad, Form.AcilKisiTelefon
                };
                var dolu = alanlar.Count(a => a != null && !(a is string s && string.IsNullOrWhiteSpace(s)));
                return (int)Math.Round(dolu * 100.0 / alanlar.Length);
            }
        }
    }

    public class BursPuanKalemi
    {
        public string Harf { get; set; } = string.Empty;
        public string Baslik { get; set; } = string.Empty;
        public string Deger { get; set; } = string.Empty;
        public int Puan { get; set; }
        public int Tavan { get; set; }
    }

    public class BursPuanSonucu
    {
        public int Puan { get; set; }                       // 100 üzerinden
        public int EkPuan { get; set; }                     // Öncelikli grup ek puanı
        public int Toplam => Puan + EkPuan;                 // Sıralamada kullanılan
        public int HamPuan { get; set; }
        public int ToplamTavan { get; set; }
        public List<BursPuanKalemi> Kalemler { get; set; } = new();
        public List<string> OncelikNedenleri { get; set; } = new();
        public List<string> ElemeNedenleri { get; set; } = new();
        public bool Oncelikli => OncelikNedenleri.Count > 0;
        public bool Elendi => ElemeNedenleri.Count > 0;
    }

    // =====================================================================
    //  DİNAMİK FİLTRE: adres çubuğundan (GET) gelir, istenen her alan
    //  birlikte kullanılabilir. Etiketler aktif filtre çiplerinde görünür.
    // =====================================================================
    public class OgrenciFiltre
    {
        public string? Arama { get; set; }
        public string? Bolum { get; set; }               // Birim kodu (yönetici)
        public int? Sinif { get; set; }
        public decimal? GanoMin { get; set; }
        public decimal? GanoMax { get; set; }
        public string? Mezun { get; set; }              // Olabilir / Olamaz
        public string? Durum { get; set; }              // Aktif / Mezuniyet Aşamasında / Pasif / Kayıt Dondurmuş
        public string? Uyruk { get; set; }
        public string? IkametIl { get; set; }
        public string? AileIl { get; set; }
        public int? GelirOraniMax { get; set; }          // Kişi başı gelir ≤ asgari ücretin %X'i
        public string? AileKonutu { get; set; }
        public string? AnneBaba { get; set; }
        public string? SehitGazi { get; set; }           // Yakini (hepsi) / Şehit çocuğu / Gazi çocuğu / ...
        public string? Engel { get; set; }               // Resmi / GayriResmi / Herhangi / Yok
        public string? AiledeEngelli { get; set; }       // Evet
        public string? Rahatsizlik { get; set; }         // Var
        public string? KanGrubu { get; set; }
        public string? Barinma { get; set; }
        public string? Calisma { get; set; }
        public string? Burs { get; set; }                // Alan / Almayan / tür
        public decimal? BursTutarMin { get; set; }
        public int? BursPuaniMin { get; set; }
        public string? Oncelikli { get; set; }           // Evet
        public string? Elenen { get; set; }              // Evet / Hayir
        public string? OzelDurum { get; set; }           // Var
        public string? Form { get; set; }                // Dolduran / Eksik
        public string? Danisman { get; set; }            // Sicil no / Yok
        public string? Takip { get; set; }               // Evet: öncelikli takiptekiler
        public string? Kosul { get; set; }               // Gelişmiş: alan~op~deger|alan~op~deger
        public string? Siralama { get; set; }            // Ad / Gano / Puan / Sinif / Gelir

        private static readonly Dictionary<string, string> Adlar = new()
        {
            [nameof(Arama)] = "Arama", [nameof(Bolum)] = "Bölüm", [nameof(Sinif)] = "Sınıf", [nameof(GanoMin)] = "GANO ≥", [nameof(GanoMax)] = "GANO ≤",
            [nameof(Mezun)] = "Mezuniyet", [nameof(Durum)] = "Durum", [nameof(Uyruk)] = "Uyruk",
            [nameof(IkametIl)] = "Yaşadığı il", [nameof(AileIl)] = "Aile ili", [nameof(GelirOraniMax)] = "Kişi başı gelir ≤ asgari ücretin %",
            [nameof(AileKonutu)] = "Aile konutu", [nameof(AnneBaba)] = "Anne-baba", [nameof(SehitGazi)] = "Şehit / gazi",
            [nameof(Engel)] = "Engel", [nameof(AiledeEngelli)] = "Ailede bakıma muhtaç birey", [nameof(Rahatsizlik)] = "Rahatsızlık",
            [nameof(KanGrubu)] = "Kan grubu", [nameof(Barinma)] = "Barınma", [nameof(Calisma)] = "Çalışma",
            [nameof(Burs)] = "Burs", [nameof(BursTutarMin)] = "Aylık burs ≥", [nameof(BursPuaniMin)] = "Burs puanı ≥",
            [nameof(Oncelikli)] = "Öncelikli grup", [nameof(Elenen)] = "Ön eleme", [nameof(OzelDurum)] = "Özel durum",
            [nameof(Form)] = "Bilgi formu", [nameof(Danisman)] = "Danışman",
            [nameof(Takip)] = "Öncelikli takip", [nameof(Kosul)] = "Koşullar", [nameof(Siralama)] = "Sıralama"
        };

        public bool Bos => Parametreler().Keys.All(k => k == nameof(Siralama));

        public Dictionary<string, string> Parametreler()
        {
            var sonuc = new Dictionary<string, string>();
            foreach (var p in GetType().GetProperties().Where(p => p.CanWrite))
            {
                var deger = p.GetValue(this);
                if (deger == null) continue;
                var metin = deger is decimal d ? d.ToString(CultureInfo.InvariantCulture) : deger.ToString();
                if (!string.IsNullOrWhiteSpace(metin)) sonuc[p.Name] = metin!;
            }
            return sonuc;
        }

        // Aktif filtre çipleri: (etiket, o filtre kaldırılınca oluşan parametreler)
        public List<(string Etiket, Dictionary<string, string> Kalan)> AktifFiltreler(Func<string, string, string>? degerAdi = null)
        {
            var p = Parametreler();
            return p.Where(x => x.Key != nameof(Siralama))
                .Select(x =>
                {
                    var kalan = new Dictionary<string, string>(p);
                    kalan.Remove(x.Key);
                    var deger = degerAdi?.Invoke(x.Key, x.Value) ?? x.Value;
                    return ($"{Adlar.GetValueOrDefault(x.Key, x.Key)}: {deger}", kalan);
                })
                .ToList();
        }
    }

    // ---------- Öğrenci listesi sayfası ----------
    public class OgrenciListeSayfa
    {
        public List<OgrenciKart> TumKartlar { get; set; } = new();
        public List<OgrenciKart> Kartlar { get; set; } = new();
        public OgrenciFiltre Filtre { get; set; } = new();
        public List<PersonelOzet> Personeller { get; set; } = new();
        public List<BirimBilgi> Birimler { get; set; } = new();
        public string Baslik { get; set; } = string.Empty;
        public string AltBaslik { get; set; } = string.Empty;
        public string SayfaAdresi { get; set; } = string.Empty;
        public string ExcelAdresi { get; set; } = string.Empty;
        public bool YoneticiGorunumu { get; set; }
    }

    // ---------- Öğrenci dosyası ----------
    public class OgrenciDosyaSayfa
    {
        public OgrenciKart Kart { get; set; } = new();
        public List<DanismanNotu> Notlar { get; set; } = new();
        public int NotSayisi { get; set; }
        public bool DanismanGorunumu { get; set; }
        public bool BolumBaskaniGorunumu { get; set; }
        public string? OgrenciFoto { get; set; }
        public string BenimSicilNo { get; set; } = string.Empty;
        public DanismanIzni? DanismanIzni { get; set; }
    }

    // ---------- Öğrenci ana sayfası ----------
    public class OgrenciAnaSayfa
    {
        public OgrenciKart Kart { get; set; } = new();
        public PersonelDetay? Danisman { get; set; }
        public string? Foto { get; set; }
        public string? DanismanFoto { get; set; }
        public DanismanIzni? DanismanIzni { get; set; }
        public PersonelDetay? VekilDanisman { get; set; }
    }

    // ---------- Ayarlar (bölüm başkanlığı) ----------
    public class AyarlarSayfa
    {
        public string BirimKod { get; set; } = string.Empty;
        public decimal AsgariUcret { get; set; }
        public string AsgariUcretTuru { get; set; } = "Brüt";      // Brüt / Net (bölüm başkanı seçer)
        public string AsgariUcretKaynak { get; set; } = string.Empty;
        public DateTime? AsgariUcretTarih { get; set; }
        public string? AsgariUcretGuncelleyen { get; set; }
        public List<BursKriterAlanSatiri> Alanlar { get; set; } = new();

        public int ToplamTavan => Alanlar.Where(a => a.Aktif && a.Tur == "Puan").Sum(a => a.Tavan);
    }

    public class BursKriterAlanSatiri
    {
        public string Alan { get; set; } = string.Empty;
        public string Harf { get; set; } = string.Empty;
        public string Baslik { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public string Tur { get; set; } = "Puan";
        public bool Aktif { get; set; }
        public int Tavan { get; set; }
        public List<BursKriterKalemSatiri> Kalemler { get; set; } = new();
    }

    public class BursKriterKalemSatiri
    {
        public string Kod { get; set; } = string.Empty;
        public string Etiket { get; set; } = string.Empty;
        public int Puan { get; set; }
        public int? AltTavan { get; set; }
        public bool Carpan { get; set; }
    }
}

namespace SelcukDanismanlik_Guncel.Web.Models
{
    // ---------- Danışman ana sayfa ----------
    public class DanismanAnaSayfa
    {
        public Models.Api.PersonelDetay? Personel { get; set; }
        public string? Foto { get; set; }
        public List<OgrenciKart> Kartlar { get; set; } = new();
        public int ToplamNot { get; set; }
        public List<(DanismanNotu Not, string OgrenciAdi)> PlanliGorusmeler { get; set; } = new();
        public DanismanIzni? AktifIzin { get; set; }
        public bool BolumBaskaniOlarak { get; set; }      // Bölüm başkanı danışman görünümünde
    }

    // ---------- Ofis ve görüşme saatleri ----------
    public class OfisSayfa
    {
        public string SicilNo { get; set; } = string.Empty;
        public DanismanOfisi? Ofis { get; set; }
        public List<OfisSaati> Saatler { get; set; } = new();
        public bool Duzenlenebilir { get; set; }
    }

    // ---------- Bölüm başkanı ana sayfa ----------
    public class YoneticiAnaSayfa
    {
        public string Bolum { get; set; } = string.Empty;
        public string BirimKod { get; set; } = string.Empty;
        public List<OgrenciKart> Kartlar { get; set; } = new();
        public List<Models.Api.PersonelOzet> Personeller { get; set; } = new();
        public Dictionary<string, DanismanIzni> AktifIzinler { get; set; } = new();
        public decimal AsgariUcret { get; set; }
    }

    // ---------- Bölüm başkanı → Danışmanlar ----------
    public class DanismanSatiri
    {
        public Models.Api.PersonelOzet Personel { get; set; } = new();
        public int OgrenciSayisi { get; set; }
        public decimal? OrtalamaGano { get; set; }
        public int MezunOlabilir { get; set; }
        public DanismanIzni? AktifIzin { get; set; }
        public DanismanOfisi? Ofis { get; set; }
        public List<OfisSaati> OfisSaatleri { get; set; } = new();
    }

    public class DanismanlarSayfa
    {
        public List<DanismanSatiri> Satirlar { get; set; } = new();
        public string? Arama { get; set; }
        public string? Durum { get; set; }      // Danisman: danışmanlığı olanlar · Izinli
    }

    // ---------- İzinler (danışman: kendi; bölüm başkanı: tüm bölüm) ----------
    public class IzinlerSayfa
    {
        public List<DanismanIzni> Izinler { get; set; } = new();
        public List<Models.Api.PersonelOzet> Personeller { get; set; } = new();
        public bool BolumBaskani { get; set; }
        public string BenimSicilNo { get; set; } = string.Empty;
        public string SayfaAdresi { get; set; } = string.Empty;

        public string Ad(string? sicil) => sicil == null ? "" : Personeller.FirstOrDefault(p => p.SicilNo == sicil)?.TamAd ?? sicil;
    }

    // ---------- Erişim kayıtları (KVKK) ----------
    public class ErisimSayfa
    {
        public List<ErisimKaydi> Kayitlar { get; set; } = new();
        public string? OgrenciNo { get; set; }
    }
}
