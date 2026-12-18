using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Fiyatlar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Sayim;
using Liganta.Core.Stok;
using Liganta.Core.UrunKarti;
using Liganta.Data;
using Liganta.Data.Isler;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.Tests.PostgreSql;

public sealed class Bilgisayar : IAsyncDisposable
{
    public const int TestParolaTekrari = Pbkdf2ParolaOzetleyici.EnAzTekrar;

    private readonly ServiceProvider _hizmetler;

    public Bilgisayar(PostgreSqlVeritabani vt, TimeProvider? saat = null, string? baglantiCumlesi = null)
    {
        var hizmetler = new ServiceCollection();
        hizmetler.AddSingleton(saat ?? TimeProvider.System);
        hizmetler.AddSingleton<IKarekodCozucu, KarekodCozucu>();
        hizmetler.AddSingleton<FiyatListesiOkuyucu>();
        hizmetler.AddDbContextFactory<LigantaDbContext>(s => s.UseNpgsql(baglantiCumlesi ?? vt.BaglantiCumlesi));
        hizmetler.AddSingleton<OturumYoneticisi>();
        hizmetler.AddSingleton<IOturum>(sp => sp.GetRequiredService<OturumYoneticisi>());
        hizmetler.AddSingleton<IYetkiDenetleyici, OturumYetkiDenetleyicisi>();
        hizmetler.AddSingleton<IParolaOzetleyici>(_ => new Pbkdf2ParolaOzetleyici(TestParolaTekrari));
        hizmetler.AddScoped<ISiraliIslem, PostgreSqlSiraliIslem>();
        hizmetler.AddScoped<IKullaniciRepository, KullaniciRepository>();
        hizmetler.AddScoped<IDenetimKaydiRepository, DenetimKaydiRepository>();
        hizmetler.AddScoped<IDenetimKaydedici, DenetimKaydedici>();
        hizmetler.AddScoped<IGirisServisi, GirisServisi>();
        hizmetler.AddScoped<IUrunKartiServisi, UrunKartiServisi>();
        hizmetler.AddScoped<IStokSayimServisi, StokSayimServisi>();
        hizmetler.AddScoped<IUrunRepository, UrunRepository>();
        hizmetler.AddScoped<IStokRepository, StokRepository>();
        hizmetler.AddScoped<IStokServisi, StokServisi>();
        hizmetler.AddScoped<IFiyatListesiServisi, FiyatListesiServisi>();
        hizmetler.AddScoped<IAnaSayfaOzetServisi, AnaSayfaOzetServisi>();
        hizmetler.AddScoped<IEczaneBilgisiRepository, EczaneBilgisiRepository>();
        hizmetler.AddScoped<IKullaniciYonetimRepository, KullaniciRepository>();
        hizmetler.AddScoped<IIlkKurulumServisi, IlkKurulumServisi>();
        hizmetler.AddScoped<IKullaniciYonetimServisi, KullaniciYonetimServisi>();
        hizmetler.AddScoped<IGirisEkraniServisi, GirisEkraniServisi>();
        hizmetler.AddScoped<IHesapServisi, HesapServisi>();
        _hizmetler = hizmetler.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    public IOturum Oturum => _hizmetler.GetRequiredService<IOturum>();

    public async Task<T> CalistirAsync<TServis, T>(Func<TServis, Task<T>> isTanimi) where TServis : notnull
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        return await isTanimi(kapsam.ServiceProvider.GetRequiredService<TServis>());
    }

    public async Task CalistirAsync<TServis>(Func<TServis, Task> isTanimi) where TServis : notnull
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        await isTanimi(kapsam.ServiceProvider.GetRequiredService<TServis>());
    }

    public async Task GirisAsync(string kullaniciAdi, string parola)
    {
        var sonuc = await CalistirAsync<IGirisServisi, GirisSonucu>(s => s.GirisYapAsync(kullaniciAdi, parola));
        Assert.True(sonuc.Basarili, $"{kullaniciAdi} giriş yapamadı: {sonuc.HataMesaji}");
    }

    public ValueTask DisposeAsync() => _hizmetler.DisposeAsync();
}
