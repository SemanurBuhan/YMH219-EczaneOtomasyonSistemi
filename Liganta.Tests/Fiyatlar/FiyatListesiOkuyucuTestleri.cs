using Liganta.Core.Fiyatlar;

namespace Liganta.Tests.Fiyatlar;

public class FiyatListesiOkuyucuTestleri
{
    private const string Barkod13 = "8699504010015";
    private const string Barkod8 = "96385074";

    private static FiyatListesiOkumaSonucu Oku(string metin) => new FiyatListesiOkuyucu().Oku(metin);

    [Fact]
    public void E17_Baslik_Satiri_Atlanir()
    {
        var sonuc = Oku($"Barkod;Ad;Fiyat\n{Barkod13};Krem;120,50");

        var satir = Assert.Single(sonuc.Satirlar);
        Assert.Equal(Barkod13, satir.Barkod.Deger);
        Assert.False(sonuc.HataVarMi);
    }

    [Fact]
    public void E17_Baslik_Yoksa_Ilk_Satir_Veri_Olarak_Okunur()
    {
        var sonuc = Oku($"{Barkod13};Krem;120,50");

        Assert.Single(sonuc.Satirlar);
    }

    [Fact]
    public void E17_Virgullu_Fiyat_Okunur()
    {
        var sonuc = Oku($"{Barkod13};Krem;120,50");

        Assert.Equal(120.50m, Assert.Single(sonuc.Satirlar).YeniFiyat);
    }

    [Fact]
    public void E17_Noktali_Fiyat_Okunur()
    {
        var sonuc = Oku($"{Barkod13};Krem;120.50");

        Assert.Equal(120.50m, Assert.Single(sonuc.Satirlar).YeniFiyat);
    }

    [Fact]
    public void E17_Ad_Alani_Olmayan_Iki_Alanli_Satir_Okunur()
    {
        var sonuc = Oku($"{Barkod13};99,90");

        var satir = Assert.Single(sonuc.Satirlar);
        Assert.Equal(99.90m, satir.YeniFiyat);
        Assert.Null(satir.UrunAdi);
    }

    [Fact]
    public void E17_Bos_Satirlar_Atlanir_Hata_Sayilmaz()
    {
        var sonuc = Oku($"\n\n{Barkod13};Krem;10\n   \n{Barkod8};Sabun;5\n");

        Assert.Equal(2, sonuc.Satirlar.Count);
        Assert.False(sonuc.HataVarMi);
    }

    [Fact]
    public void E17_Tek_Alanli_Satir_Hata_Listesine_Satir_Numarasiyla_Duser()
    {
        var sonuc = Oku($"{Barkod13};Krem;10\n{Barkod8}");

        Assert.Single(sonuc.Satirlar);
        var hata = Assert.Single(sonuc.Hatalar);
        Assert.Equal(2, hata.SatirNo);
        Assert.Equal(Barkod8, hata.Satir);
    }

    [Fact]
    public void E17_Gecersiz_Barkod_Hata_Listesine_Satir_Numarasiyla_Duser()
    {
        var sonuc = Oku($"{Barkod13};Krem;10\n{Barkod13};Krem;10\n8699504010016;Hatali;5");

        var hata = Assert.Single(sonuc.Hatalar);
        Assert.Equal(3, hata.SatirNo);
        Assert.Contains("8699504010016", hata.Neden);
    }

    [Fact]
    public void E17_Gecersiz_Fiyat_Hata_Listesine_Satir_Numarasiyla_Duser()
    {
        var sonuc = Oku($"{Barkod13};Krem;abc\n{Barkod8};Sabun;5");

        var hata = Assert.Single(sonuc.Hatalar);
        Assert.Equal(1, hata.SatirNo);
        Assert.Single(sonuc.Satirlar);
    }

    [Fact]
    public void E17_Negatif_Fiyat_Hata_Olur()
    {
        var sonuc = Oku($"{Barkod13};Krem;-5");

        Assert.Empty(sonuc.Satirlar);
        Assert.Single(sonuc.Hatalar);
    }

    [Fact]
    public void E17_Binlik_Ayiricili_Karisik_Fiyat_Hata_Olur()
    {
        var sonuc = Oku($"{Barkod13};Krem;1.234,50");

        Assert.Empty(sonuc.Satirlar);
        Assert.Single(sonuc.Hatalar);
    }

    [Fact]
    public void E17_Ayni_Barkod_Iki_Kez_Gelince_Son_Satir_Gecer()
    {
        var sonuc = Oku($"{Barkod13};Krem;10\n{Barkod8};Sabun;5\n{Barkod13};Krem;15");

        Assert.Equal(2, sonuc.Satirlar.Count);
        Assert.Equal(15m, sonuc.Satirlar.Single(s => s.Barkod.Deger == Barkod13).YeniFiyat);
    }

    [Fact]
    public void E17_13_Ve_14_Haneli_Ayni_Barkod_Tek_Urun_Sayilir()
    {
        var sonuc = Oku($"{Barkod13};Krem;10\n0{Barkod13};Krem;12");

        var satir = Assert.Single(sonuc.Satirlar);
        Assert.Equal(12m, satir.YeniFiyat);
    }

    [Fact]
    public void E17_Tirnakli_Alanlar_Temizlenir()
    {
        var sonuc = Oku($"\"{Barkod13}\";\"Krem\";\"10,5\"");

        var satir = Assert.Single(sonuc.Satirlar);
        Assert.Equal("Krem", satir.UrunAdi);
        Assert.Equal(10.5m, satir.YeniFiyat);
    }

    [Fact]
    public void E17_Null_Metin_ArgumentNullException_Verir()
    {
        Assert.Throws<ArgumentNullException>(() => new FiyatListesiOkuyucu().Oku((string)null!));
    }

    [Fact]
    public void E17_Bos_Metin_Bos_Sonuc_Verir()
    {
        var sonuc = Oku(string.Empty);

        Assert.Empty(sonuc.Satirlar);
        Assert.False(sonuc.HataVarMi);
    }
}
