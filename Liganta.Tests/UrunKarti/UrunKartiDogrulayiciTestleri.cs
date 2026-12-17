using Liganta.Core.UrunKarti;
using Liganta.Core.Urunler;

namespace Liganta.Tests.UrunKarti;

public class UrunKartiDogrulayiciTestleri
{
    private const string GecerliBarkod = "8699504010015";

    private static UrunKartiBilgisi GecerliIlac() => new()
    {
        Tur = UrunKartiTuru.Ilac,
        Ad = "Parasetamol 500 mg 20 tablet",
        BarkodMetni = GecerliBarkod,
        SatisFiyati = 45.50m,
        KdvOrani = 10,
        KritikStokSeviyesi = 5,
        EtkenMadde = "Parasetamol",
        AtcKodu = "N02BE01",
        ReceteTuru = ReceteTuru.Normal,
        Receteli = false
    };

    private static UrunKartiBilgisi GecerliIlacDisi() => new()
    {
        Tur = UrunKartiTuru.IlacDisi,
        Ad = "Nemlendirici krem",
        BarkodMetni = GecerliBarkod,
        SatisFiyati = 120m,
        KdvOrani = 20,
        KritikStokSeviyesi = 0,
        Kategori = UrunKategorisi.Diger,
        Marka = "Marka"
    };

    [Fact]
    public void F23_Gecerli_Ilac_Karti_Hatasizdir()
    {
        Assert.True(UrunKartiDogrulayici.Dogrula(GecerliIlac()).GecerliMi);
    }

    [Fact]
    public void F23_Gecerli_Ilac_Disi_Karti_Hatasizdir()
    {
        Assert.True(UrunKartiDogrulayici.Dogrula(GecerliIlacDisi()).GecerliMi);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void F23_Bos_Ad_Ad_Alaninda_Hata_Verir(string? ad)
    {
        var bilgi = GecerliIlac();
        bilgi.Ad = ad;

        var sonuc = UrunKartiDogrulayici.Dogrula(bilgi);

        Assert.Contains("boş", sonuc.IlkHata(nameof(UrunKartiBilgisi.Ad)));
        Assert.True(sonuc.AlanGecerliMi(nameof(UrunKartiBilgisi.BarkodMetni)));
    }

    [Fact]
    public void F23_Cok_Uzun_Ad_Reddedilir_Sinir_Kabul_Edilir()
    {
        var bilgi = GecerliIlac();
        bilgi.Ad = new string('a', Urun.AdEnFazlaUzunluk);
        Assert.True(UrunKartiDogrulayici.Dogrula(bilgi).AlanGecerliMi(nameof(UrunKartiBilgisi.Ad)));

        bilgi.Ad = new string('a', Urun.AdEnFazlaUzunluk + 1);
        Assert.Contains("en fazla", UrunKartiDogrulayici.Dogrula(bilgi).IlkHata(nameof(UrunKartiBilgisi.Ad)));
    }

    [Fact]
    public void F23_Barkod_Kontrol_Hanesi_Hataliysa_Barkod_Alaninda_Hata_Verir()
    {
        var bilgi = GecerliIlac();
        bilgi.BarkodMetni = "8699504010016";

        var sonuc = UrunKartiDogrulayici.Dogrula(bilgi);

        Assert.Contains("kontrol hanesi", sonuc.IlkHata(nameof(UrunKartiBilgisi.BarkodMetni)));
    }

    [Theory]
    [InlineData(null, "boş")]
    [InlineData("", "boş")]
    [InlineData("86995A4010015", "rakam")]
    [InlineData("12345", "haneli")]
    [InlineData("86995040100150000", "haneli")]
    public void F23_Gecersiz_Barkod_Anlasilir_Mesaj_Verir(string? barkod, string beklenenParca)
    {
        var bilgi = GecerliIlac();
        bilgi.BarkodMetni = barkod;

        var sonuc = UrunKartiDogrulayici.Dogrula(bilgi);

        Assert.Contains(beklenenParca, sonuc.IlkHata(nameof(UrunKartiBilgisi.BarkodMetni)));
    }

    [Fact]
    public void F23_Negatif_Fiyat_Reddedilir_Sifir_Fiyat_Kabul_Edilir()
    {
        var bilgi = GecerliIlac();
        bilgi.SatisFiyati = -0.01m;
        Assert.Contains("eksi", UrunKartiDogrulayici.Dogrula(bilgi).IlkHata(nameof(UrunKartiBilgisi.SatisFiyati)));

        bilgi.SatisFiyati = 0m;
        Assert.True(UrunKartiDogrulayici.Dogrula(bilgi).GecerliMi);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void F23_KDV_Orani_Aralik_Disindaysa_Hata_Verir(int kdv)
    {
        var bilgi = GecerliIlac();
        bilgi.KdvOrani = kdv;

        var sonuc = UrunKartiDogrulayici.Dogrula(bilgi);

        Assert.Contains("KDV", sonuc.IlkHata(nameof(UrunKartiBilgisi.KdvOrani)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(100)]
    public void F23_KDV_Orani_Aralik_Icindeyse_Kabul_Edilir(int kdv)
    {
        var bilgi = GecerliIlac();
        bilgi.KdvOrani = kdv;

        Assert.True(UrunKartiDogrulayici.Dogrula(bilgi).AlanGecerliMi(nameof(UrunKartiBilgisi.KdvOrani)));
    }

    [Fact]
    public void F23_Negatif_Kritik_Stok_Reddedilir()
    {
        var bilgi = GecerliIlac();
        bilgi.KritikStokSeviyesi = -1;

        Assert.False(UrunKartiDogrulayici.Dogrula(bilgi).AlanGecerliMi(nameof(UrunKartiBilgisi.KritikStokSeviyesi)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void F23_Ilacta_Etken_Madde_Zorunludur(string? etken)
    {
        var bilgi = GecerliIlac();
        bilgi.EtkenMadde = etken;

        Assert.Contains("Etken madde boş", UrunKartiDogrulayici.Dogrula(bilgi).IlkHata(nameof(UrunKartiBilgisi.EtkenMadde)));
    }

    [Fact]
    public void F23_Ilac_Disi_Urunde_Etken_Madde_Aranmaz()
    {
        var bilgi = GecerliIlacDisi();
        bilgi.EtkenMadde = null;

        Assert.True(UrunKartiDogrulayici.Dogrula(bilgi).GecerliMi);
    }

    [Theory]
    [InlineData("N02BE01")]
    [InlineData("n02be01")]
    [InlineData("N02")]
    [InlineData("N")]
    [InlineData(null)]
    [InlineData("")]
    public void F23_Gecerli_Ya_Da_Bos_ATC_Kodu_Kabul_Edilir(string? atc)
    {
        var bilgi = GecerliIlac();
        bilgi.AtcKodu = atc;

        Assert.True(UrunKartiDogrulayici.Dogrula(bilgi).AlanGecerliMi(nameof(UrunKartiBilgisi.AtcKodu)));
    }

    [Theory]
    [InlineData("XYZ")]
    [InlineData("N02BE0")]
    [InlineData("123456")]
    [InlineData("N02BE011")]
    public void F23_Gecersiz_ATC_Kodu_Reddedilir(string atc)
    {
        var bilgi = GecerliIlac();
        bilgi.AtcKodu = atc;

        Assert.Contains("ATC", UrunKartiDogrulayici.Dogrula(bilgi).IlkHata(nameof(UrunKartiBilgisi.AtcKodu)));
    }

    [Fact]
    public void F23_Tanimsiz_Tur_Ve_Recete_Turu_Reddedilir()
    {
        var bilgi = GecerliIlac();
        bilgi.Tur = (UrunKartiTuru)99;
        Assert.False(UrunKartiDogrulayici.Dogrula(bilgi).AlanGecerliMi(nameof(UrunKartiBilgisi.Tur)));

        var ilac = GecerliIlac();
        ilac.ReceteTuru = (ReceteTuru)99;
        Assert.False(UrunKartiDogrulayici.Dogrula(ilac).AlanGecerliMi(nameof(UrunKartiBilgisi.ReceteTuru)));
    }

    [Fact]
    public void F23_Birden_Cok_Hata_Ayni_Anda_Raporlanir()
    {
        var bilgi = GecerliIlac();
        bilgi.Ad = "";
        bilgi.BarkodMetni = "1";
        bilgi.SatisFiyati = -5m;
        bilgi.EtkenMadde = "";

        var sonuc = UrunKartiDogrulayici.Dogrula(bilgi);

        Assert.Equal(4, sonuc.Hatalar.Select(h => h.Alan).Distinct().Count());
    }

    [Fact]
    public void F23_Null_Bilgi_Reddedilir()
    {
        Assert.Throws<ArgumentNullException>(() => UrunKartiDogrulayici.Dogrula(null!));
    }
}
