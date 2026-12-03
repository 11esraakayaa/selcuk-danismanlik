using Microsoft.EntityFrameworkCore;
using SelcukDanismanlik_Guncel.Web.Data;
using SelcukDanismanlik_Guncel.Web.Models;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // İşlem reddedildiğinde (ör. geçersiz veri, yetkisiz silme) fırlatılır
    public class IslemHatasi : Exception
    {
        public IslemHatasi(string mesaj) : base(mesaj) { }
    }

    // =====================================================================
    //  DANIŞMANLIK VERİ SERVİSİ
    //  Danışmanlık sisteminin kendi veritabanına erişen tek sınıf.
    //  Yetki kontrolleri controller'larda (Yetki sınıfı) yapılır; burada
    //  ayrıca kayıt sahipliği (öğrenci no / yazan sicil no) doğrulanır.
    // =====================================================================
    public class DanismanlikVeriServisi
    {
        private readonly DanismanlikDbContext _db;

        public DanismanlikVeriServisi(DanismanlikDbContext db)
        {
            _db = db;
        }

        // ===================== OFİS VE GÖRÜŞME SAATLERİ =====================
        public async Task<(DanismanOfisi? Ofis, List<OfisSaati> Saatler)> Ofis(string sicilNo)
        {
            var ofis = await _db.DanismanOfisleri.AsNoTracking().FirstOrDefaultAsync(o => o.SicilNo == sicilNo);
            var saatler = await _db.OfisSaatleri.AsNoTracking().Where(s => s.SicilNo == sicilNo)
                .OrderBy(s => s.Gun).ThenBy(s => s.Baslangic).ToListAsync();
            return (ofis, saatler);
        }

        // Bölüm başkanı listesi için toplu
        public async Task<Dictionary<string, (DanismanOfisi? Ofis, List<OfisSaati> Saatler)>> OfislerToplu(IEnumerable<string> sicilNolar)
        {
            var l = sicilNolar.Distinct().ToList();
            var ofisler = await _db.DanismanOfisleri.AsNoTracking().Where(o => l.Contains(o.SicilNo)).ToListAsync();
            var saatler = await _db.OfisSaatleri.AsNoTracking().Where(s => l.Contains(s.SicilNo)).ToListAsync();
            return l.ToDictionary(s => s, s => (
                ofisler.FirstOrDefault(o => o.SicilNo == s),
                saatler.Where(x => x.SicilNo == s).OrderBy(x => x.Gun).ThenBy(x => x.Baslangic).ToList()));
        }

        public async Task OfisKaydet(string sicilNo, string birimKod, DanismanOfisi gelen)
        {
            var ofis = await _db.DanismanOfisleri.FirstOrDefaultAsync(o => o.SicilNo == sicilNo);
            if (ofis == null)
            {
                ofis = new DanismanOfisi { SicilNo = sicilNo };
                _db.DanismanOfisleri.Add(ofis);
            }
            ofis.BirimKod = birimKod;
            ofis.Bina = gelen.Bina;
            ofis.Kat = gelen.Kat;
            ofis.OdaNo = gelen.OdaNo;
            ofis.DahiliTelefon = gelen.DahiliTelefon;
            ofis.Aciklama = gelen.Aciklama;
            ofis.GuncellemeTarihi = DateTime.Now;
            await _db.SaveChangesAsync();
        }

        public async Task OfisSaatiEkle(OfisSaati saat)
        {
            var mevcut = await _db.OfisSaatleri.AsNoTracking().Where(s => s.SicilNo == saat.SicilNo).ToListAsync();
            var hata = OfisKurallari.Dogrula(saat.Gun, saat.Baslangic, saat.Bitis, mevcut);
            if (hata != null) throw new IslemHatasi(hata);
            _db.OfisSaatleri.Add(saat);
            await _db.SaveChangesAsync();
        }

        public async Task OfisSaatiSil(int id, string sicilNo)
        {
            // Yalnızca kendi saatini silebilir
            var s = await _db.OfisSaatleri.FirstOrDefaultAsync(x => x.Id == id && x.SicilNo == sicilNo)
                    ?? throw new IslemHatasi("Görüşme saati bulunamadı.");
            _db.OfisSaatleri.Remove(s);
            await _db.SaveChangesAsync();
        }

        // ===================== TOPLU SORGU (liste sayfaları) =====================
        public async Task<DanismanlikSorguCevabi> Sorgu(IEnumerable<string> ogrenciNolar)
        {
            var nolar = ogrenciNolar.Distinct().Take(5000).ToList();
            if (nolar.Count == 0) return new();

            var notlar = await _db.DanismanNotlari.Where(n => nolar.Contains(n.OgrenciNo))
                .GroupBy(n => n.OgrenciNo).Select(g => new { g.Key, Sayi = g.Count() }).ToListAsync();

            return new DanismanlikSorguCevabi
            {
                Formlar = await _db.OgrenciBilgiFormlari.Where(f => nolar.Contains(f.OgrenciNo)).AsNoTracking().ToListAsync(),
                Burslar = await _db.OgrenciBurslari.Where(b => nolar.Contains(b.OgrenciNo)).OrderBy(b => b.Id).AsNoTracking().ToListAsync(),
                NotSayilari = notlar.ToDictionary(x => x.Key, x => x.Sayi),
                Takipler = await _db.OgrenciTakipleri.Where(t => nolar.Contains(t.OgrenciNo)).AsNoTracking().ToDictionaryAsync(t => t.OgrenciNo)
            };
        }

        // ===================== BİLGİ FORMU =====================
        public Task<OgrenciBilgiFormu?> FormGetir(string ogrenciNo) =>
            _db.OgrenciBilgiFormlari.AsNoTracking().FirstOrDefaultAsync(f => f.OgrenciNo == ogrenciNo);

        // Öğrenci no her zaman parametreden alınır; gelen nesnedeki değer dikkate alınmaz
        public async Task FormKaydet(string ogrenciNo, OgrenciBilgiFormu gelen)
        {
            var form = await _db.OgrenciBilgiFormlari.FirstOrDefaultAsync(f => f.OgrenciNo == ogrenciNo);
            if (form == null)
            {
                form = new OgrenciBilgiFormu { OgrenciNo = ogrenciNo };
                _db.OgrenciBilgiFormlari.Add(form);
            }

            gelen.OgrenciNo = ogrenciNo;                 // anahtar değiştirilemez
            _db.Entry(form).CurrentValues.SetValues(gelen);
            form.GuncellemeTarihi = DateTime.Now;
            await _db.SaveChangesAsync();
        }

        // ===================== BURSLAR =====================
        public Task<List<OgrenciBurs>> Burslar(string ogrenciNo) =>
            _db.OgrenciBurslari.Where(b => b.OgrenciNo == ogrenciNo).OrderBy(b => b.Id).AsNoTracking().ToListAsync();

        public async Task BursEkle(OgrenciBurs burs)
        {
            if (burs.AylikTutar is <= 0 or > 100000) throw new IslemHatasi("Aylık tutar geçersiz.");
            burs.Id = 0;
            burs.EklemeTarihi = DateTime.Now;
            _db.OgrenciBurslari.Add(burs);
            await _db.SaveChangesAsync();
        }

        public async Task BursGuncelle(int id, string ogrenciNo, decimal tutar, string? kurum)
        {
            var burs = await _db.OgrenciBurslari.FirstOrDefaultAsync(b => b.Id == id && b.OgrenciNo == ogrenciNo)
                       ?? throw new IslemHatasi("Burs kaydı bulunamadı.");
            if (tutar is <= 0 or > 100000) throw new IslemHatasi("Aylık tutar geçersiz.");
            burs.AylikTutar = tutar;
            burs.KurumAdi = kurum;
            await _db.SaveChangesAsync();
        }

        // Öğrenci yalnızca kendi kaydını silebilir
        public async Task BursSil(int id, string ogrenciNo)
        {
            var burs = await _db.OgrenciBurslari.FirstOrDefaultAsync(b => b.Id == id && b.OgrenciNo == ogrenciNo)
                       ?? throw new IslemHatasi("Burs kaydı bulunamadı.");
            _db.OgrenciBurslari.Remove(burs);
            await _db.SaveChangesAsync();
        }

        // ===================== NOTLAR / GÖRÜŞMELER =====================
        public Task<List<DanismanNotu>> Notlar(string ogrenciNo) =>
            _db.DanismanNotlari.Where(n => n.OgrenciNo == ogrenciNo)
                .OrderByDescending(n => n.GorusmeTarihi ?? n.OlusturmaTarihi).AsNoTracking().ToListAsync();

        public Task<List<DanismanNotu>> NotlarToplu(IEnumerable<string> ogrenciNolar)
        {
            var nolar = ogrenciNolar.Distinct().ToList();
            return _db.DanismanNotlari.Where(n => nolar.Contains(n.OgrenciNo))
                .OrderByDescending(n => n.GorusmeTarihi ?? n.OlusturmaTarihi).AsNoTracking().ToListAsync();
        }

        // Danışmanın öğrencileri için planlanmış (gelecek) görüşmeler
        public Task<List<DanismanNotu>> PlanliGorusmeler(IEnumerable<string> ogrenciNolar)
        {
            var nolar = ogrenciNolar.Distinct().ToList();
            return _db.DanismanNotlari
                .Where(n => nolar.Contains(n.OgrenciNo) && n.GorusmeDurumu == Secenekler.GorusmePlanlandi)
                .OrderBy(n => n.GorusmeTarihi).AsNoTracking().ToListAsync();
        }

        public Task<DanismanNotu?> NotGetir(int id) => _db.DanismanNotlari.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id);

        public async Task NotEkle(DanismanNotu not)
        {
            if (string.IsNullOrWhiteSpace(not.Icerik) || not.Icerik.Length > 3000) throw new IslemHatasi("Not içeriği geçersiz.");
            not.Id = 0;
            not.OlusturmaTarihi = DateTime.Now;
            _db.DanismanNotlari.Add(not);
            await _db.SaveChangesAsync();
        }

        // Yalnızca notu yazan danışman (yetki kontrolü controller'da) durumunu değiştirir
        public async Task NotDurumGuncelle(int id, string yazanSicilNo, string durum)
        {
            if (!Secenekler.GorusmeDurumlari.Contains(durum)) throw new IslemHatasi("Geçersiz görüşme durumu.");
            var not = await _db.DanismanNotlari.FirstOrDefaultAsync(n => n.Id == id && n.YazanSicilNo == yazanSicilNo)
                      ?? throw new IslemHatasi("Yalnızca kendi yazdığınız notları güncelleyebilirsiniz.");
            not.GorusmeDurumu = durum;
            not.GuncellemeTarihi = DateTime.Now;
            await _db.SaveChangesAsync();
        }

        public async Task NotSil(int id, string yazanSicilNo)
        {
            var not = await _db.DanismanNotlari.FirstOrDefaultAsync(n => n.Id == id && n.YazanSicilNo == yazanSicilNo)
                      ?? throw new IslemHatasi("Yalnızca kendi yazdığınız notları silebilirsiniz.");
            _db.DanismanNotlari.Remove(not);
            await _db.SaveChangesAsync();
        }

        // ===================== ÖNCELİKLİ TAKİP =====================
        public async Task TakipAyarla(string ogrenciNo, string sicilNo, string? neden)
        {
            var mevcut = await _db.OgrenciTakipleri.FirstOrDefaultAsync(t => t.OgrenciNo == ogrenciNo);
            if (string.IsNullOrWhiteSpace(neden))
            {
                if (mevcut != null) _db.OgrenciTakipleri.Remove(mevcut);
            }
            else if (mevcut == null)
            {
                _db.OgrenciTakipleri.Add(new OgrenciTakip { OgrenciNo = ogrenciNo, SicilNo = sicilNo, Neden = neden.Trim()[..Math.Min(200, neden.Trim().Length)] });
            }
            else
            {
                mevcut.SicilNo = sicilNo;
                mevcut.Neden = neden.Trim()[..Math.Min(200, neden.Trim().Length)];
                mevcut.Tarih = DateTime.Now;
            }
            await _db.SaveChangesAsync();
        }

        // ===================== DANIŞMAN İZİNLERİ =====================
        public Task<List<DanismanIzni>> Izinler(string birimKod, string? sicilNo = null)
        {
            var bugun = DateTime.Today;
            var q = _db.DanismanIzinleri.Where(i => i.BirimKod == birimKod && i.Bitis >= bugun.AddDays(-90));
            if (sicilNo != null) q = q.Where(i => i.SicilNo == sicilNo);
            return q.OrderBy(i => i.Baslangic).AsNoTracking().ToListAsync();
        }

        // Bugün izinde olan danışmanlar (sicil no → izin)
        public async Task<Dictionary<string, DanismanIzni>> AktifIzinler(string birimKod)
        {
            var bugun = DateTime.Today;
            var l = await _db.DanismanIzinleri.Where(i => i.BirimKod == birimKod && i.Baslangic <= bugun && i.Bitis >= bugun)
                .AsNoTracking().ToListAsync();
            return l.GroupBy(i => i.SicilNo).ToDictionary(g => g.Key, g => g.OrderByDescending(i => i.Bitis).First());
        }

        public async Task<DanismanIzni?> AktifIzin(string sicilNo)
        {
            var bugun = DateTime.Today;
            return await _db.DanismanIzinleri.Where(i => i.SicilNo == sicilNo && i.Baslangic <= bugun && i.Bitis >= bugun)
                .OrderByDescending(i => i.Bitis).AsNoTracking().FirstOrDefaultAsync();
        }

        public async Task IzinEkle(DanismanIzni izin)
        {
            if (izin.Bitis < izin.Baslangic) throw new IslemHatasi("Bitiş tarihi başlangıçtan önce olamaz.");
            if ((izin.Bitis - izin.Baslangic).TotalDays > 366) throw new IslemHatasi("İzin süresi bir yılı aşamaz.");
            if (!Secenekler.IzinTurleri.Contains(izin.Tur)) throw new IslemHatasi("Geçersiz izin türü.");
            var cakisan = await _db.DanismanIzinleri.AnyAsync(i => i.SicilNo == izin.SicilNo && i.Baslangic <= izin.Bitis && i.Bitis >= izin.Baslangic);
            if (cakisan) throw new IslemHatasi("Bu tarihlerle çakışan bir izin kaydı zaten var.");
            izin.Id = 0;
            izin.KayitTarihi = DateTime.Now;
            _db.DanismanIzinleri.Add(izin);
            await _db.SaveChangesAsync();
        }

        public Task<DanismanIzni?> IzinGetir(int id) => _db.DanismanIzinleri.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);

        public async Task IzinSil(int id)
        {
            var izin = await _db.DanismanIzinleri.FirstOrDefaultAsync(i => i.Id == id) ?? throw new IslemHatasi("İzin kaydı bulunamadı.");
            _db.DanismanIzinleri.Remove(izin);
            await _db.SaveChangesAsync();
        }

        // ===================== ERİŞİM KAYDI (KVKK) =====================
        public async Task ErisimKaydet(ErisimKaydi kayit)
        {
            kayit.Id = 0;
            kayit.Tarih = DateTime.Now;
            if (kayit.Ayrinti?.Length > 300) kayit.Ayrinti = kayit.Ayrinti[..300];
            _db.ErisimKayitlari.Add(kayit);
            await _db.SaveChangesAsync();
        }

        public Task<List<ErisimKaydi>> ErisimKayitlari(string? birimKod, string? ogrenciNo, int adet = 300)
        {
            var q = _db.ErisimKayitlari.AsQueryable();
            if (birimKod != null) q = q.Where(e => e.BirimKod == birimKod);
            if (ogrenciNo != null) q = q.Where(e => e.OgrenciNo == ogrenciNo);
            return q.OrderByDescending(e => e.Tarih).Take(adet).AsNoTracking().ToListAsync();
        }

        // ===================== AYARLAR (bölüme özel) =====================
        public async Task<(List<Ayar> Ayarlar, List<BursAlani> Alanlar, List<BursKriteri> Kriterler)> Ayarlar(string birimKod) =>
            (await _db.Ayarlar.Where(a => a.BirimKod == birimKod).AsNoTracking().ToListAsync(),
             await _db.BursAlanlari.Where(a => a.BirimKod == birimKod).AsNoTracking().ToListAsync(),
             await _db.BursKriterleri.Where(k => k.BirimKod == birimKod).AsNoTracking().ToListAsync());

        public async Task AyarKaydet(string birimKod, string anahtar, string deger, string guncelleyen)
        {
            var ayar = await _db.Ayarlar.FirstOrDefaultAsync(a => a.BirimKod == birimKod && a.Anahtar == anahtar);
            if (ayar == null)
            {
                ayar = new Ayar { BirimKod = birimKod, Anahtar = anahtar };
                _db.Ayarlar.Add(ayar);
            }
            ayar.Deger = deger;
            ayar.Guncelleyen = guncelleyen;
            ayar.GuncellemeTarihi = DateTime.Now;
            await _db.SaveChangesAsync();
        }

        public async Task KriterleriKaydet(string birimKod, List<BursAlani> gelenAlanlar, List<BursKriteri> gelenKriterler)
        {
            var alanlar = await _db.BursAlanlari.Where(a => a.BirimKod == birimKod).ToListAsync();
            var kriterler = await _db.BursKriterleri.Where(k => k.BirimKod == birimKod).ToListAsync();

            foreach (var g in gelenAlanlar)
            {
                var a = alanlar.FirstOrDefault(x => x.Alan == g.Alan);
                if (a == null)
                {
                    a = new BursAlani { BirimKod = birimKod, Alan = g.Alan };
                    _db.BursAlanlari.Add(a);
                }
                a.Baslik = g.Baslik;
                a.Tavan = Math.Clamp(g.Tavan, 0, 100);
                a.Aktif = g.Aktif;
                a.Sira = g.Sira;
            }

            foreach (var g in gelenKriterler)
            {
                var k = kriterler.FirstOrDefault(x => x.Alan == g.Alan && x.Kod == g.Kod);
                if (k == null)
                {
                    k = new BursKriteri { BirimKod = birimKod, Alan = g.Alan, Kod = g.Kod };
                    _db.BursKriterleri.Add(k);
                }
                k.Etiket = g.Etiket;
                k.Puan = Math.Clamp(g.Puan, 0, 100);
                k.AltTavan = g.AltTavan.HasValue ? Math.Clamp(g.AltTavan.Value, 0, 100) : null;
                k.Sira = g.Sira;
            }

            await _db.SaveChangesAsync();
        }
    }
}
