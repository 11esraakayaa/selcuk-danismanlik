/* =====================================================================
   SELÇUK ÜNİVERSİTESİ - ÖĞRENCİ DANIŞMANLIK SİSTEMİ VERİTABANI
   SelcukDanismanlikDb_Guncel

   Bu veritabanını YALNIZCA danışmanlık sitesi (SelcukDanismanlik_Guncel.Web)
   kullanır. Okul bilgileri (öğrenci, personel, birim, GANO, danışman) burada
   TUTULMAZ; Selçuk Üniversitesi Test API'sinden okunur:
   https://tf.selcuk.edu.tr/testapi  ·  öğrenci / sicil numaraları oradaki ile aynıdır.
   Eski sürümlerin veritabanlarına (…_2Aralik vb.) dokunmaz.

   İçerik: öğrenci bilgi formu, burslar, danışman notları ve görüşmeler,
   danışman izinleri, öncelikli takip, erişim kayıtları (KVKK), bölüme özel
   burs ayarları. Kullanıcı / şifre tablosu YOKTUR.

   Sağlık alanları (engel, kan grubu, rahatsızlık) uygulama tarafından
   AES-256-GCM ile şifrelenerek yazılır. Bu dosyadaki örnek veriler açık
   metindir; site ilk açılışta bunları otomatik olarak şifreler.

   Tekrar çalıştırılabilir: YALNIZCA bu veritabanının tabloları silinip
   örnek verilerle yeniden kurulur.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF DB_ID(N'SelcukDanismanlikDb_Guncel') IS NULL CREATE DATABASE SelcukDanismanlikDb_Guncel;
GO
USE SelcukDanismanlikDb_Guncel;
GO

DROP TABLE IF EXISTS OgrenciBilgiFormlari;
DROP TABLE IF EXISTS OgrenciBurslari;
DROP TABLE IF EXISTS DanismanNotlari;
DROP TABLE IF EXISTS DanismanIzinleri;
DROP TABLE IF EXISTS OgrenciTakipleri;
DROP TABLE IF EXISTS ErisimKayitlari;
DROP TABLE IF EXISTS BursKriterleri;
DROP TABLE IF EXISTS BursAlanlari;
DROP TABLE IF EXISTS Ayarlar;
DROP TABLE IF EXISTS OfisSaatleri;
DROP TABLE IF EXISTS DanismanOfisleri;
-- Eski sürümlerden kalmış olabilecek tablolar
DROP TABLE IF EXISTS DanismanDegisiklikleri;
DROP TABLE IF EXISTS GorusmeTalepleri;
DROP TABLE IF EXISTS Bildirimler;
GO

-- Öğrencinin doldurduğu bilgi formu (öğrenci no = üniversite otomasyonundaki öğrenci no)
CREATE TABLE OgrenciBilgiFormlari (
    OgrenciNo                       VARCHAR(12)    NOT NULL PRIMARY KEY,
    Telefon                         VARCHAR(16)    NULL,      -- E.164: +905551234567
    IkametIl                        NVARCHAR(30)   NULL,
    IkametAdres                     NVARCHAR(250)  NULL,
    AileIkametIl                    NVARCHAR(30)   NULL,
    AileBireySayisi                 INT            NULL,      -- Kendisi dahil
    AylikAileGeliri                 DECIMAL(12,2)  NULL,      -- Toplam net (TL)
    AileKonutu                      NVARCHAR(30)   NULL,
    AnneBabaDurumu                  NVARCHAR(60)   NULL,
    SehitGaziYakinligi              NVARCHAR(40)   NULL,      -- Yok / Şehit çocuğu / Gazi çocuğu / Diğer şehit / gazi yakını
    AiledeEngelliBirey              BIT            NOT NULL DEFAULT 0,
    KardesSayisi                    INT            NULL,
    UniversitedeOkuyanKardes        INT            NULL,
    OrtaogretimdeOkuyanKardes       INT            NULL,
    AnneMeslek                      NVARCHAR(60)   NULL,
    BabaMeslek                      NVARCHAR(60)   NULL,
    Barinma                         NVARCHAR(40)   NULL,
    CalismaDurumu                   NVARCHAR(50)   NULL,
    -- Özel nitelikli kişisel veri (sağlık): şifreli saklanır, açık rıza gerekir
    SaglikRizasi                    BIT            NOT NULL DEFAULT 0,
    SaglikRizaTarihi                DATETIME2      NULL,
    EngelDurumu                     NVARCHAR(600)  NULL,
    EngelOrani                      INT            NULL,
    EngelAciklama                   NVARCHAR(800)  NULL,
    KanGrubu                        NVARCHAR(600)  NULL,
    KronikHastalik                  NVARCHAR(800)  NULL,
    MilliSporcu                     BIT            NOT NULL DEFAULT 0,
    Afetzede                        BIT            NOT NULL DEFAULT 0,
    BirdenFazlaGayrimenkulVeyaArac  BIT            NOT NULL DEFAULT 0,
    AcilKisiAdSoyad                 NVARCHAR(80)   NULL,
    AcilKisiYakinlik                NVARCHAR(30)   NULL,
    AcilKisiTelefon                 VARCHAR(16)    NULL,      -- E.164
    BeyanOnay                       BIT            NOT NULL DEFAULT 0,
    GuncellemeTarihi                DATETIME2      NULL
);

-- Burslar: miktar zorunlu, kurum adı isteğe bağlı
CREATE TABLE OgrenciBurslari (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    OgrenciNo     VARCHAR(12)   NOT NULL,
    BursTuru      NVARCHAR(40)  NOT NULL,         -- KYK Bursu / KYK Öğrenim Kredisi / Diğer Burs
    KurumAdi      NVARCHAR(100) NULL,
    AylikTutar    DECIMAL(10,2) NOT NULL,
    EklemeTarihi  DATETIME2     NOT NULL DEFAULT SYSDATETIME()
);
CREATE INDEX IX_OgrenciBurslari_OgrenciNo ON OgrenciBurslari(OgrenciNo);

-- Danışman notları ve görüşmeler. Not öğrenciye bağlıdır; yazan danışmanın adıyla saklanır.
-- Danışman değişince notları yalnızca YENİ danışman görür (eski danışman göremez).
CREATE TABLE DanismanNotlari (
    Id                INT IDENTITY(1,1) PRIMARY KEY,
    OgrenciNo         VARCHAR(12)    NOT NULL,
    YazanSicilNo      VARCHAR(10)    NOT NULL,
    YazanAdSoyad      NVARCHAR(120)  NOT NULL,
    Kategori          NVARCHAR(40)   NOT NULL,
    GorusmeTuru       NVARCHAR(20)   NULL,     -- Yüz yüze / Telefon / E-posta / Çevrim içi (NULL: görüşme değil, düz not)
    GorusmeDurumu     NVARCHAR(20)   NULL,     -- Planlandı / Tamamlandı / İptal
    GorusmeTarihi     DATETIME2      NULL,
    Icerik            NVARCHAR(3000) NOT NULL,
    OlusturmaTarihi   DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
    GuncellemeTarihi  DATETIME2      NULL
);
CREATE INDEX IX_DanismanNotlari_OgrenciNo ON DanismanNotlari(OgrenciNo);

-- Danışman izinleri: danışman kendisi, bölüm başkanı herkes için girer (okul servisinden alınmaz)
CREATE TABLE DanismanIzinleri (
    Id                INT IDENTITY(1,1) PRIMARY KEY,
    SicilNo           VARCHAR(10)    NOT NULL,
    BirimKod          VARCHAR(6)     NOT NULL,
    Baslangic         DATE           NOT NULL,
    Bitis             DATE           NOT NULL,
    Tur               NVARCHAR(40)   NOT NULL,
    Aciklama          NVARCHAR(300)  NULL,
    VekilSicilNo      VARCHAR(10)    NULL,
    KaydedenSicilNo   VARCHAR(10)    NOT NULL,
    KaydedenAdSoyad   NVARCHAR(120)  NOT NULL,
    KayitTarihi       DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT CK_DanismanIzinleri_Tarih CHECK (Bitis >= Baslangic)
);
CREATE INDEX IX_DanismanIzinleri_Birim ON DanismanIzinleri(BirimKod, Bitis);

-- Danışmanın öncelikli takibe aldığı öğrenciler
CREATE TABLE OgrenciTakipleri (
    OgrenciNo   VARCHAR(12)    NOT NULL PRIMARY KEY,
    SicilNo     VARCHAR(10)    NOT NULL,
    Neden       NVARCHAR(200)  NOT NULL,
    Tarih       DATETIME2      NOT NULL DEFAULT SYSDATETIME()
);

-- KVKK erişim kaydı: kim, ne zaman, hangi öğrencinin hangi bilgisine erişti
CREATE TABLE ErisimKayitlari (
    Id               BIGINT IDENTITY(1,1) PRIMARY KEY,
    Tarih            DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
    KullaniciKimlik  VARCHAR(12)    NOT NULL,
    KullaniciAdi     NVARCHAR(120)  NOT NULL,
    Rol              VARCHAR(20)    NOT NULL,
    BirimKod         VARCHAR(6)     NULL,
    Islem            NVARCHAR(60)   NOT NULL,
    OgrenciNo        VARCHAR(12)    NULL,
    Ayrinti          NVARCHAR(300)  NULL,
    IpAdresi         VARCHAR(45)    NULL
);
CREATE INDEX IX_ErisimKayitlari_Ogrenci ON ErisimKayitlari(OgrenciNo, Tarih);
CREATE INDEX IX_ErisimKayitlari_Birim ON ErisimKayitlari(BirimKod, Tarih);

-- Burs değerlendirme ayarları: BÖLÜME ÖZEL (yalnızca o bölümün başkanı değiştirir)
CREATE TABLE BursAlanlari (
    BirimKod  VARCHAR(6)   NOT NULL,
    Alan      VARCHAR(30)  NOT NULL,
    Baslik    NVARCHAR(80) NOT NULL,
    Tavan     INT          NOT NULL,
    Aktif     BIT          NOT NULL DEFAULT 1,
    Sira      INT          NOT NULL,
    CONSTRAINT PK_BursAlanlari PRIMARY KEY (BirimKod, Alan)
);

CREATE TABLE BursKriterleri (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    BirimKod  VARCHAR(6)    NOT NULL,
    Alan      VARCHAR(30)   NOT NULL,
    Kod       VARCHAR(20)   NOT NULL,
    Etiket    NVARCHAR(120) NOT NULL,
    Puan      INT           NOT NULL,
    AltTavan  INT           NULL,
    Sira      INT           NOT NULL,
    CONSTRAINT UQ_BursKriterleri UNIQUE (BirimKod, Alan, Kod)
);

CREATE TABLE Ayarlar (
    BirimKod          VARCHAR(6)    NOT NULL,
    Anahtar           VARCHAR(50)   NOT NULL,
    Deger             NVARCHAR(200) NOT NULL,
    GuncellemeTarihi  DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    Guncelleyen       NVARCHAR(120) NULL,
    CONSTRAINT PK_Ayarlar PRIMARY KEY (BirimKod, Anahtar)
);
GO

-- Danışman ofisi ve görüşme (ofis) saatleri: okul servisinde yok, danışman kendisi girer
CREATE TABLE DanismanOfisleri (
    SicilNo           VARCHAR(10)   NOT NULL PRIMARY KEY,
    BirimKod          VARCHAR(6)    NOT NULL,
    Bina              NVARCHAR(80)  NULL,
    Kat               NVARCHAR(20)  NULL,
    OdaNo             NVARCHAR(20)  NULL,
    DahiliTelefon     VARCHAR(10)   NULL,
    Aciklama          NVARCHAR(300) NULL,
    GuncellemeTarihi  DATETIME2     NULL
);

CREATE TABLE OfisSaatleri (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    SicilNo    VARCHAR(10)   NOT NULL,
    Gun        TINYINT       NOT NULL CHECK (Gun BETWEEN 1 AND 7),     -- 1 = Pazartesi
    Baslangic  TIME(0)       NOT NULL,
    Bitis      TIME(0)       NOT NULL,
    Aciklama   NVARCHAR(100) NULL,
    CONSTRAINT CK_OfisSaatleri_Aralik CHECK (Baslangic < Bitis)
);
CREATE INDEX IX_OfisSaatleri_Sicil ON OfisSaatleri (SicilNo, Gun);
GO

-- Örnek öğrenci bilgi formları. Öğrenci numaraları Selçuk Üniversitesi Test API verileriyle aynıdır
-- (https://tf.selcuk.edu.tr/testapi/test-verileri). Bazı öğrenciler formu henüz doldurmamıştır.
INSERT INTO OgrenciBilgiFormlari (OgrenciNo, Telefon, IkametIl, IkametAdres, AileIkametIl, AileBireySayisi, AylikAileGeliri, AileKonutu, AnneBabaDurumu, SehitGaziYakinligi, AiledeEngelliBirey, KardesSayisi, UniversitedeOkuyanKardes, OrtaogretimdeOkuyanKardes, AnneMeslek, BabaMeslek, Barinma, CalismaDurumu, SaglikRizasi, SaglikRizaTarihi, EngelDurumu, EngelOrani, EngelAciklama, KanGrubu, KronikHastalik, MilliSporcu, Afetzede, BirdenFazlaGayrimenkulVeyaArac, AcilKisiAdSoyad, AcilKisiYakinlik, AcilKisiTelefon, BeyanOnay, GuncellemeTarihi) VALUES
(N'202633001', N'+905551234501', N'Konya', N'Bosna Hersek Mah. Kampüs Cad. No:12 Selçuklu', N'Konya', 5, 30000, N'Kira', N'Anne ve baba sağ, birlikte', N'Yok', 0, 2, 0, 2, N'Ev hanımı', N'İşçi', N'KYK / devlet yurdu', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'A Rh+', NULL, 0, 0, 0, N'Sevim Yavuz', N'Anne', N'+905321110001', 1, N'2026-10-05 14:20'),
(N'220234001', N'+905551234502', N'Konya', N'Yazır Mah. 4. Sok. No:7 Selçuklu', N'Konya', 4, 52000, N'Kendi evi', N'Anne ve baba sağ, birlikte', N'Gazi çocuğu', 0, 1, 0, 1, N'Öğretmen', N'Emekli astsubay', N'Ailesinin yanında', N'Kısmi zamanlı (part-time) çalışıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'0 Rh+', NULL, 0, 0, 0, N'Hacer Taş', N'Anne', N'+905321110002', 1, N'2026-10-05 14:20'),
(N'220234002', N'+905551234503', N'Konya', N'Uluslararası Öğrenci Yurdu, Selçuklu', N'Yurt dışı', 5, 45000, N'Kendi evi', N'Anne ve baba sağ, birlikte', N'Yok', 0, 3, 1, 1, N'Öğretmen', N'Mühendis', N'Özel yurt', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'B Rh+', NULL, 0, 0, 0, N'Ahmed Kadhim', N'Baba', N'+9647701234567', 1, N'2026-10-05 14:20'),
(N'220234062', N'+905551234504', N'Konya', N'KYK Kız Yurdu, Selçuklu', N'Aksaray', 6, 26000, N'Kira', N'Anne veya baba vefat etmiş', N'Şehit çocuğu', 0, 3, 1, 2, N'Ev hanımı', NULL, N'KYK / devlet yurdu', N'Kısmi zamanlı (part-time) çalışıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'AB Rh+', NULL, 0, 0, 0, N'Zehra Sarı', N'Anne', N'+905321110004', 1, N'2026-10-05 14:20'),
(N'240234020', N'+905551234505', N'Konya', N'Akademi Mah. 3. Sok. No:8 Selçuklu', N'Ankara', 4, 38000, N'Kira', N'Anne-baba boşanmış / ayrı yaşıyor', N'Yok', 0, 2, 1, 0, N'Memur', N'Serbest meslek', N'Öğrenci evi (kirada)', N'Kısmi zamanlı (part-time) çalışıyor', 1, N'2026-10-05 14:20', N'Resmi engelli (belgeli)', 40, N'Görme (az gören)', N'A Rh-', NULL, 0, 0, 0, N'Gülay Yıldız', N'Anne', N'+905321110005', 1, N'2026-10-05 14:20'),
(N'240234102', N'+905551234506', N'Konya', N'KYK Yurdu, Meram', N'Karaman', 5, 24000, N'Kira', N'Anne ve baba sağ, birlikte', N'Diğer şehit / gazi yakını', 0, 3, 1, 1, N'Ev hanımı', N'Çiftçi', N'KYK / devlet yurdu', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'0 Rh-', N'Astım (sürekli inhaler kullanıyor)', 0, 0, 0, N'Mehmet Dinç', N'Baba', N'+905321110006', 1, N'2026-10-05 14:20'),
(N'210234084', N'+905551234507', N'Konya', N'Uluslararası Öğrenci Yurdu, Selçuklu', N'Yurt dışı', 4, 40000, N'Kendi evi', N'Anne ve baba sağ, birlikte', N'Yok', 0, 1, 0, 1, N'Doktor', N'Mühendis', N'Özel yurt', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'A Rh+', NULL, 0, 0, 0, N'Gulnara Orazova', N'Anne', N'+99365123456', 1, N'2026-10-05 14:20'),
(N'220234102', N'+905551234508', N'Konya', N'Feritpaşa Mah. 11. Sok. No:2 Selçuklu', N'Konya', 3, 95000, N'Kendi evi', N'Anne ve baba sağ, birlikte', N'Yok', 0, 1, 0, 0, N'Avukat', N'İş insanı', N'Ailesinin yanında', N'Çalışmıyor', 0, NULL, NULL, NULL, NULL, NULL, NULL, 0, 0, 1, N'Murat Dinç', N'Baba', N'+905321110008', 1, N'2026-10-05 14:20'),
(N'210234122', N'+905551234509', N'Konya', N'Sancak Mah. 7. Sok. No:3 Selçuklu', N'Hatay', 5, 18000, N'Kira', N'Anne veya baba vefat etmiş', N'Yok', 0, 3, 1, 2, N'Ev hanımı', NULL, N'Öğrenci evi (kirada)', N'Sigortalı tam zamanlı çalışıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'B Rh+', NULL, 0, 1, 0, N'Ayten Uysal', N'Anne', N'+905321110009', 1, N'2026-10-05 14:20'),
(N'230234070', N'+905551234510', N'Konya', N'Ailesinin yanında, Meram', N'Konya', 4, 60000, N'Kendi evi', N'Anne ve baba sağ, birlikte', N'Yok', 0, 1, 1, 0, N'Hemşire', N'Polis', N'Ailesinin yanında', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'AB Rh-', NULL, 1, 0, 0, N'Nuray Öztürk', N'Anne', N'+905321110010', 1, N'2026-10-05 14:20'),
(N'250234111', N'+905551234511', N'Konya', N'KYK Kız Yurdu, Selçuklu', N'Konya', 1, 0, N'Lojman / diğer', N'Devlet korumasında / yetiştirme yurdunda büyüdü', N'Yok', 0, 0, 0, 0, NULL, NULL, N'KYK / devlet yurdu', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Gayri resmi (belgesiz)', NULL, N'Disleksi (rapor yok)', N'0 Rh+', NULL, 0, 0, 0, N'Sevgi Evleri Müdürlüğü', N'Kurum', N'+903323334455', 1, N'2026-10-05 14:20'),
(N'230235070', N'+905551234512', N'Konya', N'Karatay Mah. 2. Sok. No:9 Karatay', N'Ankara', 4, 42000, N'Kira', N'Anne ve baba sağ, birlikte', N'Yok', 1, 2, 1, 0, N'Ev hanımı', N'Emekli', N'Öğrenci evi (kirada)', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'A Rh+', NULL, 0, 0, 0, N'Hasan Polat', N'Baba', N'+905321110012', 1, N'2026-10-05 14:20'),
(N'250235019', N'+905551234513', N'Konya', N'Uluslararası Öğrenci Yurdu, Selçuklu', N'Yurt dışı', 6, 30000, N'Kendi evi', N'Anne ve baba sağ, birlikte', N'Yok', 0, 4, 1, 2, N'Öğretmen', N'Şoför', N'Özel yurt', N'Çalışmıyor', 0, NULL, NULL, NULL, NULL, NULL, NULL, 0, 0, 0, N'Annagul Annayeva', N'Anne', N'+99365765432', 1, N'2026-10-05 14:20'),
(N'220236122', N'+905551234514', N'Konya', N'Yeni Mahalle 5. Sok. No:1 Selçuklu', N'Kayseri', 4, 85000, N'Kendi evi', N'Anne ve baba sağ, birlikte', N'Yok', 0, 1, 0, 1, N'Eczacı', N'Mühendis', N'Özel yurt', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'B Rh-', NULL, 0, 0, 0, N'Ali Koç', N'Baba', N'+905321110014', 1, N'2026-10-05 14:20'),
(N'250236036', N'+905551234515', N'Konya', N'KYK Kız Yurdu, Meram', N'Erzurum', 4, 27000, N'Kira', N'Anne veya baba vefat etmiş', N'Şehit çocuğu', 0, 2, 0, 2, N'Ev hanımı', NULL, N'KYK / devlet yurdu', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'A Rh+', NULL, 0, 0, 0, N'Emine Kartal', N'Anne', N'+905321110015', 1, N'2026-10-05 14:20'),
(N'250237029', N'+905551234516', N'Konya', N'Akademi Mah. 9. Sok. No:2 Selçuklu', N'Antalya', 3, 35000, N'Kira', N'Anne-baba boşanmış / ayrı yaşıyor', N'Yok', 0, 1, 0, 1, N'Kuaför', N'Şoför', N'Öğrenci evi (kirada)', N'Kısmi zamanlı (part-time) çalışıyor', 1, N'2026-10-05 14:20', N'Yok', NULL, NULL, N'0 Rh+', NULL, 0, 0, 0, N'Nur Özer', N'Anne', N'+905321110016', 1, N'2026-10-05 14:20'),
(N'250237139', N'+905551234517', N'Konya', N'KYK Yurdu, Selçuklu', N'Kahramanmaraş', 6, 22000, N'Kira', N'Anne ve baba sağ, birlikte', N'Gazi çocuğu', 1, 4, 1, 2, N'Ev hanımı', N'Emekli asker', N'KYK / devlet yurdu', N'Çalışmıyor', 1, N'2026-10-05 14:20', N'Resmi engelli (belgeli)', 50, N'Ortopedik (sol bacak)', N'B Rh+', NULL, 0, 1, 0, N'Hüseyin Karaca', N'Baba', N'+905321110017', 1, N'2026-10-05 14:20');

INSERT INTO OgrenciBurslari (OgrenciNo, BursTuru, KurumAdi, AylikTutar, EklemeTarihi) VALUES
(N'202633001', N'KYK Öğrenim Kredisi', N'KYK', 3000, '2026-10-01 10:00'),
(N'220234062', N'KYK Bursu', N'KYK', 3000, '2026-10-01 10:00'),
(N'220234062', N'Diğer Burs', NULL, 1500, '2026-10-01 10:00'),
(N'240234020', N'Diğer Burs', N'Türk Eğitim Vakfı', 2000, '2026-10-01 10:00'),
(N'210234122', N'KYK Bursu', N'KYK', 3000, '2026-10-01 10:00'),
(N'250234111', N'KYK Bursu', N'KYK', 3000, '2026-10-01 10:00'),
(N'250234111', N'Diğer Burs', N'Konya Büyükşehir Belediyesi', 1000, '2026-10-01 10:00'),
(N'230235070', N'KYK Öğrenim Kredisi', N'KYK', 3000, '2026-10-01 10:00'),
(N'250236036', N'KYK Bursu', N'KYK', 3000, '2026-10-01 10:00'),
(N'250237139', N'KYK Bursu', N'KYK', 3000, '2026-10-01 10:00'),
(N'240234102', N'KYK Bursu', N'KYK', 3000, '2026-10-01 10:00');

-- Danışman notları. 220234102 numaralı öğrencinin ilk notu önceki danışmanı Dr. Öğr. Üyesi Efe Yalçın'a aittir;
-- şu anki danışmanı Prof. Dr. Yasemin Temiz bu notu yazanın adıyla görür.
INSERT INTO DanismanNotlari (OgrenciNo, YazanSicilNo, YazanAdSoyad, Kategori, GorusmeTuru, GorusmeDurumu, GorusmeTarihi, Icerik, OlusturmaTarihi) VALUES
(N'240234020', N'7121', N'Doç. Dr. Ecrin Karaca', N'Görüşme Notu', N'Yüz yüze', N'Tamamlandı', '2026-10-08 10:30', N'Bitirme projesi konusu görüşüldü. Görüntü işleme üzerine çalışmak istiyor; literatür taraması için kaynak önerildi.', '2026-10-08 10:30'),
(N'240234020', N'7121', N'Doç. Dr. Ecrin Karaca', N'Akademik', N'E-posta', N'Tamamlandı', '2026-10-20 15:10', N'Mezuniyet aşamasında. Son dönem ders yükü ve staj evrakları kontrol edildi.', '2026-10-20 15:10'),
(N'240234020', N'7121', N'Doç. Dr. Ecrin Karaca', N'Akademik', N'Yüz yüze', N'Planlandı', '2026-12-10 14:00', N'Mezuniyet sonrası yüksek lisans planı konuşulacak.', '2026-12-01 09:00'),
(N'202633001', N'7121', N'Doç. Dr. Ecrin Karaca', N'Görüşme Notu', N'Yüz yüze', N'Tamamlandı', '2026-10-02 11:00', N'1. sınıf oryantasyon görüşmesi yapıldı. Kampüs olanakları ve danışmanlık saatleri anlatıldı.', '2026-10-02 11:00'),
(N'220234062', N'7121', N'Doç. Dr. Ecrin Karaca', N'Burs / Maddi Durum', N'Telefon', N'Tamamlandı', '2026-11-12 11:00', N'Kısmi zamanlı çalışıyor; ders saatleriyle çakışmaması için program önerildi. Burs başvurusu için yönlendirildi.', '2026-11-12 11:00'),
(N'240234102', N'7121', N'Doç. Dr. Ecrin Karaca', N'Sağlık', N'Yüz yüze', N'Tamamlandı', '2026-10-22 11:30', N'Astım rahatsızlığı var; sınav dönemlerinde ilaçlarını yanında bulundurması gerektiğini belirtti.', '2026-10-22 11:30'),
(N'220234102', N'10977', N'Dr. Öğr. Üyesi Efe Yalçın', N'Akademik', N'Yüz yüze', N'Tamamlandı', '2025-04-15 14:00', N'GANO düşüşü konuşuldu; ders çalışma planı hazırlandı. (Önceki danışman notu)', '2025-04-15 14:00'),
(N'220234102', N'4549', N'Prof. Dr. Yasemin Temiz', N'Akademik', N'Çevrim içi', N'Tamamlandı', '2026-10-14 13:20', N'Mezuniyet için gereken GANO şartı hatırlatıldı; not yükseltme dersleri belirlendi.', '2026-10-14 13:20'),
(N'210234122', N'8846', N'Dr. Öğr. Üyesi Nur Ünal', N'Akademik', N'Yüz yüze', N'Tamamlandı', '2026-10-02 16:00', N'GANO 2,00 altında. Tekrar alınacak dersler belirlendi; ayda bir görüşme planlandı.', '2026-10-02 16:00'),
(N'210234122', N'8846', N'Dr. Öğr. Üyesi Nur Ünal', N'Akademik', N'Yüz yüze', N'İptal', '2026-11-05 16:00', N'Öğrencinin iş yoğunluğu nedeniyle görüşme ertelendi.', '2026-11-05 16:00'),
(N'240234055', N'10977', N'Dr. Öğr. Üyesi Efe Yalçın', N'Görüşme Notu', N'Telefon', N'Tamamlandı', '2026-09-20 10:00', N'Öğrenci kaydının pasife alınacağını bildirdi; geri dönüş koşulları anlatıldı.', '2026-09-20 10:00'),
(N'230235070', N'7283', N'Doç. Dr. Yasin Gürbüz', N'Akademik', N'Yüz yüze', N'Tamamlandı', '2026-10-10 10:15', N'Mezuniyet aşamasında; staj belgeleri teslim edildi.', '2026-10-10 10:15'),
(N'250236036', N'5178', N'Prof. Dr. Halil Dinç', N'Burs / Maddi Durum', N'Yüz yüze', N'Tamamlandı', '2026-10-18 09:45', N'Şehit çocuğu; burs başvurularında öncelik hakkı hakkında bilgi verildi.', '2026-10-18 09:45');

-- Dr. Öğr. Üyesi Nur Ünal görevlendirmede; öğrencileri için vekil danışman Dr. Öğr. Üyesi Efe Yalçın
INSERT INTO DanismanIzinleri (SicilNo, BirimKod, Baslangic, Bitis, Tur, Aciklama, VekilSicilNo, KaydedenSicilNo, KaydedenAdSoyad, KayitTarihi) VALUES
(N'8846', N'033001', '2026-12-01', '2026-12-20', N'Görevlendirme', N'Yurt dışı konferans görevlendirmesi', N'10977', N'4549', N'Prof. Dr. Yasemin Temiz', '2026-11-25 10:00'),
(N'7121', N'033001', '2027-01-26', '2027-02-06', N'Yıllık izin', NULL, NULL, N'7121', N'Doç. Dr. Ecrin Karaca', '2026-11-28 15:30');

INSERT INTO OgrenciTakipleri (OgrenciNo, SicilNo, Neden, Tarih) VALUES
(N'210234122', N'8846', N'GANO 2,00 altında; ayda bir görüşme', '2026-10-02 16:05'),
(N'240234102', N'7121', N'Kronik rahatsızlık; sınav dönemi takibi', '2026-10-22 11:40');

-- Burs değerlendirme kriterleri (Genel Burs Değerlendirme Formu varsayılanları) — her bölüm için ayrı;
-- yalnızca o bölümün başkanı değiştirir.
INSERT INTO BursAlanlari (BirimKod, Alan, Baslik, Tavan, Aktif, Sira) VALUES
(N'033001', N'Gelir', N'Kişi başına düşen gelir', 40, 1, 1),
(N'033001', N'AileSosyal', N'Aile ve sosyal durum', 20, 1, 2),
(N'033001', N'Barinma', N'Barınma ve ikamet', 15, 1, 3),
(N'033001', N'Kardes', N'Okuyan kardeş sayısı', 10, 1, 4),
(N'033001', N'OgrenciGelir', N'Öğrencinin gelir ve burs durumu', 10, 1, 5),
(N'033001', N'Agno', N'Akademik başarı (AGNO)', 5, 1, 6),
(N'033001', N'Oncelik', N'Öncelikli gruplar (ek puan)', 0, 1, 7),
(N'033001', N'OnEleme', N'Ön eleme kriterleri', 0, 1, 8),
(N'033002', N'Gelir', N'Kişi başına düşen gelir', 40, 1, 1),
(N'033002', N'AileSosyal', N'Aile ve sosyal durum', 20, 1, 2),
(N'033002', N'Barinma', N'Barınma ve ikamet', 15, 1, 3),
(N'033002', N'Kardes', N'Okuyan kardeş sayısı', 10, 1, 4),
(N'033002', N'OgrenciGelir', N'Öğrencinin gelir ve burs durumu', 10, 1, 5),
(N'033002', N'Agno', N'Akademik başarı (AGNO)', 5, 1, 6),
(N'033002', N'Oncelik', N'Öncelikli gruplar (ek puan)', 0, 1, 7),
(N'033002', N'OnEleme', N'Ön eleme kriterleri', 0, 1, 8),
(N'033003', N'Gelir', N'Kişi başına düşen gelir', 40, 1, 1),
(N'033003', N'AileSosyal', N'Aile ve sosyal durum', 20, 1, 2),
(N'033003', N'Barinma', N'Barınma ve ikamet', 15, 1, 3),
(N'033003', N'Kardes', N'Okuyan kardeş sayısı', 10, 1, 4),
(N'033003', N'OgrenciGelir', N'Öğrencinin gelir ve burs durumu', 10, 1, 5),
(N'033003', N'Agno', N'Akademik başarı (AGNO)', 5, 1, 6),
(N'033003', N'Oncelik', N'Öncelikli gruplar (ek puan)', 0, 1, 7),
(N'033003', N'OnEleme', N'Ön eleme kriterleri', 0, 1, 8),
(N'033004', N'Gelir', N'Kişi başına düşen gelir', 40, 1, 1),
(N'033004', N'AileSosyal', N'Aile ve sosyal durum', 20, 1, 2),
(N'033004', N'Barinma', N'Barınma ve ikamet', 15, 1, 3),
(N'033004', N'Kardes', N'Okuyan kardeş sayısı', 10, 1, 4),
(N'033004', N'OgrenciGelir', N'Öğrencinin gelir ve burs durumu', 10, 1, 5),
(N'033004', N'Agno', N'Akademik başarı (AGNO)', 5, 1, 6),
(N'033004', N'Oncelik', N'Öncelikli gruplar (ek puan)', 0, 1, 7),
(N'033004', N'OnEleme', N'Ön eleme kriterleri', 0, 1, 8);

INSERT INTO BursKriterleri (BirimKod, Alan, Kod, Etiket, Puan, AltTavan, Sira) VALUES
(N'033001', N'Gelir', N'G25', N'Asgari ücretin %25''inden az', 40, NULL, 1),
(N'033001', N'Gelir', N'G40', N'Asgari ücretin %25 – %40''ı', 30, NULL, 2),
(N'033001', N'Gelir', N'G60', N'Asgari ücretin %41 – %60''ı', 20, NULL, 3),
(N'033001', N'Gelir', N'G80', N'Asgari ücretin %61 – %80''i', 10, NULL, 4),
(N'033001', N'Gelir', N'G80U', N'Asgari ücretin %80''inden fazla', 0, NULL, 5),
(N'033001', N'AileSosyal', N'IKISI', N'Anne ve baba vefat etmiş / devlet korumasında büyümüş', 20, NULL, 1),
(N'033001', N'AileSosyal', N'BIRI', N'Anne veya baba vefat etmiş', 12, NULL, 2),
(N'033001', N'AileSosyal', N'AYRI', N'Anne-baba boşanmış / ayrı yaşıyor', 8, NULL, 3),
(N'033001', N'AileSosyal', N'ENGELLI', N'Ailede %40+ engelli veya bakıma muhtaç hasta birey var', 8, NULL, 4),
(N'033001', N'AileSosyal', N'BIRLIKTE', N'Anne ve baba sağ, birlikte', 0, NULL, 5),
(N'033001', N'Barinma', N'AILEKIRA', N'Ailesi kirada oturuyor', 6, NULL, 1),
(N'033001', N'Barinma', N'OZEL', N'Öğrenci özel yurtta / öğrenci evinde kalıyor', 9, NULL, 2),
(N'033001', N'Barinma', N'KYK', N'Öğrenci KYK / devlet yurdunda kalıyor', 5, NULL, 3),
(N'033001', N'Barinma', N'AILE', N'Öğrenci ailesinin / akrabasının yanında', 0, NULL, 4),
(N'033001', N'Kardes', N'UNI', N'Üniversitede okuyan her kardeş için', 4, 8, 1),
(N'033001', N'Kardes', N'ORTA', N'İlk / ortaöğretimde okuyan her kardeş için', 2, 6, 2),
(N'033001', N'OgrenciGelir', N'YOK', N'Burs almıyor ve çalışmıyor', 10, NULL, 1),
(N'033001', N'OgrenciGelir', N'KREDI', N'Sadece KYK öğrenim kredisi (geri ödemeli) alıyor', 7, NULL, 2),
(N'033001', N'OgrenciGelir', N'KISMI', N'Kısmi zamanlı (part-time) çalışıyor', 5, NULL, 3),
(N'033001', N'OgrenciGelir', N'BURS', N'KYK bursu veya karşılıksız burs alıyor', 2, NULL, 4),
(N'033001', N'OgrenciGelir', N'TAM', N'Sigortalı tam zamanlı çalışıyor', 0, NULL, 5),
(N'033001', N'Agno', N'A300', N'AGNO 3,00 – 4,00 (veya 1. sınıf yeni kayıt)', 5, NULL, 1),
(N'033001', N'Agno', N'A250', N'AGNO 2,50 – 2,99', 3, NULL, 2),
(N'033001', N'Agno', N'A200', N'AGNO 2,00 – 2,49', 1, NULL, 3),
(N'033001', N'Agno', N'A000', N'AGNO 2,00 altı', 0, NULL, 4),
(N'033001', N'Oncelik', N'EK', N'Öncelikli gruba girenlere eklenecek puan', 20, NULL, 1),
(N'033001', N'OnEleme', N'VARLIK', N'Ailede birden fazla gayrimenkul / ticari veya lüks araç', 1, NULL, 3),
(N'033002', N'Gelir', N'G25', N'Asgari ücretin %25''inden az', 40, NULL, 1),
(N'033002', N'Gelir', N'G40', N'Asgari ücretin %25 – %40''ı', 30, NULL, 2),
(N'033002', N'Gelir', N'G60', N'Asgari ücretin %41 – %60''ı', 20, NULL, 3),
(N'033002', N'Gelir', N'G80', N'Asgari ücretin %61 – %80''i', 10, NULL, 4),
(N'033002', N'Gelir', N'G80U', N'Asgari ücretin %80''inden fazla', 0, NULL, 5),
(N'033002', N'AileSosyal', N'IKISI', N'Anne ve baba vefat etmiş / devlet korumasında büyümüş', 20, NULL, 1),
(N'033002', N'AileSosyal', N'BIRI', N'Anne veya baba vefat etmiş', 12, NULL, 2),
(N'033002', N'AileSosyal', N'AYRI', N'Anne-baba boşanmış / ayrı yaşıyor', 8, NULL, 3),
(N'033002', N'AileSosyal', N'ENGELLI', N'Ailede %40+ engelli veya bakıma muhtaç hasta birey var', 8, NULL, 4),
(N'033002', N'AileSosyal', N'BIRLIKTE', N'Anne ve baba sağ, birlikte', 0, NULL, 5),
(N'033002', N'Barinma', N'AILEKIRA', N'Ailesi kirada oturuyor', 6, NULL, 1),
(N'033002', N'Barinma', N'OZEL', N'Öğrenci özel yurtta / öğrenci evinde kalıyor', 9, NULL, 2),
(N'033002', N'Barinma', N'KYK', N'Öğrenci KYK / devlet yurdunda kalıyor', 5, NULL, 3),
(N'033002', N'Barinma', N'AILE', N'Öğrenci ailesinin / akrabasının yanında', 0, NULL, 4),
(N'033002', N'Kardes', N'UNI', N'Üniversitede okuyan her kardeş için', 4, 8, 1),
(N'033002', N'Kardes', N'ORTA', N'İlk / ortaöğretimde okuyan her kardeş için', 2, 6, 2),
(N'033002', N'OgrenciGelir', N'YOK', N'Burs almıyor ve çalışmıyor', 10, NULL, 1),
(N'033002', N'OgrenciGelir', N'KREDI', N'Sadece KYK öğrenim kredisi (geri ödemeli) alıyor', 7, NULL, 2),
(N'033002', N'OgrenciGelir', N'KISMI', N'Kısmi zamanlı (part-time) çalışıyor', 5, NULL, 3),
(N'033002', N'OgrenciGelir', N'BURS', N'KYK bursu veya karşılıksız burs alıyor', 2, NULL, 4),
(N'033002', N'OgrenciGelir', N'TAM', N'Sigortalı tam zamanlı çalışıyor', 0, NULL, 5),
(N'033002', N'Agno', N'A300', N'AGNO 3,00 – 4,00 (veya 1. sınıf yeni kayıt)', 5, NULL, 1),
(N'033002', N'Agno', N'A250', N'AGNO 2,50 – 2,99', 3, NULL, 2),
(N'033002', N'Agno', N'A200', N'AGNO 2,00 – 2,49', 1, NULL, 3),
(N'033002', N'Agno', N'A000', N'AGNO 2,00 altı', 0, NULL, 4),
(N'033002', N'Oncelik', N'EK', N'Öncelikli gruba girenlere eklenecek puan', 20, NULL, 1),
(N'033002', N'OnEleme', N'VARLIK', N'Ailede birden fazla gayrimenkul / ticari veya lüks araç', 1, NULL, 3),
(N'033003', N'Gelir', N'G25', N'Asgari ücretin %25''inden az', 40, NULL, 1),
(N'033003', N'Gelir', N'G40', N'Asgari ücretin %25 – %40''ı', 30, NULL, 2),
(N'033003', N'Gelir', N'G60', N'Asgari ücretin %41 – %60''ı', 20, NULL, 3),
(N'033003', N'Gelir', N'G80', N'Asgari ücretin %61 – %80''i', 10, NULL, 4),
(N'033003', N'Gelir', N'G80U', N'Asgari ücretin %80''inden fazla', 0, NULL, 5),
(N'033003', N'AileSosyal', N'IKISI', N'Anne ve baba vefat etmiş / devlet korumasında büyümüş', 20, NULL, 1),
(N'033003', N'AileSosyal', N'BIRI', N'Anne veya baba vefat etmiş', 12, NULL, 2),
(N'033003', N'AileSosyal', N'AYRI', N'Anne-baba boşanmış / ayrı yaşıyor', 8, NULL, 3),
(N'033003', N'AileSosyal', N'ENGELLI', N'Ailede %40+ engelli veya bakıma muhtaç hasta birey var', 8, NULL, 4),
(N'033003', N'AileSosyal', N'BIRLIKTE', N'Anne ve baba sağ, birlikte', 0, NULL, 5),
(N'033003', N'Barinma', N'AILEKIRA', N'Ailesi kirada oturuyor', 6, NULL, 1),
(N'033003', N'Barinma', N'OZEL', N'Öğrenci özel yurtta / öğrenci evinde kalıyor', 9, NULL, 2),
(N'033003', N'Barinma', N'KYK', N'Öğrenci KYK / devlet yurdunda kalıyor', 5, NULL, 3),
(N'033003', N'Barinma', N'AILE', N'Öğrenci ailesinin / akrabasının yanında', 0, NULL, 4),
(N'033003', N'Kardes', N'UNI', N'Üniversitede okuyan her kardeş için', 4, 8, 1),
(N'033003', N'Kardes', N'ORTA', N'İlk / ortaöğretimde okuyan her kardeş için', 2, 6, 2),
(N'033003', N'OgrenciGelir', N'YOK', N'Burs almıyor ve çalışmıyor', 10, NULL, 1),
(N'033003', N'OgrenciGelir', N'KREDI', N'Sadece KYK öğrenim kredisi (geri ödemeli) alıyor', 7, NULL, 2),
(N'033003', N'OgrenciGelir', N'KISMI', N'Kısmi zamanlı (part-time) çalışıyor', 5, NULL, 3),
(N'033003', N'OgrenciGelir', N'BURS', N'KYK bursu veya karşılıksız burs alıyor', 2, NULL, 4),
(N'033003', N'OgrenciGelir', N'TAM', N'Sigortalı tam zamanlı çalışıyor', 0, NULL, 5),
(N'033003', N'Agno', N'A300', N'AGNO 3,00 – 4,00 (veya 1. sınıf yeni kayıt)', 5, NULL, 1),
(N'033003', N'Agno', N'A250', N'AGNO 2,50 – 2,99', 3, NULL, 2),
(N'033003', N'Agno', N'A200', N'AGNO 2,00 – 2,49', 1, NULL, 3),
(N'033003', N'Agno', N'A000', N'AGNO 2,00 altı', 0, NULL, 4),
(N'033003', N'Oncelik', N'EK', N'Öncelikli gruba girenlere eklenecek puan', 20, NULL, 1),
(N'033003', N'OnEleme', N'VARLIK', N'Ailede birden fazla gayrimenkul / ticari veya lüks araç', 1, NULL, 3),
(N'033004', N'Gelir', N'G25', N'Asgari ücretin %25''inden az', 40, NULL, 1),
(N'033004', N'Gelir', N'G40', N'Asgari ücretin %25 – %40''ı', 30, NULL, 2),
(N'033004', N'Gelir', N'G60', N'Asgari ücretin %41 – %60''ı', 20, NULL, 3),
(N'033004', N'Gelir', N'G80', N'Asgari ücretin %61 – %80''i', 10, NULL, 4),
(N'033004', N'Gelir', N'G80U', N'Asgari ücretin %80''inden fazla', 0, NULL, 5),
(N'033004', N'AileSosyal', N'IKISI', N'Anne ve baba vefat etmiş / devlet korumasında büyümüş', 20, NULL, 1),
(N'033004', N'AileSosyal', N'BIRI', N'Anne veya baba vefat etmiş', 12, NULL, 2),
(N'033004', N'AileSosyal', N'AYRI', N'Anne-baba boşanmış / ayrı yaşıyor', 8, NULL, 3),
(N'033004', N'AileSosyal', N'ENGELLI', N'Ailede %40+ engelli veya bakıma muhtaç hasta birey var', 8, NULL, 4),
(N'033004', N'AileSosyal', N'BIRLIKTE', N'Anne ve baba sağ, birlikte', 0, NULL, 5),
(N'033004', N'Barinma', N'AILEKIRA', N'Ailesi kirada oturuyor', 6, NULL, 1),
(N'033004', N'Barinma', N'OZEL', N'Öğrenci özel yurtta / öğrenci evinde kalıyor', 9, NULL, 2),
(N'033004', N'Barinma', N'KYK', N'Öğrenci KYK / devlet yurdunda kalıyor', 5, NULL, 3),
(N'033004', N'Barinma', N'AILE', N'Öğrenci ailesinin / akrabasının yanında', 0, NULL, 4),
(N'033004', N'Kardes', N'UNI', N'Üniversitede okuyan her kardeş için', 4, 8, 1),
(N'033004', N'Kardes', N'ORTA', N'İlk / ortaöğretimde okuyan her kardeş için', 2, 6, 2),
(N'033004', N'OgrenciGelir', N'YOK', N'Burs almıyor ve çalışmıyor', 10, NULL, 1),
(N'033004', N'OgrenciGelir', N'KREDI', N'Sadece KYK öğrenim kredisi (geri ödemeli) alıyor', 7, NULL, 2),
(N'033004', N'OgrenciGelir', N'KISMI', N'Kısmi zamanlı (part-time) çalışıyor', 5, NULL, 3),
(N'033004', N'OgrenciGelir', N'BURS', N'KYK bursu veya karşılıksız burs alıyor', 2, NULL, 4),
(N'033004', N'OgrenciGelir', N'TAM', N'Sigortalı tam zamanlı çalışıyor', 0, NULL, 5),
(N'033004', N'Agno', N'A300', N'AGNO 3,00 – 4,00 (veya 1. sınıf yeni kayıt)', 5, NULL, 1),
(N'033004', N'Agno', N'A250', N'AGNO 2,50 – 2,99', 3, NULL, 2),
(N'033004', N'Agno', N'A200', N'AGNO 2,00 – 2,49', 1, NULL, 3),
(N'033004', N'Agno', N'A000', N'AGNO 2,00 altı', 0, NULL, 4),
(N'033004', N'Oncelik', N'EK', N'Öncelikli gruba girenlere eklenecek puan', 20, NULL, 1),
(N'033004', N'OnEleme', N'VARLIK', N'Ailede birden fazla gayrimenkul / ticari veya lüks araç', 1, NULL, 3);

INSERT INTO Ayarlar (BirimKod, Anahtar, Deger, Guncelleyen) VALUES
(N'033001', 'AsgariUcret', N'33030.00', N'Kurulum'),
(N'033001', 'AsgariUcretTuru', N'Brüt', N'Kurulum'),
(N'033001', 'AsgariUcretKaynak', N'Kurulum (2026 brüt asgari ücret)', N'Kurulum'),
(N'033002', 'AsgariUcret', N'33030.00', N'Kurulum'),
(N'033002', 'AsgariUcretTuru', N'Brüt', N'Kurulum'),
(N'033002', 'AsgariUcretKaynak', N'Kurulum (2026 brüt asgari ücret)', N'Kurulum'),
(N'033003', 'AsgariUcret', N'33030.00', N'Kurulum'),
(N'033003', 'AsgariUcretTuru', N'Brüt', N'Kurulum'),
(N'033003', 'AsgariUcretKaynak', N'Kurulum (2026 brüt asgari ücret)', N'Kurulum'),
(N'033004', 'AsgariUcret', N'33030.00', N'Kurulum'),
(N'033004', 'AsgariUcretTuru', N'Brüt', N'Kurulum'),
(N'033004', 'AsgariUcretKaynak', N'Kurulum (2026 brüt asgari ücret)', N'Kurulum');
GO

-- Ofis ve görüşme saatleri (demo; sicil numaraları test API'sindeki ile aynı)
-- 8846 Nur Ünal 1-20 Aralık görevlendirmede: öğrencileri vekil 10977 Efe Yalçın'ın ofisini de görür
INSERT INTO DanismanOfisleri (SicilNo, BirimKod, Bina, Kat, OdaNo, DahiliTelefon, Aciklama, GuncellemeTarihi) VALUES
(N'4549',  N'033001', N'Teknoloji Fakültesi B Blok', N'3', N'B-301', '3301', N'Bölüm başkanlığı sekreterliğinin yanı', '2026-11-25 09:00'),
(N'7121',  N'033001', N'Teknoloji Fakültesi B Blok', N'2', N'B-214', '3314', N'Merdivenden çıkınca sağda', '2026-11-25 09:00'),
(N'8846',  N'033001', N'Teknoloji Fakültesi B Blok', N'2', N'B-208', '3308', NULL, '2026-11-25 09:00'),
(N'10977', N'033001', N'Teknoloji Fakültesi B Blok', N'1', N'B-112', '3312', NULL, '2026-11-25 09:00'),
(N'4179',  N'033002', N'Teknoloji Fakültesi A Blok', N'3', N'A-305', '3205', NULL, '2026-11-25 09:00');

INSERT INTO OfisSaatleri (SicilNo, Gun, Baslangic, Bitis, Aciklama) VALUES
(N'4549',  3, '14:00', '16:00', N'Randevulu'),
(N'7121',  2, '10:00', '12:00', N'Randevusuz'),
(N'7121',  4, '13:30', '15:30', N'Randevusuz'),
(N'7121',  5, '16:00', '17:00', N'Çevrim içi (Teams)'),
(N'8846',  1, '09:30', '11:30', NULL),
(N'8846',  3, '13:00', '14:00', NULL),
(N'10977', 2, '14:00', '16:00', NULL),
(N'10977', 4, '10:00', '11:00', NULL),
(N'4179',  2, '14:00', '16:00', NULL);
GO
