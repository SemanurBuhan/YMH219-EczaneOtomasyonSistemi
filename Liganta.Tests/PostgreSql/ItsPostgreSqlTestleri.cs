using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Its;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data;
using Liganta.Data.Demo;
using Liganta.Data.Isler;
using Liganta.Data.Its;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class ItsPostgreSqlTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";
    private static readonly DateOnly Skt = new(2028, 12, 31);

    private readonly PostgreSqlVeritabani _vt;
    private readonly SimulatorAyarlari _ayarlar = new() { YanitGecikmesi = TimeSpan.Zero };
    private readonly AyarliSaat _saat = new();
    private ServiceProvider _hizmetler = null!;
    private Guid _urunId;

    public ItsPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    private sealed class AyarliSaat : TimeProvider
    {
        public TimeSpan Fark { get; set; }

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Fark;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kasiyer", olusturma: DateTime.UtcNow);
        await using (var baglam = _vt.YeniBaglam())
        {
            var urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 0, UrunKategorisi.Diger);
            _urunId = urun.Id;
            var parti = new StokPartisi(urun.Id, "LOT1", Skt, 3, 90m, DateTime.UtcNow);
            baglam.Kullanicilar.Add(kullanici);
            baglam.Urunler.Add(urun);
            baglam.StokPartileri.Add(parti);
            for (var i = 1; i <= 3; i++)
            {
                baglam.KarekodKutulari.Add(new KarekodKutu(urun.Barkod, $"SN{i}", "LOT1", Skt, parti.Id));
                baglam.ItsSimulatorKutulari.Add(new ItsSimulatorKutusu(new ItsKutuKaydi(Gtin14, $"SN{i}", "LOT1", Skt, ItsKutuDurumu.Eczanede)));
            }
            await baglam.SaveChangesAsync();
        }

        var hizmetler = new ServiceCollection();
        hizmetler.AddSingleton<TimeProvider>(_saat);
        hizmetler.AddSingleton<ISimulatorAyarlari>(_ayarlar);
        hizmetler.AddSingleton<IPosServisi>(sp => new PosSimulatoru(_ayarlar, TimeProvider.System));
        hizmetler.AddSingleton<IKarekodCozucu, KarekodCozucu>();
        hizmetler.AddDbContextFactory<LigantaDbContext>(s => s.UseNpgsql(_vt.BaglantiCumlesi));
        hizmetler.AddScoped<ISiraliIslem, PostgreSqlSiraliIslem>();
        hizmetler.AddSingleton<OturumYoneticisi>();
        hizmetler.AddSingleton<IOturum>(sp => sp.GetRequiredService<OturumYoneticisi>());
        hizmetler.AddSingleton<IYetkiDenetleyici, OturumYetkiDenetleyicisi>();
        hizmetler.AddScoped<IDenetimKaydiRepository, DenetimKaydiRepository>();
        hizmetler.AddScoped<IDenetimKaydedici, Liganta.Core.Denetim.DenetimKaydedici>();
        hizmetler.AddScoped<IUrunRepository, UrunRepository>();
        hizmetler.AddScoped<IStokRepository, StokRepository>();
        hizmetler.AddScoped<IKarekodKutuRepository, KarekodKutuRepository>();
        hizmetler.AddSingleton<IItsSimulatorDeposu, ItsSimulatorDeposu>();
        hizmetler.AddSingleton<IItsServisi, ItsSimulatoru>();
        hizmetler.AddScoped<IItsRepository, ItsRepository>();
        hizmetler.AddScoped<IItsBildirimKuyrugu, ItsBildirimKuyrugu>();
        hizmetler.AddScoped<IItsKarsilastirmaServisi, ItsKarsilastirmaServisi>();
        hizmetler.AddScoped<IStokServisi, StokServisi>();
        hizmetler.AddScoped<IAnaSayfaOzetServisi, AnaSayfaOzetServisi>();
        hizmetler.AddScoped<ISatisRepository, SatisRepository>();
        hizmetler.AddScoped<ISatisServisi, SatisServisi>();
        _hizmetler = hizmetler.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        _hizmetler.GetRequiredService<OturumYoneticisi>().Baslat(kullanici, DateTime.UtcNow);
    }

    public async Task DisposeAsync() => await _hizmetler.DisposeAsync();

    private async Task<T> ServisteAsync<TServis, T>(Func<TServis, Task<T>> islem) where TServis : notnull
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        return await islem(kapsam.ServiceProvider.GetRequiredService<TServis>());
    }

    private Task<ItsKarsilastirmaSonucu> KarsilastirAsync() => ServisteAsync<IItsKarsilastirmaServisi, ItsKarsilastirmaSonucu>(s => s.KarsilastirAsync());

    private Task<ItsIslemSonucu> GiderAsync(ItsFarki fark) => ServisteAsync<IItsKarsilastirmaServisi, ItsIslemSonucu>(s => s.FarkiGiderAsync(fark));

    private Task<int> MiktarAsync() => _vt.TekDegerAsync<int>($"SELECT sum(miktar)::int FROM stok.partiler WHERE urun_id = '{_urunId}'");

    private Task<string?> ItsDurumuAsync(string seriNo) => _vt.TekDegerAsync<string>($"SELECT durum FROM its.simulator_kutulari WHERE seri_no = '{seriNo}'");

    private Task ItsYazAsync(string seriNo, ItsKutuDurumu durum) =>
        _hizmetler.GetRequiredService<IItsSimulatorDeposu>().YazAsync(new ItsKutuKaydi(Gtin14, seriNo, "LOT1", Skt, durum));

    private async Task SatAsync(int sira)
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        var servis = kapsam.ServiceProvider.GetRequiredService<ISatisServisi>();
        var satis = await servis.YeniSatisBaslatAsync();
        await servis.KarekodlaEkleAsync(satis.Id, $"01{Gtin14}1728123110LOT1{GS}21SN{sira}");
        Assert.True((await servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, 150m)).SatisTamamlandi);
    }

    [Fact]
    public async Task E11_Satis_Bildirimi_Siraya_Girer_Ve_Gonderilince_Fark_Kalmaz()
    {
        await SatAsync(1);
        Assert.Equal("Bekliyor", await _vt.TekDegerAsync<string>("SELECT durum FROM its.bildirimler"));
        Assert.Equal("Eczanede", await ItsDurumuAsync("SN1"));

        var sonuc = await KarsilastirAsync();

        Assert.Empty(sonuc.Farklar);
        Assert.Equal(3, sonuc.KutuSayisi);
        Assert.Equal("Satildi", await ItsDurumuAsync("SN1"));
        Assert.Equal("Gonderildi", await _vt.TekDegerAsync<string>("SELECT durum FROM its.bildirimler"));
    }

    [Fact]
    public async Task E11_Its_Kapaliyken_Satis_Durmaz_Bildirim_Baglanti_Donunce_Gider()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Its, SimulatorDurumu.Cokus);
        await SatAsync(1);
        var kapali = await ServisteAsync<IItsBildirimKuyrugu, ItsGonderimSonucu>(k => k.BekleyenleriGonderAsync());
        Assert.NotNull(kapali.BaglantiHatasi);
        Assert.Equal(0, kapali.Gonderilen);
        await Assert.ThrowsAsync<ItsHatasi>(KarsilastirAsync);

        _ayarlar.DurumAyarla(DisSistemTuru.Its, SimulatorDurumu.Onay);
        var acik = await ServisteAsync<IItsBildirimKuyrugu, ItsGonderimSonucu>(k => k.BekleyenleriGonderAsync());

        Assert.Equal(1, acik.Gonderilen);
        Assert.Equal("Satildi", await ItsDurumuAsync("SN1"));
    }

    [Fact]
    public async Task E11_Satis_Tusuna_Basilmamis_Kutu_Stoktan_Dusulur_Ve_Ikinci_Kez_Dusulmez()
    {
        await ItsYazAsync("SN2", ItsKutuDurumu.Satildi);
        var fark = Assert.Single((await KarsilastirAsync()).Farklar);
        Assert.Equal(ItsFarkTuru.SatisTusunaBasilmamis, fark.Tur);

        Assert.True((await GiderAsync(fark)).Tamamlandi);

        Assert.Equal(2, await MiktarAsync());
        Assert.Equal("Satildi", await _vt.TekDegerAsync<string>("SELECT durum FROM stok.karekod_kutulari WHERE seri_no = 'SN2'"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler WHERE tur = 'Satis'"));
        Assert.Equal(0, await _vt.TekDegerAsync<int>("SELECT fark_sayisi FROM its.karsilastirmalar"));
        await Assert.ThrowsAsync<ItsHatasi>(() => GiderAsync(fark));
        Assert.Equal(2, await MiktarAsync());
        Assert.Empty((await KarsilastirAsync()).Farklar);
    }

    [Fact]
    public async Task E11_Its_Kapatilmis_Kutu_Imha_Olarak_Dusulur()
    {
        await ItsYazAsync("SN3", ItsKutuDurumu.Deaktif);

        await GiderAsync(Assert.Single((await KarsilastirAsync()).Farklar));

        Assert.Equal(2, await MiktarAsync());
        Assert.Equal("ImhaEdildi", await _vt.TekDegerAsync<string>("SELECT durum FROM stok.karekod_kutulari WHERE seri_no = 'SN3'"));
        Assert.Empty((await KarsilastirAsync()).Farklar);
    }

    [Fact]
    public async Task E11_Mal_Kabulde_Okutulmamis_Kutu_Son_Alis_Fiyatiyla_Stoga_Alinir()
    {
        await ItsYazAsync("YENI1", ItsKutuDurumu.Eczanede);
        var fark = Assert.Single((await KarsilastirAsync()).Farklar);
        Assert.Equal("Bepanthen Krem 30 g", fark.UrunAdi);

        await GiderAsync(fark);

        Assert.Equal(4, await MiktarAsync());
        Assert.Empty((await KarsilastirAsync()).Farklar);
    }

    [Fact]
    public async Task E11_Alim_Bildirimi_Its_Reddederse_Fark_Listede_Kalir()
    {
        await _vt.KomutAsync("DELETE FROM its.simulator_kutulari WHERE seri_no = 'SN1'");
        var fark = Assert.Single((await KarsilastirAsync()).Farklar);
        Assert.Equal(ItsFarkTuru.AlimBildirilmemis, fark.Tur);

        _ayarlar.DurumAyarla(DisSistemTuru.Its, SimulatorDurumu.Ret);
        Assert.False((await GiderAsync(fark)).Tamamlandi);
        _ayarlar.DurumAyarla(DisSistemTuru.Its, SimulatorDurumu.Onay);
        Assert.Single((await KarsilastirAsync()).Farklar);
        Assert.True((await GiderAsync(fark)).Tamamlandi);

        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM its.bildirimler"));
        Assert.Empty((await KarsilastirAsync()).Farklar);
    }

    [Fact]
    public async Task E11_Gunluk_Karsilastirma_Gunde_Bir_Kez_Yapilir_Ve_Ana_Sayfada_Gorunur()
    {
        await ItsYazAsync("SN2", ItsKutuDurumu.Satildi);

        var ilk = await ServisteAsync<IItsKarsilastirmaServisi, ItsKarsilastirmaKaydi?>(s => s.GunlukKarsilastirmaAsync());
        var ikinci = await ServisteAsync<IItsKarsilastirmaServisi, ItsKarsilastirmaKaydi?>(s => s.GunlukKarsilastirmaAsync());
        _saat.Fark = TimeSpan.FromDays(1);
        var ertesiGun = await ServisteAsync<IItsKarsilastirmaServisi, ItsKarsilastirmaKaydi?>(s => s.GunlukKarsilastirmaAsync());

        Assert.True(ilk!.Otomatik);
        Assert.Null(ikinci);
        Assert.NotNull(ertesiGun);
        var isler = await ServisteAsync<IAnaSayfaOzetServisi, IReadOnlyList<IlgilenilecekIs>>(s => s.IlgilenilecekIsleriGetirAsync());
        Assert.Equal("1 kutu İTS ile tutmuyor", Assert.Single(isler, i => i.Tur == IlgilenilecekIsTuru.ItsFarki).Baslik);
    }

    [Fact]
    public async Task E11_Muhasebeci_Karsilastirma_Yapamaz()
    {
        _hizmetler.GetRequiredService<OturumYoneticisi>().Baslat(KimlikYardimcisi.KullaniciOlustur(Rol.Muhasebeci), DateTime.UtcNow);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(KarsilastirAsync);
    }

    [Fact]
    public async Task E11_Demo_Verisinde_Bilerek_Birakilan_Farklar_Bulunur()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync();
        await using var baglam = _vt.YeniBaglam();
        var its = await _hizmetler.GetRequiredService<IItsServisi>().EczaneKutulariniGetirAsync();
        var depo = new ItsRepository(baglam);

        var farklar = ItsKarsilastirici.Karsilastir(await depo.YerelKutulariGetirAsync(), its, urunler: await depo.GtinUrunleriniGetirAsync());

        Assert.Equal(DemoVeriYukleyici.DemoItsFarklari.Order(), farklar.Select(f => f.Tur));
        Assert.All(farklar, f => Assert.NotNull(f.UrunId));
    }
}
