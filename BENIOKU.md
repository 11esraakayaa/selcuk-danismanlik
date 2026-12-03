# SelcukDanismanlik_Guncel · Selçuk Üniversitesi Öğrenci - Danışmanlık Otomasyonu

Bu bir OBİS değildir: ders seçme/bırakma, ders programı, sınav notu, duyuru **yoktur**.
Okul bilgileri hocamızın verdiği **Selçuk Üniversitesi Test API**'sinden okunur:

- Belgeler (Swagger): https://tf.selcuk.edu.tr/testapi/docs
- Test verileri: https://tf.selcuk.edu.tr/testapi/test-verileri

Bu sürümde kendi yazdığımız taklit okul servisi (`SelcukBilgiIslem_2Aralik.Api`) ve okul veritabanı (`SelcukBilgiIslemDb_2Aralik`) **kullanılmaz**.

## Mimari

```
┌──────────────────────────────────────────┐  HTTPS + JSON   ┌──────────────────────────────────────────┐
│ 1. SUNUCU · Selçuk Üniversitesi Test API │ ◄────────────── │ 2. SUNUCU · SelcukDanismanlik_Guncel.Web │
│ tf.selcuk.edu.tr/testapi  (salt okuma)   │                 │ Danışmanlık sitesi (MVC) · localhost:5201│
│  • GET  /birimler                        │                 │                                          │
│  • GET  /birim/{birimkod}/personel       │                 │ DB: SelcukDanismanlikDb_Guncel           │
│  • GET  /danisman/{sicil}/ogrenciler     │                 │  • Bilgi formu (sağlık alanları ŞİFRELİ) │
│  • GET  /ogrenci/{ogrenci_no}            │                 │  • Burslar · notlar / görüşmeler         │
│  • POST /hesap/dogrula → true / false    │                 │  • İzinler · öncelikli takip             │
│                                          │                 │  • Erişim kayıtları · burs ayarları      │
└──────────────────────────────────────────┘                 └──────────────────────────────────────────┘
```

- **Okul bilgileri** (öğrenci no, ad soyad, fakülte, bölüm, sınıf, GANO, mezun olabilir, öğrenim durumu, uyruk, danışman; personelin sicil no, unvan, ad soyad; birimler) test API'sinden gelir ve **değiştirilemez**.
- **Danışmanlık verileri** (öğrencinin girdiği bilgi formu, şehit / gazi yakınlığı, burslar, danışman notları, izinler, takip, ayarlar) sitenin kendi veritabanında tutulur. Öğrenci ve sicil numaraları test API'sindekiyle aynıdır.
- Sitede **kullanıcı / şifre tablosu yoktur.** Giriş: e-posta + şifre `POST /hesap/dogrula`'ya gider, servis `dogrulandi: true / false` döner. Kapalı hesaplar giremez.
- Servisin göndermediği bilgiler (AKTS, cinsiyet, doğum, Erasmus, disiplin, telefon) sistemde **gösterilmez**. Servisin vermediği ama bizim için gerekli olanlar (asgari ücret, danışman ofisi ve görüşme saatleri, öğrenci fotoğrafı) sitenin kendi veritabanında / klasöründe tutulur.

### Servisin vermediği iki bilgi (appsettings.json → `OkulServisi`)

| Ayar | Neden | Değer |
|---|---|---|
| `PersonelEpostalari` | Servis personel e-postasından sicil numarasını vermez. Eşleşme test verilerindeki "Bağlı kayıt" sütunundan alınmıştır. Listede olmayan e-postalar için "ad baş harfi + soyad" kuralı denenir (yalnızca tek kişiye uyuyorsa). | `ekaraca@selcuk.edu.tr → 7121` … |
| `BolumBaskanlari` | Servis idari görev (bölüm başkanı) bilgisi vermez. | 033001 → 4549 · 033002 → 4179 · 033003 → 5178 · 033004 → 4296 |

Öğrencide sorun yoktur: e-postanın baş kısmı öğrenci numarasıdır (`240234020@ogr.selcuk.edu.tr` → `240234020`).

## Roller (tek giriş ekranı)

| Rol | Nasıl belirlenir | Ne yapar |
|---|---|---|
| **Öğrenci** | `@ogr.selcuk.edu.tr` e-postası | Kendi bilgileri, burs formu (şehit / gazi yakınlığı dahil), danışman bilgisi |
| **Danışman** | Diğer personel | Yalnızca **şu an** danışmanı olduğu öğrenciler: not / görüşme, öncelikli takip, izin girişi |
| **Bölüm Başkanı** | `OkulServisi:BolumBaskanlari` ayarı | Yalnızca **kendi bölümü**: öğrenciler, danışmanlar, izinler, erişim kayıtları, burs ayarları |

Bölüm başkanı tek tuşla danışman görünümüne geçer. Sistem Teknoloji Fakültesi'nin dört bölümüne hizmet verir (`Kapsam:BirimKodlari` = 033001-033004); dekanlık personeli giriş yapamaz.

## Visual Studio ile Çalıştırma

1. `SelcukDanismanlik_Guncel.sln` dosyasını açın. Tek proje vardır: **SelcukDanismanlik_Guncel.Web** (başlangıç projesi).
2. **F5**. Geliştirme ortamında `Veritabani:OtomatikKur` açıktır: `SelcukDanismanlikDb_Guncel` yoksa ilk açılışta kurulur, varsa dokunulmaz. Eski projelerin veritabanlarına (`…_2Aralik`) **dokunulmaz**.
   İsterseniz SSMS'te `SQL/DanismanlikVeritabani.sql` dosyasını kendiniz de çalıştırabilirsiniz.
3. Tarayıcı `http://localhost:5201` adresini açar. Bilgisayarın internete bağlı olması gerekir (okul bilgileri test API'sinden gelir).

> SQL Server adı `localhost\SQLEXPRESS` değilse `SelcukDanismanlik_Guncel.Web/appsettings.json` → `ConnectionStrings:DanismanlikDb` satırını değiştirin.
> Test API adresi değişirse `appsettings.json` → `OkulServisi:BaseUrl`.

Giriş ekranındaki logo ve kampüs fotoğrafı `wwwroot/images/selcuklogo1.png` ve `wwwroot/images/selcukuzaktan.jpg` dosyalarıdır.

## Docker ile Çalıştırma

```bash
cp .env.example .env        # SQL_SA_SIFRE ve SAGLIK_ANAHTARI değerlerini doldurun
docker compose up -d --build
```

Site: http://localhost:5201 · SQL Server: `localhost,14333` · Sağlık kontrolü: `/saglik`.

Yüklenen öğrenci fotoğrafları `web-fotograflar` Docker biriminde kalıcıdır.

**Var olan veritabanı:** Silmenize gerek yok. Site her açılışta eksik olanları tamamlar (şehit / gazi sütunu, ofis tabloları, asgari ücret türü); verilere dokunmaz. Ofis/saat demo kayıtlarını görmek isterseniz veritabanını silip yeniden kurun (`docker compose down -v` → `docker compose up -d --build`, Visual Studio'da SSMS'ten `SelcukDanismanlikDb_Guncel`'i silip F5).

## Deneme Hesapları (Selçuk Üniversitesi Test API)

| Rol | E-posta | Şifre |
|---|---|---|
| Öğrenci (Erkan Yavuz, 1. sınıf) | `202633001@ogr.selcuk.edu.tr` | `Ogrenci2026!` |
| Öğrenci (Nur Yıldız, mezuniyet aşamasında) | `240234020@ogr.selcuk.edu.tr` | `Deniz26-` |
| Danışman (Doç. Dr. Ecrin Karaca, 7121, 8 öğrenci) | `ekaraca@selcuk.edu.tr` | `Danisman2026!` |
| Danışman (Dr. Öğr. Üyesi Nur Ünal, 8846, 1-20 Aralık görevlendirmede) | `nunal@selcuk.edu.tr` | `Menekse19.` |
| Bölüm Başkanı – Bilgisayar Müh. (Prof. Dr. Yasemin Temiz, 4549) | `ytemiz@selcuk.edu.tr` | `Deniz42#` |
| Bölüm Başkanı – Elektrik-Elektronik Müh. (Prof. Dr. Emine Arslan, 4179) | `earslan@selcuk.edu.tr` | `Akasya20#` |
| Kapalı hesap (giremez) | `ycoskun@selcuk.edu.tr` | `Kestane77!` |

Tüm hesaplar: https://tf.selcuk.edu.tr/testapi/test-verileri

## Özellikler

**Öğrenci:** Ana sayfa (öğrenci no, GANO, öğrenim durumu, mezuniyet durumu, danışman) · Bilgilerim (iletişim, sağlık, acil durum; kimlik ve akademik bilgiler salt okunur) · Burs Bilgilerim (Genel Burs Değerlendirme Formu + burslar) · Danışman Bilgileri · bilgi formu çıktısı.

**Şehit / gazi yakınlığı:** Öğrenci Burs Bilgilerim formunda seçer (Yok / Şehit çocuğu / Gazi çocuğu / Diğer şehit / gazi yakını). Profilde, çıktıda ve Excel'de görünür; özel durumlara girer; burs puanında **öncelikli grup ek puanı** verir; hazır filtrede ve gelişmiş koşullarda filtrelenir.

**Öğrenci fotoğrafı (yükle / kamerayla çek):** Test API'si fotoğraf vermez. Öğrenci "Fotoğrafım" sayfasından JPG/PNG yükler veya tarayıcıda kamerayla çeker. Fotoğraf tarayıcıda 600 px kare JPEG'e küçültülür (konum gibi EXIF bilgileri silinir); sunucu **dosya imzasını** (JPEG/PNG) ve 2 MB sınırını ayrıca kontrol eder. Dosya **wwwroot dışında** (`Foto:YuklemeKlasoru`, varsayılan `App_Data/fotograflar`) saklanır, yalnızca `/Foto/Ogrenci/{no}` adresinden **yetki kontrolüyle** (öğrencinin kendisi, şu anki danışmanı, bölüm başkanı) verilir. Yükleme / silme erişim kaydına yazılır. Kamera yalnızca `localhost` veya `https` üzerinde açılır (tarayıcı kuralı).

**Ofis ve görüşme saatleri:** Test API'si vermez; danışman "Ofis ve Görüşme Saatleri" sayfasından bina/kat/oda, dahili telefon ve haftalık saatlerini girer (08:00–22:00, aynı gün çakışma kontrolü, en fazla 20 aralık). Öğrenci "Danışman Bilgileri"nde ofisi, saatleri ve **"şu an görüşme saatinde / sıradaki saat"** bilgisini görür; danışman izindeyse **vekilin ofisi ve saatleri** de gösterilir (ör. Nur Ünal → vekil Efe Yalçın). Bölüm başkanı "Danışmanlar" listesinde salt okunur görür.

**Danışman notları:** Not ya da görüşme kaydı (tür, tarih, durum). Notları yalnızca öğrencinin şu anki danışmanı görür; danışman değişirse notlar yazanın adıyla yeni danışmana geçer (ör. 220234102 numaralı öğrencide önceki danışman Efe Yalçın'ın notu). Bölüm başkanı yalnızca not sayısını görür.

**Filtreler:** Sınıf, GANO, mezuniyet, öğrenim durumu (Aktif / Mezuniyet Aşamasında / Pasif / Kayıt Dondurmuş), uyruk (yabancı uyruklular), il, anne-baba, şehit / gazi, engel, gelir, barınma, çalışma, burs, burs puanı, özel durum, takip, danışman + gelişmiş **alan · koşul · değer** (ör. *GANO > 3,5 ve uyruk = T.C.*). Excel aynı filtreyle aktarılır.

**KVKK:** Sağlık bilgileri yalnızca açık rıza ile kaydedilir ve AES-256-GCM ile şifreli saklanır. Öğrenci verisine her erişim kaydedilir; kayıtları yalnızca bölüm başkanı görür.

## Burs Değerlendirmesi (100 puan, bölüme özel ayar)

| | Kriter | Tavan |
|---|---|---|
| A | Kişi başı gelir ÷ asgari ücret (**brüt** veya net, bölüm seçer; varsayılan brüt) | 40 |
| B | Aile ve sosyal durum | 20 |
| C | Barınma | 15 |
| D | Okuyan kardeş | 10 |
| E | Öğrencinin gelir/burs durumu | 10 |
| F | AGNO (1. sınıfta GANO yok sayılır) | 5 |
| + | Öncelikli gruplar (devlet koruması, %40+ engelli, milli sporcu, **şehit / gazi yakını**, afetzede) | +20 |
| × | Ön eleme: birden fazla gayrimenkul/araç | sıralama dışı |

Asgari ücret test API'sinde olmadığı için bölüm başkanı tarafından **elle** girilir (Ayarlar); **Brüt / Net** türünü de seçer (varsayılan **brüt**, 2026: 33.030,00 ₺). Eski kurulumdaki net tutar "Net" olarak okunmaya devam eder.

## Güvenlik

- Şifre sitede hiç tutulmaz ve adres çubuğuna yazılmaz; yalnızca test API'sine gönderilir.
- Giriş koruması kişi bazlı (e-posta + IP): 5 hatadan sonra artan bekleme (1 → 15 dk).
- Hata mesajı e-postanın mı şifrenin mi yanlış olduğunu söylemez.
- Oturum 5 dakikada bir test API'sine yeniden sorulur (öğrenci pasifleşti mi, personel bölümde mi).
- Çerez HttpOnly + SameSite=Strict; tüm formlarda AntiForgery; CSP ve güvenlik başlıkları.

## Testler

```bash
dotnet test SelcukDanismanlik_Guncel.Tests
```

105 birim testi: test API cevaplarının okunması, ad-soyad ayrımı, e-posta adı, giriş koruması, yetki kuralları, sağlık şifrelemesi, veri standartları, koşul filtresi, burs puanı, şehit / gazi önceliği, brüt / net asgari ücret, ofis saati kuralları (çakışma, sıradaki saat), fotoğraf dosya imzası.
