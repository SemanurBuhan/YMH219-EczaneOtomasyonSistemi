using Liganta.Core.Cariler;
using Liganta.Core.Hastalar;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Data.Demo;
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

    [Fact]
    public async Task E20_Demo_Sifirlama_Satis_Kasa_Ve_Cari_Kaydi_Varken_Calisir()
    {
        await _vt.DemoYukleAsync();
        var demoSatisSayisi = await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satislar");
        Assert.True(demoSatisSayisi > 0);
        var demoKasaSayisi = await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.kasa_oturumlari");
        var demoHesapSayisi = await _vt.TekDegerAsync<long>("SELECT count(*) FROM cari.hesaplar");
        await using (var baglam = _vt.YeniBaglam())
        {
            var kullanici = baglam.Kullanicilar.First();
            var urun = baglam.Urunler.First();
            var hasta = new Hasta("Ayşe Yılmaz", TcKimlikNo.Olustur("10000000146"), null, null, DateTime.UtcNow);
            baglam.Hastalar.Add(hasta);
            var hesap = CariHesap.HastaIcin(hasta.Id, DateTime.UtcNow);
            hesap.HareketEkle(CariHareketTuru.VeresiyeSatis, 50m, DateTime.UtcNow, kullanici.Id, "Satış", Guid.NewGuid());
            baglam.CariHesaplar.Add(hesap);
            var kasa = new KasaOturumu(100m, kullanici.Id, DateTime.UtcNow);
            kasa.HareketEkle(KasaHareketTuru.NakitTahsilat, 10m, DateTime.UtcNow, kullanici.Id, "Tahsilat", null, hesap.Id);
            baglam.KasaOturumlari.Add(kasa);
            var satis = new Core.Satislar.Satis("S-1", DateTime.UtcNow, kullanici.Id, hasta.Id);
            satis.KalemEkle(urun.Id, urun.Ad, 1, 10m, 20);
            baglam.Satislar.Add(satis);
            await baglam.SaveChangesAsync();
        }

        await using (var baglam = _vt.YeniBaglam())
        {
            await PostgreSqlVeritabani.DemoYukleyici().SifirlaAsync(baglam, DateTime.UtcNow, "eczaci");
        }

        Assert.Equal(0, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satislar WHERE satis_no = 'S-1'"));
        Assert.Equal(demoSatisSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satislar"));
        Assert.Equal(demoKasaSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.kasa_oturumlari"));
        Assert.Equal(0, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.kasa_oturumlari WHERE kapanis_zamani IS NULL"));
        Assert.Equal(demoHesapSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM cari.hesaplar"));
        Assert.Equal(0, await _vt.TekDegerAsync<long>("SELECT count(*) FROM cari.hastalar WHERE ad_soyad = 'Ayşe Yılmaz'"));
        Assert.True(await _vt.TekDegerAsync<long>("SELECT count(*) FROM cari.kronik_ilaclar") > 0);
        Assert.True(await _vt.TekDegerAsync<long>("SELECT count(*) FROM katalog.urunler") > 0);
    }
}
