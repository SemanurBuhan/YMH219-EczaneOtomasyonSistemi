using Liganta.Core.Kasalar;

namespace Liganta.Tests.Kasa;

public class KasaOturumuTestleri
{
    private static readonly DateTime Acilis = new(2026, 12, 19, 6, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Sonra = Acilis.AddHours(2);
    private static readonly Guid Kullanici = Guid.NewGuid();

    private static KasaOturumu Oturum(decimal acilisNakdi = 100m) => new(acilisNakdi, Kullanici, Acilis);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    [InlineData(0.004)]
    public void E21_Tutar_Sifir_Ya_Da_Eksi_Reddedilir(double tutar)
    {
        var oturum = Oturum();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => oturum.HareketEkle(KasaHareketTuru.ParaYatirma, (decimal)tutar, Sonra, Kullanici));
        Assert.Empty(oturum.Hareketler);
    }

    [Fact]
    public void E21_Masrafta_Aciklama_Zorunlu()
    {
        var oturum = Oturum();

        Assert.Throws<KasaHatasi>(() => oturum.HareketEkle(KasaHareketTuru.Masraf, 10m, Sonra, Kullanici));
        Assert.Throws<KasaHatasi>(() => oturum.HareketEkle(KasaHareketTuru.Masraf, 10m, Sonra, Kullanici, "   "));
        Assert.Empty(oturum.Hareketler);
    }

    [Fact]
    public void E21_Masraf_Aciklamasi_Kirpilir_Ve_Kaydedilir()
    {
        var oturum = Oturum();

        var hareket = oturum.HareketEkle(KasaHareketTuru.Masraf, 10m, Sonra, Kullanici, "  kargo ücreti ");

        Assert.Equal("kargo ücreti", hareket.Aciklama);
    }

    [Fact]
    public void E21_Satis_Hareketi_Satis_Kimligi_Olmadan_Yazilmaz()
    {
        var oturum = Oturum();

        Assert.Throws<ArgumentException>(() => oturum.HareketEkle(KasaHareketTuru.NakitSatis, 10m, Sonra, Kullanici));
        Assert.Throws<ArgumentException>(() => oturum.HareketEkle(KasaHareketTuru.KartSatis, 10m, Sonra, Kullanici));
        Assert.Empty(oturum.Hareketler);
    }

    [Fact]
    public void E21_Satis_Disi_Hareket_Satisa_Baglanamaz()
    {
        var oturum = Oturum();

        Assert.Throws<ArgumentException>(
            () => oturum.HareketEkle(KasaHareketTuru.Masraf, 10m, Sonra, Kullanici, "x", Guid.NewGuid()));
    }

    [Fact]
    public void E21_Bos_Guid_Satis_Kimligi_Reddedilir()
    {
        var oturum = Oturum();

        Assert.Throws<ArgumentException>(
            () => oturum.HareketEkle(KasaHareketTuru.NakitSatis, 10m, Sonra, Kullanici, null, Guid.Empty));
    }

    [Fact]
    public void E21_Yalniz_Tahsilat_Cari_Hesaba_Baglanir()
    {
        var oturum = Oturum();

        Assert.Throws<ArgumentException>(
            () => oturum.HareketEkle(KasaHareketTuru.ParaYatirma, 10m, Sonra, Kullanici, null, null, Guid.NewGuid()));
        var tahsilat = oturum.HareketEkle(KasaHareketTuru.NakitTahsilat, 10m, Sonra, Kullanici, null, null, Guid.NewGuid());
        Assert.NotNull(tahsilat.CariHesapId);
    }

    [Fact]
    public void E21_Kullanicisiz_Hareket_Reddedilir()
    {
        var oturum = Oturum();

        Assert.Throws<ArgumentException>(
            () => oturum.HareketEkle(KasaHareketTuru.ParaYatirma, 10m, Sonra, Guid.Empty));
    }

    [Fact]
    public void E21_Kapanmis_Kasa_Gunune_Hareket_Yazilamaz()
    {
        var oturum = Oturum();
        oturum.Kapat(100m, null, Sonra, Kullanici);

        var hata = Assert.Throws<KasaHatasi>(() => oturum.HareketEkle(KasaHareketTuru.ParaYatirma, 10m, Sonra, Kullanici));

        Assert.Contains("kapatıldı", hata.Message);
        Assert.Empty(oturum.Hareketler);
    }

    [Fact]
    public void E21_Kapanmis_Kasa_Ikinci_Kez_Kapatilamaz()
    {
        var oturum = Oturum();
        oturum.Kapat(100m, null, Sonra, Kullanici);

        Assert.Throws<KasaHatasi>(() => oturum.Kapat(100m, null, Sonra, Kullanici));
    }

    [Theory]
    [InlineData(KasaHareketTuru.SayimFazlasi)]
    [InlineData(KasaHareketTuru.SayimEksigi)]
    public void E21_Sayim_Farki_Elle_Yazilamaz(KasaHareketTuru tur)
    {
        var oturum = Oturum();

        var hata = Assert.Throws<KasaHatasi>(() => oturum.HareketEkle(tur, 5m, Sonra, Kullanici));

        Assert.Contains("elle yazılmaz", hata.Message);
    }

    [Fact]
    public void E21_Ayni_Satis_Kasaya_Iki_Kez_Yazilmaz()
    {
        var oturum = Oturum();
        var satisId = Guid.NewGuid();
        oturum.HareketEkle(KasaHareketTuru.NakitSatis, 50m, Sonra, Kullanici, null, satisId);

        Assert.Throws<KasaHatasi>(() => oturum.HareketEkle(KasaHareketTuru.NakitSatis, 50m, Sonra, Kullanici, null, satisId));
        Assert.Single(oturum.Hareketler);
    }

    [Fact]
    public void E21_Ayni_Satisin_Nakit_Ve_Kart_Ayri_Hareket_Olur()
    {
        var oturum = Oturum();
        var satisId = Guid.NewGuid();

        oturum.HareketEkle(KasaHareketTuru.NakitSatis, 30m, Sonra, Kullanici, null, satisId);
        oturum.HareketEkle(KasaHareketTuru.KartSatis, 70m, Sonra, Kullanici, null, satisId);

        Assert.Equal(2, oturum.Hareketler.Count);
        Assert.True(oturum.SatisYazildiMi(satisId));
    }

    [Fact]
    public void E21_Acilistan_Once_Hareket_Yazilamaz()
    {
        var oturum = Oturum();

        Assert.Throws<KasaHatasi>(() => oturum.HareketEkle(KasaHareketTuru.ParaYatirma, 10m, Acilis.AddMinutes(-1), Kullanici));
    }

    [Fact]
    public void E21_Beklenen_Nakit_Acilis_Arti_Nakit_Girisler_Eksi_Nakit_Cikislar()
    {
        var oturum = Oturum(100m);
        oturum.HareketEkle(KasaHareketTuru.NakitSatis, 200m, Sonra, Kullanici, null, Guid.NewGuid());
        oturum.HareketEkle(KasaHareketTuru.NakitTahsilat, 50m, Sonra, Kullanici);
        oturum.HareketEkle(KasaHareketTuru.ParaYatirma, 25m, Sonra, Kullanici);
        oturum.HareketEkle(KasaHareketTuru.Masraf, 30m, Sonra, Kullanici, "kargo");
        oturum.HareketEkle(KasaHareketTuru.ParaCekme, 40m, Sonra, Kullanici);
        oturum.HareketEkle(KasaHareketTuru.KartSatis, 500m, Sonra, Kullanici, null, Guid.NewGuid());
        oturum.HareketEkle(KasaHareketTuru.KartTahsilat, 60m, Sonra, Kullanici);

        Assert.Equal(100m + 200m + 50m + 25m - 30m - 40m, oturum.BeklenenNakit);
        Assert.Equal(305m, oturum.BeklenenNakit);
        Assert.Equal(560m, oturum.KartToplami);
        Assert.Equal(305m, oturum.KasadakiNakit);
    }

    [Fact]
    public void E21_Kasadaki_Nakitten_Fazla_Nakit_Cikarilamaz()
    {
        var oturum = Oturum(100m);

        var hata = Assert.Throws<KasaHatasi>(() => oturum.HareketEkle(KasaHareketTuru.ParaCekme, 100.01m, Sonra, Kullanici));

        Assert.Contains("₺100,00", hata.Message);
        Assert.Contains("₺100,01", hata.Message);
        oturum.HareketEkle(KasaHareketTuru.ParaCekme, 100m, Sonra, Kullanici);
        Assert.Equal(0m, oturum.KasadakiNakit);
    }

    [Fact]
    public void E21_Kasa_Sifirken_Masraf_Cikarilamaz()
    {
        var oturum = Oturum(0m);

        Assert.Throws<KasaHatasi>(() => oturum.HareketEkle(KasaHareketTuru.Masraf, 1m, Sonra, Kullanici, "kargo"));
    }

    [Fact]
    public void E21_Kartli_Odeme_Kasadaki_Nakiti_Etkilemez()
    {
        var oturum = Oturum(0m);
        oturum.HareketEkle(KasaHareketTuru.KartSatis, 500m, Sonra, Kullanici, null, Guid.NewGuid());

        Assert.Equal(0m, oturum.KasadakiNakit);
        Assert.Equal(500m, oturum.KartToplami);
    }

    [Theory]
    [InlineData(-1)]
    public void E21_Eksi_Acilis_Nakdi_Reddedilir(double tutar)
    {
        Assert.Throws<KasaHatasi>(() => Oturum((decimal)tutar));
    }

    [Fact]
    public void E21_Acan_Kullanici_Bos_Olamaz()
    {
        Assert.Throws<ArgumentException>(() => new KasaOturumu(0m, Guid.Empty, Acilis));
    }

    [Fact]
    public void E21_Onceki_Gunden_Kalan_Acik_Kasa_Taninir()
    {
        var oturum = Oturum();

        Assert.True(oturum.OncekiGundenKaldiMi(new DateOnly(2026, 12, 20)));
        Assert.False(oturum.OncekiGundenKaldiMi(new DateOnly(2026, 12, 19)));
        oturum.Kapat(100m, null, Sonra, Kullanici);
        Assert.False(oturum.OncekiGundenKaldiMi(new DateOnly(2026, 12, 20)));
    }
}
