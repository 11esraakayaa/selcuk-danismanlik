using SelcukDanismanlik_Guncel.Web.Models;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // Veritabanındaki (bölüm başkanlığınca değiştirilebilir) puanlarla burs puanını hesaplar
    public class BursPuanHesaplayici
    {
        private readonly AyarlarSayfa _ayarlar;
        private readonly BursHesapBaglami _baglam;

        public BursPuanHesaplayici(AyarlarSayfa ayarlar)
        {
            _ayarlar = ayarlar;
            _baglam = new BursHesapBaglami
            {
                AsgariUcret = ayarlar.AsgariUcret,
                Puanlar = ayarlar.Alanlar
                    .SelectMany(a => a.Kalemler.Select(k => (a.Alan, k)))
                    .ToDictionary(x => x.k.Kod, x => (x.k.Puan, x.k.AltTavan))
            };
        }

        public decimal AsgariUcret => _ayarlar.AsgariUcret;
        public string AsgariUcretTuru => _ayarlar.AsgariUcretTuru;

        // Bilgi formu doldurulmamış öğrenci puanlanmaz (null)
        public BursPuanSonucu? Hesapla(OgrenciKart kart)
        {
            if (kart.Form == null) return null;

            var sonuc = new BursPuanSonucu();
            foreach (var alan in _ayarlar.Alanlar.Where(a => a.Aktif))
            {
                var tanim = BursAlanTanimlari.Bul(alan.Alan);
                if (tanim == null) continue;

                switch (alan.Tur)
                {
                    case "Puan":
                        var (puan, deger) = tanim.Hesapla(kart, _baglam);
                        puan = Math.Clamp(puan, 0, alan.Tavan);       // alan tavanı aşılamaz
                        sonuc.Kalemler.Add(new BursPuanKalemi
                        {
                            Harf = alan.Harf, Baslik = alan.Baslik, Deger = deger, Puan = puan, Tavan = alan.Tavan
                        });
                        sonuc.HamPuan += puan;
                        sonuc.ToplamTavan += alan.Tavan;
                        break;

                    case "Ek":
                        sonuc.OncelikNedenleri = tanim.Tetikleyenler(kart);
                        if (sonuc.OncelikNedenleri.Count > 0) sonuc.EkPuan = _baglam.P("EK");
                        break;

                    case "Eleme":
                        sonuc.ElemeNedenleri = tanim.Tetikleyenler(kart)
                            .Where(kod => _baglam.P(kod) > 0)        // bölüm başkanlığı kapatmadıysa
                            .Select(kod => tanim.Kalemler.First(k => k.Kod == kod).Etiket)
                            .ToList();
                        break;
                }
            }

            // 100 üzerinden puan: kriterler kapatılsa/değiştirilse de ölçek sabit kalır
            sonuc.Puan = sonuc.ToplamTavan > 0 ? (int)Math.Round(sonuc.HamPuan * 100.0 / sonuc.ToplamTavan) : 0;
            return sonuc;
        }
    }

    // =====================================================================
    //  AYARLAR: asgari ücret + burs kriter puanları / çarpanlar / tavanlar
    //  BÖLÜME ÖZEL: her bölüm başkanı yalnızca kendi bölümünün (birim kodu)
    //  ayarlarını görür ve değiştirir. Öğrencinin puanı kendi bölümünün
    //  ayarlarıyla hesaplanır. Ayar yoksa formdaki varsayılanlar kullanılır.
    // =====================================================================
    public class BursPuanServisi
    {
        // Asgari ücret tutarı + türü (Brüt / Net) bölüme özel saklanır.
        // Hoca kararı: varsayılan BRÜT. Eski kurulumlardaki "AsgariUcretNet" anahtarı okunmaya devam eder (Net kabul edilir).
        public const string AnahtarAsgariUcret = "AsgariUcret";
        public const string AnahtarEskiAsgariUcretNet = "AsgariUcretNet";
        public const string AnahtarAsgariUcretTuru = "AsgariUcretTuru";
        public const string AnahtarAsgariUcretKaynak = "AsgariUcretKaynak";
        public const string TurBrut = "Brüt";
        public const string TurNet = "Net";
        public const string VarsayilanTur = TurBrut;
        public const decimal VarsayilanBrutAsgariUcret = 33030.00m;   // 2026 brüt
        public const decimal VarsayilanNetAsgariUcret = 28075.50m;    // 2026 net
        public const decimal VarsayilanAsgariUcret = VarsayilanBrutAsgariUcret;

        public static bool TurGecerli(string? tur) => tur == TurBrut || tur == TurNet;
        public static decimal VarsayilanTutar(string tur) => tur == TurNet ? VarsayilanNetAsgariUcret : VarsayilanBrutAsgariUcret;

        private readonly DanismanlikVeriServisi _veri;
        private readonly Dictionary<string, BursPuanHesaplayici> _istekIci = new();   // istek boyunca önbellek

        public BursPuanServisi(DanismanlikVeriServisi veri)
        {
            _veri = veri;
        }

        public async Task<BursPuanHesaplayici> HesaplayiciGetir(string birimKod)
        {
            if (_istekIci.TryGetValue(birimKod, out var h)) return h;
            h = new BursPuanHesaplayici(await AyarlariGetir(birimKod));
            _istekIci[birimKod] = h;
            return h;
        }

        public async Task<AyarlarSayfa> AyarlariGetir(string birimKod)
        {
            var (ayarlar, alanlar, kriterler) = await _veri.Ayarlar(birimKod);
            var asgari = ayarlar.FirstOrDefault(a => a.Anahtar == AnahtarAsgariUcret);
            var turKaydi = ayarlar.FirstOrDefault(a => a.Anahtar == AnahtarAsgariUcretTuru)?.Deger;
            if (asgari == null)
            {
                // Eski kurulum: yalnızca net tutar kayıtlı
                asgari = ayarlar.FirstOrDefault(a => a.Anahtar == AnahtarEskiAsgariUcretNet);
                if (asgari != null) turKaydi ??= TurNet;
            }
            var tur = TurGecerli(turKaydi) ? turKaydi! : VarsayilanTur;

            var sayfa = new AyarlarSayfa
            {
                BirimKod = birimKod,
                AsgariUcretTuru = tur,
                AsgariUcret = asgari != null && decimal.TryParse(asgari.Deger, System.Globalization.NumberStyles.Number,
                                  System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : VarsayilanTutar(tur),
                AsgariUcretKaynak = ayarlar.FirstOrDefault(a => a.Anahtar == AnahtarAsgariUcretKaynak)?.Deger ?? "Varsayılan",
                AsgariUcretTarih = asgari?.GuncellemeTarihi,
                AsgariUcretGuncelleyen = asgari?.Guncelleyen
            };

            foreach (var t in BursAlanTanimlari.Hepsi)
            {
                var kayit = alanlar.FirstOrDefault(a => a.Alan == t.Alan);
                sayfa.Alanlar.Add(new BursKriterAlanSatiri
                {
                    Alan = t.Alan,
                    Harf = t.Harf,
                    Baslik = t.Baslik,
                    Aciklama = t.Aciklama,
                    Tur = t.Tur,
                    Aktif = kayit?.Aktif ?? true,
                    Tavan = kayit?.Tavan ?? t.VarsayilanTavan,
                    Kalemler = t.Kalemler.Select(k =>
                    {
                        var db = kriterler.FirstOrDefault(x => x.Alan == t.Alan && x.Kod == k.Kod);
                        return new BursKriterKalemSatiri
                        {
                            Kod = k.Kod,
                            Etiket = k.Etiket,
                            Puan = db?.Puan ?? k.VarsayilanPuan,
                            AltTavan = db != null ? db.AltTavan : k.VarsayilanAltTavan,
                            Carpan = k.Carpan
                        };
                    }).ToList()
                });
            }
            return sayfa;
        }

        public async Task AsgariUcretKaydet(string birimKod, decimal tutar, string tur, string kaynak, string guncelleyen)
        {
            if (!TurGecerli(tur)) throw new ArgumentException("Asgari ücret türü Brüt veya Net olmalı.", nameof(tur));
            await _veri.AyarKaydet(birimKod, AnahtarAsgariUcret, tutar.ToString(System.Globalization.CultureInfo.InvariantCulture), guncelleyen);
            await _veri.AyarKaydet(birimKod, AnahtarAsgariUcretTuru, tur, guncelleyen);
            await _veri.AyarKaydet(birimKod, AnahtarAsgariUcretKaynak, kaynak, guncelleyen);
            _istekIci.Remove(birimKod);
        }

        public async Task KriterleriKaydet(string birimKod, List<BursKriterAlanSatiri> gelenler)
        {
            var alanlar = new List<BursAlani>();
            var kriterler = new List<BursKriteri>();

            for (int sira = 0; sira < BursAlanTanimlari.Hepsi.Count; sira++)
            {
                var t = BursAlanTanimlari.Hepsi[sira];
                var gelen = gelenler.FirstOrDefault(a => a.Alan == t.Alan);
                if (gelen == null) continue;

                alanlar.Add(new BursAlani { Alan = t.Alan, Baslik = t.Baslik, Aktif = gelen.Aktif, Tavan = Math.Clamp(gelen.Tavan, 0, 100), Sira = sira + 1 });

                for (int i = 0; i < t.Kalemler.Count; i++)
                {
                    var k = t.Kalemler[i];
                    var g = gelen.Kalemler.FirstOrDefault(x => x.Kod == k.Kod);
                    kriterler.Add(new BursKriteri
                    {
                        Alan = t.Alan,
                        Kod = k.Kod,
                        Etiket = k.Etiket,
                        Puan = Math.Clamp(g?.Puan ?? k.VarsayilanPuan, 0, 100),
                        AltTavan = k.VarsayilanAltTavan.HasValue ? Math.Clamp(g?.AltTavan ?? k.VarsayilanAltTavan.Value, 0, 100) : null,
                        Sira = i + 1
                    });
                }
            }

            await _veri.KriterleriKaydet(birimKod, alanlar, kriterler);
            _istekIci.Remove(birimKod);
        }

        public Task VarsayilanaDon(string birimKod) =>
            KriterleriKaydet(birimKod, BursAlanTanimlari.Hepsi.Select(t => new BursKriterAlanSatiri
            {
                Alan = t.Alan,
                Aktif = true,
                Tavan = t.VarsayilanTavan,
                Kalemler = t.Kalemler.Select(k => new BursKriterKalemSatiri { Kod = k.Kod, Puan = k.VarsayilanPuan, AltTavan = k.VarsayilanAltTavan }).ToList()
            }).ToList());
    }
}
