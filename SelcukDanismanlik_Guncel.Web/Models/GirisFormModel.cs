namespace SelcukDanismanlik_Guncel.Web.Models
{
    public class GirisFormModel
    {
        public string Action { get; set; } = string.Empty;
        public string Baslik { get; set; } = string.Empty;
        public string Ipucu { get; set; } = string.Empty;
        public string Ikon { get; set; } = string.Empty;
        public string? Eposta { get; set; }
        public bool Basarili { get; set; }
        public bool Hatali { get; set; }
        public string? Mesaj { get; set; }
        public string? YonlendirmeUrl { get; set; }
    }
}
