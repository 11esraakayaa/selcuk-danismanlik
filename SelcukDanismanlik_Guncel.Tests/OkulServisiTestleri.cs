using System.Text.Json;
using SelcukDanismanlik_Guncel.Web.Models.Api;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Tests;

// Okul servisi (Selçuk Üniversitesi Test API) cevaplarının okunması
public class OkulServisiTestleri
{
    [Fact]
    public void Danisman_ogrencileri_cevabi_okunur()
    {
        const string json = """
        {"danisman_sicil":"7121","danisman":"Doç. Dr. Ecrin Karaca","ogrenci_sayisi":1,
         "ogrenciler":[{"ogrenci_no":"240234020","ad_soyad":"Nur Yıldız","fakulte":"Teknoloji Fakültesi",
         "bolum":"Bilgisayar Mühendisliği Bölümü","sinif":4,"gano":3.12,"mezun_olabilir":true,
         "ogrenim_durumu":"Mezuniyet Aşamasında","uyruk":"T.C."}]}
        """;
        var c = JsonSerializer.Deserialize<ServisDanismanOgrencileri>(json)!;
        Assert.Equal("7121", c.DanismanSicil);
        var o = Assert.Single(c.Ogrenciler);
        Assert.Equal("240234020", o.OgrenciNo);
        Assert.Equal(3.12m, o.Gano);
        Assert.True(o.MezunOlabilir);
        Assert.Equal("Mezuniyet Aşamasında", o.OgrenimDurumu);
    }

    [Fact]
    public void Hesap_dogrulama_cevabi_okunur() =>
        Assert.False(JsonSerializer.Deserialize<ServisHesapDogrulama>("""{"eposta":"x@selcuk.edu.tr","dogrulandi":false}""")!.Dogrulandi);

    [Theory]
    [InlineData("Nur Yıldız", "Nur", "Yıldız")]
    [InlineData("Abdirahman Mohamed", "Abdirahman", "Mohamed")]
    [InlineData("Ali Can Demir", "Ali Can", "Demir")]
    public void Ad_soyad_ayrilir(string adSoyad, string ad, string soyad)
    {
        Assert.Equal(ad, AdSoyadParcala.Ad(adSoyad));
        Assert.Equal(soyad, AdSoyadParcala.Soyad(adSoyad));
    }

    [Theory]
    [InlineData("Ecrin Karaca", "ekaraca")]
    [InlineData("Yasin Gürbüz", "ygurbuz")]
    [InlineData("Oğuz Coşkun", "ocoskun")]
    [InlineData("İsmail Kalkan", "ikalkan")]
    public void Personel_eposta_adi_uretilir(string adSoyad, string beklenen) =>
        Assert.Equal(beklenen, BilgiIslemApiIstemcisi.EpostaAdi(adSoyad));
}
