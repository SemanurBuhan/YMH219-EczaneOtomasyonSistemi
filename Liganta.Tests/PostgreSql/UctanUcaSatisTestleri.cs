using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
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
public sealed class UctanUcaSatisTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";
    private const string BarkodluBarkod = "8699504020014";

    private readonly PostgreSqlVeritabani _vt;
    private ServiceProvider _hizmetler = null!;
    private Guid _barkodluUrunId;
    private Guid _karekodluUrunId;

    public UctanUcaSatisTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kasiyer", olusturma: DateTime.UtcNow);
        await using (var baglam = _vt.YeniBaglam())
        {
            var barkodlu = new IlacDisiUrun("Nemlendirici Krem", new Barkod(BarkodluBarkod), 100m, 20, 0, UrunKategorisi.Diger);
            var karekodlu = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 0, UrunKategorisi.Diger);
            _barkodluUrunId = barkodlu.Id;
            _karekodluUrunId = karekodlu.Id;
            var parti1 = new StokPartisi(barkodlu.Id, "BRK1", new DateOnly(2027, 12, 31), 10, 60m, DateTime.UtcNow);
            var parti2 = new StokPartisi(karekodlu.Id, "LOT1", new DateOnly(2027, 12, 31), 5, 90m, DateTime.UtcNow);
            baglam.Kullanicilar.Add(kullanici);
            baglam.Urunler.AddRange(barkodlu, karekodlu);
            baglam.StokPartileri.AddRange(parti1, parti2);
            baglam.StokHareketleri.Add(new StokHareketi(barkodlu.Id, parti1.Id, StokHareketTuru.MalKabul, 10, DateTime.UtcNow, "açılış"));
            baglam.StokHareketleri.Add(new StokHareketi(karekodlu.Id, parti2.Id, StokHareketTuru.MalKabul, 5, DateTime.UtcNow, "açılış"));
            for (var i = 1; i <= 5; i++)
            {
                baglam.KarekodKutulari.Add(new KarekodKutu(karekodlu.Barkod, $"SN{i}", "LOT1", new DateOnly(2027, 12, 31), parti2.Id));
            }
            await baglam.SaveChangesAsync();
        }

        var hizmetler = new ServiceCollection();
        hizmetler.AddSingleton(TimeProvider.System);
        hizmetler.AddSingleton<ISimulatorAyarlari>(_ =>
        {
            var ayarlar = new SimulatorAyarlari { YanitGecikmesi = TimeSpan.Zero };
            ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Onay);
            return ayarlar;
        });
        hizmetler.AddSingleton<IPosServisi>(sp => new ZamanAsimliPosServisi(
            new PosSimulatoru(sp.GetRequiredService<ISimulatorAyarlari>(), sp.GetRequiredService<TimeProvider>()),
            sp.GetRequiredService<TimeProvider>()));
        hizmetler.AddSingleton<IKarekodCozucu, KarekodCozucu>();
        hizmetler.AddDbContext<LigantaDbContext>(s => s.UseNpgsql(_vt.BaglantiCumlesi));
        hizmetler.AddScoped<ISiraliIslem, PostgreSqlSiraliIslem>();
        hizmetler.AddSingleton<OturumYoneticisi>();
        hizmetler.AddSingleton<IOturum>(sp => sp.GetRequiredService<OturumYoneticisi>());
        hizmetler.AddSingleton<IYetkiDenetleyici, OturumYetkiDenetleyicisi>();
        hizmetler.AddScoped<IDenetimKaydiRepository, DenetimKaydiRepository>();
        hizmetler.AddScoped<IDenetimKaydedici, DenetimKaydedici>();
        hizmetler.AddScoped<IUrunRepository, UrunRepository>();
        hizmetler.AddScoped<IStokRepository, StokRepository>();
        hizmetler.AddScoped<IKarekodKutuRepository, KarekodKutuRepository>();
        hizmetler.AddScoped<IStokServisi, StokServisi>();
        hizmetler.AddScoped<ISatisRepository, SatisRepository>();
        hizmetler.AddScoped<ISatisServisi, SatisServisi>();
        _hizmetler = hizmetler.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        _hizmetler.GetRequiredService<OturumYoneticisi>().Baslat(kullanici, DateTime.UtcNow);
    }

    public async Task DisposeAsync() => await _hizmetler.DisposeAsync();

    private static string Karekod(int sira) => $"01{Gtin14}1727123110LOT1{GS}21SN{sira}";

    private Task<T> ServisteAsync<T>(Func<ISatisServisi, Task<T>> is_)
    {
        return Calistir();

        async Task<T> Calistir()
        {
            await using var kapsam = _hizmetler.CreateAsyncScope();
            return await is_(kapsam.ServiceProvider.GetRequiredService<ISatisServisi>());
        }
    }

    private async Task DurumuDogrulaAsync(Guid satisId, int barkodluKalan, int karekodluKalan, long satisHareketi)
    {
        Assert.Equal("Tamamlandi", await _vt.TekDegerAsync<string>($"SELECT durum FROM satis.satislar WHERE id = '{satisId}'"));
        Assert.Equal(barkodluKalan, await _vt.TekDegerAsync<int>($"SELECT miktar FROM stok.partiler WHERE urun_id = '{_barkodluUrunId}'"));
        Assert.Equal(karekodluKalan, await _vt.TekDegerAsync<int>($"SELECT miktar FROM stok.partiler WHERE urun_id = '{_karekodluUrunId}'"));
        Assert.Equal(satisHareketi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler WHERE tur = 'Satis'"));
    }

    [Fact]
    public async Task F01_TekKapsamdaBarkodluUrunNakitTamOdemeSatisiTamamlar()
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        var servis = kapsam.ServiceProvider.GetRequiredService<ISatisServisi>();

        var satis = await servis.YeniSatisBaslatAsync();
        await servis.UrunEkleAsync(satis.Id, _barkodluUrunId, 2);
        var sonuc = await servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, 200m);

        Assert.True(sonuc.SatisTamamlandi);
        await DurumuDogrulaAsync(satis.Id, 8, 5, 1);
    }

    [Fact]
    public async Task F01_TekKapsamdaBarkodluVeKarekodluSepetKartlaTamamlanir()
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        var servis = kapsam.ServiceProvider.GetRequiredService<ISatisServisi>();

        var satis = await servis.YeniSatisBaslatAsync();
        await servis.UrunEkleAsync(satis.Id, _barkodluUrunId, 1);
        await servis.KarekodlaEkleAsync(satis.Id, Karekod(1));
        var sonuc = await servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, 250m);

        Assert.True(sonuc.SatisTamamlandi);
        await DurumuDogrulaAsync(satis.Id, 9, 4, 2);
        Assert.Equal("Satildi", await _vt.TekDegerAsync<string>("SELECT durum FROM stok.karekod_kutulari WHERE seri_no = 'SN1'"));
    }

    [Fact]
    public async Task F01_TekKapsamdaKismiNakitVeKalanKartTamamlanir()
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        var servis = kapsam.ServiceProvider.GetRequiredService<ISatisServisi>();

        var satis = await servis.YeniSatisBaslatAsync();
        await servis.UrunEkleAsync(satis.Id, _barkodluUrunId, 3);
        var nakit = await servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, 100m);
        var kart = await servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, 200m);

        Assert.False(nakit.SatisTamamlandi);
        Assert.True(kart.SatisTamamlandi);
        await DurumuDogrulaAsync(satis.Id, 7, 5, 1);
        Assert.Equal(2L, await _vt.TekDegerAsync<long>($"SELECT count(*) FROM satis.odemeler WHERE satis_id = '{satis.Id}'"));
    }

    [Fact]
    public async Task F01_HerIslemAyriKapsamdaBarkodluVeKarekodluSepetKismiNakitKalanKartTamamlanir()
    {
        var satis = await ServisteAsync(s => s.YeniSatisBaslatAsync());
        await ServisteAsync(s => s.UrunEkleAsync(satis.Id, _barkodluUrunId, 2));
        await ServisteAsync(s => s.KarekodlaEkleAsync(satis.Id, Karekod(2)));
        var nakit = await ServisteAsync(s => s.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, 100m));
        var kart = await ServisteAsync(s => s.OdemeAlAsync(satis.Id, OdemeTipi.Kart, 250m));

        Assert.False(nakit.SatisTamamlandi);
        Assert.True(kart.SatisTamamlandi);
        await DurumuDogrulaAsync(satis.Id, 8, 4, 2);
    }

    [Fact]
    public async Task F01_HerIslemAyriKapsamdaBarkodluUrunNakitTamOdemeSatisiTamamlar()
    {
        var satis = await ServisteAsync(s => s.YeniSatisBaslatAsync());
        await ServisteAsync(s => s.UrunEkleAsync(satis.Id, _barkodluUrunId, 1));
        var sonuc = await ServisteAsync(s => s.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, 100m));

        Assert.True(sonuc.SatisTamamlandi);
        await DurumuDogrulaAsync(satis.Id, 9, 5, 1);
    }
}
