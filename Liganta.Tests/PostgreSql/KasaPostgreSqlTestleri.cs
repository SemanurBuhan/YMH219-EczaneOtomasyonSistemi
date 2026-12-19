using Liganta.Core.Kalicilik;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class KasaPostgreSqlTestleri : IAsyncLifetime
{
    private readonly PostgreSqlVeritabani _vt;
    private Kullanici _kullanici = null!;

    public KasaPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await using var baglam = _vt.YeniBaglam();
        _kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci, "eczaci", olusturma: DateTime.UtcNow);
        baglam.Kullanicilar.Add(_kullanici);
        await baglam.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task E21_Iki_Acik_Kasa_Veritabaninda_Reddedilir()
    {
        await using var birinci = _vt.YeniBaglam();
        await using var ikinci = _vt.YeniBaglam();
        var kasa1 = new KasaRepository(birinci);
        var kasa2 = new KasaRepository(ikinci);
        await kasa1.EkleAsync(new KasaOturumu(100m, _kullanici.Id, DateTime.UtcNow));
        await kasa2.EkleAsync(new KasaOturumu(200m, _kullanici.Id, DateTime.UtcNow));

        await kasa1.KaydetAsync();

        await Assert.ThrowsAsync<BenzersizlikHatasi>(() => kasa2.KaydetAsync());
    }

    [Fact]
    public async Task E21_Gun_Sonu_Sirasinda_Araya_Giren_Hareket_Gun_Sonunu_Reddeder()
    {
        Guid oturumId;
        await using (var hazirlik = _vt.YeniBaglam())
        {
            var oturum = new KasaOturumu(100m, _kullanici.Id, DateTime.UtcNow);
            hazirlik.KasaOturumlari.Add(oturum);
            await hazirlik.SaveChangesAsync();
            oturumId = oturum.Id;
        }
        await using var eczaci = _vt.YeniBaglam();
        await using var kalfa = _vt.YeniBaglam();
        var eczaciDeposu = new KasaRepository(eczaci);
        var kalfaDeposu = new KasaRepository(kalfa);
        var gunSonuOturumu = await eczaciDeposu.AcikOturumGetirAsync();
        var kalfaOturumu = await kalfaDeposu.AcikOturumGetirAsync();
        Assert.Equal(oturumId, gunSonuOturumu!.Id);

        kalfaOturumu!.HareketEkle(KasaHareketTuru.Masraf, 20m, DateTime.UtcNow, _kullanici.Id, "Kargo");
        await kalfaDeposu.GuncelleAsync(kalfaOturumu);
        await kalfaDeposu.KaydetAsync();
        gunSonuOturumu.Kapat(100m, null, DateTime.UtcNow, _kullanici.Id);
        await eczaciDeposu.GuncelleAsync(gunSonuOturumu);

        await Assert.ThrowsAsync<EszamanlilikHatasi>(() => eczaciDeposu.KaydetAsync());
    }
}
