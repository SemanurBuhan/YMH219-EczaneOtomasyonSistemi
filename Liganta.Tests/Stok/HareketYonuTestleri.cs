using Liganta.Core.Kimlik;
using Liganta.Core.Sayim;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Stok;

public class HareketYonuTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);

    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();

    private static StokHareketi Hareket(StokHareketTuru tur, int miktar = 3)
        => new(Guid.NewGuid(), null, tur, miktar, Simdi);

    public static TheoryData<StokHareketTuru, HareketYonu> TurYonleri => new()
    {
        { StokHareketTuru.MalKabul, HareketYonu.Giris },
        { StokHareketTuru.IadeAlma, HareketYonu.Giris },
        { StokHareketTuru.SayimFazlasi, HareketYonu.Giris },
        { StokHareketTuru.TakasGirisi, HareketYonu.Giris },
        { StokHareketTuru.Satis, HareketYonu.Cikis },
        { StokHareketTuru.Imha, HareketYonu.Cikis },
        { StokHareketTuru.TakasCikisi, HareketYonu.Cikis },
        { StokHareketTuru.SayimEksigi, HareketYonu.Cikis }
    };

    [Theory]
    [MemberData(nameof(TurYonleri))]
    public void F39_Her_Turun_Yonu_Ve_Isareti_Dogrudur(StokHareketTuru tur, HareketYonu yon)
    {
        Assert.Equal(yon, tur.Yon());
        Assert.Equal((int)yon, tur.Isaret());
        Assert.Equal(yon == HareketYonu.Giris, tur.GirisMi());
        Assert.Equal(yon == HareketYonu.Giris ? 1 : -1, tur.Isaret());
    }

    [Fact]
    public void F39_Tum_Enum_Degerlerinin_Yonu_Tanimlidir_Ve_Sekiz_Tur_Vardir()
    {
        var turler = Enum.GetValues<StokHareketTuru>();

        Assert.Equal(8, turler.Length);
        foreach (var tur in turler)
        {
            Assert.True(tur.Isaret() is 1 or -1, $"{tur} için yön tanımlı olmalı");
            Assert.False(string.IsNullOrWhiteSpace(tur.Ad()));
        }
        Assert.Equal(4, turler.Count(t => t.GirisMi()));
    }

    [Fact]
    public void F39_Tanimsiz_Turun_Yonu_Istenirse_Hata_Verir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((StokHareketTuru)99).Yon());
        Assert.Throws<ArgumentOutOfRangeException>(() => ((StokHareketTuru)99).Isaret());
        Assert.Throws<ArgumentOutOfRangeException>(() => Hareket((StokHareketTuru)99));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-50)]
    [InlineData(int.MinValue)]
    public void F39_Sifir_Ya_Da_Eksi_Miktarli_Hareket_Reddedilir(int miktar)
    {
        foreach (var tur in Enum.GetValues<StokHareketTuru>())
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Hareket(tur, miktar));
        }
    }

    [Fact]
    public void F39_Cikis_Hareketi_Arti_Miktarla_Yazilir_Isaretli_Miktar_Eksidir()
    {
        var satis = Hareket(StokHareketTuru.Satis, 4);

        Assert.Equal(4, satis.Miktar);
        Assert.Equal(-4, satis.IsaretliMiktar);
        Assert.Equal(HareketYonu.Cikis, satis.Yon);
        Assert.False(satis.GirisMi);
    }

    [Fact]
    public void F39_Giris_Hareketi_Isaretli_Miktari_Artidir()
    {
        var kabul = Hareket(StokHareketTuru.MalKabul, 7);

        Assert.Equal(7, kabul.IsaretliMiktar);
        Assert.Equal(HareketYonu.Giris, kabul.Yon);
        Assert.True(kabul.GirisMi);
    }

    [Fact]
    public void F39_Her_Turde_Isaretli_Miktar_Miktar_Carpi_Isarettir()
    {
        foreach (var tur in Enum.GetValues<StokHareketTuru>())
        {
            Assert.Equal(tur.Isaret() * 5, Hareket(tur, 5).IsaretliMiktar);
        }
    }

    [Fact]
    public void F39_Sayim_Farki_Turu_Isaretten_Secilir()
    {
        Assert.Equal(StokHareketTuru.SayimFazlasi, StokHareketTuruUzantilari.SayimFarkiTuru(3));
        Assert.Equal(StokHareketTuru.SayimFazlasi, StokHareketTuruUzantilari.SayimFarkiTuru(1));
        Assert.Equal(StokHareketTuru.SayimEksigi, StokHareketTuruUzantilari.SayimFarkiTuru(-3));
        Assert.Equal(StokHareketTuru.SayimEksigi, StokHareketTuruUzantilari.SayimFarkiTuru(-1));
    }

    [Fact]
    public void F39_Sayim_Farki_Sifirsa_Hata_Verir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StokHareketTuruUzantilari.SayimFarkiTuru(0));
    }

    private StokSayimServisi SayimServisiKur()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        return new StokSayimServisi(_urunler, _stok, new SabitSaat(Simdi), oturum, new OturumYetkiDenetleyicisi(oturum), new SahteDenetimKaydedici());
    }

    private StokPartisi PartiEkle(int miktar, string partiNo = "L1")
    {
        var urun = _urunler.Urunler.FirstOrDefault();
        if (urun is null)
        {
            urun = new IlacDisiUrun("Alfa", new Barkod("8699504010015"), 100m, 20, 0, UrunKategorisi.Diger);
            _urunler.Urunler.Add(urun);
        }
        var parti = new StokPartisi(urun.Id, partiNo, new DateOnly(2027, 12, 31), miktar, 50m, new DateTime(2026, 1, 1));
        _stok.Partiler.Add(parti);
        return parti;
    }

    [Fact]
    public async Task E21_Sayim_Fazla_Cikarsa_SayimFazlasi_Turu_Ve_Arti_Miktar_Yazilir()
    {
        var parti = PartiEkle(10);
        var servis = SayimServisiKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 14);

        await servis.SayimiUygulaAsync(sayim);

        var hareket = Assert.Single(_stok.Hareketler);
        Assert.Equal(StokHareketTuru.SayimFazlasi, hareket.Tur);
        Assert.Equal(4, hareket.Miktar);
        Assert.Equal(4, hareket.IsaretliMiktar);
    }

    [Fact]
    public async Task E21_Sayim_Eksik_Cikarsa_SayimEksigi_Turu_Ve_Arti_Miktar_Yazilir()
    {
        var parti = PartiEkle(10);
        var servis = SayimServisiKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 7);

        await servis.SayimiUygulaAsync(sayim);

        var hareket = Assert.Single(_stok.Hareketler);
        Assert.Equal(StokHareketTuru.SayimEksigi, hareket.Tur);
        Assert.Equal(3, hareket.Miktar);
        Assert.Equal(-3, hareket.IsaretliMiktar);
    }

    [Fact]
    public async Task E21_Sayim_Farki_Olmayan_Parti_Icin_Hareket_Yazilmaz()
    {
        var parti = PartiEkle(10);
        var servis = SayimServisiKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 10);

        await servis.SayimiUygulaAsync(sayim);

        Assert.Empty(_stok.Hareketler);
    }

    [Fact]
    public async Task E21_Ayni_Sayimda_Fazla_Ve_Eksik_Partiler_Ayri_Turlerle_Yazilir()
    {
        var fazla = PartiEkle(10, "L1");
        var eksik = PartiEkle(10, "L2");
        var servis = SayimServisiKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(fazla.Id, 12);
        sayim.Say(eksik.Id, 9);

        await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(StokHareketTuru.SayimFazlasi, _stok.Hareketler.Single(h => h.StokPartisiId == fazla.Id).Tur);
        Assert.Equal(StokHareketTuru.SayimEksigi, _stok.Hareketler.Single(h => h.StokPartisiId == eksik.Id).Tur);
        Assert.Equal(1, _stok.Hareketler.Sum(h => h.IsaretliMiktar));
    }
}
