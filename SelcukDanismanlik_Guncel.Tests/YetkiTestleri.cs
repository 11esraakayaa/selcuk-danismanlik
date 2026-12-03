using SelcukDanismanlik_Guncel.Web.Models.Api;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Tests;

public class YetkiTestleri
{
    private static OgrenciDetay Ogr(string danisman = "100103", string birim = "033001") =>
        new() { OgrenciNo = "233301015", BirimKod = birim, DanismanSicilNo = danisman };

    [Fact]
    public void Danisman_yalnizca_kendi_ogrencisini_gorur()
    {
        Assert.True(Yetki.OgrenciyiGorebilir(Roller.Danisman, "100103", "033001", Ogr()));
        Assert.False(Yetki.OgrenciyiGorebilir(Roller.Danisman, "100102", "033001", Ogr()));
    }

    [Fact]
    public void Eski_danisman_notlari_goremez()
    {
        var ogr = Ogr(danisman: "100104");          // danışman 100103 → 100104 değişti
        Assert.False(Yetki.NotlariGorebilir(Roller.Danisman, "100103", ogr));
        Assert.True(Yetki.NotlariGorebilir(Roller.Danisman, "100104", ogr));
    }

    [Fact]
    public void Bolum_baskani_yalnizca_kendi_bolumunu_gorur_notlari_goremez()
    {
        Assert.True(Yetki.OgrenciyiGorebilir(Roller.BolumBaskani, "100101", "033001", Ogr()));
        Assert.False(Yetki.OgrenciyiGorebilir(Roller.BolumBaskani, "100101", "033002", Ogr()));
        Assert.False(Yetki.NotlariGorebilir(Roller.BolumBaskani, "100101", Ogr()));
    }

    [Fact]
    public void Bolum_baskani_danisman_gorunumunde_kendi_ogrencisinin_notlarini_gorur()
    {
        var ogr = Ogr(danisman: "100101");
        Assert.True(Yetki.NotlariGorebilir(Roller.Danisman, "100101", ogr));
    }

    [Fact]
    public void Ogrenci_yalnizca_kendini_gorur()
    {
        Assert.True(Yetki.OgrenciyiGorebilir(Roller.Ogrenci, "233301015", "033001", Ogr()));
        Assert.False(Yetki.OgrenciyiGorebilir(Roller.Ogrenci, "233301022", "033001", Ogr()));
    }

    [Fact]
    public void Danismansiz_ogrenciyi_hicbir_danisman_goremez() =>
        Assert.False(Yetki.OgrenciyiGorebilir(Roller.Danisman, "", "033001", Ogr(danisman: null!)));

    [Fact]
    public void Not_yalnizca_yazan_ve_hala_danisman_olan_tarafindan_degistirilir()
    {
        Assert.True(Yetki.NotuDegistirebilir("100103", Ogr(), "100103"));
        Assert.False(Yetki.NotuDegistirebilir("100103", Ogr(), "100102"));
        Assert.False(Yetki.NotuDegistirebilir("100103", Ogr(danisman: "100104"), "100103"));
    }

    [Fact]
    public void Izin_danisman_kendine_bolum_baskani_bolumune_girer()
    {
        Assert.True(Yetki.IzinGirebilir(Roller.Danisman, "100103", "033001", "100103", "033001"));
        Assert.False(Yetki.IzinGirebilir(Roller.Danisman, "100103", "033001", "100102", "033001"));
        Assert.True(Yetki.IzinGirebilir(Roller.BolumBaskani, "100101", "033001", "100102", "033001"));
        Assert.False(Yetki.IzinGirebilir(Roller.BolumBaskani, "100101", "033001", "200101", "033002"));
        Assert.False(Yetki.IzinGirebilir(Roller.Ogrenci, "233301015", "033001", "100103", "033001"));
    }
}
