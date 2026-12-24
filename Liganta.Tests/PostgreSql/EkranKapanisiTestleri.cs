using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Karekod;
using Liganta.Core.Stok;
using Liganta.Data;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Liganta.Tests.PostgreSql;

[Collection(EkranKapanisiKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class EkranKapanisiTestleri : IAsyncLifetime
{
    private const int IptalBeklemeMs = 200;
    private static readonly TimeSpan Bekleme = TimeSpan.FromSeconds(20);
    private readonly PostgreSqlVeritabani _vt;
    private ServiceProvider? _hizmetler;

    public EkranKapanisiTestleri(EkranKapanisiVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        var baglantiCumlesi = new NpgsqlConnectionStringBuilder(_vt.BaglantiCumlesi) { CancellationTimeout = IptalBeklemeMs }.ConnectionString;
        var hizmetler = new ServiceCollection();
        hizmetler.AddSingleton(TimeProvider.System);
        hizmetler.AddSingleton<IKarekodCozucu, KarekodCozucu>();
        hizmetler.AddDbContext<LigantaDbContext>(s => s.UseNpgsql(baglantiCumlesi));
        hizmetler.AddScoped<IUrunRepository, UrunRepository>();
        hizmetler.AddScoped<IStokRepository, StokRepository>();
        hizmetler.AddScoped<IStokServisi, StokServisi>();
        hizmetler.AddScoped<IAnaSayfaOzetServisi, AnaSayfaOzetServisi>();
        _hizmetler = hizmetler.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await _vt.DemoYukleAsync();
    }

    public async Task DisposeAsync()
    {
        if (_hizmetler is not null)
        {
            await _hizmetler.DisposeAsync();
        }
    }

    [Fact]
    public async Task Ana_Sayfa_Yuklenirken_Ekran_Yuz_Kez_Kapatilinca_Baglanti_Bozulmaz_Ve_Sonraki_Ekran_Veriyi_Dogru_Okur()
    {
        var beklenen = await OzetAlAsync();
        var hatalar = new List<string>();

        for (var tur = 0; tur < 100; tur++)
        {
            var kapsam = Ac();
            kapsam.Isler.HataOlustu += (_, bilgi) =>
            {
                if (!bilgi.IptalSirasinda)
                {
                    lock (hatalar)
                    {
                        hatalar.Add(bilgi.Hata.GetBaseException().Message);
                    }
                }
            };
            var servis = kapsam.Hizmetler.GetRequiredService<IAnaSayfaOzetServisi>();
            _ = kapsam.Isler.Baslat(iptal => servis.OzetGetirAsync(iptal));
            await Task.Delay(tur % 9);

            try
            {
                await kapsam.KapatAsync().WaitAsync(Bekleme);
            }
            catch (Exception hata)
            {
                hatalar.Add($"{tur}. kapanış: {hata.GetType().Name}: {hata.Message}");
            }

            var sonraki = await OzetAlAsync().WaitAsync(Bekleme);
            Assert.Equal(beklenen.ToplamUrunSayisi, sonraki.ToplamUrunSayisi);
            Assert.Equal(beklenen.KritikStokUrunSayisi, sonraki.KritikStokUrunSayisi);
            Assert.Equal(beklenen.MiadiYaklasanKutuSayisi, sonraki.MiadiYaklasanKutuSayisi);
        }

        Assert.Empty(hatalar);
        Assert.True(beklenen.ToplamUrunSayisi > 0);
    }

    [Fact]
    public async Task Kapanis_Bitince_Ekranin_Isleri_Bitmis_Ve_Veritabaninda_Asili_Sorgu_Kalmamis_Olur()
    {
        var kapsam = Ac();
        var servis = kapsam.Hizmetler.GetRequiredService<IAnaSayfaOzetServisi>();
        _ = kapsam.Isler.Baslat(iptal => servis.OzetGetirAsync(iptal));

        await kapsam.KapatAsync().WaitAsync(Bekleme);

        Assert.Equal(0, kapsam.Isler.CalisanIsSayisi);
        var asili = await _vt.TekDegerAsync<long>(
            "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND backend_type = 'client backend' AND state = 'active' AND pid <> pg_backend_pid()");
        Assert.Equal(0, asili);
    }

    private IsKapsami Ac()
    {
        var kapsam = _hizmetler!.CreateAsyncScope();
        return new IsKapsami(kapsam, kapsam.ServiceProvider, new IsTakipcisi());
    }

    private async Task<StokOzeti> OzetAlAsync()
    {
        await using var kapsam = _hizmetler!.CreateAsyncScope();
        return await kapsam.ServiceProvider.GetRequiredService<IAnaSayfaOzetServisi>().StokOzetiGetirAsync();
    }
}
