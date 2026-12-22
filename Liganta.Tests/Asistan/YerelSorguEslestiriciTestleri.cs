using Liganta.Core.Asistan;

namespace Liganta.Tests.Asistan;

public class YerelSorguEslestiriciTestleri
{
    [Theory]
    [InlineData("Kritik stokta ne var?", HazirSorgu.KritikStok, null)]
    [InlineData("Bugün kaç satış yaptık?", HazirSorgu.BugunkuSatis, null)]
    [InlineData("Son 7 günde ciro ne kadar?", HazirSorgu.DonemSatisi, 7)]
    [InlineData("Bu ay en çok satan ürünler hangileri?", HazirSorgu.EnCokSatanlar, 30)]
    [InlineData("Kaç hastamız var?", HazirSorgu.HastaSayisi, null)]
    [InlineData("Giden kutusunda reçete var mı?", HazirSorgu.GidenKutusu, null)]
    [InlineData("Miadı yaklaşan ürünler hangileri?", HazirSorgu.MiadiYaklasan, null)]
    public void Belirgin_Sorular_Kesin_Eslesir(string soru, HazirSorgu beklenen, int? gun)
    {
        var eslesme = YerelSorguEslestirici.Eslestir(soru);

        Assert.NotNull(eslesme);
        Assert.Equal(beklenen, eslesme.Istek.Sorgu);
        Assert.Equal(gun, eslesme.Istek.Gun);
        Assert.True(eslesme.Kesin);
    }

    [Theory]
    [InlineData("Parol stoğu kaç?", "Parol")]
    [InlineData("Elimizde kaç kutu Arveles var?", "Arveles")]
    [InlineData("Augmentin 1000 mg stokta var mı?", "Augmentin 1000 mg")]
    [InlineData("Majezik'in stoğu ne kadar?", "Majezik")]
    public void Stok_Sorusunda_Urun_Adi_Ayiklanir(string soru, string urun)
    {
        var eslesme = YerelSorguEslestirici.Eslestir(soru);

        Assert.NotNull(eslesme);
        Assert.Equal(HazirSorgu.StokDurumu, eslesme.Istek.Sorgu);
        Assert.Equal(urun, eslesme.Istek.Urun);
        Assert.True(eslesme.Kesin);
    }

    [Fact]
    public void Urun_Adi_Olmayan_Stok_Sorusu_Kesin_Sayilmaz()
    {
        var eslesme = YerelSorguEslestirici.Eslestir("Onun stoğu kaç?");

        Assert.NotNull(eslesme);
        Assert.False(eslesme.Kesin);
    }

    [Theory]
    [InlineData("Sefiller'in yazarı kim?")]
    [InlineData("Perakende satış nasıl yapılır?")]
    public void Sayi_Sorusu_Olmayanlar_Kesin_Eslesmez(string soru)
    {
        var eslesme = YerelSorguEslestirici.Eslestir(soru);

        Assert.True(eslesme is null || !eslesme.Kesin);
    }
}
