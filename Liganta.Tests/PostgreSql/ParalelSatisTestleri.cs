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
public sealed class ParalelSatisTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";
    private const int KutuSayisi = 8;

    private readonly PostgreSqlVeritabani _vt;
    private Kullanici _kullanici = null!;

    public ParalelSatisTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await using var baglam = _vt.YeniBaglam();
        var urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 0, UrunKategorisi.Diger);
        var parti = new StokPartisi(urun.Id, "LOT1", new DateOnly(2027, 12, 31), KutuSayisi, 90m, DateTime.UtcNow);
        _kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kasiyer", olusturma: DateTime.UtcNow);
        baglam.Kullanicilar.Add(_kullanici);
        baglam.Urunler.Add(urun);
        baglam.StokPartileri.Add(parti);
        baglam.StokHareketleri.Add(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.MalKabul, KutuSayisi, DateTime.UtcNow, "açılış"));
        for (var i = 1; i <= KutuSayisi; i++)
        {
            baglam.KarekodKutulari.Add(new KarekodKutu(urun.Barkod, $"SN{i}", "LOT1", new DateOnly(2027, 12, 31), parti.Id));
        }
        await baglam.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Karekod(int sira) => $"01{Gtin14}1727123110LOT1{GS}21SN{sira}";

    private Task<Guid> KutuIdAsync(int sira) => _vt.TekDegerAsync<Guid>($"SELECT id FROM stok.karekod_kutulari WHERE seri_no = 'SN{sira}'");

    private sealed class Kasa : IAsyncDisposable
    {
        private readonly LigantaDbContext _baglam;

        public Kasa(PostgreSqlVeritabani vt, Kullanici kullanici, SimulatorDurumu posDurumu = SimulatorDurumu.Onay, bool gercekSatisDeposu = false)
        {
            _baglam = vt.YeniBaglam();
            var saat = TimeProvider.System;
            var ayarlar = new SimulatorAyarlari { YanitGecikmesi = TimeSpan.Zero };
            ayarlar.DurumAyarla(DisSistemTuru.Pos, posDurumu);
            var oturum = new OturumYoneticisi();
            oturum.Baslat(kullanici, DateTime.UtcNow);
            var urunler = new UrunRepository(_baglam);
            var stok = new StokRepository(_baglam);
            var cozucu = new KarekodCozucu();
            Servis = new SatisServisi(gercekSatisDeposu ? new SatisRepository(_baglam) : new SahteSatisRepository(), urunler, stok, new KarekodKutuRepository(_baglam), new StokServisi(urunler, stok, cozucu, saat), cozucu,
                new ZamanAsimliPosServisi(new PosSimulatoru(ayarlar, saat), saat), new OturumYetkiDenetleyicisi(oturum), oturum, saat, new SahteDenetimKaydedici());
        }

        public SatisServisi Servis { get; }

        public async Task<Satis> SepetAsync(int kutuSirasi)
        {
            var satis = await Servis.YeniSatisBaslatAsync();
            await Servis.KarekodlaEkleAsync(satis.Id, Karekod(kutuSirasi));
            return satis;
        }

        public async Task<object> OdeAsync(Satis satis, OdemeTipi tip)
        {
            try
            {
                return await Servis.OdemeAlAsync(satis.Id, tip, satis.Toplam);
            }
            catch (Exception hata)
            {
                return hata;
            }
        }

        public ValueTask DisposeAsync() => _baglam.DisposeAsync();
    }

    private static async Task<T[]> AyniAndaAsync<T>(params Func<Task<T>>[] isler)
    {
        var baslat = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gorevler = isler.Select(async i =>
        {
            await baslat.Task;
            return await i();
        }).ToArray();
        baslat.SetResult();
        return await Task.WhenAll(gorevler);
    }

    [Fact]
    public async Task E08_Yirmi_Baglanti_Ayni_Kutuyu_Ayni_Anda_Ayirinca_Yalnizca_Biri_Basarir()
    {
        var kutuId = await KutuIdAsync(1);
        var baglamlar = Enumerable.Range(0, 20).Select(_ => _vt.YeniBaglam()).ToList();
        try
        {
            var sonuclar = await AyniAndaAsync(baglamlar
                .Select(b => (Func<Task<bool>>)(() => new KarekodKutuRepository(b).AyirAsync(kutuId, DateTime.UtcNow)))
                .ToArray());

            Assert.Equal(1, sonuclar.Count(s => s));
        }
        finally
        {
            foreach (var b in baglamlar)
            {
                await b.DisposeAsync();
            }
        }
        Assert.Equal("Ayrildi", await _vt.TekDegerAsync<string>($"SELECT durum FROM stok.karekod_kutulari WHERE id = '{kutuId}'"));
    }

    [Fact]
    public async Task E08_Ayrilmamis_Kutu_Birakilamaz_Ayrilan_Kutu_Birakilinca_Stoga_Doner()
    {
        var kutuId = await KutuIdAsync(1);
        await using var baglam = _vt.YeniBaglam();
        var depo = new KarekodKutuRepository(baglam);
        var izlenen = await depo.KutuGetirAsync(kutuId);

        Assert.False(await depo.AyirmayiBirakAsync(kutuId, DateTime.UtcNow));
        Assert.True(await depo.AyirAsync(kutuId, DateTime.UtcNow));
        Assert.Equal(KarekodKutuDurumu.Ayrildi, izlenen!.Durum);
        Assert.True(await depo.AyirmayiBirakAsync(kutuId, DateTime.UtcNow));
        Assert.Equal(KarekodKutuDurumu.Stokta, izlenen.Durum);
        Assert.Equal("Stokta", await _vt.TekDegerAsync<string>($"SELECT durum FROM stok.karekod_kutulari WHERE id = '{kutuId}'"));
    }

    [Theory]
    [InlineData(OdemeTipi.Nakit)]
    [InlineData(OdemeTipi.Kart)]
    public async Task E08_Iki_Kasa_Ayni_Kutuyu_Ayni_Anda_Satinca_Biri_Tamamlanir_Digeri_Reddedilir(OdemeTipi tip) =>
        await IkiKasaAyniKutuyuSatarAsync(tip, false);

    [Theory]
    [InlineData(OdemeTipi.Nakit)]
    [InlineData(OdemeTipi.Kart)]
    public async Task E08_Gercek_Satis_Deposuyla_Iki_Kasa_Ayni_Kutuyu_Satinca_Biri_Tamamlanir_Digeri_Reddedilir(OdemeTipi tip) =>
        await IkiKasaAyniKutuyuSatarAsync(tip, true);

    private async Task IkiKasaAyniKutuyuSatarAsync(OdemeTipi tip, bool gercekDepo)
    {
        for (var sira = 1; sira <= KutuSayisi; sira++)
        {
            await using var kasa1 = new Kasa(_vt, _kullanici, gercekSatisDeposu: gercekDepo);
            await using var kasa2 = new Kasa(_vt, _kullanici, gercekSatisDeposu: gercekDepo);
            var sepet1 = await kasa1.SepetAsync(sira);
            var sepet2 = await kasa2.SepetAsync(sira);

            var sonuclar = await AyniAndaAsync(() => kasa1.OdeAsync(sepet1, tip), () => kasa2.OdeAsync(sepet2, tip));

            Assert.Single(sonuclar, s => s is OdemeSonucu { SatisTamamlandi: true });
            var hata = Assert.IsType<KutuBaskaSatistaHatasi>(Assert.Single(sonuclar, s => s is Exception));
            Assert.StartsWith("Bu kutu az önce başka bir satışta kullanıldı, sepetten çıkarıldı", hata.Message);
            var reddedilen = sonuclar[0] is Exception ? sepet1 : sepet2;
            Assert.Empty(reddedilen.Kalemler);
            Assert.Empty(reddedilen.Odemeler);
        }

        Assert.Equal((long)KutuSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.karekod_kutulari WHERE durum = 'Satildi'"));
        Assert.Equal(0, await _vt.TekDegerAsync<int>("SELECT miktar FROM stok.partiler"));
        Assert.Equal((long)KutuSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler WHERE tur = 'Satis'"));
        Assert.Equal(0L, await _vt.TekDegerAsync<long>("SELECT sum(isaretli_miktar) FROM stok.hareketler"));
        if (gercekDepo)
        {
            Assert.Equal((long)KutuSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satislar WHERE durum = 'Tamamlandi'"));
            Assert.Equal((long)KutuSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satislar WHERE durum = 'Acik'"));
        }
    }

    [Fact]
    public async Task E08_Ayni_Kutu_Icin_Iki_Ayrilmis_Kalem_Benzersizlik_Hatasiyla_Reddedilir()
    {
        var kutuId = await KutuIdAsync(1);
        var urunId = await _vt.TekDegerAsync<Guid>("SELECT id FROM katalog.urunler");
        var kullaniciId = _kullanici.Id;
        await using var baglam1 = _vt.YeniBaglam();
        await using var baglam2 = _vt.YeniBaglam();
        var simdi = DateTime.UtcNow;
        var satis1 = new Satis("S261219-9001", simdi, kullaniciId);
        var satis2 = new Satis("S261219-9002", simdi, kullaniciId);
        var kalem1 = satis1.KalemEkle(urunId, "Bepanthen", 1, 150m, 20, kutuId);
        var kalem2 = satis2.KalemEkle(urunId, "Bepanthen", 1, 150m, 20, kutuId);
        satis1.KutuAyriminiIsaretle(kalem1.Id, true);
        satis2.KutuAyriminiIsaretle(kalem2.Id, true);
        var depo1 = new SatisRepository(baglam1);
        var depo2 = new SatisRepository(baglam2);
        await depo1.EkleAsync(satis1);
        await depo2.EkleAsync(satis2);

        await depo1.KaydetAsync();
        var hata = await Assert.ThrowsAnyAsync<Exception>(() => depo2.KaydetAsync());

        var pg = hata as Npgsql.PostgresException ?? hata.InnerException as Npgsql.PostgresException ?? hata.InnerException?.InnerException as Npgsql.PostgresException;
        Assert.Equal("23505", pg?.SqlState);
        Assert.Equal(1L, await _vt.TekDegerAsync<long>($"SELECT count(*) FROM satis.satis_kalemleri WHERE karekod_kutu_id = '{kutuId}'"));
    }

    [Fact]
    public async Task E08_Satilmis_Kutu_Diger_Kasada_Kartla_Odenmek_Istenince_Pos_Cagrilmadan_Reddedilir()
    {
        await using var kasa1 = new Kasa(_vt, _kullanici);
        await using var kasa2 = new Kasa(_vt, _kullanici);
        var sepet1 = await kasa1.SepetAsync(1);
        var sepet2 = await kasa2.SepetAsync(1);

        await kasa1.Servis.OdemeAlAsync(sepet1.Id, OdemeTipi.Nakit, sepet1.Toplam);
        var hata = await kasa2.OdeAsync(sepet2, OdemeTipi.Kart);

        Assert.IsType<KutuBaskaSatistaHatasi>(hata);
        Assert.Empty(sepet2.Odemeler);
        Assert.Equal("Satildi", await _vt.TekDegerAsync<string>("SELECT durum FROM stok.karekod_kutulari WHERE seri_no = 'SN1'"));
    }

    [Fact]
    public async Task E08_Pos_Reddedince_Kutu_Veritabaninda_Stoga_Doner_Ve_Diger_Kasa_Satabilir()
    {
        await using var kasa1 = new Kasa(_vt, _kullanici, SimulatorDurumu.Ret);
        await using var kasa2 = new Kasa(_vt, _kullanici);
        var sepet1 = await kasa1.SepetAsync(1);
        var sepet2 = await kasa2.SepetAsync(1);

        var red = await kasa1.Servis.OdemeAlAsync(sepet1.Id, OdemeTipi.Kart, sepet1.Toplam);

        Assert.False(red.Basarili);
        Assert.Equal("Stokta", await _vt.TekDegerAsync<string>("SELECT durum FROM stok.karekod_kutulari WHERE seri_no = 'SN1'"));
        Assert.True((await kasa2.Servis.OdemeAlAsync(sepet2.Id, OdemeTipi.Nakit, sepet2.Toplam)).SatisTamamlandi);
        Assert.Equal("Satildi", await _vt.TekDegerAsync<string>("SELECT durum FROM stok.karekod_kutulari WHERE seri_no = 'SN1'"));
    }
}
