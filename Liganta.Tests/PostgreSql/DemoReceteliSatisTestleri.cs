using Liganta.Core.Its;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Raporlar;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.Data.Demo;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class DemoReceteliSatisTestleri : IAsyncLifetime
{
    private static readonly DateTime Simdi = new(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);

    private readonly PostgreSqlVeritabani _vt;

    public DemoReceteliSatisTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync(Simdi, DemoVeriBoyutu.Tam);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Satislarin_Yaklasik_Yarisi_Receteli_Ve_Paylar_Gercek_Hesapla_Ayni()
    {
        await using var baglam = _vt.YeniBaglam();
        var satislar = await baglam.Satislar.AsNoTracking().Include(s => s.Kalemler).Include(s => s.Odemeler).AsSplitQuery().ToListAsync();
        var receteler = await baglam.Receteler.AsNoTracking().Include(r => r.Kalemler).ThenInclude(k => k.Kutular).AsSplitQuery().ToListAsync();
        var raporlar = (await baglam.Raporlar.AsNoTracking().ToListAsync()).ToLookup(r => r.HastaId);
        var satisSozlugu = satislar.ToDictionary(s => s.Id);

        Assert.InRange(satislar.Count(s => s.ReceteId is not null) / (double)satislar.Count, 0.45, 0.55);
        Assert.Equal(satislar.Count(s => s.ReceteId is not null), receteler.Count);
        Assert.Equal(receteler.Count, receteler.Select(r => r.EReceteNo).Distinct().Count());
        Assert.DoesNotContain(receteler, r => DemoEReceteleriNumaralari.Contains(r.EReceteNo));
        foreach (var recete in receteler)
        {
            var satis = satisSozlugu[recete.SatisId!.Value];
            var hesap = KatilimPayiHesaplayici.Hesapla(recete, raporlar[recete.HastaId].ToList());
            Assert.Equal(ReceteDurumu.Karsilandi, recete.Durum);
            Assert.Equal(recete.Id, satis.ReceteId);
            Assert.Equal(recete.HastaId, satis.HastaId);
            Assert.Equal(hesap.ToplamKatilimPayi, recete.ToplamKatilimPayi);
            Assert.Equal(recete.KurumPayi, satis.Odemeler.Where(o => o.OdemeTipi == OdemeTipi.Kurum).Sum(o => o.Tutar));
            Assert.Equal(satis.Toplam - recete.KurumPayi, satis.Odemeler.Where(o => o.OdemeTipi != OdemeTipi.Kurum).Sum(o => o.Tutar));
            Assert.Equal(
                recete.Kalemler.SelectMany(k => k.Kutular).Select(k => k.KarekodKutuId).Order(),
                satis.Kalemler.Select(k => k.KarekodKutuId!.Value).Order());
        }
    }

    [Fact]
    public async Task Receteyle_Satilmasi_Gereken_Ilaclar_Yalniz_Receteli_Satista()
    {
        await using var baglam = _vt.YeniBaglam();
        var gerekenler = (await baglam.Urunler.OfType<Ilac>().AsNoTracking().ToListAsync()).Where(i => i.ReceteGerekir).Select(i => i.Id).ToHashSet();

        var perakende = await baglam.Satislar.Where(s => s.ReceteId == null).SelectMany(s => s.Kalemler).Select(k => k.UrunId).Distinct().ToListAsync();
        var receteli = await baglam.Satislar.Where(s => s.ReceteId != null).SelectMany(s => s.Kalemler).Select(k => k.UrunId).Distinct().ToListAsync();

        Assert.DoesNotContain(perakende, gerekenler.Contains);
        Assert.Contains(receteli, gerekenler.Contains);
    }

    [Fact]
    public async Task Raporlar_Kasa_Ve_Asistan_Ayni_Rakamlari_Verir()
    {
        await using var baglam = _vt.YeniBaglam();
        var bugun = TurkiyeSaati.Gun(Simdi);
        var baslangic = TurkiyeSaati.GunBaslangiciUtc(bugun.AddDays(-DemoStokPlani.GecmisGunSayisi));
        var bitis = TurkiyeSaati.GunBaslangiciUtc(bugun);
        var kayitlar = await new RaporRepository(baglam).TamamlananSatislariGetirAsync(baslangic, bitis);
        var ozet = GunlukSatisOzeti.Olustur(bugun, kayitlar);
        var asistan = new AsistanSorgulari(baglam);
        var toplam = await asistan.SatisToplamiAsync(baslangic, bitis);
        var kasalar = await new KasaRepository(baglam).OturumlariGetirAsync(bugun.AddDays(-DemoStokPlani.GecmisGunSayisi), bugun);

        Assert.True(ozet.Kurum > 0);
        Assert.True(ozet.ReceteliSayisi > 0);
        Assert.Equal(ozet.Toplam, ozet.Nakit + ozet.Kart + ozet.Veresiye + ozet.Kurum);
        Assert.Equal(ozet.Toplam, toplam.Ciro);
        Assert.Equal(ozet.SatisSayisi, toplam.SatisSayisi);
        Assert.Equal(ozet.ReceteliSayisi, (await asistan.ReceteSayilariAsync(baslangic, bitis)).Karsilanan);
        Assert.Equal(ozet.Nakit, kasalar.Sum(k => k.NakitSatisToplami));
        Assert.Equal(ozet.Kart, kasalar.Sum(k => k.KartToplami));
        Assert.All(kasalar, k => Assert.False(k.AcikMi));
        Assert.All(kasalar, k => Assert.Equal(DemoKasaAcilisi, k.BeklenenNakit));
    }

    [Fact]
    public async Task Satilan_Recete_Kutulari_Its_Ile_Ayni_Durumdadir()
    {
        await using var baglam = _vt.YeniBaglam();
        var satilan = await baglam.KarekodKutulari.CountAsync(k => k.Durum == KarekodKutuDurumu.Satildi);
        var bildirilen = await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.karekod_kutulari k JOIN its.simulator_kutulari i ON i.seri_no = k.seri_no WHERE k.durum = 'Satildi' AND i.durum = 'Satildi'");

        Assert.True(satilan > 1000);
        Assert.InRange(satilan - bildirilen, 0, DemoVeriYukleyici.DemoItsFarklari.Count);
    }

    private const decimal DemoKasaAcilisi = 1000m;

    private static readonly IReadOnlyCollection<string> DemoEReceteleriNumaralari = Liganta.Core.DisSistemler.DemoEReceteleri.Numaralar.ToList();
}
