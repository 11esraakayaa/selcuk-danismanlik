using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SelcukDanismanlik_Guncel.Web.Models
{
    // =====================================================================
    //  DANIŞMANLIK VERİLERİ (SelcukDanismanlikDb_Guncel)
    //  Bu tablolar YALNIZCA danışmanlık sitesinin veritabanındadır; okul
    //  servisi bunları görmez. Resmi bilgilerle bağlantı öğrenci no ve
    //  sicil no üzerinden kurulur.
    // =====================================================================

    // ---------- Öğrenci Bilgi Formu (öğrencinin beyanı) ----------
    [Table("OgrenciBilgiFormlari")]
    public class OgrenciBilgiFormu
    {
        [Key, MaxLength(12)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public string OgrenciNo { get; set; } = string.Empty;

        // Bilgilerim: iletişim (telefonlar E.164 biçiminde saklanır: +905551234567)
        [MaxLength(16)] public string? Telefon { get; set; }
        [MaxLength(30)] public string? IkametIl { get; set; }
        [MaxLength(250)] public string? IkametAdres { get; set; }

        // Sağlık: özel nitelikli kişisel veri → açık rıza + şifreli saklama (DanismanlikDbContext)
        public bool SaglikRizasi { get; set; }
        public DateTime? SaglikRizaTarihi { get; set; }
        public string? EngelDurumu { get; set; }
        public int? EngelOrani { get; set; }
        public string? EngelAciklama { get; set; }
        public string? KanGrubu { get; set; }
        public string? KronikHastalik { get; set; }

        // Acil durum
        [MaxLength(80)] public string? AcilKisiAdSoyad { get; set; }
        [MaxLength(30)] public string? AcilKisiYakinlik { get; set; }
        [MaxLength(16)] public string? AcilKisiTelefon { get; set; }

        // Burs Bilgilerim: aile, ekonomik durum, barınma, özel durumlar
        [MaxLength(30)] public string? AileIkametIl { get; set; }
        public int? AileBireySayisi { get; set; }
        [Column(TypeName = "decimal(12,2)")] public decimal? AylikAileGeliri { get; set; }
        [MaxLength(30)] public string? AileKonutu { get; set; }
        [MaxLength(60)] public string? AnneBabaDurumu { get; set; }
        [MaxLength(40)] public string? SehitGaziYakinligi { get; set; }     // Yok / Şehit çocuğu / Gazi çocuğu / Diğer şehit-gazi yakını
        public bool AiledeEngelliBirey { get; set; }
        public int? KardesSayisi { get; set; }
        public int? UniversitedeOkuyanKardes { get; set; }
        public int? OrtaogretimdeOkuyanKardes { get; set; }
        [MaxLength(60)] public string? AnneMeslek { get; set; }
        [MaxLength(60)] public string? BabaMeslek { get; set; }
        [MaxLength(40)] public string? Barinma { get; set; }
        [MaxLength(50)] public string? CalismaDurumu { get; set; }
        public bool MilliSporcu { get; set; }
        public bool Afetzede { get; set; }
        public bool BirdenFazlaGayrimenkulVeyaArac { get; set; }
        public bool BeyanOnay { get; set; }

        public DateTime? GuncellemeTarihi { get; set; }
    }

    // ---------- Burs: miktar zorunlu, kurum adı isteğe bağlı ----------
    [Table("OgrenciBurslari")]
    public class OgrenciBurs
    {
        public int Id { get; set; }
        [MaxLength(12)] public string OgrenciNo { get; set; } = string.Empty;
        [MaxLength(40)] public string BursTuru { get; set; } = string.Empty;
        [MaxLength(100)] public string? KurumAdi { get; set; }
        [Column(TypeName = "decimal(10,2)")] public decimal AylikTutar { get; set; }
        public DateTime EklemeTarihi { get; set; } = DateTime.Now;
    }

    // ---------- Danışman notu / görüşme (yazan danışmanın sicil no ve adıyla) ----------
    [Table("DanismanNotlari")]
    public class DanismanNotu
    {
        public int Id { get; set; }
        [MaxLength(12)] public string OgrenciNo { get; set; } = string.Empty;
        [MaxLength(10)] public string YazanSicilNo { get; set; } = string.Empty;
        [MaxLength(120)] public string YazanAdSoyad { get; set; } = string.Empty;
        [MaxLength(40)] public string Kategori { get; set; } = string.Empty;
        [MaxLength(20)] public string? GorusmeTuru { get; set; }      // Yüz yüze / Telefon / E-posta / Çevrim içi · null: düz not
        [MaxLength(20)] public string? GorusmeDurumu { get; set; }    // Planlandı / Tamamlandı / İptal
        public DateTime? GorusmeTarihi { get; set; }
        [MaxLength(3000)] public string Icerik { get; set; } = string.Empty;
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public DateTime? GuncellemeTarihi { get; set; }
    }

    // ---------- Danışman izni (danışman kendisi, bölüm başkanı herkes için girer) ----------
    [Table("DanismanIzinleri")]
    public class DanismanIzni
    {
        public int Id { get; set; }
        [MaxLength(10)] public string SicilNo { get; set; } = string.Empty;
        [MaxLength(6)] public string BirimKod { get; set; } = string.Empty;
        [Column(TypeName = "date")] public DateTime Baslangic { get; set; }
        [Column(TypeName = "date")] public DateTime Bitis { get; set; }
        [MaxLength(40)] public string Tur { get; set; } = string.Empty;
        [MaxLength(300)] public string? Aciklama { get; set; }
        [MaxLength(10)] public string? VekilSicilNo { get; set; }
        [MaxLength(10)] public string KaydedenSicilNo { get; set; } = string.Empty;
        [MaxLength(120)] public string KaydedenAdSoyad { get; set; } = string.Empty;
        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        public bool Aktif(DateTime gun) => Baslangic.Date <= gun.Date && gun.Date <= Bitis.Date;
        public bool Gelecek(DateTime gun) => Baslangic.Date > gun.Date;
    }

    // ---------- Danışman ofisi ve görüşme (ofis) saatleri ----------
    // Danışman kendisi girer; öğrencisi (ve izindeyken vekilin öğrencileri) görür,
    // bölüm başkanı salt okunur görür.
    [Table("DanismanOfisleri")]
    public class DanismanOfisi
    {
        [Key, MaxLength(10)] public string SicilNo { get; set; } = string.Empty;
        [MaxLength(6)] public string BirimKod { get; set; } = string.Empty;
        [MaxLength(80)] public string? Bina { get; set; }
        [MaxLength(20)] public string? Kat { get; set; }
        [MaxLength(20)] public string? OdaNo { get; set; }
        [MaxLength(10)] public string? DahiliTelefon { get; set; }
        [MaxLength(300)] public string? Aciklama { get; set; }       // yol tarifi / not
        public DateTime? GuncellemeTarihi { get; set; }

        public string Konum => string.Join(" · ", new[] { Bina, Kat != null ? Kat + ". kat" : null, OdaNo != null ? "Oda " + OdaNo : null }
                                                  .Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    [Table("OfisSaatleri")]
    public class OfisSaati
    {
        public int Id { get; set; }
        [MaxLength(10)] public string SicilNo { get; set; } = string.Empty;
        public byte Gun { get; set; }                                  // 1 = Pazartesi … 7 = Pazar
        [Column(TypeName = "time(0)")] public TimeSpan Baslangic { get; set; }
        [Column(TypeName = "time(0)")] public TimeSpan Bitis { get; set; }
        [MaxLength(100)] public string? Aciklama { get; set; }        // ör. "Randevusuz", "Çevrim içi (Teams)"
    }

    // ---------- Öncelikli takip ----------
    [Table("OgrenciTakipleri")]
    public class OgrenciTakip
    {
        [Key, MaxLength(12)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public string OgrenciNo { get; set; } = string.Empty;
        [MaxLength(10)] public string SicilNo { get; set; } = string.Empty;
        [MaxLength(200)] public string Neden { get; set; } = string.Empty;
        public DateTime Tarih { get; set; } = DateTime.Now;
    }

    // ---------- KVKK erişim kaydı ----------
    [Table("ErisimKayitlari")]
    public class ErisimKaydi
    {
        public long Id { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Now;
        [MaxLength(12)] public string KullaniciKimlik { get; set; } = string.Empty;
        [MaxLength(120)] public string KullaniciAdi { get; set; } = string.Empty;
        [MaxLength(20)] public string Rol { get; set; } = string.Empty;
        [MaxLength(6)] public string? BirimKod { get; set; }
        [MaxLength(60)] public string Islem { get; set; } = string.Empty;
        [MaxLength(12)] public string? OgrenciNo { get; set; }
        [MaxLength(300)] public string? Ayrinti { get; set; }
        [MaxLength(45)] public string? IpAdresi { get; set; }
    }

    // ---------- Burs ayarları (bölüme özel) ----------
    [Table("BursAlanlari")]
    public class BursAlani
    {
        [MaxLength(6)] public string BirimKod { get; set; } = string.Empty;
        [MaxLength(30)] public string Alan { get; set; } = string.Empty;
        [MaxLength(80)] public string Baslik { get; set; } = string.Empty;
        public int Tavan { get; set; }
        public bool Aktif { get; set; } = true;
        public int Sira { get; set; }
    }

    [Table("BursKriterleri")]
    public class BursKriteri
    {
        public int Id { get; set; }
        [MaxLength(6)] public string BirimKod { get; set; } = string.Empty;
        [MaxLength(30)] public string Alan { get; set; } = string.Empty;
        [MaxLength(20)] public string Kod { get; set; } = string.Empty;
        [MaxLength(120)] public string Etiket { get; set; } = string.Empty;
        public int Puan { get; set; }
        public int? AltTavan { get; set; }
        public int Sira { get; set; }
    }

    [Table("Ayarlar")]
    public class Ayar
    {
        [MaxLength(6)] public string BirimKod { get; set; } = string.Empty;
        [MaxLength(50)] public string Anahtar { get; set; } = string.Empty;
        [MaxLength(200)] public string Deger { get; set; } = string.Empty;
        public DateTime GuncellemeTarihi { get; set; } = DateTime.Now;
        [MaxLength(120)] public string? Guncelleyen { get; set; }
    }

    // ---------- Toplu sorgu sonucu (liste sayfaları) ----------
    public class DanismanlikSorguCevabi
    {
        public List<OgrenciBilgiFormu> Formlar { get; set; } = new();
        public List<OgrenciBurs> Burslar { get; set; } = new();
        public Dictionary<string, int> NotSayilari { get; set; } = new();
        public Dictionary<string, OgrenciTakip> Takipler { get; set; } = new();
    }
}
