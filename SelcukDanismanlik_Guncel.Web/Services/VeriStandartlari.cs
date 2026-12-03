using System.Text.RegularExpressions;
using SelcukDanismanlik_Guncel.Web.Models;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // =====================================================================
    //  VERİ STANDARTLARI
    //  • Telefon: E.164 (+905551234567). Türkiye cep (5xx) ve sabit hat
    //    (2xx-4xx) numaraları ile + ile başlayan yabancı numaralar kabul edilir.
    //  • Öğrenci no: 9 hane · Sicil no: 1-10 hane (okul servisi kuralı) · Birim kodu: 6 hane
    //  • İl: 81 il listesinden (plaka kodu ile birlikte) veya "Yurt dışı"
    // =====================================================================
    public static class VeriStandartlari
    {
        private static readonly Regex OgrenciNoDeseni = new(@"^\d{9}$", RegexOptions.Compiled);
        private static readonly Regex SicilNoDeseni = new(@"^\d{1,10}$", RegexOptions.Compiled);
        private static readonly Regex BirimKodDeseni = new(@"^\d{6}$", RegexOptions.Compiled);

        public static bool OgrenciNoGecerli(string? no) => no != null && OgrenciNoDeseni.IsMatch(no);
        public static bool SicilNoGecerli(string? no) => no != null && SicilNoDeseni.IsMatch(no);
        public static bool BirimKodGecerli(string? kod) => kod != null && BirimKodDeseni.IsMatch(kod);

        // Girilen telefonu E.164'e çevirir; geçersizse null döner
        public static string? TelefonE164(string? girilen)
        {
            if (string.IsNullOrWhiteSpace(girilen)) return null;
            var s = girilen.Trim();
            var arti = s.StartsWith('+') || s.StartsWith("00");
            var rakam = new string(s.Where(char.IsDigit).ToArray());
            if (s.StartsWith("00")) rakam = rakam[2..];

            // Yalnızca rakam, boşluk, tire, nokta, parantez ve baştaki + kabul edilir
            if (s.Any(c => !char.IsDigit(c) && c is not (' ' or '-' or '.' or '(' or ')' or '+'))) return null;
            if (s.LastIndexOf('+') > 0) return null;

            if (arti)
            {
                if (rakam.StartsWith("90")) return TurkiyeNumarasi(rakam[2..]);
                // Yabancı numara: ülke kodu 1-3 hane, toplam 8-15 rakam (E.164 üst sınırı)
                return rakam.Length is >= 8 and <= 15 && rakam[0] != '0' ? "+" + rakam : null;
            }

            if (rakam.StartsWith("90") && rakam.Length == 12) return TurkiyeNumarasi(rakam[2..]);
            if (rakam.StartsWith('0')) rakam = rakam[1..];
            return TurkiyeNumarasi(rakam);
        }

        // 10 haneli ulusal numara: 5xx (cep) veya 2xx/3xx/4xx (sabit hat)
        private static string? TurkiyeNumarasi(string ulusal) =>
            ulusal.Length == 10 && ulusal[0] is '2' or '3' or '4' or '5' ? "+90" + ulusal : null;

        // Ekranda okunaklı gösterim: +90 555 123 45 67
        public static string? TelefonGoster(string? e164)
        {
            if (string.IsNullOrWhiteSpace(e164)) return null;
            if (e164.StartsWith("+90") && e164.Length == 13)
            {
                var u = e164[3..];
                return $"+90 {u[..3]} {u[3..6]} {u[6..8]} {u[8..]}";
            }
            return e164;
        }

        // İl adı → plaka kodu (01-81); "Yurt dışı" ve bilinmeyenler için null
        public static string? IlKodu(string? il)
        {
            if (string.IsNullOrWhiteSpace(il)) return null;
            var i = Array.IndexOf(Secenekler.Iller, il.Trim());
            return i >= 0 && i < 81 ? Plakalar[i] : null;
        }

        // Secenekler.Iller alfabetik sıradadır; plaka kodları aynı sırayla
        private static readonly string[] Plakalar =
        {
            "01", "02", "03", "04", "68", "05", "06", "07", "75", "08",
            "09", "10", "74", "72", "69", "11", "12", "13", "14", "15",
            "16", "17", "18", "19", "20", "21", "81", "22", "23", "24",
            "25", "26", "27", "28", "29", "30", "31", "76", "32", "34",
            "35", "46", "78", "70", "36", "37", "38", "71", "39", "40",
            "79", "41", "42", "43", "44", "45", "47", "33", "48", "49",
            "50", "51", "52", "80", "53", "54", "55", "56", "57", "58",
            "63", "73", "59", "60", "61", "62", "64", "65", "77", "66",
            "67"
        };
    }
}
