using Liganta.Core.Cariler;

namespace Liganta.Tests.Cariler;

public class CariHesapTestleri
{
    private static readonly DateTime Acilis = new(2026, 12, 19, 6, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Sonra = Acilis.AddHours(1);
    private static readonly Guid Kullanici = Guid.NewGuid();

    private static CariHesap Hasta(decimal limit = CariHesap.VarsayilanHastaKrediLimiti) => CariHesap.HastaIcin(Guid.NewGuid(), Acilis, limit);

    private static CariHesap Kurum(decimal? limit = null) => CariHesap.KurumIcin("SGK Diyarbakır", Acilis, limit);

    private static CariHareket Borc(CariHesap hesap, decimal tutar)
        => hesap.HareketEkle(hesap.Tur == CariHesapTuru.Hasta ? CariHareketTuru.VeresiyeSatis : CariHareketTuru.KurumSatisi, tutar, Sonra, Kullanici, null, Guid.NewGuid());

    [Fact]
    public void F43_Hasta_Hesabi_Varsayilan_Limit_Iki_Bin_Lira_Ve_Aktif_Acilir()
    {
        var hesap = CariHesap.HastaIcin(Guid.NewGuid(), Acilis);

        Assert.Equal(2000m, hesap.KrediLimiti);
        Assert.Equal(0m, hesap.Bakiye);
        Assert.True(hesap.Aktif);
        Assert.Equal(CariHesapTuru.Hasta, hesap.Tur);
        Assert.False(hesap.BorcluMu);
    }

    [Fact]
    public void F43_Hasta_Hesabi_Hasta_Kimligi_Olmadan_Acilmaz()
    {
        Assert.Throws<ArgumentException>(() => CariHesap.HastaIcin(Guid.Empty, Acilis));
    }

    [Fact]
    public void F43_Kurum_Hesabinda_Limit_Bos_Ise_Sinirsizdir()
    {
        var hesap = Kurum();

        Assert.Null(hesap.KrediLimiti);
        Assert.Null(hesap.KalanLimit);
        Borc(hesap, 5_000_000m);
        Assert.Equal(5_000_000m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Kurum_Adi_Dogrulanir_Ve_Bosluklar_Temizlenir()
    {
        Assert.Throws<CariHatasi>(() => CariHesap.KurumIcin("A", Acilis));
        Assert.Throws<CariHatasi>(() => CariHesap.KurumIcin("  ", Acilis));
        Assert.Throws<CariHatasi>(() => CariHesap.KurumIcin(new string('a', CariHesap.KurumAdiEnFazlaUzunluk + 1), Acilis));
        Assert.Equal("Özel Sağlık Sigortası", CariHesap.KurumIcin("  Özel   Sağlık Sigortası ", Acilis).KurumAdi);
    }

    [Fact]
    public void F43_Limit_Asilirsa_Borc_Reddedilir_Ve_Bakiye_Degismez()
    {
        var hesap = Hasta(2000m);
        Borc(hesap, 1500m);

        var hata = Assert.Throws<CariHatasi>(() => Borc(hesap, 500.01m));

        Assert.Equal(1500m, hesap.Bakiye);
        Assert.Contains("₺2.000,00", hata.Message);
        Assert.Contains("₺1.500,00", hata.Message);
        Assert.Contains("₺500,00", hata.Message);
    }

    [Fact]
    public void F43_Limit_Tam_Dolarsa_Borc_Kabul_Edilir()
    {
        var hesap = Hasta(2000m);

        Borc(hesap, 2000m);

        Assert.Equal(2000m, hesap.Bakiye);
        Assert.Equal(0m, hesap.KalanLimit);
        Assert.False(hesap.BorcYazilabilirMi(0.01m));
    }

    [Fact]
    public void F43_Sifir_Limit_Veresiyeyi_Kapatir()
    {
        var hesap = Hasta(0m);

        Assert.Throws<CariHatasi>(() => Borc(hesap, 0.01m));
        Assert.False(hesap.BorcYazilabilirMi(1m));
        Assert.Equal(0m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Hasta_Limiti_Bos_Birakilamaz_Ama_Sifirlanabilir()
    {
        var hesap = Hasta();

        Assert.Throws<CariHatasi>(() => hesap.KrediLimitiDegistir(null));
        hesap.KrediLimitiDegistir(0m);
        Assert.Equal(0m, hesap.KrediLimiti);
        hesap.KrediLimitiDegistir(750.555m);
        Assert.Equal(750.56m, hesap.KrediLimiti);
    }

    [Fact]
    public void F43_Eksi_Limit_Reddedilir()
    {
        Assert.Throws<CariHatasi>(() => Hasta(-1m));
        Assert.Throws<CariHatasi>(() => Hasta().KrediLimitiDegistir(-0.01m));
        Assert.Throws<CariHatasi>(() => Kurum(-5m));
    }

    [Fact]
    public void F43_Kurum_Limiti_Sonradan_Konup_Kaldirilabilir()
    {
        var hesap = Kurum();

        hesap.KrediLimitiDegistir(1000m);
        Assert.Throws<CariHatasi>(() => Borc(hesap, 1000.01m));
        hesap.KrediLimitiDegistir(null);
        Borc(hesap, 1000.01m);
        Assert.Equal(1000.01m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Tahsilat_Borctan_Fazla_Olamaz()
    {
        var hesap = Hasta();
        Borc(hesap, 100m);

        var hata = Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.Tahsilat, 100.01m, Sonra, Kullanici));

        Assert.Equal(100m, hesap.Bakiye);
        Assert.Contains("borçtan fazla", hata.Message);
        Assert.Contains("₺100,00", hata.Message);
    }

    [Fact]
    public void F43_Borcu_Olmayan_Hesaba_Tahsilat_Yazilamaz_Bakiye_Eksiye_Dusmez()
    {
        var hesap = Hasta();

        Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.Tahsilat, 1m, Sonra, Kullanici));

        Assert.Equal(0m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Satis_Iadesi_Borctan_Fazla_Olamaz()
    {
        var hesap = Hasta();
        Borc(hesap, 50m);

        Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.SatisIadesi, 60m, Sonra, Kullanici, null, Guid.NewGuid()));

        hesap.HareketEkle(CariHareketTuru.SatisIadesi, 50m, Sonra, Kullanici, null, Guid.NewGuid());
        Assert.Equal(0m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Tam_Tahsilat_Bakiyeyi_Sifirlar()
    {
        var hesap = Hasta();
        Borc(hesap, 123.45m);

        hesap.HareketEkle(CariHareketTuru.Tahsilat, 123.45m, Sonra, Kullanici);

        Assert.Equal(0m, hesap.Bakiye);
        Assert.False(hesap.BorcluMu);
    }

    [Fact]
    public void F43_Pasif_Hesaba_Borc_Yazilmaz_Ama_Tahsilat_Yazilir()
    {
        var hesap = Hasta();
        Borc(hesap, 100m);
        hesap.Pasiflestir();

        var hata = Assert.Throws<CariHatasi>(() => Borc(hesap, 10m));
        hesap.HareketEkle(CariHareketTuru.Tahsilat, 40m, Sonra, Kullanici);

        Assert.Contains("pasif", hata.Message);
        Assert.False(hesap.BorcYazilabilirMi(1m));
        Assert.Equal(60m, hesap.Bakiye);
        hesap.Aktiflestir();
        Borc(hesap, 10m);
        Assert.Equal(70m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Veresiye_Satis_Kurum_Hesabina_Yazilmaz()
    {
        var kurum = Kurum();

        var hata = Assert.Throws<CariHatasi>(() => kurum.HareketEkle(CariHareketTuru.VeresiyeSatis, 10m, Sonra, Kullanici, null, Guid.NewGuid()));

        Assert.Contains("kurum", hata.Message);
        Assert.Equal(0m, kurum.Bakiye);
    }

    [Fact]
    public void F43_Kurum_Satisi_Hasta_Hesabina_Yazilmaz()
    {
        var hasta = Hasta();

        Assert.Throws<CariHatasi>(() => hasta.HareketEkle(CariHareketTuru.KurumSatisi, 10m, Sonra, Kullanici, null, Guid.NewGuid()));
        Assert.Equal(0m, hasta.Bakiye);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void F43_Tutar_Sifir_Ya_Da_Eksi_Reddedilir(double tutar)
    {
        var hesap = Hasta();

        Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.Tahsilat, (decimal)tutar, Sonra, Kullanici));
        Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.VeresiyeSatis, (decimal)tutar, Sonra, Kullanici, null, Guid.NewGuid()));
    }

    [Fact]
    public void F43_Satis_Hareketi_Satis_Kimligi_Olmadan_Yazilmaz_Tahsilat_Satisa_Baglanmaz()
    {
        var hesap = Hasta();
        Borc(hesap, 100m);

        Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.VeresiyeSatis, 10m, Sonra, Kullanici));
        Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.Tahsilat, 10m, Sonra, Kullanici, null, Guid.NewGuid()));
        Assert.Equal(100m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Kullanicisiz_Hareket_Reddedilir()
    {
        Assert.Throws<ArgumentException>(() => Hasta().HareketEkle(CariHareketTuru.Tahsilat, 1m, Sonra, Guid.Empty));
    }

    [Theory]
    [InlineData(CariHareketTuru.VeresiyeSatis, CariYon.Borc)]
    [InlineData(CariHareketTuru.KurumSatisi, CariYon.Borc)]
    [InlineData(CariHareketTuru.Tahsilat, CariYon.Alacak)]
    [InlineData(CariHareketTuru.SatisIadesi, CariYon.Alacak)]
    public void F43_Hareket_Turunun_Yonu_Dogru(CariHareketTuru tur, CariYon yon)
    {
        Assert.Equal(yon, tur.Yon());
        Assert.Equal(yon == CariYon.Borc, tur.BorcMu());
        Assert.Equal((int)yon, tur.Isaret());
    }

    [Fact]
    public void F43_Hareketin_Borc_Alacak_Ve_Isaretli_Tutari_Turden_Cikar()
    {
        var hesap = Hasta();
        var borc = Borc(hesap, 80m);
        var alacak = hesap.HareketEkle(CariHareketTuru.Tahsilat, 30m, Sonra, Kullanici);

        Assert.Equal(80m, borc.Borc);
        Assert.Equal(0m, borc.Alacak);
        Assert.Equal(80m, borc.IsaretliTutar);
        Assert.Equal(0m, alacak.Borc);
        Assert.Equal(30m, alacak.Alacak);
        Assert.Equal(-30m, alacak.IsaretliTutar);
    }

    [Fact]
    public void F43_Bakiye_Hareketlerin_Isaretli_Toplamina_Esittir()
    {
        var hesap = Kurum();
        var hareketler = new List<CariHareket>
        {
            Borc(hesap, 1000m),
            Borc(hesap, 250.75m),
            hesap.HareketEkle(CariHareketTuru.Tahsilat, 400m, Sonra, Kullanici),
            hesap.HareketEkle(CariHareketTuru.SatisIadesi, 50.25m, Sonra, Kullanici, null, Guid.NewGuid()),
            Borc(hesap, 10m)
        };

        Assert.Equal(hareketler.Sum(h => h.IsaretliTutar), hesap.Bakiye);
        Assert.Equal(810.5m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Reddedilen_Hareketler_Bakiyeyi_Oynatmaz()
    {
        var hesap = Hasta(100m);
        var hareketler = new List<CariHareket> { Borc(hesap, 60m) };

        Assert.Throws<CariHatasi>(() => Borc(hesap, 50m));
        Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.Tahsilat, 61m, Sonra, Kullanici));
        hareketler.Add(hesap.HareketEkle(CariHareketTuru.Tahsilat, 10m, Sonra, Kullanici));

        Assert.Equal(hareketler.Sum(h => h.IsaretliTutar), hesap.Bakiye);
        Assert.Equal(50m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Kalan_Limit_Limitten_Borcu_Cikarir_Ve_Eksiye_Dusmez()
    {
        var hesap = Hasta(500m);
        Borc(hesap, 120m);
        Assert.Equal(380m, hesap.KalanLimit);

        hesap.KrediLimitiDegistir(100m);

        Assert.Equal(0m, hesap.KalanLimit);
        Assert.True(hesap.BorcluMu);
    }

    [Fact]
    public void F43_Limit_Dusurulunce_Mevcut_Borc_Silinmez_Ama_Yeni_Borc_Yazilmaz()
    {
        var hesap = Hasta(500m);
        Borc(hesap, 300m);
        hesap.KrediLimitiDegistir(200m);

        Assert.Throws<CariHatasi>(() => Borc(hesap, 1m));
        Assert.Equal(300m, hesap.Bakiye);
        hesap.HareketEkle(CariHareketTuru.Tahsilat, 150m, Sonra, Kullanici);
        Borc(hesap, 50m);
        Assert.Equal(200m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Kurus_Yuvarlama_Tutari_Iki_Haneye_Indirir()
    {
        var hesap = Hasta();

        var hareket = Borc(hesap, 10.005m);

        Assert.Equal(10.01m, hareket.Tutar);
        Assert.Equal(10.01m, hesap.Bakiye);
    }

    [Fact]
    public void F43_Para_Mesajlari_Turkce_Bicimde_Yazilir()
    {
        var hesap = Hasta(2000m);
        Borc(hesap, 1234.56m);

        var hata = Assert.Throws<CariHatasi>(() => Borc(hesap, 800m));

        Assert.Contains("₺1.234,56", hata.Message);
        Assert.Contains("₺765,44", hata.Message);
    }

    [Fact]
    public void F43_Kurum_Adi_Hasta_Hesabinda_Degistirilemez()
    {
        Assert.Throws<CariHatasi>(() => Hasta().KurumAdiDegistir("Yeni Ad"));
        var kurum = Kurum();
        kurum.KurumAdiDegistir("Özel Sigorta");
        Assert.Equal("Özel Sigorta", kurum.KurumAdi);
    }

    [Fact]
    public void F43_Aciklama_Cok_Uzunsa_Reddedilir()
    {
        var hesap = Hasta();

        Assert.Throws<CariHatasi>(() => hesap.HareketEkle(CariHareketTuru.Tahsilat, 1m, Sonra, Kullanici, new string('x', CariHareket.AciklamaEnFazlaUzunluk + 1)));
    }
}
