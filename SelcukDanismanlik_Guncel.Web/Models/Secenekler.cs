namespace SelcukDanismanlik_Guncel.Web.Models
{
    // Formlarda ve filtrelerde kullanılan sabit seçenek listeleri
    public static class Secenekler
    {
        public static readonly string[] Iller =
        {
            "Adana", "Adıyaman", "Afyonkarahisar", "Ağrı", "Aksaray", "Amasya", "Ankara", "Antalya", "Ardahan", "Artvin",
            "Aydın", "Balıkesir", "Bartın", "Batman", "Bayburt", "Bilecik", "Bingöl", "Bitlis", "Bolu", "Burdur",
            "Bursa", "Çanakkale", "Çankırı", "Çorum", "Denizli", "Diyarbakır", "Düzce", "Edirne", "Elazığ", "Erzincan",
            "Erzurum", "Eskişehir", "Gaziantep", "Giresun", "Gümüşhane", "Hakkari", "Hatay", "Iğdır", "Isparta", "İstanbul",
            "İzmir", "Kahramanmaraş", "Karabük", "Karaman", "Kars", "Kastamonu", "Kayseri", "Kırıkkale", "Kırklareli", "Kırşehir",
            "Kilis", "Kocaeli", "Konya", "Kütahya", "Malatya", "Manisa", "Mardin", "Mersin", "Muğla", "Muş",
            "Nevşehir", "Niğde", "Ordu", "Osmaniye", "Rize", "Sakarya", "Samsun", "Siirt", "Sinop", "Sivas",
            "Şanlıurfa", "Şırnak", "Tekirdağ", "Tokat", "Trabzon", "Tunceli", "Uşak", "Van", "Yalova", "Yozgat",
            "Zonguldak", "Yurt dışı"
        };

        // ---- Aile ----
        public const string AbBirlikte = "Anne ve baba sağ, birlikte";
        public const string AbAyri = "Anne-baba boşanmış / ayrı yaşıyor";
        public const string AbBiriVefat = "Anne veya baba vefat etmiş";
        public const string AbIkisiVefat = "Anne ve baba vefat etmiş";
        public const string AbDevletKorumasi = "Devlet korumasında / yetiştirme yurdunda büyüdü";
        public static readonly string[] AnneBabaDurumu = { AbBirlikte, AbAyri, AbBiriVefat, AbIkisiVefat, AbDevletKorumasi };

        public static readonly string[] AileKonutu = { "Kendi evi", "Kira", "Lojman / diğer" };

        // ---- Okul servisindeki öğrenim durumları ----
        public static readonly string[] OgrenimDurumlari = { "Aktif", "Mezuniyet Aşamasında", "Pasif", "Kayıt Dondurmuş" };

        // ---- Şehit / gazi yakınlığı ----
        public const string SgYok = "Yok";
        public const string SgSehitCocugu = "Şehit çocuğu";
        public const string SgGaziCocugu = "Gazi çocuğu";
        public const string SgDiger = "Diğer şehit / gazi yakını";
        public static readonly string[] SehitGazi = { SgYok, SgSehitCocugu, SgGaziCocugu, SgDiger };

        // ---- Öğrenci ----
        public const string BarAile = "Ailesinin yanında";
        public const string BarKyk = "KYK / devlet yurdu";
        public const string BarOzelYurt = "Özel yurt";
        public const string BarOgrenciEvi = "Öğrenci evi (kirada)";
        public const string BarAkraba = "Akraba yanında";
        public static readonly string[] Barinma = { BarAile, BarKyk, BarOzelYurt, BarOgrenciEvi, BarAkraba };

        public const string CalYok = "Çalışmıyor";
        public const string CalKismi = "Kısmi zamanlı (part-time) çalışıyor";
        public const string CalTam = "Sigortalı tam zamanlı çalışıyor";
        public static readonly string[] Calisma = { CalYok, CalKismi, CalTam };

        // ---- Sağlık ----
        public static readonly string[] Engel = { "Yok", "Resmi engelli (belgeli)", "Gayri resmi (belgesiz)" };
        public static readonly string[] KanGrubu = { "0 Rh+", "0 Rh-", "A Rh+", "A Rh-", "B Rh+", "B Rh-", "AB Rh+", "AB Rh-" };

        // ---- Notlar ----
        public static readonly string[] NotKategorileri =
            { "Görüşme Notu", "Akademik", "Kişisel / Sosyal", "Sağlık", "Burs / Maddi Durum", "Diğer" };

        // ---- Görüşmeler ----
        public static readonly string[] GorusmeTurleri = { "Yüz yüze", "Telefon", "E-posta", "Çevrim içi" };
        public const string GorusmePlanlandi = "Planlandı";
        public const string GorusmeTamamlandi = "Tamamlandı";
        public const string GorusmeIptal = "İptal";
        public static readonly string[] GorusmeDurumlari = { GorusmePlanlandi, GorusmeTamamlandi, GorusmeIptal };

        // ---- Danışman izinleri ----
        public static readonly string[] IzinTurleri = { "Yıllık izin", "Hastalık izni", "Görevlendirme", "Doğum / ebeveyn izni", "Diğer" };

        // ---- Burslar ----
        public const string KykBursu = "KYK Bursu";
        public const string KykKredisi = "KYK Öğrenim Kredisi";
        public const string DigerBurs = "Diğer Burs";
        public static readonly string[] StandartBurslar = { KykBursu, KykKredisi };

        // ---- Yardımcılar ----
        public static bool ResmiEngelli(string? e) => e != null && e.StartsWith("Resmi");
        public static bool GayriResmiEngelli(string? e) => e != null && e.StartsWith("Gayri");
        public static bool SehitGaziYakini(string? s) => !string.IsNullOrWhiteSpace(s) && s != SgYok;
    }
}
