using SelcukDanismanlik_Guncel.Web.Models;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // =====================================================================
    //  OFİS (GÖRÜŞME) SAATİ KURALLARI — tek yerde, test edilebilir
    //  • Gün 1-7 (Pazartesi-Pazar)
    //  • Saat 08:00-22:00 arası, başlangıç < bitiş, en az 15 dk
    //  • Aynı gün içinde çakışan iki saat olamaz
    //  • Bir danışman en fazla 20 saat aralığı girebilir
    // =====================================================================
    public static class OfisKurallari
    {
        public const int EnFazlaAralik = 20;
        public static readonly TimeSpan EnErken = new(8, 0, 0);
        public static readonly TimeSpan EnGec = new(22, 0, 0);

        public static readonly string[] Gunler = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

        public static string GunAdi(byte gun) => gun is >= 1 and <= 7 ? Gunler[gun - 1] : "?";

        // .NET'te Pazar = 0; bizde Pazartesi = 1 … Pazar = 7
        public static byte GunNo(DateTime t) => (byte)(t.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)t.DayOfWeek);

        public static string? Dogrula(byte gun, TimeSpan bas, TimeSpan bit, IEnumerable<OfisSaati> mevcut)
        {
            if (gun is < 1 or > 7) return "Geçersiz gün.";
            if (bas < EnErken || bit > EnGec) return "Görüşme saatleri 08:00 - 22:00 arasında olmalıdır.";
            if (bit <= bas) return "Bitiş saati başlangıçtan sonra olmalıdır.";
            if (bit - bas < TimeSpan.FromMinutes(15)) return "Görüşme aralığı en az 15 dakika olmalıdır.";
            var liste = mevcut.ToList();
            if (liste.Count >= EnFazlaAralik) return $"En fazla {EnFazlaAralik} görüşme saati girilebilir.";
            if (liste.Any(s => s.Gun == gun && bas < s.Bitis && s.Baslangic < bit))
                return $"{GunAdi(gun)} günü bu saatle çakışan bir görüşme saati zaten var.";
            return null;
        }

        // Şu an görüşme saati içinde mi?
        public static OfisSaati? SuAnki(IEnumerable<OfisSaati> saatler, DateTime simdi)
        {
            var g = GunNo(simdi);
            var t = simdi.TimeOfDay;
            return saatler.FirstOrDefault(s => s.Gun == g && s.Baslangic <= t && t < s.Bitis);
        }

        // Sıradaki görüşme saati (bu hafta içinden, gerekirse haftaya sarar)
        public static (OfisSaati Saat, DateTime Tarih)? Siradaki(IEnumerable<OfisSaati> saatler, DateTime simdi)
        {
            var l = saatler.ToList();
            if (l.Count == 0) return null;
            for (int i = 0; i < 8; i++)
            {
                var gun = simdi.Date.AddDays(i);
                var g = GunNo(gun);
                var aday = l.Where(s => s.Gun == g && (i > 0 || s.Baslangic > simdi.TimeOfDay))
                            .OrderBy(s => s.Baslangic).FirstOrDefault();
                if (aday != null) return (aday, gun + aday.Baslangic);
            }
            return null;
        }

        public static string Saat(TimeSpan t) => t.ToString(@"hh\:mm");
    }
}
