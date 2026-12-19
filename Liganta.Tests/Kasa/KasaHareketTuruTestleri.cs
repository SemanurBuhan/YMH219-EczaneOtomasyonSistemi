using Liganta.Core.Kasalar;
using Liganta.Core.Stok;

namespace Liganta.Tests.Kasa;

public class KasaHareketTuruTestleri
{
    [Theory]
    [InlineData(KasaHareketTuru.NakitSatis, HareketYonu.Giris, true)]
    [InlineData(KasaHareketTuru.KartSatis, HareketYonu.Giris, false)]
    [InlineData(KasaHareketTuru.NakitTahsilat, HareketYonu.Giris, true)]
    [InlineData(KasaHareketTuru.KartTahsilat, HareketYonu.Giris, false)]
    [InlineData(KasaHareketTuru.Masraf, HareketYonu.Cikis, true)]
    [InlineData(KasaHareketTuru.ParaCekme, HareketYonu.Cikis, true)]
    [InlineData(KasaHareketTuru.ParaYatirma, HareketYonu.Giris, true)]
    [InlineData(KasaHareketTuru.SayimFazlasi, HareketYonu.Giris, true)]
    [InlineData(KasaHareketTuru.SayimEksigi, HareketYonu.Cikis, true)]
    public void E21_Her_Kasa_Hareket_Turunun_Yonu_Ve_Nakit_Olmasi_Dogru(KasaHareketTuru tur, HareketYonu yon, bool nakit)
    {
        Assert.Equal(yon, tur.Yon());
        Assert.Equal(nakit, tur.NakitMi());
        Assert.Equal(yon == HareketYonu.Giris, tur.GirisMi());
        Assert.Equal((int)yon, tur.Isaret());
    }

    [Fact]
    public void E21_Tum_Turler_Icin_Yon_Ve_Ad_Tanimli()
    {
        foreach (var tur in Enum.GetValues<KasaHareketTuru>())
        {
            _ = tur.Yon();
            Assert.False(string.IsNullOrWhiteSpace(tur.Ad()));
        }
    }

    [Fact]
    public void E21_Tanimsiz_Tur_Reddedilir()
    {
        var tanimsiz = (KasaHareketTuru)99;

        Assert.Throws<ArgumentOutOfRangeException>(() => tanimsiz.Yon());
        Assert.Throws<ArgumentOutOfRangeException>(() => tanimsiz.NakitMi());
    }

    [Fact]
    public void E21_Sayim_Farki_Turu_Isaretten_Secilir_Ve_Sifir_Reddedilir()
    {
        Assert.Equal(KasaHareketTuru.SayimFazlasi, KasaHareketTuruUzantilari.SayimFarkiTuru(5m));
        Assert.Equal(KasaHareketTuru.SayimEksigi, KasaHareketTuruUzantilari.SayimFarkiTuru(-5m));
        Assert.Throws<ArgumentOutOfRangeException>(() => KasaHareketTuruUzantilari.SayimFarkiTuru(0m));
    }

    [Fact]
    public void E21_Yalniz_Masrafta_Aciklama_Zorunlu()
    {
        foreach (var tur in Enum.GetValues<KasaHareketTuru>())
        {
            Assert.Equal(tur == KasaHareketTuru.Masraf, tur.AciklamaZorunluMu());
        }
    }
}
