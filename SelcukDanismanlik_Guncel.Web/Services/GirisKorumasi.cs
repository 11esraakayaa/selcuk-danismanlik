using Microsoft.Extensions.Caching.Memory;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // =====================================================================
    //  GİRİŞ KORUMASI (kaba kuvvet saldırılarına karşı, KİŞİ BAZLI)
    //  • Sayaç "e-posta + IP" çifti için tutulur: saldırgan başka bir
    //    bilgisayardan deneyerek gerçek kullanıcının hesabını KİLİTLEYEMEZ.
    //  • 5 hatalı denemeden sonra bekleme süresi artarak uzar:
    //    1 dk → 2 dk → 4 dk → 8 dk → en çok 15 dk.
    //  • Aynı IP'den 15 dakikada 50 hatalı deneme (farklı e-postalarla
    //    tarama) → o IP 15 dk bekletilir.
    //  • Okulun tamamına uygulanan ortak bir sınır YOKTUR: dönem başı
    //    yoğunluğunda doğru şifreyle giren kimse reddedilmez.
    // =====================================================================
    public class GirisKorumasi
    {
        public const int UcretsizDeneme = 5;
        public const int IpSiniri = 50;
        public static readonly TimeSpan EnUzunBekleme = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan SayacSuresi = TimeSpan.FromMinutes(15);

        private readonly IMemoryCache _onbellek;
        private readonly Func<DateTimeOffset> _saat;

        public GirisKorumasi(IMemoryCache onbellek) : this(onbellek, () => DateTimeOffset.UtcNow) { }

        internal GirisKorumasi(IMemoryCache onbellek, Func<DateTimeOffset> saat)
        {
            _onbellek = onbellek;
            _saat = saat;
        }

        private sealed class Sayac
        {
            public int Hatali;
            public DateTimeOffset? KilitBitis;
        }

        private static string KisiAnahtari(string eposta, string ip) => $"giris:{eposta.Trim().ToLowerInvariant()}|{ip}";
        private static string IpAnahtari(string ip) => "giris-ip:" + ip;

        // Kalan bekleme süresi (yoksa null)
        public TimeSpan? KalanBekleme(string eposta, string ip)
        {
            var simdi = _saat();
            TimeSpan? enUzun = null;
            foreach (var anahtar in new[] { KisiAnahtari(eposta, ip), IpAnahtari(ip) })
            {
                if (_onbellek.TryGetValue(anahtar, out Sayac? s) && s!.KilitBitis > simdi)
                {
                    var kalan = s.KilitBitis.Value - simdi;
                    if (enUzun == null || kalan > enUzun) enUzun = kalan;
                }
            }
            return enUzun;
        }

        public void HataliDeneme(string eposta, string ip)
        {
            var simdi = _saat();

            var kisi = Al(KisiAnahtari(eposta, ip));
            kisi.Hatali++;
            if (kisi.Hatali >= UcretsizDeneme)
            {
                // 5. hatada 1 dk, sonra her hatada iki katı (en çok 15 dk)
                var us = Math.Min(kisi.Hatali - UcretsizDeneme, 4);
                var dakika = Math.Min(Math.Pow(2, us), EnUzunBekleme.TotalMinutes);
                kisi.KilitBitis = simdi + TimeSpan.FromMinutes(dakika);
            }
            Koy(KisiAnahtari(eposta, ip), kisi);

            var ipSayac = Al(IpAnahtari(ip));
            ipSayac.Hatali++;
            if (ipSayac.Hatali >= IpSiniri) ipSayac.KilitBitis = simdi + EnUzunBekleme;
            Koy(IpAnahtari(ip), ipSayac);
        }

        public void BasariliGiris(string eposta, string ip) => _onbellek.Remove(KisiAnahtari(eposta, ip));

        public static string BeklemeMesaji(TimeSpan kalan)
        {
            var dk = (int)Math.Ceiling(kalan.TotalMinutes);
            return dk <= 1
                ? "Çok fazla hatalı deneme yapıldı. Lütfen 1 dakika sonra tekrar deneyiniz."
                : $"Çok fazla hatalı deneme yapıldı. Lütfen {dk} dakika sonra tekrar deneyiniz.";
        }

        private Sayac Al(string anahtar) => _onbellek.TryGetValue(anahtar, out Sayac? s) ? s! : new Sayac();

        private void Koy(string anahtar, Sayac s) =>
            _onbellek.Set(anahtar, s, new MemoryCacheEntryOptions { AbsoluteExpiration = _saat() + SayacSuresi + EnUzunBekleme });
    }
}
