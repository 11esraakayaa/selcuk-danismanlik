using System.Security.Cryptography;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Tests;

public class SaglikSifrelemeTestleri
{
    private static readonly SaglikSifreleme S = new(RandomNumberGenerator.GetBytes(32));

    [Fact]
    public void Sifrelenen_deger_geri_cozulur()
    {
        var sifreli = S.Sifrele("Astım, düzenli ilaç kullanımı");
        Assert.StartsWith(SaglikSifreleme.Onek, sifreli);
        Assert.DoesNotContain("Astım", sifreli);
        Assert.Equal("Astım, düzenli ilaç kullanımı", S.Coz(sifreli));
    }

    [Fact]
    public void Ayni_metin_her_seferinde_farkli_sifrelenir() =>
        Assert.NotEqual(S.Sifrele("A Rh+"), S.Sifrele("A Rh+"));

    [Fact]
    public void Bos_deger_bos_kalir()
    {
        Assert.Null(S.Sifrele(null));
        Assert.Null(S.Coz(null));
    }

    [Fact]
    public void Eski_acik_metin_okunabilir_ve_iki_kez_sifrelenmez()
    {
        Assert.Equal("0 Rh-", S.Coz("0 Rh-"));
        var bir = S.Sifrele("x");
        Assert.Equal(bir, S.Sifrele(bir));
    }

    [Fact]
    public void Baska_anahtar_ile_cozulemez()
    {
        var sifreli = S.Sifrele("gizli");
        var baska = new SaglikSifreleme(RandomNumberGenerator.GetBytes(32));
        Assert.ThrowsAny<CryptographicException>(() => baska.Coz(sifreli));
    }

    [Fact]
    public void Degistirilmis_veri_reddedilir()
    {
        var sifreli = S.Sifrele("gizli")!;
        var bayt = Convert.FromBase64String(sifreli[SaglikSifreleme.Onek.Length..]);
        bayt[^1] ^= 0x01;
        Assert.ThrowsAny<CryptographicException>(() => S.Coz(SaglikSifreleme.Onek + Convert.ToBase64String(bayt)));
    }

    [Theory]
    [InlineData("kisa")]
    [InlineData("")]
    public void Gecersiz_anahtar_kabul_edilmez(string anahtar) =>
        Assert.ThrowsAny<Exception>(() => SaglikSifreleme.Base64Anahtardan(anahtar));
}
