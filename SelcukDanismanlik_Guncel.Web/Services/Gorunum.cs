using System.Globalization;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // Görünümlerde (cshtml) kullanılan küçük biçimlendirme yardımcıları
    public static class Gorunum
    {
        public static readonly CultureInfo Tr = new("tr-TR");

        public static string Gano(decimal? g) => g?.ToString("0.00", Tr) ?? "—";
        public static string Para(decimal tutar) => tutar.ToString("N0", Tr) + " ₺";
        public static string ParaKurus(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";
        public static string Tarih(DateTime t) => t.ToString("dd.MM.yyyy", Tr);
        public static string TarihSaat(DateTime t) => t.ToString("dd.MM.yyyy HH:mm", Tr);
        public static string Bos(string? s) => string.IsNullOrWhiteSpace(s) ? "—" : s;

        // Okul servisindeki öğrenim durumunun rozet rengi
        public static string DurumRenk(string? durum) => durum switch
        {
            "Aktif" => "yesil",
            "Mezuniyet Aşamasında" => "mavi",
            "Kayıt Dondurmuş" => "turuncu",
            "Pasif" => "kirmizi",
            _ => ""
        };
        public static string Bos(int? s) => s?.ToString() ?? "—";

        public static string DogumTarihi(string iso) =>
            DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.ToString("dd.MM.yyyy", Tr) : iso;

        public static string PuanSinif(int? puan) => puan switch
        {
            null => "dusuk",
            >= 70 => "yuksek",
            >= 45 => "orta",
            _ => "dusuk"
        };

        public static string KategoriRozet(string kategori) => kategori switch
        {
            "Görüşme Notu" => "mavi",
            "Akademik" => "lacivert",
            "Kişisel / Sosyal" => "mor",
            "Burs / Maddi Durum" => "yesil",
            _ => ""
        };
    
        // Ekranlarda kullanılan sade çizgi ikonlar (SVG)
        public static Microsoft.AspNetCore.Html.HtmlString Ikon(string ad)
        {
            var yol = ad switch
            {
                "ev" => "<path d='M3 10.5 12 3l9 7.5'/><path d='M5 9.5V21h14V9.5'/>",
                "kisi" => "<circle cx='12' cy='8' r='4'/><path d='M4 21c0-4 4-6 8-6s8 2 8 6'/>",
                "kisiler" => "<circle cx='9' cy='8' r='4'/><path d='M2 21c0-4 3-6 7-6s7 2 7 6'/><path d='M16 4a4 4 0 0 1 0 8'/><path d='M22 21c0-3-2-5-5-5.5'/>",
                "form" => "<rect x='4' y='3' width='16' height='18' rx='2'/><path d='M8 7h8M8 11h8M8 15h5'/>",
                "burs" => "<circle cx='12' cy='12' r='9'/><path d='M14.8 9A3 3 0 0 0 12 7.5c-1.7 0-3 1-3 2.3 0 3 6 1.6 6 4.6 0 1.3-1.3 2.3-3 2.3a3 3 0 0 1-2.8-1.5M12 6v1.5M12 16.7v1.5'/>",
                "danisman" => "<circle cx='12' cy='7' r='4'/><path d='M5 21c0-4 3-7 7-7s7 3 7 7'/><path d='m9 14 3 3 3-3'/>",
                "bina" => "<rect x='4' y='2' width='16' height='20' rx='2'/><path d='M9 22v-4h6v4M8 6h.01M16 6h.01M8 10h.01M16 10h.01M8 14h.01M16 14h.01'/>",
                "ayar" => "<path d='M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3'/><path d='M1 14h6M9 8h6M17 16h6'/>",
                "kep" => "<path d='M22 10 12 5 2 10l10 5 10-5z'/><path d='M6 12v5c3 2 9 2 12 0v-5'/>",
                "grafik" => "<path d='M3 3v18h18'/><path d='m7 15 4-4 3 3 5-6'/>",
                "kitap" => "<path d='M4 4h6a3 3 0 0 1 3 3v13a2 2 0 0 0-2-2H4z'/><path d='M20 4h-6a3 3 0 0 0-3 3v13a2 2 0 0 1 2-2h7z'/>",
                "not" => "<path d='M4 4h12l4 4v12H4z'/><path d='M16 4v4h4M8 12h8M8 16h5'/>",
                "kalem" => "<path d='M12 20h9'/><path d='M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4z'/>",
                "kilit" => "<rect x='4' y='11' width='16' height='10' rx='2'/><path d='M8 11V7a4 4 0 0 1 8 0v4'/>",
                "excel" => "<path d='M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z'/><path d='M14 3v6h6M9 13l4 5M13 13l-4 5'/>",
                "yazici" => "<path d='M6 9V3h12v6'/><rect x='3' y='9' width='18' height='8' rx='2'/><path d='M6 14h12v7H6z'/>",
                "takvim" => "<rect x='3' y='5' width='18' height='16' rx='2'/><path d='M16 3v4M8 3v4M3 11h18'/>",
                "uyari" => "<path d='M12 3 2 21h20z'/><path d='M12 10v5M12 18h.01'/>",
                "tik" => "<path d='m5 12 5 5L20 7'/>",
                "geri" => "<path d='m15 18-6-6 6-6'/>",
                "arti" => "<path d='M12 5v14M5 12h14'/>",
                "cop" => "<path d='M3 6h18M8 6V4h8v2M6 6l1 15h10l1-15'/>",
                "telefon" => "<path d='M22 16.9v3a2 2 0 0 1-2.2 2 19.8 19.8 0 0 1-8.6-3.1 19.5 19.5 0 0 1-6-6A19.8 19.8 0 0 1 2.1 4.2 2 2 0 0 1 4.1 2h3a2 2 0 0 1 2 1.7c.1.9.4 1.8.7 2.7a2 2 0 0 1-.5 2.1L8 9.8a16 16 0 0 0 6 6l1.3-1.3a2 2 0 0 1 2.1-.4c.9.3 1.8.6 2.7.7a2 2 0 0 1 1.7 2z'/>",
                "posta" => "<rect x='2' y='4' width='20' height='16' rx='2'/><path d='m22 6-10 7L2 6'/>",
                "kalp" => "<path d='M20.8 4.6a5.5 5.5 0 0 0-7.8 0L12 5.7l-1-1.1a5.5 5.5 0 0 0-7.8 7.8l1 1.1L12 21l7.8-7.5 1-1.1a5.5 5.5 0 0 0 0-7.8z'/>",
                "bayrak" => "<path d='M4 22V4'/><path d='M4 4h13l-2 4 2 4H4'/>",
                "filtre" => "<path d='M22 3H2l8 9.5V19l4 2v-8.5z'/>",
                _ => "<circle cx='12' cy='12' r='9'/>"
            };
            return new($"<svg viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'>{yol}</svg>");
        }
    }
}
