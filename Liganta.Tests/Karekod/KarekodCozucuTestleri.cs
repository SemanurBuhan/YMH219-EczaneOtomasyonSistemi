using System.Diagnostics;
using Liganta.Core.Karekod;
using Liganta.Core.Stok.Hatalar;

namespace Liganta.Tests.Karekod;

public class KarekodCozucuTestleri
{
    private const string GS = "\u001D";
    private const string Gtin = "08699504010015";

    private static IKarekodCozucu CozucuOlustur() => new KarekodCozucu();

    private static string HamVeri(string gtin = Gtin, string skt = "281231", string parti = "LOT123", string seri = "SN0001")
        => $"01{gtin}17{skt}10{parti}{GS}21{seri}";

    [Fact]
    public void GS_Ayiricili_Ham_Veri_Cozulur()
    {
        var bilgi = CozucuOlustur().Coz(HamVeri());

        Assert.Equal(Gtin, bilgi.Gtin.Deger);
        Assert.Equal("SN0001", bilgi.SeriNo);
        Assert.Equal("LOT123", bilgi.PartiNo);
        Assert.Equal(new DateOnly(2028, 12, 31), bilgi.SonKullanmaTarihi);
    }

    [Fact]
    public void Sembol_Oneki_d2_Atilarak_Cozulur()
    {
        var bilgi = CozucuOlustur().Coz("]d2" + HamVeri());

        Assert.Equal(Gtin, bilgi.Gtin.Deger);
        Assert.Equal("SN0001", bilgi.SeriNo);
        Assert.Equal("LOT123", bilgi.PartiNo);
    }

    [Fact]
    public void Alanlar_Farkli_Sirada_Olsa_Da_Cozulur()
    {
        var veri = $"21SN0001{GS}10LOT123{GS}17281231{GS}01{Gtin}";

        var bilgi = CozucuOlustur().Coz(veri);

        Assert.Equal(Gtin, bilgi.Gtin.Deger);
        Assert.Equal("SN0001", bilgi.SeriNo);
        Assert.Equal("LOT123", bilgi.PartiNo);
        Assert.Equal(new DateOnly(2028, 12, 31), bilgi.SonKullanmaTarihi);
    }

    [Fact]
    public void Parantezli_Bicim_Cozulur()
    {
        var veri = $"(01){Gtin}(17)281231(10)LOT123(21)SN0001";

        var bilgi = CozucuOlustur().Coz(veri);

        Assert.Equal(Gtin, bilgi.Gtin.Deger);
        Assert.Equal("SN0001", bilgi.SeriNo);
        Assert.Equal("LOT123", bilgi.PartiNo);
        Assert.Equal(new DateOnly(2028, 12, 31), bilgi.SonKullanmaTarihi);
    }

    [Fact]
    public void Gorunur_GS_Gosterimi_Cozulur()
    {
        var veri = $"01{Gtin}17281231" + "10LOT123<GS>21SN0001";

        var bilgi = CozucuOlustur().Coz(veri);

        Assert.Equal("LOT123", bilgi.PartiNo);
        Assert.Equal("SN0001", bilgi.SeriNo);
    }

    [Theory]
    [InlineData("280200", 2028, 2, 29)]
    [InlineData("270200", 2027, 2, 28)]
    [InlineData("270400", 2027, 4, 30)]
    [InlineData("271200", 2027, 12, 31)]
    public void SKT_Gun_00_Ayin_Son_Gunu_Olur(string skt, int yil, int ay, int gun)
    {
        var bilgi = CozucuOlustur().Coz(HamVeri(skt: skt));

        Assert.Equal(new DateOnly(yil, ay, gun), bilgi.SonKullanmaTarihi);
    }

    [Fact]
    public void SKT_Gun_Dolu_Ise_Aynen_Alinir()
    {
        var bilgi = CozucuOlustur().Coz(HamVeri(skt: "270615"));

        Assert.Equal(new DateOnly(2027, 6, 15), bilgi.SonKullanmaTarihi);
    }

    [Theory]
    [InlineData("01{G}17281231" + "10LOT123")]
    [InlineData("01{G}17281231" + "21SN0001")]
    [InlineData("01{G}10LOT123{S}21SN0001")]
    [InlineData("1728123110LOT123{S}21SN0001")]
    public void Eksik_Zorunlu_Alan_GecersizKarekodHatasi_Firlatir(string sablon)
    {
        var veri = sablon.Replace("{G}", Gtin).Replace("{S}", GS);

        Assert.Throws<GecersizKarekodHatasi>(() => CozucuOlustur().Coz(veri));
    }

    [Fact]
    public void Tekrar_Eden_Alan_GecersizKarekodHatasi_Firlatir()
    {
        var veri = HamVeri() + GS + "21SN0002";

        Assert.Throws<GecersizKarekodHatasi>(() => CozucuOlustur().Coz(veri));
    }

    [Fact]
    public void Tekrar_Eden_Parti_Alani_GecersizKarekodHatasi_Firlatir()
    {
        var veri = HamVeri() + GS + "10LOT999";

        Assert.Throws<GecersizKarekodHatasi>(() => CozucuOlustur().Coz(veri));
    }

    [Theory]
    [InlineData("08699504010012")]
    [InlineData("0869950401001A")]
    public void Gecersiz_Gtin_GecersizKarekodHatasi_Firlatir(string gtin)
    {
        Assert.Throws<GecersizKarekodHatasi>(() => CozucuOlustur().Coz(HamVeri(gtin: gtin)));
    }

    [Theory]
    [InlineData("281301")]
    [InlineData("280232")]
    [InlineData("290229")]
    [InlineData("28123A")]
    [InlineData("2812")]
    public void Gecersiz_Tarih_GecersizKarekodHatasi_Firlatir(string skt)
    {
        Assert.Throws<GecersizKarekodHatasi>(() => CozucuOlustur().Coz(HamVeri(skt: skt)));
    }

    [Fact]
    public void Yirmi_Karakterlik_Seri_No_Kabul_Edilir()
    {
        var seri = new string('A', 20);

        var bilgi = CozucuOlustur().Coz(HamVeri(seri: seri));

        Assert.Equal(seri, bilgi.SeriNo);
    }

    [Fact]
    public void Yirmi_Karakterden_Uzun_Seri_No_GecersizKarekodHatasi_Firlatir()
    {
        var seri = new string('A', 21);

        Assert.Throws<GecersizKarekodHatasi>(() => CozucuOlustur().Coz(HamVeri(seri: seri)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("merhaba")]
    [InlineData("]d2")]
    public void Coz_Bozuk_Veride_GecersizKarekodHatasi_Firlatir(string veri)
    {
        var hata = Assert.Throws<GecersizKarekodHatasi>(() => CozucuOlustur().Coz(veri));

        Assert.Equal(veri, hata.HamVeri);
        Assert.StartsWith("Karekod okunamadı", hata.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("merhaba")]
    [InlineData("01123")]
    [InlineData("0108699504010012")]
    [InlineData("(01)(17)(10)(21)")]
    public void TryCoz_Bozuk_Veride_False_Doner_Ve_Istisna_Firlatmaz(string? veri)
    {
        var sonuc = CozucuOlustur().TryCoz(veri, out var bilgi);

        Assert.False(sonuc);
        Assert.Null(bilgi);
    }

    [Fact]
    public void TryCoz_Gecerli_Veride_True_Doner()
    {
        var sonuc = CozucuOlustur().TryCoz(HamVeri(), out var bilgi);

        Assert.True(sonuc);
        Assert.NotNull(bilgi);
        Assert.Equal("SN0001", bilgi.SeriNo);
    }

    [Fact]
    public void IKarekodCozucu_Uzerinden_Kullanilabilir()
    {
        IKarekodCozucu cozucu = new KarekodCozucu();

        var bilgi = cozucu.Coz(HamVeri());

        Assert.Equal("LOT123", bilgi.PartiNo);
        Assert.True(cozucu.TryCoz(HamVeri(), out _));
    }

    [Fact]
    public void MiadiDolmusMu_Tarihe_Gore_Karar_Verir()
    {
        var bilgi = CozucuOlustur().Coz(HamVeri(skt: "270615"));

        Assert.False(bilgi.MiadiDolmusMu(new DateOnly(2027, 6, 15)));
        Assert.True(bilgi.MiadiDolmusMu(new DateOnly(2027, 6, 16)));
        Assert.False(bilgi.MiadiDolmusMu(new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void E12_OnBinKarekod_Bir_Saniyeden_Kisa_Surede_Cozulur()
    {
        var cozucu = CozucuOlustur();
        var veri = "]d2" + HamVeri();
        cozucu.Coz(veri);

        var enKisa = long.MaxValue;
        for (var deneme = 0; deneme < 3; deneme++)
        {
            var kronometre = Stopwatch.StartNew();
            for (var i = 0; i < 10_000; i++)
            {
                cozucu.Coz(veri);
            }
            enKisa = Math.Min(enKisa, kronometre.ElapsedMilliseconds);
        }

        Assert.True(enKisa < 1000, $"10.000 çözüm en iyi denemede {enKisa} ms sürdü.");
    }
}
