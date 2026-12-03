using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Web.Data
{
    // Danışmanlık sisteminin KENDİ veritabanı (SelcukDanismanlikDb_Guncel).
    // Okul servisi bu veritabanına erişmez.
    public class DanismanlikDbContext : DbContext
    {
        private readonly SaglikSifreleme _sifreleme;

        public DanismanlikDbContext(DbContextOptions<DanismanlikDbContext> options, SaglikSifreleme sifreleme) : base(options)
        {
            _sifreleme = sifreleme;
        }

        public DbSet<OgrenciBilgiFormu> OgrenciBilgiFormlari { get; set; } = null!;
        public DbSet<OgrenciBurs> OgrenciBurslari { get; set; } = null!;
        public DbSet<DanismanNotu> DanismanNotlari { get; set; } = null!;
        public DbSet<DanismanIzni> DanismanIzinleri { get; set; } = null!;
        public DbSet<OgrenciTakip> OgrenciTakipleri { get; set; } = null!;
        public DbSet<ErisimKaydi> ErisimKayitlari { get; set; } = null!;
        public DbSet<BursAlani> BursAlanlari { get; set; } = null!;
        public DbSet<BursKriteri> BursKriterleri { get; set; } = null!;
        public DbSet<Ayar> Ayarlar { get; set; } = null!;
        public DbSet<DanismanOfisi> DanismanOfisleri { get; set; } = null!;
        public DbSet<OfisSaati> OfisSaatleri { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.Entity<BursAlani>().HasKey(a => new { a.BirimKod, a.Alan });
            mb.Entity<Ayar>().HasKey(a => new { a.BirimKod, a.Anahtar });

            // Sağlık alanları veritabanına AES-256-GCM ile şifreli yazılır, okunurken çözülür
            var sifreli = new ValueConverter<string?, string?>(
                v => _sifreleme.Sifrele(v),
                v => _sifreleme.Coz(v));

            var form = mb.Entity<OgrenciBilgiFormu>();
            form.Property(f => f.EngelDurumu).HasConversion(sifreli).HasMaxLength(600);
            form.Property(f => f.EngelAciklama).HasConversion(sifreli).HasMaxLength(800);
            form.Property(f => f.KanGrubu).HasConversion(sifreli).HasMaxLength(600);
            form.Property(f => f.KronikHastalik).HasConversion(sifreli).HasMaxLength(800);
        }

        // Daha önce kurulmuş veritabanında sonradan eklenen sütun yoksa ekler (mevcut verilere dokunmaz)
        // (şehit / gazi sütunu, ofis tabloları, asgari ücret türü). Her açılışta güvenle çalışır.
        public async Task<int> EksikSutunlariEkle()
        {
            var n = await Database.ExecuteSqlRawAsync(
                "IF COL_LENGTH('dbo.OgrenciBilgiFormlari', 'SehitGaziYakinligi') IS NULL " +
                "ALTER TABLE dbo.OgrenciBilgiFormlari ADD SehitGaziYakinligi NVARCHAR(40) NULL;");

            n += await Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID('dbo.DanismanOfisleri', 'U') IS NULL
CREATE TABLE dbo.DanismanOfisleri (
    SicilNo VARCHAR(10) NOT NULL PRIMARY KEY, BirimKod VARCHAR(6) NOT NULL,
    Bina NVARCHAR(80) NULL, Kat NVARCHAR(20) NULL, OdaNo NVARCHAR(20) NULL,
    DahiliTelefon VARCHAR(10) NULL, Aciklama NVARCHAR(300) NULL, GuncellemeTarihi DATETIME2 NULL);");

            n += await Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID('dbo.OfisSaatleri', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OfisSaatleri (
        Id INT IDENTITY(1,1) PRIMARY KEY, SicilNo VARCHAR(10) NOT NULL,
        Gun TINYINT NOT NULL CHECK (Gun BETWEEN 1 AND 7),
        Baslangic TIME(0) NOT NULL, Bitis TIME(0) NOT NULL, Aciklama NVARCHAR(100) NULL,
        CONSTRAINT CK_OfisSaatleri_Aralik CHECK (Baslangic < Bitis));
    CREATE INDEX IX_OfisSaatleri_Sicil ON dbo.OfisSaatleri (SicilNo, Gun);
END");

            // Eski kurulumda yalnızca net tutar vardı: türü açıkça 'Net' işaretle (tutar değişmez)
            n += await Database.ExecuteSqlRawAsync(@"
INSERT INTO dbo.Ayarlar (BirimKod, Anahtar, Deger, Guncelleyen)
SELECT a.BirimKod, 'AsgariUcretTuru', N'Net', N'Güncelleme' FROM dbo.Ayarlar a
WHERE a.Anahtar = 'AsgariUcretNet'
  AND NOT EXISTS (SELECT 1 FROM dbo.Ayarlar b WHERE b.BirimKod = a.BirimKod AND b.Anahtar IN ('AsgariUcret', 'AsgariUcretTuru'));");
            return n;
        }

        // Kurulum dosyasındaki açık metin sağlık verilerini şifreler (bir kez, açılışta)
        public async Task<int> AcikSaglikVerileriniSifrele()
        {
            var sayi = 0;
            var formlar = await OgrenciBilgiFormlari
                .FromSqlRaw("SELECT * FROM OgrenciBilgiFormlari WHERE " +
                            "(EngelDurumu IS NOT NULL AND EngelDurumu NOT LIKE 'enc:v1:%') OR " +
                            "(EngelAciklama IS NOT NULL AND EngelAciklama NOT LIKE 'enc:v1:%') OR " +
                            "(KanGrubu IS NOT NULL AND KanGrubu NOT LIKE 'enc:v1:%') OR " +
                            "(KronikHastalik IS NOT NULL AND KronikHastalik NOT LIKE 'enc:v1:%')")
                .ToListAsync();

            foreach (var f in formlar)
            {
                var e = Entry(f);
                e.Property(x => x.EngelDurumu).IsModified = true;
                e.Property(x => x.EngelAciklama).IsModified = true;
                e.Property(x => x.KanGrubu).IsModified = true;
                e.Property(x => x.KronikHastalik).IsModified = true;
                sayi++;
            }
            await SaveChangesAsync();
            return sayi;
        }
    }
}
