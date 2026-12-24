using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Hastalar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data;
using Liganta.Data.Isler;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class ReceteUctanUcaTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";

    private readonly PostgreSqlVeritabani _vt;
    private readonly SimulatorAyarlari _ayarlar = new() { YanitGecikmesi = TimeSpan.Zero };
    private ServiceProvider _hizmetler = null!;
    private readonly List<string> _karekodlar = [];
    private Func<Task>? _medulaCevabindanOnce;

    public ReceteUctanUcaTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kalfa", olusturma: DateTime.UtcNow);
        await using (var baglam = _vt.YeniBaglam())
        {
            baglam.Kullanicilar.Add(kullanici);
            baglam.Hastalar.Add(new Hasta("Fatma Şahin", null, null, new DateOnly(1964, 3, 15), DateTime.UtcNow.AddDays(-60)));
            foreach (var (ad, etken, atc, govde, fiyat) in new[]
            {
                ("Delix 5 mg 28 tablet", "Ramipril", "C09AA05", "869911111111", 64.50m),
                ("Norvasc 10 mg 30 tablet", "Amlodipin besilat", "C08CA01", "869922222222", 95.20m)
            })
            {
                var ilac = new Ilac(ad, new Barkod(govde + Barkod.KontrolHanesiHesapla(govde)), fiyat, 10, 0, etken, ReceteTuru.Normal, atc);
                var parti = new StokPartisi(ilac.Id, "LOT1", new DateOnly(2027, 12, 31), 1, fiyat / 2, DateTime.UtcNow);
                baglam.Urunler.Add(ilac);
                baglam.StokPartileri.Add(parti);
                baglam.StokHareketleri.Add(new StokHareketi(ilac.Id, parti.Id, StokHareketTuru.MalKabul, 1, DateTime.UtcNow, "açılış"));
                baglam.KarekodKutulari.Add(new KarekodKutu(ilac.Barkod, "SN1", "LOT1", new DateOnly(2027, 12, 31), parti.Id));
                _karekodlar.Add($"01{ilac.Barkod.Gtin14}1727123110LOT1{GS}21SN1");
            }
            await baglam.SaveChangesAsync();
        }

        var hizmetler = new ServiceCollection();
        hizmetler.AddSingleton(TimeProvider.System);
        hizmetler.AddSingleton<ISimulatorAyarlari>(_ayarlar);
        hizmetler.AddSingleton<MedulaSimulatoru>();
        hizmetler.AddSingleton<IMedulaServisi>(sp => new AradaIsYapanMedula(new ZamanAsimliMedulaServisi(sp.GetRequiredService<MedulaSimulatoru>(), sp.GetRequiredService<TimeProvider>()), this));
        hizmetler.AddSingleton<GidenKutusuKilidi>();
        hizmetler.AddSingleton<IKarekodCozucu, KarekodCozucu>();
        hizmetler.AddSingleton<ITcKoruyucu, AnahtarsizTcKoruyucu>();
        hizmetler.AddDbContext<LigantaDbContext>(s => s.UseNpgsql(_vt.BaglantiCumlesi));
        hizmetler.AddSingleton<OturumYoneticisi>();
        hizmetler.AddSingleton<IOturum>(sp => sp.GetRequiredService<OturumYoneticisi>());
        hizmetler.AddSingleton<IYetkiDenetleyici, OturumYetkiDenetleyicisi>();
        hizmetler.AddScoped<IUrunRepository, UrunRepository>();
        hizmetler.AddScoped<IStokRepository, StokRepository>();
        hizmetler.AddScoped<IHastaRepository, HastaRepository>();
        hizmetler.AddScoped<IReceteRepository, ReceteRepository>();
        hizmetler.AddScoped<IGidenKutusuRepository, GidenKutusuRepository>();
        hizmetler.AddScoped<IGidenKutusuServisi, GidenKutusuServisi>();
        hizmetler.AddSingleton<IPosServisi>(sp => new ZamanAsimliPosServisi(new PosSimulatoru(sp.GetRequiredService<ISimulatorAyarlari>(), sp.GetRequiredService<TimeProvider>()), sp.GetRequiredService<TimeProvider>()));
        hizmetler.AddScoped<ISiraliIslem, PostgreSqlSiraliIslem>();
        hizmetler.AddScoped<IDenetimKaydiRepository, DenetimKaydiRepository>();
        hizmetler.AddScoped<IDenetimKaydedici, DenetimKaydedici>();
        hizmetler.AddScoped<IKarekodKutuRepository, KarekodKutuRepository>();
        hizmetler.AddScoped<IStokServisi, StokServisi>();
        hizmetler.AddScoped<ISatisRepository, SatisRepository>();
        hizmetler.AddScoped<ISatisServisi, SatisServisi>();
        hizmetler.AddScoped<IReceteServisi, ReceteServisi>();
        _hizmetler = hizmetler.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        _hizmetler.GetRequiredService<OturumYoneticisi>().Baslat(kullanici, DateTime.UtcNow);
    }

    public async Task DisposeAsync() => await _hizmetler.DisposeAsync();

    private async Task<T> KapsamdaAsync<T>(Func<IServiceProvider, Task<T>> is_)
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        return await is_(kapsam.ServiceProvider);
    }

    [Theory]
    [InlineData("2FS2601")]
    [InlineData("5HC2601")]
    public async Task E09_Ayni_Recete_Iki_Bilgisayarda_Ayni_Anda_Acilirsa_Sade_Mesajla_Ayni_Kayit_Acilir(string numara)
    {
        Guid ilkAcilan = Guid.Empty;
        _medulaCevabindanOnce = async () =>
            ilkAcilan = await KapsamdaAsync(async sp => (await sp.GetRequiredService<IReceteServisi>().EReceteSorgulaAsync(numara)).Recete!.Id);

        var sonuc = await KapsamdaAsync(async sp =>
        {
            var servis = sp.GetRequiredService<IReceteServisi>();
            var ikinci = await servis.EReceteSorgulaAsync(numara);
            if (ikinci.Recete is null)
            {
                ikinci = await servis.EReceteSorgulaAsync(numara);
            }
            await servis.KatilimPayiHesaplaAsync(ikinci.Recete!.Id);
            return ikinci;
        });

        Assert.Equal(ilkAcilan, sonuc.Recete!.Id);
        Assert.Contains("başka bir bilgisayarda", sonuc.Mesaj);
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM recete.receteler"));
    }

    [Fact]
    public async Task E10_Coken_MEDULA_Donunce_Giden_Kutusundaki_Recete_Veritabaninda_Provizyon_Alir()
    {
        var receteId = await KapsamdaAsync(async sp => (await sp.GetRequiredService<IReceteServisi>().EReceteSorgulaAsync("2FS2601")).Recete!.Id);
        foreach (var karekod in _karekodlar)
        {
            await KapsamdaAsync(sp => sp.GetRequiredService<IReceteServisi>().KarekodEsleAsync(receteId, karekod));
        }

        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        var karsilama = await KapsamdaAsync(sp => sp.GetRequiredService<IReceteServisi>().KarsilaAsync(receteId));

        Assert.True(karsilama.GidenKutusundaMi);
        Assert.Equal("GidenKutusunda", await _vt.TekDegerAsync<string>($"SELECT durum FROM recete.receteler WHERE id = '{receteId}'"));
        Assert.Equal(2L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM recete.eslenen_kutular"));
        Assert.Equal(2, await _vt.TekDegerAsync<int>("SELECT jsonb_array_length(icerik->'kutular') FROM mesaj.giden_mesajlar WHERE durum = 'Bekliyor'"));
        Assert.Equal(19.73m, await _vt.TekDegerAsync<decimal>($"SELECT recete_katilim_payi + (SELECT sum(katilim_payi) FROM recete.recete_kalemleri WHERE recete_id = '{receteId}') FROM recete.receteler WHERE id = '{receteId}'"));

        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Onay);
        var gonderim = await KapsamdaAsync(sp => sp.GetRequiredService<IGidenKutusuServisi>().BekleyenleriGonderAsync(zamaniBeklemeden: true));

        Assert.Equal(1, gonderim.Gonderilen);
        Assert.Equal("Karsilandi", await _vt.TekDegerAsync<string>($"SELECT durum FROM recete.receteler WHERE id = '{receteId}'"));
        Assert.StartsWith("PRV", await _vt.TekDegerAsync<string>($"SELECT provizyon_no FROM recete.receteler WHERE id = '{receteId}'"));
        Assert.Equal("Gonderildi", await _vt.TekDegerAsync<string>("SELECT durum FROM mesaj.giden_mesajlar"));
    }

    [Fact]
    public async Task E09_Karsilanan_Recetenin_Odemesi_Gercek_Satista_Alinir_Kutular_Satilir()
    {
        var receteId = await KapsamdaAsync(async sp => (await sp.GetRequiredService<IReceteServisi>().EReceteSorgulaAsync("2FS2601")).Recete!.Id);
        foreach (var karekod in _karekodlar)
        {
            await KapsamdaAsync(sp => sp.GetRequiredService<IReceteServisi>().KarekodEsleAsync(receteId, karekod));
        }
        await KapsamdaAsync(sp => sp.GetRequiredService<IReceteServisi>().KarsilaAsync(receteId));
        var hastaId = await _vt.TekDegerAsync<Guid>("SELECT id FROM cari.hastalar");

        var toplu = await KapsamdaAsync(sp => sp.GetRequiredService<IReceteServisi>().TekOdemedeToplaAsync(hastaId, [receteId]));
        var odeme = await KapsamdaAsync(sp => sp.GetRequiredService<ISatisServisi>().OdemeAlAsync(toplu.Satis.Id, OdemeTipi.Nakit, toplu.HastaninOdeyecegi));

        Assert.True(odeme.SatisTamamlandi);
        Assert.Equal(receteId, await _vt.TekDegerAsync<Guid>($"SELECT recete_id FROM satis.satislar WHERE id = '{toplu.Satis.Id}'"));
        Assert.Equal(toplu.Satis.Id, await _vt.TekDegerAsync<Guid>($"SELECT satis_id FROM recete.receteler WHERE id = '{receteId}'"));
        Assert.Equal(2L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.karekod_kutulari WHERE durum = 'Satildi'"));
        Assert.Equal(toplu.KurumToplami, await _vt.TekDegerAsync<decimal>($"SELECT tutar FROM satis.odemeler WHERE satis_id = '{toplu.Satis.Id}' AND odeme_tipi = 'Kurum'"));
    }

    [Fact]
    public async Task E09_Kurumun_Tamamini_Odedigi_Recete_Satisa_Baglanir_Ve_Fis_Kapanir()
    {
        var receteId = await KapsamdaAsync(async sp => (await sp.GetRequiredService<IReceteServisi>().EReceteSorgulaAsync("2FS2601")).Recete!.Id);
        foreach (var karekod in _karekodlar)
        {
            await KapsamdaAsync(sp => sp.GetRequiredService<IReceteServisi>().KarekodEsleAsync(receteId, karekod));
        }
        await KapsamdaAsync(sp => sp.GetRequiredService<IReceteServisi>().KarsilaAsync(receteId));
        await _vt.SatirlarAsync("UPDATE recete.receteler SET recete_katilim_payi = 0 RETURNING id::text");
        await _vt.SatirlarAsync("UPDATE recete.recete_kalemleri SET katilim_payi = 0 RETURNING id::text");
        var hastaId = await _vt.TekDegerAsync<Guid>("SELECT id FROM cari.hastalar");

        var toplu = await KapsamdaAsync(sp => sp.GetRequiredService<IReceteServisi>().TekOdemedeToplaAsync(hastaId, [receteId]));

        Assert.Equal(0m, toplu.HastaninOdeyecegi);
        Assert.False(toplu.Satis.AcikMi);
        Assert.Equal(toplu.Satis.Id, await _vt.TekDegerAsync<Guid>($"SELECT satis_id FROM recete.receteler WHERE id = '{receteId}'"));
        Assert.Equal(2L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.karekod_kutulari WHERE durum = 'Satildi'"));
    }

    private sealed class AradaIsYapanMedula(IMedulaServisi ic, ReceteUctanUcaTestleri test) : IMedulaServisi
    {
        public string SistemAdi => ic.SistemAdi;

        public async Task<MedulaSonucu> EReceteSorgulaAsync(string eReceteNo, CancellationToken iptal = default)
        {
            if (Interlocked.Exchange(ref test._medulaCevabindanOnce, null) is { } is_)
            {
                await is_();
            }
            return await ic.EReceteSorgulaAsync(eReceteNo, iptal);
        }

        public Task<MedulaSonucu> HastaninEReceteleriniSorgulaAsync(string hastaAdSoyad, string? tcKimlikNo, string acikEReceteNo, CancellationToken iptal = default) =>
            ic.HastaninEReceteleriniSorgulaAsync(hastaAdSoyad, tcKimlikNo, acikEReceteNo, iptal);

        public Task<MedulaSonucu> ReceteKaydetAsync(MedulaReceteIstegi istek, CancellationToken iptal = default) => ic.ReceteKaydetAsync(istek, iptal);
    }
}
