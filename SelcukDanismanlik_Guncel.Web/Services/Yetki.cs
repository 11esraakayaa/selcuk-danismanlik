using SelcukDanismanlik_Guncel.Web.Models.Api;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // =====================================================================
    //  YETKİ KURALLARI (tek yerde, test edilebilir)
    //  • Öğrenci: yalnızca kendisi
    //  • Danışman: yalnızca ŞU AN danışmanı olduğu öğrenci (eski danışman göremez)
    //  • Bölüm Başkanı: yalnızca KENDİ bölümünün (birim kodu) öğrencileri, salt okunur
    // =====================================================================
    public static class Yetki
    {
        public static bool OgrenciyiGorebilir(string rol, string kimlik, string birimKod, OgrenciDetay ogrenci) => rol switch
        {
            Roller.Ogrenci => ogrenci.OgrenciNo == kimlik,
            Roller.Danisman => !string.IsNullOrEmpty(ogrenci.DanismanSicilNo) && ogrenci.DanismanSicilNo == kimlik,
            Roller.BolumBaskani => !string.IsNullOrEmpty(birimKod) && ogrenci.BirimKod == birimKod,
            _ => false
        };

        // Notları yalnızca öğrencinin şu anki danışmanı görür ve yazar
        public static bool NotlariGorebilir(string rol, string kimlik, OgrenciDetay ogrenci) =>
            rol == Roller.Danisman && ogrenci.DanismanSicilNo == kimlik;

        // Not yalnızca yazanı tarafından ve yazan hâlâ danışmansa silinir / güncellenir
        public static bool NotuDegistirebilir(string kimlik, OgrenciDetay ogrenci, string yazanSicilNo) =>
            ogrenci.DanismanSicilNo == kimlik && yazanSicilNo == kimlik;

        // İzin: danışman yalnızca kendisi için, bölüm başkanı bölümündeki herkes için
        public static bool IzinGirebilir(string rol, string kimlik, string birimKod, string hedefSicil, string hedefBirimKod) => rol switch
        {
            Roller.Danisman => hedefSicil == kimlik,
            Roller.BolumBaskani => hedefBirimKod == birimKod,
            _ => false
        };
    }
}
