using System.Diagnostics;
using Liganta.Core.AnaSayfa;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Siparisler;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.Data.Demo;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class DemoStokVeSatisTestleri : IAsyncLifetime
{
    private static readonly DateTime Simdi = new(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc);

    private readonly PostgreSqlVeritabani _vt;

    public DemoStokVeSatisTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public Task InitializeAsync() => _vt.TemizleAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static DemoVeriYukleyici Yukleyici() => PostgreSqlVeritabani.DemoYukleyici(DemoVeriBoyutu.Tam);

    [Fact]
    public async Task Demo_Stogu_Bin_Ilac_Iki_Yuz_Ilac_Disi_Urun_Ve_Gercekci_Dagilimla_Yuklenir()
    {
        await _vt.DemoYukleAsync(Simdi, DemoVeriBoyutu.Tam);

        await using var baglam = _vt.YeniBaglam();
        var ilaclar = await baglam.Urunler.OfType<Ilac>().ToListAsync();
        Assert.Equal(1000, ilaclar.Count);
        Assert.Equal(200, await baglam.Urunler.OfType<IlacDisiUrun>().CountAsync());
        Assert.Equal(1200, ilaclar.Select(i => i.Ad).Concat(await baglam.Urunler.OfType<IlacDisiUrun>().Select(u => u.Ad).ToListAsync()).Distinct().Count());
        Assert.Equal(30, ilaclar.Count(i => i.ReceteTuru == ReceteTuru.Yesil));
        Assert.Equal(12, ilaclar.Count(i => i.ReceteTuru == ReceteTuru.Kirmizi));

        var partiler = await baglam.StokPartileri.ToListAsync();
        var stoklar = partiler.GroupBy(p => p.UrunId).ToDictionary(g => g.Key, g => g.Sum(p => p.Miktar));
        var urunler = await baglam.Urunler.ToListAsync();
        var tukenmis = urunler.Count(u => stoklar.GetValueOrDefault(u.Id) == 0);
        var kritik = urunler.Count(u => stoklar.GetValueOrDefault(u.Id) is > 0 and var m && m <= u.KritikStokSeviyesi);
        var asistan = new AsistanSorgulari(baglam);
        var ozetSaati = new SabitSaat(Simdi);
        var urunDeposu = new UrunRepository(baglam);
        var ozet = await new AnaSayfaOzetServisi(new StokServisi(urunDeposu, new StokRepository(baglam), new KarekodCozucu(), ozetSaati), urunDeposu, ozetSaati).StokOzetiGetirAsync();
        Assert.Equal((ozet.KritikStokUrunSayisi, ozet.TukenenUrunSayisi), ((await asistan.KritikStokAsync()).Count, await asistan.TukenenUrunSayisiAsync()));
        Assert.Equal(tukenmis, ozet.TukenenUrunSayisi);
        Assert.InRange(tukenmis, 20, 150);
        Assert.InRange(kritik, 40, 250);
        Assert.True(urunler.Count - tukenmis - kritik > urunler.Count * 0.7, $"{tukenmis} tükenmiş, {kritik} kritik");
        var bugun = TurkiyeSaati.Gun(Simdi);
        Assert.DoesNotContain(partiler, p => p.Miktar > 0 && p.SonKullanmaTarihi < bugun);
        Assert.Contains(partiler, p => p.Miktar > 0 && p.SonKullanmaTarihi <= bugun.AddDays(90));
    }

    [Fact]
    public async Task Satis_Gecmisi_Doksan_Gune_Yayilir_Hafta_Ici_Pazardan_Yogun_Bugun_Satis_Yok()
    {
        await _vt.DemoYukleAsync(Simdi, DemoVeriBoyutu.Tam);

        await using var baglam = _vt.YeniBaglam();
        var satislar = await baglam.Satislar.Include(s => s.Kalemler).Include(s => s.Odemeler).AsNoTracking().ToListAsync();
        var bugun = TurkiyeSaati.Gun(Simdi);
        var gunler = satislar.GroupBy(s => TurkiyeSaati.Gun(s.Tarih)).ToDictionary(g => g.Key, g => g.Count());

        Assert.InRange(satislar.Count, 2500, 5000);
        Assert.All(gunler.Keys, g => Assert.InRange(g, bugun.AddDays(-DemoStokPlani.GecmisGunSayisi), bugun.AddDays(-1)));
        Assert.True(gunler.Count >= 85, $"{gunler.Count} günde satış var");
        var haftaIci = gunler.Where(g => g.Key.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)).Average(g => g.Value);
        var cumartesi = gunler.Where(g => g.Key.DayOfWeek == DayOfWeek.Saturday).Average(g => g.Value);
        var pazar = gunler.Where(g => g.Key.DayOfWeek == DayOfWeek.Sunday).Average(g => g.Value);
        Assert.InRange(haftaIci, 35, 70);
        Assert.True(haftaIci > cumartesi && cumartesi > pazar * 2, $"hafta içi {haftaIci:0}, cumartesi {cumartesi:0}, pazar {pazar:0}");
        Assert.All(satislar, s =>
        {
            Assert.Equal(SatisDurumu.Tamamlandi, s.Durum);
            Assert.Equal(s.Kalemler.Sum(k => k.Tutar), s.Toplam);
            Assert.Equal(s.Toplam, s.Odemeler.Sum(o => o.Tutar));
            Assert.InRange(TurkiyeSaati.Yerel(s.Tarih).Hour, 9, 19);
        });
        var ortalamaSepet = satislar.Average(s => s.Toplam);
        Assert.InRange(ortalamaSepet, 80m, 800m);
        Assert.InRange(satislar.Count(s => s.Odemeler.Any(o => o.OdemeTipi == OdemeTipi.Kart)) / (double)satislar.Count, 0.4, 0.7);
    }

    [Fact]
    public async Task Pahali_Ilactan_Rafta_En_Cok_Bir_Kutu_Var_Perakende_Satisi_Ve_Siparis_Onerisi_Yok()
    {
        await _vt.DemoYukleAsync(Simdi, DemoVeriBoyutu.Tam);

        await using var baglam = _vt.YeniBaglam();
        var pahalilar = await baglam.Urunler.OfType<Ilac>().AsNoTracking().Where(i => i.SatisFiyati > DemoStokPlani.PahaliIlacSiniri).ToListAsync();
        var idler = pahalilar.Select(i => i.Id).ToHashSet();
        var stoklar = await baglam.StokPartileri.Where(p => idler.Contains(p.UrunId)).GroupBy(p => p.UrunId).Select(g => g.Sum(p => p.Miktar)).ToListAsync();
        var servis = new SiparisOnerisiServisi(new StokHiziRepository(baglam), HerkeseIzinVerenYetkiDenetleyici.Ornek, TimeProvider.System);

        Assert.Equal(50, pahalilar.Count);
        Assert.Contains(1, stoklar);
        Assert.All(stoklar, s => Assert.InRange(s, 0, 1));
        Assert.All(pahalilar, i => Assert.Equal(0, i.KritikStokSeviyesi));
        Assert.False(await baglam.SatisKalemleri.AnyAsync(k => idler.Contains(k.UrunId)));
        Assert.DoesNotContain(await servis.OnerileriGetirAsync(45), o => idler.Contains(o.Hiz.UrunId));
    }

    [Fact]
    public async Task Satislar_Stoktan_Dusulmus_Parti_Miktari_Hareketlerle_Ve_Kutularla_Tutarli()
    {
        await _vt.DemoYukleAsync(Simdi, DemoVeriBoyutu.Tam);

        await using var baglam = _vt.YeniBaglam();
        var hareketler = await baglam.StokHareketleri.AsNoTracking().ToListAsync();
        var kutular = await baglam.KarekodKutulari.AsNoTracking().Where(k => k.Durum == KarekodKutuDurumu.Stokta).GroupBy(k => k.StokPartisiId).Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Sayi);
        var ilacIdleri = (await baglam.Urunler.OfType<Ilac>().Select(i => i.Id).ToListAsync()).ToHashSet();
        var satilanKalem = await baglam.SatisKalemleri.SumAsync(k => k.Miktar);

        Assert.Equal(satilanKalem, hareketler.Where(h => h.Tur == StokHareketTuru.Satis).Sum(h => h.Miktar));
        foreach (var parti in await baglam.StokPartileri.AsNoTracking().ToListAsync())
        {
            var gelen = hareketler.Where(h => h.StokPartisiId == parti.Id && h.Tur == StokHareketTuru.MalKabul).Sum(h => h.Miktar);
            var giden = hareketler.Where(h => h.StokPartisiId == parti.Id && h.Tur is StokHareketTuru.Satis or StokHareketTuru.Imha).Sum(h => h.Miktar);
            Assert.Equal(parti.Miktar, gelen - giden);
            if (ilacIdleri.Contains(parti.UrunId))
            {
                Assert.Equal(parti.Miktar, kutular.GetValueOrDefault(parti.Id));
            }
        }
    }

    [Fact]
    public async Task Sifirlama_Otuz_Saniyeyi_Gecmez_Ve_Adimlari_Sirayla_Bildirir()
    {
        await _vt.DemoYukleAsync(Simdi, DemoVeriBoyutu.Tam);
        var adimlar = new List<string>();

        var sure = Stopwatch.StartNew();
        await using (var baglam = _vt.YeniBaglam())
        {
            await Yukleyici().SifirlaAsync(baglam, Simdi, "eczaci", default, new AnindaIlerleme(adimlar.Add));
        }
        sure.Stop();

        Assert.True(sure.Elapsed < TimeSpan.FromSeconds(30), $"Sıfırlama {sure.Elapsed.TotalSeconds:0.0} sn sürdü");
        Assert.Equal([DemoVeriYukleyici.IlerlemeSilme, DemoVeriYukleyici.IlerlemeUrunler, DemoVeriYukleyici.IlerlemeKisiler, DemoVeriYukleyici.IlerlemeSatislar], adimlar);
        Assert.True(await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satislar") > 2500);
    }

    [Fact]
    public async Task Sifirlama_Yarida_Iptal_Edilirse_Eski_Veri_Oldugu_Gibi_Kalir()
    {
        await _vt.DemoYukleAsync(Simdi, DemoVeriBoyutu.Tam);
        var satisSayisi = await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satislar");
        var urunSayisi = await _vt.TekDegerAsync<long>("SELECT count(*) FROM katalog.urunler");
        using var iptal = new CancellationTokenSource();

        await using (var baglam = _vt.YeniBaglam())
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Yukleyici().SifirlaAsync(baglam, Simdi, "eczaci", iptal.Token,
                new AnindaIlerleme(adim => { if (adim == DemoVeriYukleyici.IlerlemeSatislar) iptal.Cancel(); })));
        }

        Assert.Equal(satisSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM satis.satislar"));
        Assert.Equal(urunSayisi, await _vt.TekDegerAsync<long>("SELECT count(*) FROM katalog.urunler"));
    }

    private sealed class AnindaIlerleme(Action<string> eylem) : IProgress<string>
    {
        public void Report(string value) => eylem(value);
    }
}
