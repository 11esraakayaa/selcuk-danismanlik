using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Tests;

public class VeriStandartlariTestleri
{
    [Theory]
    [InlineData("0555 123 45 67", "+905551234567")]
    [InlineData("5551234567", "+905551234567")]
    [InlineData("+90 (555) 123-45-67", "+905551234567")]
    [InlineData("905551234567", "+905551234567")]
    [InlineData("0090 555 123 45 67", "+905551234567")]
    [InlineData("0332 223 10 00", "+903322231000")]
    [InlineData("+49 30 1234567", "+49301234567")]
    public void Telefon_E164_bicimine_cevrilir(string girilen, string beklenen) =>
        Assert.Equal(beklenen, VeriStandartlari.TelefonE164(girilen));

    [Theory]
    [InlineData("12345")]
    [InlineData("0555 123 45 6")]
    [InlineData("0655 123 45 67")]
    [InlineData("abc5551234567")]
    [InlineData("+90 555 123 45 67 89")]
    [InlineData("55+51234567")]
    public void Gecersiz_telefon_reddedilir(string girilen) =>
        Assert.Null(VeriStandartlari.TelefonE164(girilen));

    [Fact]
    public void Telefon_okunakli_gosterilir() =>
        Assert.Equal("+90 555 123 45 67", VeriStandartlari.TelefonGoster("+905551234567"));

    [Theory]
    [InlineData("Adana", "01")]
    [InlineData("Ankara", "06")]
    [InlineData("İstanbul", "34")]
    [InlineData("İzmir", "35")]
    [InlineData("Konya", "42")]
    [InlineData("Düzce", "81")]
    [InlineData("Şanlıurfa", "63")]
    [InlineData("Çanakkale", "17")]
    [InlineData("Yozgat", "66")]
    public void Il_plaka_kodu_dogru(string il, string kod) => Assert.Equal(kod, VeriStandartlari.IlKodu(il));

    [Fact]
    public void Tum_iller_benzersiz_plaka_kodu_alir()
    {
        var kodlar = SelcukDanismanlik_Guncel.Web.Models.Secenekler.Iller.Where(i => i != "Yurt dışı").Select(VeriStandartlari.IlKodu).ToList();
        Assert.Equal(81, kodlar.Count);
        Assert.DoesNotContain(null, kodlar);
        Assert.Equal(81, kodlar.Distinct().Count());
        Assert.Null(VeriStandartlari.IlKodu("Yurt dışı"));
    }

    [Theory]
    [InlineData("233301015", true)]
    [InlineData("23330101", false)]
    [InlineData("2333010150", false)]
    [InlineData("23330101a", false)]
    [InlineData("../../x", false)]
    public void Ogrenci_no_dokuz_hane(string no, bool gecerli) => Assert.Equal(gecerli, VeriStandartlari.OgrenciNoGecerli(no));

    [Theory]
    [InlineData("7121", true)]          // okul servisi: 1-10 haneli sicil
    [InlineData("10977", true)]
    [InlineData("", false)]
    [InlineData("12a4", false)]
    [InlineData("12345678901", false)]
    public void Sicil_no_bir_ile_on_hane(string no, bool gecerli) => Assert.Equal(gecerli, VeriStandartlari.SicilNoGecerli(no));
}
