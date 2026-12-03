using System.Text.Json.Serialization;

namespace SelcukDanismanlik_Guncel.Web.Models.Api
{
    // =====================================================================
    //  OKUL SERVİSİ (Selçuk Üniversitesi Test API) VERİLERİ
    //  Adres: https://tf.selcuk.edu.tr/testapi  ·  Belgeler: /testapi/docs
    //  Bu bilgiler veritabanında DEĞİL, servisten gelir ve BU SİSTEMDE
    //  DEĞİŞTİRİLEMEZ (değişiklik üniversite otomasyonunda yapılır).
    //
    //  Dosyanın üst kısmı sitede kullanılan modellerdir; alt kısmı servisin
    //  gönderdiği JSON'un birebir karşılığıdır (alan adları servisteki gibi).
    // =====================================================================

    public class BirimBilgi
    {
        public string BirimKod { get; set; } = string.Empty;
        public string BirimAdi { get; set; } = string.Empty;
        public string Fakulte { get; set; } = string.Empty;
        public int PersonelSayisi { get; set; }
    }

    public class PersonelOzet
    {
        public string SicilNo { get; set; } = string.Empty;
        public string Unvan { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string UnvanAdSoyad { get; set; } = string.Empty;

        // Servis görev bilgisi vermez; bölüm başkanları appsettings.json → OkulServisi:BolumBaskanlari
        public string? IdariGorev { get; set; }

        public string Ad => AdSoyadParcala.Ad(AdSoyad);
        public string Soyad => AdSoyadParcala.Soyad(AdSoyad);
        public string TamAd => string.IsNullOrWhiteSpace(UnvanAdSoyad) ? $"{Unvan} {AdSoyad}".Trim() : UnvanAdSoyad;
    }

    public class PersonelDetay : PersonelOzet
    {
        public string BirimKod { get; set; } = string.Empty;
        public string BirimAdi { get; set; } = string.Empty;
        public string Fakulte { get; set; } = string.Empty;
        public string? Eposta { get; set; }          // Yalnızca giriş yapan kişi için bilinir

        public bool BolumBaskaniMi => IdariGorev == "Bölüm Başkanı";
    }

    public class OgrenciDetay
    {
        public string OgrenciNo { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string Fakulte { get; set; } = string.Empty;
        public string Bolum { get; set; } = string.Empty;
        public string BirimKod { get; set; } = string.Empty;      // Bölüm adından /birimler listesiyle bulunur
        public int Sinif { get; set; }
        public decimal? Gano { get; set; }                          // 1. sınıfta servis 0.00 gönderir → henüz yok (boş)
        public bool MezunOlabilir { get; set; }
        public string OgrenciDurumu { get; set; } = string.Empty;   // Aktif / Mezuniyet Aşamasında / Pasif / Kayıt Dondurmuş
        public string? Uyruk { get; set; }
        public string? DanismanSicilNo { get; set; }
        public PersonelOzet? Danisman { get; set; }

        public string Ad => AdSoyadParcala.Ad(AdSoyad);
        public string Soyad => AdSoyadParcala.Soyad(AdSoyad);

        // Öğrenci e-postasının yerel kısmı öğrenci numarasıdır (test servisi kuralı)
        public string Eposta => $"{OgrenciNo}@ogr.selcuk.edu.tr";

        public string MezuniyetYazi => MezunOlabilir ? "Mezun olabilir" : "Mezun olamaz";
    }

    // Servis ad ve soyadı tek alanda gönderir: son kelime soyad kabul edilir
    public static class AdSoyadParcala
    {
        public static string Ad(string adSoyad)
        {
            var i = adSoyad.Trim().LastIndexOf(' ');
            return i < 0 ? adSoyad.Trim() : adSoyad.Trim()[..i];
        }

        public static string Soyad(string adSoyad)
        {
            var i = adSoyad.Trim().LastIndexOf(' ');
            return i < 0 ? string.Empty : adSoyad.Trim()[(i + 1)..];
        }
    }

    // =====================================================================
    //  SERVİSİN JSON CEVAPLARI (alan adları servisteki gibi: ogrenci_no ...)
    // =====================================================================
    public class ServisBirim
    {
        [JsonPropertyName("birimkod")] public string BirimKod { get; set; } = string.Empty;
        [JsonPropertyName("birim_adi")] public string? BirimAdi { get; set; }
        [JsonPropertyName("fakulte")] public string? Fakulte { get; set; }
        [JsonPropertyName("personel_sayisi")] public int PersonelSayisi { get; set; }
    }

    public class ServisBirimPersoneli : ServisBirim
    {
        [JsonPropertyName("personel")] public List<ServisPersonel> Personel { get; set; } = new();
    }

    public class ServisPersonel
    {
        [JsonPropertyName("sicil")] public string Sicil { get; set; } = string.Empty;
        [JsonPropertyName("unvan")] public string Unvan { get; set; } = string.Empty;
        [JsonPropertyName("ad_soyad")] public string AdSoyad { get; set; } = string.Empty;
        [JsonPropertyName("unvan_ad_soyad")] public string UnvanAdSoyad { get; set; } = string.Empty;
    }

    public class ServisOgrenci
    {
        [JsonPropertyName("ogrenci_no")] public string OgrenciNo { get; set; } = string.Empty;
        [JsonPropertyName("ad_soyad")] public string AdSoyad { get; set; } = string.Empty;
        [JsonPropertyName("fakulte")] public string Fakulte { get; set; } = string.Empty;
        [JsonPropertyName("bolum")] public string Bolum { get; set; } = string.Empty;
        [JsonPropertyName("sinif")] public int Sinif { get; set; }
        [JsonPropertyName("gano")] public decimal Gano { get; set; }
        [JsonPropertyName("mezun_olabilir")] public bool MezunOlabilir { get; set; }
        [JsonPropertyName("ogrenim_durumu")] public string OgrenimDurumu { get; set; } = string.Empty;
        [JsonPropertyName("uyruk")] public string? Uyruk { get; set; }
    }

    public class ServisOgrenciDetay : ServisOgrenci
    {
        [JsonPropertyName("danisman_sicil")] public string? DanismanSicil { get; set; }
        [JsonPropertyName("danisman")] public string? Danisman { get; set; }
    }

    public class ServisDanismanOgrencileri
    {
        [JsonPropertyName("danisman_sicil")] public string DanismanSicil { get; set; } = string.Empty;
        [JsonPropertyName("danisman")] public string? Danisman { get; set; }
        [JsonPropertyName("ogrenci_sayisi")] public int OgrenciSayisi { get; set; }
        [JsonPropertyName("ogrenciler")] public List<ServisOgrenci> Ogrenciler { get; set; } = new();
    }

    public class ServisHesapDogrulama
    {
        [JsonPropertyName("eposta")] public string Eposta { get; set; } = string.Empty;
        [JsonPropertyName("dogrulandi")] public bool Dogrulandi { get; set; }
    }
}
