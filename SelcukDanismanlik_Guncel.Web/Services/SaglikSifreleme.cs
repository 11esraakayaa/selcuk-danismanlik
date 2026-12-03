using System.Security.Cryptography;
using System.Text;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // =====================================================================
    //  SAĞLIK VERİSİ ŞİFRELEME (KVKK md. 6 - özel nitelikli kişisel veri)
    //  AES-256-GCM: her kayıt için rastgele 12 baytlık nonce + 16 baytlık etiket.
    //  Veritabanındaki biçim: "enc:v1:{base64(nonce|etiket|şifreli)}"
    //  Anahtar ortam değişkeninden gelir: Sifreleme__SaglikAnahtari (32 bayt, base64).
    //  Önek taşımayan (eski / açık metin) değerler olduğu gibi okunur; site
    //  açılışta bunları şifreleyip yeniden yazar.
    // =====================================================================
    public sealed class SaglikSifreleme
    {
        public const string Onek = "enc:v1:";
        private readonly byte[] _anahtar;

        public SaglikSifreleme(byte[] anahtar)
        {
            if (anahtar.Length != 32) throw new ArgumentException("Sağlık verisi anahtarı 32 bayt (AES-256) olmalıdır.");
            _anahtar = anahtar;
        }

        public static SaglikSifreleme Base64Anahtardan(string? base64)
        {
            if (string.IsNullOrWhiteSpace(base64))
                throw new InvalidOperationException("Sifreleme:SaglikAnahtari tanımlı değil (32 baytlık base64). Ortam değişkeni: Sifreleme__SaglikAnahtari");
            return new SaglikSifreleme(Convert.FromBase64String(base64));
        }

        public static bool SifreliMi(string? deger) => deger != null && deger.StartsWith(Onek, StringComparison.Ordinal);

        public string? Sifrele(string? acik)
        {
            if (acik == null || SifreliMi(acik)) return acik;
            var veri = Encoding.UTF8.GetBytes(acik);
            var nonce = RandomNumberGenerator.GetBytes(12);
            var etiket = new byte[16];
            var sifreli = new byte[veri.Length];
            using (var aes = new AesGcm(_anahtar, 16))
                aes.Encrypt(nonce, veri, sifreli, etiket);

            var paket = new byte[12 + 16 + sifreli.Length];
            Buffer.BlockCopy(nonce, 0, paket, 0, 12);
            Buffer.BlockCopy(etiket, 0, paket, 12, 16);
            Buffer.BlockCopy(sifreli, 0, paket, 28, sifreli.Length);
            return Onek + Convert.ToBase64String(paket);
        }

        public string? Coz(string? kayitli)
        {
            if (!SifreliMi(kayitli)) return kayitli;
            var paket = Convert.FromBase64String(kayitli![Onek.Length..]);
            var nonce = paket.AsSpan(0, 12);
            var etiket = paket.AsSpan(12, 16);
            var sifreli = paket.AsSpan(28);
            var acik = new byte[sifreli.Length];
            using (var aes = new AesGcm(_anahtar, 16))
                aes.Decrypt(nonce, sifreli, etiket, acik);
            return Encoding.UTF8.GetString(acik);
        }
    }
}
