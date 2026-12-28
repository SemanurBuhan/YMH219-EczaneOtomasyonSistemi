using Liganta.Core.Zaman;
using Liganta.Core.AnaSayfa;
using Liganta.Core.Asistan;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.Fiyatlar;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Isler;
using Liganta.Core.Its;
using Liganta.Core.Cariler;
using Liganta.Core.DisaAktarma;
using Liganta.Core.Hastalar;
using Liganta.Core.Kasalar;
using Liganta.Core.Sms;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Sayim;
using Liganta.Core.Raporlar;
using Liganta.Core.Siparisler;
using Liganta.Core.DisSistemler.EReceteUretimi;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Liganta.Core.Stok;
using Liganta.Core.StokDosyasi;
using Liganta.Core.UrunKarti;
using Liganta.Data;
using Liganta.Data.Demo;
using Liganta.Data.DisaAktarma;
using Liganta.Data.Isler;
using Liganta.Data.Its;
using Liganta.Data.Repolar;
using Liganta.UI.Kurulum;
using Liganta.UI.Asistan;
using Liganta.UI.Ekranlar.MalKabul;
using Liganta.UI.Ekranlar.StokDosyasi;
using Liganta.UI.Tema;
using Liganta.UI.UstCubuk;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Uygulama;

public sealed class UygulamaKokunu : IDisposable
{
    private readonly ServiceProvider _hizmetler;

    private UygulamaKokunu(ServiceProvider hizmetler)
    {
        _hizmetler = hizmetler;
    }

    public IServiceProvider Hizmetler => _hizmetler;

    public static UygulamaKokunu Olustur(Ayarlar ayarlar, TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(tema);
        var hizmetler = new ServiceCollection();

        hizmetler.AddSingleton(TimeProvider.System);
        hizmetler.AddSingleton(tema);
        hizmetler.AddSingleton<ISimulatorAyarlari, SimulatorAyarlari>();
        hizmetler.AddSingleton<SimulatorDurumKaynagi>();
        hizmetler.AddSingleton<IDurumKaynagi>(sp => sp.GetRequiredService<SimulatorDurumKaynagi>());
        hizmetler.AddSingleton<IBaglantiKaynagi>(sp => sp.GetRequiredService<SimulatorDurumKaynagi>());
        hizmetler.AddSingleton<IPosServisi>(sp => new ZamanAsimliPosServisi(
            new PosSimulatoru(sp.GetRequiredService<ISimulatorAyarlari>(), sp.GetRequiredService<TimeProvider>()),
            sp.GetRequiredService<TimeProvider>()));
        hizmetler.AddSingleton<IItsSimulatorDeposu, ItsSimulatorDeposu>();
        hizmetler.AddSingleton<IItsServisi>(sp => new ZamanAsimliItsServisi(
            new ItsSimulatoru(sp.GetRequiredService<IItsSimulatorDeposu>(), sp.GetRequiredService<ISimulatorAyarlari>(), sp.GetRequiredService<TimeProvider>()),
            sp.GetRequiredService<TimeProvider>()));
        hizmetler.AddSingleton<IEReceteUretimKaynagi, EReceteUretimKaynagi>();
        hizmetler.AddSingleton(sp => new EReceteUretici(sp.GetRequiredService<IEReceteUretimKaynagi>(), sp.GetRequiredService<ISutKuralMotoru>()));
        hizmetler.AddSingleton(sp => new MedulaSimulatoru(sp.GetRequiredService<ISimulatorAyarlari>(), sp.GetRequiredService<TimeProvider>(), sp.GetRequiredService<EReceteUretici>()));
        hizmetler.AddSingleton<IMedulaServisi>(sp => new ZamanAsimliMedulaServisi(
            sp.GetRequiredService<MedulaSimulatoru>(),
            sp.GetRequiredService<TimeProvider>()));
        hizmetler.AddSingleton<GidenKutusuKilidi>();
        hizmetler.AddSingleton<IKarekodCozucu, KarekodCozucu>();
        hizmetler.AddSingleton<FiyatListesiOkuyucu>();

        hizmetler.AddSingleton<ITcKoruyucu>(_ => ayarlar.TcAnahtari is { } anahtar ? TcKoruyucu.Base64Anahtardan(anahtar) : new AnahtarsizTcKoruyucu());

        var baglantiCumlesi = ayarlar.BaglantiCumlesi;
        hizmetler.AddDbContextFactory<LigantaDbContext>(secenek => secenek.UseNpgsql(baglantiCumlesi));
        hizmetler.AddScoped<IsTakipcisi>();
        hizmetler.AddScoped<ISiraliIslem, PostgreSqlSiraliIslem>();

        hizmetler.AddSingleton<OturumYoneticisi>();
        hizmetler.AddSingleton<IOturum>(sp => sp.GetRequiredService<OturumYoneticisi>());
        hizmetler.AddSingleton<IYetkiDenetleyici, OturumYetkiDenetleyicisi>();
        hizmetler.AddSingleton<IParolaOzetleyici>(_ => new Pbkdf2ParolaOzetleyici());

        hizmetler.AddSingleton<IMalKabulOturumUretici, MalKabulOturumUretici>();
        hizmetler.AddScoped<EkranVeriKilidi>();
        hizmetler.AddScoped<IKullaniciRepository, KullaniciRepository>();
        hizmetler.AddScoped<IDenetimKaydiRepository, DenetimKaydiRepository>();
        hizmetler.AddScoped<IDenetimKaydedici, DenetimKaydedici>();
        hizmetler.AddScoped<IDenetimZinciriRepository, DenetimZinciriRepository>();
        hizmetler.AddSingleton<IOzetHesaplayici>(Sha256OzetHesaplayici.Ornek);
        hizmetler.AddSingleton<IGunlukOzetDefteri>(_ => new DosyaGunlukOzetDefteri(CalismaOrtami.Simdiki.DenetimOzetleriYolu));
        hizmetler.AddScoped<IDenetimZinciriServisi, DenetimZinciriServisi>();
        hizmetler.AddScoped<IDenetimKurcalayici, DenetimKurcalayici>();
        hizmetler.AddScoped<IGirisServisi, GirisServisi>();
        hizmetler.AddScoped<IUrunKartiServisi, UrunKartiServisi>();
        hizmetler.AddScoped<IStokSayimServisi, StokSayimServisi>();
        hizmetler.AddScoped<IUrunRepository, UrunRepository>();
        hizmetler.AddScoped<IStokRepository, StokRepository>();
        hizmetler.AddScoped<IKarekodKutuRepository, KarekodKutuRepository>();
        hizmetler.AddScoped<IItsRepository, ItsRepository>();
        hizmetler.AddScoped<IItsBildirimKuyrugu, ItsBildirimKuyrugu>();
        hizmetler.AddScoped<IItsKarsilastirmaServisi, ItsKarsilastirmaServisi>();
        hizmetler.AddScoped<IKarekodListeRepository, KarekodListeRepository>();
        hizmetler.AddSingleton<IStokDosyasiPenceresi, StokDosyasiPenceresi>();
        hizmetler.AddScoped<IStokDosyasiRepository, StokDosyasiRepository>();
        hizmetler.AddScoped<IStokDosyasiServisi, StokDosyasiServisi>();
        hizmetler.AddScoped<IDeaktivasyonServisi, DeaktivasyonServisi>();
        hizmetler.AddScoped<IBozukKarekodServisi, BozukKarekodServisi>();
        hizmetler.AddScoped<IStokServisi, StokServisi>();
        hizmetler.AddScoped<IDemoKarekodServisi, DemoKarekodServisi>();
        hizmetler.AddScoped<IStokHiziRepository, StokHiziRepository>();
        hizmetler.AddScoped<ISiparisOnerisiServisi, SiparisOnerisiServisi>();
        hizmetler.AddScoped<IRaporRepository, RaporRepository>();
        hizmetler.AddScoped<IRaporServisi, RaporServisi>();
        hizmetler.AddScoped<ISatisRepository, SatisRepository>();
        hizmetler.AddScoped<IAskidakiKutuRepository, AskidakiKutuRepository>();
        hizmetler.AddScoped<ISatisServisi, SatisServisi>();
        hizmetler.AddScoped<IReceteRepository, ReceteRepository>();
        hizmetler.AddScoped<IGidenKutusuRepository, GidenKutusuRepository>();
        hizmetler.AddScoped<IGidenKutusuServisi, GidenKutusuServisi>();
        hizmetler.AddScoped<IReceteServisi, ReceteServisi>();
        hizmetler.AddScoped<ISutKuralRepository, SutKuralRepository>();
        hizmetler.AddSingleton<ISutKuralMotoru>(_ => new SutKuralMotoru());
        hizmetler.AddScoped<ISutKontrolServisi, SutKontrolServisi>();
        hizmetler.AddSingleton<ISutDuyuruKaynagi>(_ => new GecmisSutDuyuruKaynagi());
        hizmetler.AddSingleton<SutTaramaKilidi>();
        hizmetler.AddSingleton<SutDuyuruHabercisi>();
        hizmetler.AddScoped<ISutTakipRepository, SutTakipRepository>();
        hizmetler.AddScoped<ISutTakipServisi, SutTakipServisi>();
        hizmetler.AddScoped<IKesintiRepository, KesintiRepository>();
        hizmetler.AddScoped<IKesintiServisi, KesintiServisi>();
        hizmetler.AddScoped<IYarimSatisServisi, YarimSatisServisi>();
        hizmetler.AddScoped<IFiyatListesiServisi, FiyatListesiServisi>();
        hizmetler.AddScoped<IBekleyenIsKaynagi, BekleyenReceteIsi>();
        hizmetler.AddScoped<IBekleyenIsKaynagi, KapanmamisKasaIsi>();
        hizmetler.AddScoped<IBekleyenIsKaynagi, BitecekIlacIsi>();
        hizmetler.AddScoped<IBekleyenIsKaynagi, SutOnayIsi>();
        hizmetler.AddScoped<IBekleyenIsKaynagi, AcikVeresiyeIsi>();
        hizmetler.AddScoped<IAnaSayfaOzetServisi, AnaSayfaOzetServisi>();
        hizmetler.AddScoped<IBaslangicDurumuRepository, BaslangicDurumuRepository>();
        hizmetler.AddScoped<IBaslangicServisi, BaslangicServisi>();
        hizmetler.AddScoped<IEczaneBilgisiRepository, EczaneBilgisiRepository>();
        hizmetler.AddScoped<IKullaniciYonetimRepository, KullaniciRepository>();
        hizmetler.AddScoped<IIlkKurulumServisi, IlkKurulumServisi>();
        hizmetler.AddScoped<IKullaniciYonetimServisi, KullaniciYonetimServisi>();
        hizmetler.AddScoped<IGirisEkraniServisi, GirisEkraniServisi>();
        hizmetler.AddScoped<IHesapServisi, HesapServisi>();
        hizmetler.AddScoped<IKasaRepository, KasaRepository>();
        hizmetler.AddScoped<IHastaRepository, HastaRepository>();
        hizmetler.AddScoped<ICariHesapRepository, CariHesapRepository>();
        hizmetler.AddScoped<IKronikIlacRepository, KronikIlacRepository>();
        hizmetler.AddScoped<IHastaServisi, HastaServisi>();
        hizmetler.AddScoped<ITumVeriYazici, TumVeriYazici>();
        hizmetler.AddScoped<IVeriDisaAktarmaServisi, VeriDisaAktarmaServisi>();
        hizmetler.AddScoped<IKronikIlacServisi, KronikIlacServisi>();
        hizmetler.AddSingleton<ISmsGonderici, SmsSimulatoru>();
        hizmetler.AddScoped<ISmsMesajRepository, SmsMesajRepository>();
        hizmetler.AddScoped<ISmsServisi, SmsServisi>();
        hizmetler.AddScoped<KasaServisi>();
        hizmetler.AddScoped<IKasaServisi>(sp => sp.GetRequiredService<KasaServisi>());
        hizmetler.AddScoped<ISatisOlayDinleyicisi>(sp => sp.GetRequiredService<KasaServisi>());
        hizmetler.AddScoped<CariServisi>();
        hizmetler.AddScoped<ICariServisi>(sp => sp.GetRequiredService<CariServisi>());
        hizmetler.AddScoped<IVeresiyeDefteri>(sp => sp.GetRequiredService<CariServisi>());
        hizmetler.AddScoped<ISatisOlayDinleyicisi>(sp => sp.GetRequiredService<CariServisi>());
        hizmetler.AddSingleton(sp => AsistanIstemciFabrikasi.Olustur(ayarlar, sp.GetRequiredService<TimeProvider>()));
        if (ayarlar.Sirlar is { } sirlar)
        {
            hizmetler.AddScoped<IAsistanAnahtarServisi>(sp =>
            {
                var istemci = sp.GetRequiredService<YedekliSohbetIstemcisi>();
                return new AsistanAnahtarServisi(sirlar, sp.GetRequiredService<IYetkiDenetleyici>(), () => AsistanIstemciFabrikasi.Yenile(istemci, ayarlar));
            });
        }
        hizmetler.AddScoped<IAsistanSorgulari, AsistanSorgulari>();
        hizmetler.AddScoped<IAsistanServisi>(sp =>
        {
            var istemci = sp.GetRequiredService<YedekliSohbetIstemcisi>();
            return new AsistanServisi(
                istemci.AnaVarMi || istemci.YedekVarMi ? istemci : null,
                sp.GetRequiredService<IAsistanSorgulari>(),
                sp.GetRequiredService<TimeProvider>(),
                sp.GetRequiredService<IYetkiDenetleyici>(),
                sp.GetRequiredService<SutOzetDeposu>(),
                sp.GetRequiredService<IBaglantiKaynagi>());
        });

        hizmetler.AddSingleton(sp =>
        {
            var kapsamlar = sp.GetRequiredService<IServiceScopeFactory>();
            return new SutOzetDeposu(async (duyuru, iptal) =>
            {
                await using var kapsam = kapsamlar.CreateAsyncScope();
                return await kapsam.ServiceProvider.GetRequiredService<IAsistanServisi>().DuyuruOzetleAsync(duyuru, iptal);
            });
        });

        return new UygulamaKokunu(hizmetler.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }));
    }

    public const string IlerlemeTablolar = "Tablolar hazırlanıyor";

    public async Task VeritabaniniHazirlaAsync(CancellationToken iptal = default, IProgress<string>? ilerleme = null)
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        var baglam = kapsam.ServiceProvider.GetRequiredService<LigantaDbContext>();
        var saat = kapsam.ServiceProvider.GetRequiredService<TimeProvider>();

        ilerleme?.Report(IlerlemeTablolar);
        await baglam.Database.MigrateAsync(iptal);
        await using var islem = await baglam.Database.BeginTransactionAsync(iptal);
        await new DemoVeriYukleyici().KurallariYukleAsync(baglam, TurkiyeSaati.SimdiUtc(saat), iptal);
        await islem.CommitAsync(iptal);
    }

    public void Dispose() => _hizmetler.Dispose();
}
