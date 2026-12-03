using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Tests;

public class OfisVeFotoTestleri
{
    private static OfisSaati S(byte gun, int bas, int bit) =>
        new() { SicilNo = "100102", Gun = gun, Baslangic = TimeSpan.FromHours(bas), Bitis = TimeSpan.FromHours(bit) };

    private static readonly List<OfisSaati> Bos = new();

    [Fact]
    public void Gecerli_saat_kabul_edilir() =>
        Assert.Null(OfisKurallari.Dogrula(2, TimeSpan.FromHours(10), TimeSpan.FromHours(12), Bos));

    [Theory]
    [InlineData(0, 10, 12)]     // geçersiz gün
    [InlineData(8, 10, 12)]
    [InlineData(2, 7, 9)]       // 08:00'den önce
    [InlineData(2, 21, 23)]     // 22:00'den sonra
    [InlineData(2, 12, 12)]     // başlangıç = bitiş
    [InlineData(2, 14, 12)]     // ters
    public void Hatali_saat_reddedilir(int gun, int bas, int bit) =>
        Assert.NotNull(OfisKurallari.Dogrula((byte)gun, TimeSpan.FromHours(bas), TimeSpan.FromHours(bit), Bos));

    [Fact]
    public void Ayni_gun_cakisan_saat_reddedilir()
    {
        var mevcut = new List<OfisSaati> { S(2, 10, 12) };
        Assert.NotNull(OfisKurallari.Dogrula(2, TimeSpan.FromHours(11), TimeSpan.FromHours(13), mevcut));
        Assert.Null(OfisKurallari.Dogrula(2, TimeSpan.FromHours(12), TimeSpan.FromHours(13), mevcut));   // uç uca: çakışma değil
        Assert.Null(OfisKurallari.Dogrula(3, TimeSpan.FromHours(11), TimeSpan.FromHours(13), mevcut));   // başka gün
    }

    [Fact]
    public void En_fazla_aralik_siniri()
    {
        var mevcut = Enumerable.Range(0, OfisKurallari.EnFazlaAralik).Select(_ => S(7, 8, 9)).ToList();
        Assert.NotNull(OfisKurallari.Dogrula(1, TimeSpan.FromHours(10), TimeSpan.FromHours(11), mevcut));
    }

    [Fact]
    public void Su_anki_ve_siradaki_saat()
    {
        var saatler = new List<OfisSaati> { S(2, 10, 12), S(4, 14, 15) };
        var sali11 = new DateTime(2026, 12, 1, 11, 0, 0);          // 1 Aralık 2026 Salı
        Assert.Equal(DayOfWeek.Tuesday, sali11.DayOfWeek);
        Assert.NotNull(OfisKurallari.SuAnki(saatler, sali11));

        var sali13 = sali11.AddHours(2);
        Assert.Null(OfisKurallari.SuAnki(saatler, sali13));
        var sira = OfisKurallari.Siradaki(saatler, sali13)!.Value;
        Assert.Equal((byte)4, sira.Saat.Gun);
        Assert.Equal(new DateTime(2026, 12, 3, 14, 0, 0), sira.Tarih);

        // Perşembe 16:00 → haftaya Salı
        var sonraki = OfisKurallari.Siradaki(saatler, new DateTime(2026, 12, 3, 16, 0, 0))!.Value;
        Assert.Equal(new DateTime(2026, 12, 8, 10, 0, 0), sonraki.Tarih);
    }

    [Fact]
    public void Pazar_yedinci_gundur() =>
        Assert.Equal((byte)7, OfisKurallari.GunNo(new DateTime(2026, 12, 6)));

    [Fact]
    public void Foto_turu_dosya_imzasindan_belirlenir()
    {
        Assert.Equal(".jpg", FotoServisi.TurBelirle(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0 }));
        Assert.Equal(".png", FotoServisi.TurBelirle(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0 }));
        Assert.Null(FotoServisi.TurBelirle("<svg onload=alert(1)>"u8));       // SVG / HTML reddedilir
        Assert.Null(FotoServisi.TurBelirle("GIF89a"u8));
        Assert.Null(FotoServisi.TurBelirle(ReadOnlySpan<byte>.Empty));
    }

    [Fact]
    public void Ofis_konumu_bos_alanlari_atlar()
    {
        Assert.Equal("B Blok · 2. kat · Oda B-214", new DanismanOfisi { Bina = "B Blok", Kat = "2", OdaNo = "B-214" }.Konum);
        Assert.Equal("Oda 12", new DanismanOfisi { OdaNo = "12" }.Konum);
        Assert.Equal("", new DanismanOfisi().Konum);
    }
}
