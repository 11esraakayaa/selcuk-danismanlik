using SelcukDanismanlik_Guncel.Web.Models;
using SelcukDanismanlik_Guncel.Web.Models.Api;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Tests;

// Gelişmiş filtre: alan · koşul · değer (ör. GANO > 3,5 ve uyruk T.C.)
public class KosulFiltresiTestleri
{
    private static OgrenciKart K(string no, decimal? gano, string uyruk, int sinif = 3, string? il = null, bool takip = false) => new()
    {
        Api = new OgrenciDetay { OgrenciNo = no, Gano = gano, Uyruk = uyruk, Sinif = sinif },
        Form = il == null ? null : new OgrenciBilgiFormu { OgrenciNo = no, IkametIl = il },
        Takip = takip ? new OgrenciTakip { OgrenciNo = no, Neden = "x" } : null
    };

    private static readonly List<OgrenciKart> Liste = new()
    {
        K("000000001", 3.62m, "T.C.", il: "Konya"),
        K("000000002", 3.40m, "T.C."),
        K("000000003", 3.80m, "Irak", sinif: 4, takip: true),
        K("000000004", null, "T.C.", sinif: 1),
    };

    private static List<string> Uygula(string kosul) =>
        KosulFiltresi.Uygula(Liste, KosulFiltresi.Coz(kosul)).Select(k => k.OgrenciNo).ToList();

    [Fact]
    public void Gano_buyuk_ve_uyruk_tc() =>
        Assert.Equal(new[] { "000000001" }, Uygula("Gano~bu~3.5|Uyruk~esit~T.C."));

    [Fact]
    public void Virgullu_ondalik_kabul_edilir() =>
        Assert.Equal(new[] { "000000001", "000000003" }, Uygula("Gano~bue~3,5"));

    [Fact]
    public void Turkce_buyuk_kucuk_harf_duyarsiz() =>
        Assert.Equal(new[] { "000000003" }, Uygula("Uyruk~esit~ırak"));

    [Fact]
    public void Icerir_operatoru() =>
        Assert.Equal(3, Uygula("Uyruk~icerir~t.c").Count);

    [Fact]
    public void Bos_ve_dolu()
    {
        Assert.Equal(new[] { "000000004" }, Uygula("Gano~bos~"));
        Assert.Equal(new[] { "000000001" }, Uygula("IkametIl~dolu~"));
    }

    [Fact]
    public void Evet_hayir_alani() =>
        Assert.Equal(new[] { "000000003" }, Uygula("Takipte~esit~Evet"));

    [Fact]
    public void Bilinmeyen_alan_ve_operator_yok_sayilir()
    {
        Assert.Empty(KosulFiltresi.Coz("Sifre~esit~x|Gano~sil~1|bozuk"));
        Assert.Equal(4, Uygula("Yok~esit~1").Count);
    }

    [Fact]
    public void Sayisal_olmayan_deger_eslesmez() =>
        Assert.Empty(Uygula("Gano~bu~abc"));

    [Fact]
    public void En_fazla_yirmi_kosul_okunur() =>
        Assert.Equal(20, KosulFiltresi.Coz(string.Join("|", Enumerable.Repeat("Sinif~bue~1", 50))).Count);

    [Fact]
    public void Kosul_yazisi_okunakli() =>
        Assert.Equal("GANO > 3.5", KosulFiltresi.Yazi(new KosulFiltresi.Kosul("Gano", "bu", "3.5")));
}
