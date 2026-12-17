using Liganta.Core.Sayim;
using Liganta.Core.Stok;

namespace Liganta.Tests.Sayim;

public class StokSayimiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 17, 10, 0, 0);

    private static StokPartisi Parti(int miktar = 10, decimal alis = 50m, string partiNo = "LOT1")
        => new(Guid.NewGuid(), partiNo, new DateOnly(2027, 12, 31), miktar, alis, new DateTime(2026, 1, 1));

    [Fact]
    public void E21_Sayilan_Sistemden_Fazlaysa_Fark_Pozitif_Olur()
    {
        var sayim = new StokSayimi(Simdi);
        var satir = sayim.SatirEkle("Ürün", "8699504010015", Parti(10));

        satir.Say(13);

        Assert.Equal(3, satir.Fark);
        Assert.True(satir.FarkVarMi);
        Assert.Equal(150m, satir.TutarFarki);
    }

    [Fact]
    public void E21_Sayilan_Sistemden_Azsa_Fark_Negatif_Ve_Tutar_Negatif_Olur()
    {
        var sayim = new StokSayimi(Simdi);
        var satir = sayim.SatirEkle("Ürün", null, Parti(10, 12.5m));

        satir.Say(7);

        Assert.Equal(-3, satir.Fark);
        Assert.Equal(-37.5m, satir.TutarFarki);
    }

    [Fact]
    public void E21_Sayilan_Sistemle_Esitse_Fark_Yoktur()
    {
        var sayim = new StokSayimi(Simdi);
        var satir = sayim.SatirEkle("Ürün", null, Parti(10));

        satir.Say(10);

        Assert.False(satir.FarkVarMi);
        Assert.Equal(0m, satir.TutarFarki);
    }

    [Fact]
    public void E21_Negatif_Sayim_Reddedilir()
    {
        var sayim = new StokSayimi(Simdi);
        var satir = sayim.SatirEkle("Ürün", null, Parti(10));

        Assert.Throws<ArgumentOutOfRangeException>(() => satir.Say(-1));
        Assert.False(satir.SayildiMi);
    }

    [Fact]
    public void E21_Sifir_Sayim_Gecerlidir_Ve_Tum_Miktar_Eksik_Sayilir()
    {
        var sayim = new StokSayimi(Simdi);
        var satir = sayim.SatirEkle("Ürün", null, Parti(4));

        satir.Say(0);

        Assert.True(satir.SayildiMi);
        Assert.Equal(-4, satir.Fark);
    }

    [Fact]
    public void E21_Sayilmayan_Satirda_Fark_Sifirdir_Ve_Sayilmayan_Olarak_Sayilir()
    {
        var sayim = new StokSayimi(Simdi);
        var sayilan = sayim.SatirEkle("A", null, Parti(10, partiNo: "L1"));
        var sayilmayan = sayim.SatirEkle("B", null, Parti(5, partiNo: "L2"));
        sayilan.Say(9);

        Assert.False(sayilmayan.SayildiMi);
        Assert.Equal(0, sayilmayan.Fark);
        Assert.Equal(1, sayim.SayilanSatirSayisi);
        Assert.Equal(1, sayim.SayilmayanSatirSayisi);
        Assert.Equal(1, sayim.FarkliSatirSayisi);
    }

    [Fact]
    public void E21_Sayimi_Temizleme_Satiri_Sayilmamis_Yapar()
    {
        var sayim = new StokSayimi(Simdi);
        var satir = sayim.SatirEkle("Ürün", null, Parti(10));
        satir.Say(3);

        satir.SayimiTemizle();

        Assert.False(satir.SayildiMi);
        Assert.Equal(0, satir.Fark);
    }

    [Fact]
    public void E21_Toplamlar_Fazla_Eksik_Ve_Tutar_Farkini_Birlestirir()
    {
        var sayim = new StokSayimi(Simdi);
        sayim.SatirEkle("A", null, Parti(10, 10m, "L1")).Say(15);
        sayim.SatirEkle("B", null, Parti(10, 20m, "L2")).Say(6);

        Assert.Equal(5, sayim.ToplamFazla);
        Assert.Equal(4, sayim.ToplamEksik);
        Assert.Equal(5 * 10m - 4 * 20m, sayim.TutarFarki);
    }

    [Fact]
    public void E21_Ayni_Parti_Ikinci_Kez_Eklenemez()
    {
        var sayim = new StokSayimi(Simdi);
        var parti = Parti(10);
        sayim.SatirEkle("Ürün", null, parti);

        Assert.Throws<InvalidOperationException>(() => sayim.SatirEkle("Ürün", null, parti));
    }

    [Fact]
    public void E21_Listede_Olmayan_Parti_Sayilamaz()
    {
        var sayim = new StokSayimi(Simdi);

        Assert.Throws<InvalidOperationException>(() => sayim.Say(Guid.NewGuid(), 3));
    }

    [Fact]
    public void E21_Bos_Urun_Adi_Reddedilir()
    {
        var sayim = new StokSayimi(Simdi);

        Assert.Throws<ArgumentException>(() => sayim.SatirEkle("  ", null, Parti()));
    }

    [Fact]
    public void E21_Cok_Uzun_Sayan_Kullanici_Adi_Reddedilir()
    {
        Assert.Throws<ArgumentException>(() => new StokSayimi(Simdi, new string('a', StokSayimi.SayanKullaniciAdiEnFazlaUzunluk + 1)));
    }
}
