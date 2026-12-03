using Microsoft.Extensions.Caching.Memory;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Tests;

// Kişi bazlı giriş koruması: bir kişinin hatası başkasını kilitlememeli
public class GirisKorumasiTestleri
{
    // Önbellek kayıtları gerçek saate göre silindiği için test saati "şimdi"den başlar (sabit tarih ileride testi bozuyordu)
    private DateTimeOffset _simdi = DateTimeOffset.UtcNow;
    private GirisKorumasi Yeni() => new(new MemoryCache(new MemoryCacheOptions()), () => _simdi);

    [Fact]
    public void Bes_hataya_kadar_bekleme_yok()
    {
        var k = Yeni();
        for (int i = 0; i < GirisKorumasi.UcretsizDeneme - 1; i++) k.HataliDeneme("a@selcuk.edu.tr", "1.1.1.1");
        Assert.Null(k.KalanBekleme("a@selcuk.edu.tr", "1.1.1.1"));
    }

    [Fact]
    public void Besinci_hatadan_sonra_bir_dakika_beklenir_ve_sure_katlanir()
    {
        var k = Yeni();
        for (int i = 0; i < GirisKorumasi.UcretsizDeneme; i++) k.HataliDeneme("a@selcuk.edu.tr", "1.1.1.1");
        Assert.Equal(TimeSpan.FromMinutes(1), k.KalanBekleme("a@selcuk.edu.tr", "1.1.1.1"));

        _simdi = _simdi.AddMinutes(1).AddSeconds(1);
        k.HataliDeneme("a@selcuk.edu.tr", "1.1.1.1");
        Assert.Equal(TimeSpan.FromMinutes(2), k.KalanBekleme("a@selcuk.edu.tr", "1.1.1.1"));
    }

    [Fact]
    public void Bekleme_en_fazla_on_bes_dakika()
    {
        var k = Yeni();
        for (int i = 0; i < 30; i++)
        {
            k.HataliDeneme("a@selcuk.edu.tr", "1.1.1.1");
            _simdi = _simdi.AddMinutes(16);
        }
        k.HataliDeneme("a@selcuk.edu.tr", "1.1.1.1");
        Assert.True(k.KalanBekleme("a@selcuk.edu.tr", "1.1.1.1") <= GirisKorumasi.EnUzunBekleme);
    }

    [Fact]
    public void Baska_bilgisayardaki_saldirgan_gercek_kullaniciyi_kilitleyemez()
    {
        var k = Yeni();
        for (int i = 0; i < 10; i++) k.HataliDeneme("kurban@selcuk.edu.tr", "6.6.6.6");
        Assert.NotNull(k.KalanBekleme("kurban@selcuk.edu.tr", "6.6.6.6"));
        Assert.Null(k.KalanBekleme("kurban@selcuk.edu.tr", "10.0.0.5"));
    }

    [Fact]
    public void Bir_kisinin_hatasi_digerlerini_etkilemez()
    {
        var k = Yeni();
        for (int i = 0; i < 10; i++) k.HataliDeneme("a@selcuk.edu.tr", "1.1.1.1");
        Assert.Null(k.KalanBekleme("b@selcuk.edu.tr", "2.2.2.2"));
    }

    [Fact]
    public void Ayni_ipden_cok_sayida_farkli_hesap_denemesi_ipyi_bekletir()
    {
        var k = Yeni();
        for (int i = 0; i < GirisKorumasi.IpSiniri; i++) k.HataliDeneme($"x{i}@selcuk.edu.tr", "9.9.9.9");
        Assert.NotNull(k.KalanBekleme("yeni@selcuk.edu.tr", "9.9.9.9"));
        Assert.Null(k.KalanBekleme("yeni@selcuk.edu.tr", "8.8.8.8"));
    }

    [Fact]
    public void Basarili_giris_sayaci_sifirlar()
    {
        var k = Yeni();
        for (int i = 0; i < 4; i++) k.HataliDeneme("a@selcuk.edu.tr", "1.1.1.1");
        k.BasariliGiris("a@selcuk.edu.tr", "1.1.1.1");
        for (int i = 0; i < 4; i++) k.HataliDeneme("a@selcuk.edu.tr", "1.1.1.1");
        Assert.Null(k.KalanBekleme("a@selcuk.edu.tr", "1.1.1.1"));
    }

    [Fact]
    public void Eposta_buyuk_kucuk_harf_farki_sayaci_bolmez()
    {
        var k = Yeni();
        for (int i = 0; i < 5; i++) k.HataliDeneme(i % 2 == 0 ? "A@Selcuk.edu.tr" : "a@selcuk.edu.tr", "1.1.1.1");
        Assert.NotNull(k.KalanBekleme("a@selcuk.edu.tr", "1.1.1.1"));
    }
}
