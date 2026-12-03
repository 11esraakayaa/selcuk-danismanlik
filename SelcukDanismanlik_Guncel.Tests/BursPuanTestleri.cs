using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Models.Api;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Tests;

public class BursPuanTestleri
{
    // Formdaki varsayılan kriterlerle ayar (bölüm başkanı değişiklik yapmadıysa)
    private static AyarlarSayfa Varsayilan(decimal asgari = 28075.50m) => new()
    {
        BirimKod = "033001",
        AsgariUcret = asgari,
        Alanlar = BursAlanTanimlari.Hepsi.Select(t => new BursKriterAlanSatiri
        {
            Alan = t.Alan, Harf = t.Harf, Baslik = t.Baslik, Tur = t.Tur, Aktif = true, Tavan = t.VarsayilanTavan,
            Kalemler = t.Kalemler.Select(k => new BursKriterKalemSatiri { Kod = k.Kod, Puan = k.VarsayilanPuan, AltTavan = k.VarsayilanAltTavan, Carpan = k.Carpan }).ToList()
        }).ToList()
    };

    private static OgrenciKart Kart(decimal gelir, int birey, string? anneBaba = null) => new()
    {
        Api = new OgrenciDetay { OgrenciNo = "233301015", Gano = 3m, Sinif = 3, OgrenciDurumu = "Aktif" },
        Form = new OgrenciBilgiFormu { OgrenciNo = "233301015", AylikAileGeliri = gelir, AileBireySayisi = birey, AnneBabaDurumu = anneBaba, BeyanOnay = true },
        AsgariUcret = 28075.50m
    };

    [Fact]
    public void Formu_olmayan_ogrenci_puanlanmaz() =>
        Assert.Null(new BursPuanHesaplayici(Varsayilan()).Hesapla(new OgrenciKart { Api = new OgrenciDetay() }));

    [Fact]
    public void Dusuk_gelirli_ogrenci_daha_yuksek_puan_alir()
    {
        var h = new BursPuanHesaplayici(Varsayilan());
        var dusuk = h.Hesapla(Kart(15000, 5))!;
        var yuksek = h.Hesapla(Kart(150000, 3))!;
        Assert.True(dusuk.Puan > yuksek.Puan, $"{dusuk.Puan} > {yuksek.Puan}");
    }

    [Fact]
    public void Puan_yuzu_gecmez_ve_kalemler_tavani_asmaz()
    {
        var s = new BursPuanHesaplayici(Varsayilan()).Hesapla(Kart(1000, 10, Secenekler.AnneBabaDurumu.Last()))!;
        Assert.InRange(s.Puan, 0, 100);
        Assert.All(s.Kalemler, k => Assert.True(k.Puan <= k.Tavan));
    }

    [Fact]
    public void Kapatilan_alan_puana_katilmaz()
    {
        var ayar = Varsayilan();
        foreach (var a in ayar.Alanlar.Where(a => a.Tur == "Puan")) a.Aktif = false;
        var s = new BursPuanHesaplayici(ayar).Hesapla(Kart(15000, 5))!;
        Assert.Empty(s.Kalemler);
    }

    [Theory]
    [InlineData("Şehit çocuğu", true)]
    [InlineData("Gazi çocuğu", true)]
    [InlineData("Diğer şehit / gazi yakını", true)]
    [InlineData("Yok", false)]
    [InlineData(null, false)]
    public void Sehit_gazi_yakini_oncelikli_gruba_girer(string? deger, bool oncelikli)
    {
        var kart = Kart(40000, 4);
        kart.Form!.SehitGaziYakinligi = deger;
        var s = new BursPuanHesaplayici(Varsayilan()).Hesapla(kart)!;
        Assert.Equal(oncelikli, s.Oncelikli);
        if (oncelikli) Assert.Contains(deger!, s.OncelikNedenleri);
    }

    [Fact]
    public void Brut_asgari_ucretle_gelir_orani_netten_dusuk_cikar()
    {
        // Aynı gelir, brüt (daha büyük) tutara oranlanınca oran düşer → gelir puanı düşmez
        var net = new BursPuanHesaplayici(Varsayilan(BursPuanServisi.VarsayilanNetAsgariUcret)).Hesapla(Kart(30000, 4))!;
        var brut = new BursPuanHesaplayici(Varsayilan(BursPuanServisi.VarsayilanBrutAsgariUcret)).Hesapla(Kart(30000, 4))!;
        Assert.True(brut.HamPuan >= net.HamPuan);
        Assert.Equal(BursPuanServisi.TurBrut, BursPuanServisi.VarsayilanTur);
    }

    [Theory]
    [InlineData("Brüt", true)]
    [InlineData("Net", true)]
    [InlineData("brut", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Asgari_ucret_turu_yalnizca_brut_veya_net(string? tur, bool gecerli) =>
        Assert.Equal(gecerli, BursPuanServisi.TurGecerli(tur));
}
