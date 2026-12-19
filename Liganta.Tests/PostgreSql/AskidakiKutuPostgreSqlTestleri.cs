using Liganta.Core.DisSistemler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class AskidakiKutuPostgreSqlTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";

    private readonly PostgreSqlVeritabani _vt;
    private readonly AyarlanabilirSaat _saat = new(new DateTime(2026, 12, 19, 10, 0, 0));
    private Kullanici _kullanici = null!;
    private Guid _urunId;
    private Guid _partiId;

    public AskidakiKutuPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await using var baglam = _vt.YeniBaglam();
        var urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 0, UrunKategorisi.Diger);
        var parti = new StokPartisi(urun.Id, "LOT1", new DateOnly(2027, 12, 31), 5, 90m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        _urunId = urun.Id;
        _partiId = parti.Id;
        _kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kasiyer", olusturma: DateTime.UtcNow);
        baglam.Kullanicilar.Add(_kullanici);
        baglam.Urunler.Add(urun);
        baglam.StokPartileri.Add(parti);
        baglam.StokHareketleri.Add(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.MalKabul, 5, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), "açılış"));
        for (var i = 1; i <= 5; i++)
        {
            baglam.KarekodKutulari.Add(new KarekodKutu(urun.Barkod, $"SN{i}", "LOT1", new DateOnly(2027, 12, 31), parti.Id));
        }
        await baglam.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Karekod(int sira) => $"01{Gtin14}1727123110LOT1{GS}21SN{sira}";

    private Task<Guid> KutuIdAsync(int sira) => _vt.TekDegerAsync<Guid>($"SELECT id FROM stok.karekod_kutulari WHERE seri_no = 'SN{sira}'");

    private Task<string?> KutuDurumuAsync(int sira) => _vt.TekDegerAsync<string>($"SELECT durum FROM stok.karekod_kutulari WHERE seri_no = 'SN{sira}'");

    private async Task<Satis> KismiKartOdemeliSatisAsync(int kutuSirasi)
    {
        await using var baglam = _vt.YeniBaglam();
        var ayarlar = new SimulatorAyarlari { YanitGecikmesi = TimeSpan.Zero };
        var oturum = new OturumYoneticisi();
        oturum.Baslat(_kullanici, DateTime.UtcNow);
        var urunler = new UrunRepository(baglam);
        var stok = new StokRepository(baglam);
        var cozucu = new KarekodCozucu();
        var servis = new SatisServisi(new SatisRepository(baglam), urunler, stok, new KarekodKutuRepository(baglam), new StokServisi(urunler, stok, cozucu, _saat), cozucu,
            new ZamanAsimliPosServisi(new PosSimulatoru(ayarlar, _saat), _saat), new OturumYetkiDenetleyicisi(oturum), oturum, _saat, new SahteDenetimKaydedici());
        var satis = await servis.YeniSatisBaslatAsync();
        await servis.KarekodlaEkleAsync(satis.Id, Karekod(kutuSirasi));
        var sonuc = await servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, 100m);
        Assert.True(sonuc.Basarili);
        Assert.False(sonuc.SatisTamamlandi);
        return satis;
    }

    private async Task<AskidakiKutuSonucu> BirakAsync(bool oturumlu = false)
    {
        await using var baglam = _vt.YeniBaglam();
        var oturum = new OturumYoneticisi();
        if (oturumlu)
        {
            oturum.Baslat(_kullanici, DateTime.UtcNow);
        }
        var servis = new YarimSatisServisi(new SatisRepository(baglam), new KarekodKutuRepository(baglam), new AskidakiKutuRepository(baglam), oturum, _saat, new SahteDenetimKaydedici());
        return await servis.AskidakiKutulariBirakAsync();
    }

    private async Task SahipsizAyrilmisKutuOlusturAsync(int sira)
    {
        await using var baglam = _vt.YeniBaglam();
        Assert.True(await new KarekodKutuRepository(baglam).AyirAsync(await KutuIdAsync(sira), _saat.GetUtcNow().UtcDateTime));
    }

    [Fact]
    public async Task E11_Sahipsiz_Ayrilmis_Kutu_Uygulama_Acilirken_Stoga_Doner()
    {
        await SahipsizAyrilmisKutuOlusturAsync(1);
        Assert.Equal("Ayrildi", await KutuDurumuAsync(1));
        _saat.Ilerlet(TimeSpan.FromMinutes(2));

        var sonuc = await BirakAsync();

        Assert.Equal(1, sonuc.SahipsizBirakilan);
        Assert.Equal(0, sonuc.HareketsizSatistanBirakilan);
        Assert.Equal("Stokta", await KutuDurumuAsync(1));
    }

    [Fact]
    public async Task E11_Cok_Yeni_Ayrilmis_Kutu_Bir_Dakika_Dolmadan_Birakilmaz()
    {
        await SahipsizAyrilmisKutuOlusturAsync(1);
        _saat.Ilerlet(TimeSpan.FromSeconds(30));

        var sonuc = await BirakAsync();

        Assert.Equal(0, sonuc.SahipsizBirakilan);
        Assert.Equal("Ayrildi", await KutuDurumuAsync(1));
    }

    [Fact]
    public async Task E11_Acik_Satisa_Ait_Ayrilmis_Kutu_15_Dakikadan_Once_Yerinde_Kalir()
    {
        await KismiKartOdemeliSatisAsync(1);
        _saat.Ilerlet(TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(59));

        var sonuc = await BirakAsync();

        Assert.False(sonuc.KutuBirakildiMi);
        Assert.Equal("Ayrildi", await KutuDurumuAsync(1));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satis_kalemleri WHERE kutu_ayrildi"));
    }

    [Fact]
    public async Task E11_15_Dakika_Hareketsiz_Satisin_Kutusu_Doner_Kalem_Isareti_Kalkar_Satis_Silinmez()
    {
        var satis = await KismiKartOdemeliSatisAsync(1);
        _saat.Ilerlet(YarimSatisKurallari.HareketsizlikSuresi);

        var sonuc = await BirakAsync();

        Assert.Equal(1, sonuc.HareketsizSatistanBirakilan);
        Assert.Equal([satis.SatisNo], sonuc.SatisNolari);
        Assert.Equal("Stokta", await KutuDurumuAsync(1));
        Assert.Equal(0L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satis_kalemleri WHERE kutu_ayrildi"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>($"SELECT count(*) FROM satis.satislar WHERE id = '{satis.Id}' AND durum = 'Acik'"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>($"SELECT count(*) FROM satis.satis_kalemleri WHERE satis_id = '{satis.Id}'"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>($"SELECT count(*) FROM satis.odemeler WHERE satis_id = '{satis.Id}'"));
    }

    [Fact]
    public async Task E11_Uygulama_Acilisinda_Oturumsuz_Calisir_Sahipli_Kutuya_Dokunmaz_Sahipsizi_Birakir()
    {
        await KismiKartOdemeliSatisAsync(1);
        await SahipsizAyrilmisKutuOlusturAsync(2);
        _saat.Ilerlet(TimeSpan.FromMinutes(5));

        var sonuc = await BirakAsync(oturumlu: false);

        Assert.Equal(1, sonuc.SahipsizBirakilan);
        Assert.Equal("Ayrildi", await KutuDurumuAsync(1));
        Assert.Equal("Stokta", await KutuDurumuAsync(2));
    }

    [Fact]
    public async Task E11_Birakilan_Kutu_Yeniden_Okutulup_Satis_Tamamlanabilir_Stok_Bir_Kez_Duser()
    {
        var satis = await KismiKartOdemeliSatisAsync(1);
        _saat.Ilerlet(YarimSatisKurallari.HareketsizlikSuresi);
        await BirakAsync();

        await using var baglam = _vt.YeniBaglam();
        var ayarlar = new SimulatorAyarlari { YanitGecikmesi = TimeSpan.Zero };
        var oturum = new OturumYoneticisi();
        oturum.Baslat(_kullanici, DateTime.UtcNow);
        var urunler = new UrunRepository(baglam);
        var stok = new StokRepository(baglam);
        var cozucu = new KarekodCozucu();
        var servis = new SatisServisi(new SatisRepository(baglam), urunler, stok, new KarekodKutuRepository(baglam), new StokServisi(urunler, stok, cozucu, _saat), cozucu,
            new ZamanAsimliPosServisi(new PosSimulatoru(ayarlar, _saat), _saat), new OturumYetkiDenetleyicisi(oturum), oturum, _saat, new SahteDenetimKaydedici());

        var sonuc = await servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, 50m);

        Assert.True(sonuc.SatisTamamlandi);
        Assert.Equal("Satildi", await KutuDurumuAsync(1));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler WHERE tur = 'Satis'"));
    }
}
