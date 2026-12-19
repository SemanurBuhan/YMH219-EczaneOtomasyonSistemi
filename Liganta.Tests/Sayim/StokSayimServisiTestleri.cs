using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Core.Sayim;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Sayim;

public class StokSayimServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 17, 10, 0, 0);

    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    private StokSayimServisi ServisKur(Rol rol = Rol.Kalfa)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new StokSayimServisi(_urunler, _stok, new SabitSaat(Simdi), oturum, new OturumYetkiDenetleyicisi(oturum), _denetim);
    }

    private IlacDisiUrun UrunEkle(string ad, string onEk)
    {
        var urun = new IlacDisiUrun(ad, new Barkod(onEk + Barkod.KontrolHanesiHesapla(onEk)), 100m, 20, 0, UrunKategorisi.Diger);
        _urunler.Urunler.Add(urun);
        return urun;
    }

    private StokPartisi PartiEkle(Urun urun, string partiNo, int miktar, decimal alis = 50m, int yil = 2027)
    {
        var parti = new StokPartisi(urun.Id, partiNo, new DateOnly(yil, 12, 31), miktar, alis, new DateTime(2026, 1, 1));
        _stok.Partiler.Add(parti);
        return parti;
    }

    [Fact]
    public async Task E21_Sayim_Baslat_Stoktaki_Her_Partiyi_Listeler_Bos_Partileri_Almaz()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        PartiEkle(urun, "L1", 10);
        PartiEkle(urun, "L2", 0);
        PartiEkle(urun, "L3", 5, yil: 2028);
        var servis = ServisKur();

        var sayim = await servis.SayimBaslatAsync();

        Assert.Equal(["L1", "L3"], sayim.Satirlar.Select(s => s.PartiNo).ToArray());
        Assert.Equal("deneme.kullanici", sayim.SayanKullaniciAdi);
        Assert.Equal(Simdi, sayim.BaslamaZamani);
    }

    [Fact]
    public async Task E21_Fazla_Cikan_Parti_Artirilir_Ve_SayimFarki_Hareketi_Yazilir()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10, 50m);
        var servis = ServisKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 13);

        var sonuc = await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(13, parti.Miktar);
        var hareket = Assert.Single(_stok.Hareketler);
        Assert.Equal(StokHareketTuru.SayimFazlasi, hareket.Tur);
        Assert.Equal(3, hareket.Miktar);
        Assert.Equal(parti.Id, hareket.StokPartisiId);
        Assert.Equal(new SayimUygulamaSonucu(1, 3, 0, 150m, 0), sonuc);
        Assert.True(sayim.Uygulandi);
        Assert.Equal(Simdi, sayim.UygulanmaZamani);
        Assert.True(_stok.KaydetSayisi >= 1);
    }

    [Fact]
    public async Task E21_Eksik_Cikan_Parti_Azaltilir_Ve_Hareket_SayimEksigi_Olarak_Yazilir()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10, 50m);
        var servis = ServisKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 6);

        var sonuc = await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(6, parti.Miktar);
        var hareket = Assert.Single(_stok.Hareketler);
        Assert.Equal(StokHareketTuru.SayimEksigi, hareket.Tur);
        Assert.Equal(4, hareket.Miktar);
        Assert.Equal(-4, hareket.IsaretliMiktar);
        Assert.Equal(-200m, sonuc.TutarFarki);
        Assert.Equal(4, sonuc.ToplamEksik);
    }

    [Fact]
    public async Task E21_Tutar_Farki_Alis_Fiyatiyla_Hesaplanir_Ve_Isaretlidir()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var fazla = PartiEkle(urun, "L1", 10, 10m);
        var eksik = PartiEkle(urun, "L2", 10, 25m, 2028);
        var servis = ServisKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(fazla.Id, 12);
        sayim.Say(eksik.Id, 9);

        var sonuc = await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(2 * 10m - 1 * 25m, sonuc.TutarFarki);
        Assert.Equal(2, sonuc.DuzeltilenPartiSayisi);
        Assert.Equal(2, sonuc.ToplamFazla);
        Assert.Equal(1, sonuc.ToplamEksik);
    }

    [Fact]
    public async Task E21_Farksiz_Ve_Sayilmayan_Partilere_Dokunulmaz()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var esit = PartiEkle(urun, "L1", 10);
        var sayilmayan = PartiEkle(urun, "L2", 8, yil: 2028);
        var servis = ServisKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(esit.Id, 10);

        var sonuc = await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(10, esit.Miktar);
        Assert.Equal(8, sayilmayan.Miktar);
        Assert.Empty(_stok.Hareketler);
        Assert.False(sonuc.FarkVarMi);
        Assert.Equal(1, sonuc.SayilmayanSatirSayisi);
    }

    [Fact]
    public async Task E21_Ayni_Sayim_Ikinci_Kez_Uygulanamaz_Ve_Stok_Degismez()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10);
        var servis = ServisKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 12);
        await servis.SayimiUygulaAsync(sayim);

        await Assert.ThrowsAsync<InvalidOperationException>(() => servis.SayimiUygulaAsync(sayim));

        Assert.Equal(12, parti.Miktar);
        Assert.Single(_stok.Hareketler);
    }

    [Fact]
    public async Task E21_Uygulanmis_Sayimin_Satirlari_Degistirilemez()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10);
        var servis = ServisKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 12);
        await servis.SayimiUygulaAsync(sayim);

        Assert.Throws<InvalidOperationException>(() => sayim.Say(parti.Id, 5));
    }

    [Fact]
    public async Task E21_Eksiye_Dusecekse_Hicbir_Parti_Degismez()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var iyi = PartiEkle(urun, "L1", 10);
        var kotu = PartiEkle(urun, "L2", 5, yil: 2028);
        var (servis, saat) = SaatliServisKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(iyi.Id, 12);
        sayim.Say(kotu.Id, 0);
        SatisYap(kotu, 3, saat);

        await Assert.ThrowsAsync<YetersizStokHatasi>(() => servis.SayimiUygulaAsync(sayim));

        Assert.Equal(10, iyi.Miktar);
        Assert.Equal(2, kotu.Miktar);
        Assert.All(_stok.Hareketler, h => Assert.Equal(StokHareketTuru.Satis, h.Tur));
        Assert.False(sayim.Uygulandi);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task E21_Muhasebeci_Sayimi_Baslatamaz_Ve_Uygulayamaz()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10);
        var kalfaServisi = ServisKur(Rol.Kalfa);
        var sayim = await kalfaServisi.SayimBaslatAsync();
        sayim.Say(parti.Id, 3);
        var muhasebeciServisi = ServisKur(Rol.Muhasebeci);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => muhasebeciServisi.SayimBaslatAsync());
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => muhasebeciServisi.SayimiUygulaAsync(sayim));

        Assert.Equal(10, parti.Miktar);
        Assert.False(sayim.Uygulandi);
    }

    [Fact]
    public async Task E21_Eczaci_Sayimi_Uygulayabilir()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10);
        var servis = ServisKur(Rol.Eczaci);
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 11);

        await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(11, parti.Miktar);
    }

    [Fact]
    public async Task E21_Uygulama_Denetim_Kaydi_Yazar()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10);
        var servis = ServisKur();
        var sayim = await servis.SayimBaslatAsync();
        sayim.Say(parti.Id, 9);

        await servis.SayimiUygulaAsync(sayim);

        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.StokSayimiUygulandi, kayit.Islem);
        Assert.Contains("eksik 1 adet", kayit.Aciklama);
    }

    [Fact]
    public async Task E21_Secili_Urunlerle_Baslatilirsa_Yalnizca_Onlar_Listelenir()
    {
        var a = UrunEkle("Alfa", "869950401001");
        var b = UrunEkle("Beta", "869950401002");
        PartiEkle(a, "L1", 10);
        PartiEkle(b, "L2", 10);
        var servis = ServisKur();

        var sayim = await servis.SayimBaslatAsync([b.Id]);

        var satir = Assert.Single(sayim.Satirlar);
        Assert.Equal("Beta", satir.UrunAdi);
    }

    [Fact]
    public async Task E21_Olmayan_Urunle_Baslatma_UrunBulunamadi_Hatasi_Verir()
    {
        var servis = ServisKur();

        await Assert.ThrowsAsync<UrunBulunamadiHatasi>(() => servis.SayimBaslatAsync([Guid.NewGuid()]));
    }

    [Fact]
    public async Task E21_Stok_Sifirken_Sayim_Bos_Liste_Doner_Ve_Uygulama_Bir_Sey_Yapmaz()
    {
        UrunEkle("Alfa", "869950401001");
        var servis = ServisKur();

        var sayim = await servis.SayimBaslatAsync();
        var sonuc = await servis.SayimiUygulaAsync(sayim);

        Assert.Empty(sayim.Satirlar);
        Assert.False(sonuc.FarkVarMi);
        Assert.Empty(_stok.Hareketler);
    }

    private (StokSayimServisi Servis, AyarlanabilirSaat Saat) SaatliServisKur()
    {
        var saat = new AyarlanabilirSaat(Simdi);
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        return (new StokSayimServisi(_urunler, _stok, saat, oturum, new OturumYetkiDenetleyicisi(oturum), _denetim), saat);
    }

    private void SatisYap(StokPartisi parti, int adet, AyarlanabilirSaat saat)
    {
        saat.Ilerlet(TimeSpan.FromMinutes(1));
        parti.Dus(adet);
        _stok.Hareketler.Add(new StokHareketi(parti.UrunId, parti.Id, StokHareketTuru.Satis, adet, saat.GetUtcNow().UtcDateTime));
        saat.Ilerlet(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Sayimdan_Once_Yapilan_Satis_Sayildigi_Andaki_Miktara_Dahildir_Fark_Cikmaz()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10);
        var (servis, saat) = SaatliServisKur();
        var sayim = await servis.SayimBaslatAsync();

        SatisYap(parti, 2, saat);
        sayim.Say(parti.Id, 8);
        var sonuc = await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(8, parti.Miktar);
        Assert.DoesNotContain(_stok.Hareketler, h => h.Tur is StokHareketTuru.SayimEksigi or StokHareketTuru.SayimFazlasi);
        Assert.Equal(0, sonuc.DuzeltilenPartiSayisi);
        Assert.Equal(8, Assert.Single(sayim.Satirlar).SistemMiktari);
    }

    [Fact]
    public async Task Sayimdan_Sonra_Yapilan_Satis_Ayri_Hareket_Olarak_Duser_Ve_Farki_Bozmaz()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10);
        var (servis, saat) = SaatliServisKur();
        var sayim = await servis.SayimBaslatAsync();

        sayim.Say(parti.Id, 9);
        SatisYap(parti, 2, saat);
        var sonuc = await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(7, parti.Miktar);
        var duzeltme = Assert.Single(_stok.Hareketler, h => h.Tur == StokHareketTuru.SayimEksigi);
        Assert.Equal(1, duzeltme.Miktar);
        Assert.Equal(1, sonuc.ToplamEksik);
        Assert.Equal(10, parti.Miktar + 2 + 1);
    }

    [Fact]
    public async Task Sayimdan_Once_Ve_Sonra_Satis_Olunca_Fark_Sayildigi_Andaki_Miktara_Gore_Hesaplanir()
    {
        var urun = UrunEkle("Alfa", "869950401001");
        var parti = PartiEkle(urun, "L1", 10);
        var (servis, saat) = SaatliServisKur();
        var sayim = await servis.SayimBaslatAsync();

        SatisYap(parti, 1, saat);
        sayim.Say(parti.Id, 10);
        SatisYap(parti, 3, saat);
        var sonuc = await servis.SayimiUygulaAsync(sayim);

        var satir = Assert.Single(sayim.Satirlar);
        Assert.Equal(10, satir.BaslangictakiMiktar);
        Assert.Equal(9, satir.SistemMiktari);
        Assert.Equal(1, satir.Fark);
        Assert.Equal(7, parti.Miktar);
        Assert.Equal(1, sonuc.ToplamFazla);
        Assert.Single(_stok.Hareketler, h => h.Tur == StokHareketTuru.SayimFazlasi && h.Miktar == 1);
    }

    [Fact]
    public async Task Iki_Urun_Farkli_Anlarda_Sayilinca_Her_Biri_Kendi_Sayim_Anina_Gore_Duzeltilir()
    {
        var alfa = PartiEkle(UrunEkle("Alfa", "869950401001"), "A1", 10);
        var beta = PartiEkle(UrunEkle("Beta", "869950401002"), "B1", 10);
        var (servis, saat) = SaatliServisKur();
        var sayim = await servis.SayimBaslatAsync();

        sayim.Say(alfa.Id, 10);
        SatisYap(alfa, 2, saat);
        SatisYap(beta, 2, saat);
        sayim.Say(beta.Id, 7);
        await servis.SayimiUygulaAsync(sayim);

        Assert.Equal(8, alfa.Miktar);
        Assert.Equal(7, beta.Miktar);
    }
}
