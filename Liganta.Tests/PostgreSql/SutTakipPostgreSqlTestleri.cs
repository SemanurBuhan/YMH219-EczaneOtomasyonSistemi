using Liganta.Core.DisSistemler;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Liganta.Data;
using Liganta.Data.Demo;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class SutTakipPostgreSqlTestleri : IAsyncLifetime
{
    private static readonly DateTime Simdi = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    private readonly PostgreSqlVeritabani _vt;

    public SutTakipPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync(Simdi);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<OturumYoneticisi> OturumAsync(LigantaDbContext baglam, Rol rol)
    {
        var oturum = new OturumYoneticisi();
        oturum.Baslat(await baglam.Kullanicilar.FirstAsync(k => k.Rol == rol), Simdi);
        return oturum;
    }

    private static async Task<SutTakipServisi> TakipAsync(LigantaDbContext baglam, Rol rol = Rol.Eczaci)
    {
        var oturum = await OturumAsync(baglam, rol);
        return new SutTakipServisi(new OrnekSutDuyuruKaynagi(), new SutTakipRepository(baglam), new OturumYetkiDenetleyicisi(oturum), oturum, new SabitSaat(Simdi), new SahteDenetimKaydedici());
    }

    private static async Task<KesintiServisi> KesintiAsync(LigantaDbContext baglam, Rol rol = Rol.Muhasebeci)
    {
        var oturum = await OturumAsync(baglam, rol);
        return new KesintiServisi(new KesintiRepository(baglam), new OturumYetkiDenetleyicisi(oturum), oturum, new SabitSaat(Simdi), new SahteDenetimKaydedici());
    }

    [Fact]
    public async Task E02_Asistan_Sorgusu_Bekleyenleri_Ve_Son_Gunlerde_Karar_Verilenleri_Getirir()
    {
        await using var baglam = _vt.YeniBaglam();
        await baglam.SutDuyurulari.ExecuteDeleteAsync();
        var servis = await TakipAsync(baglam);
        await servis.TaraAsync();
        var bekleyenler = (await servis.OzetGetirAsync()).Bekleyenler;
        await servis.OnaylaAsync(bekleyenler[0].Duyuru.Id);
        await using var okuma = _vt.YeniBaglam();
        var sorgular = new AsistanSorgulari(okuma);

        var hepsi = await sorgular.SutDuyurulariAsync(Simdi.AddDays(-30));
        var yalnizcaBekleyen = await sorgular.SutDuyurulariAsync(Simdi.AddMinutes(1));

        Assert.Equal(bekleyenler.Count, hepsi.Count);
        Assert.Single(hepsi, d => d.Durum == SutDuyuruDurumu.Onaylandi);
        Assert.Equal(bekleyenler.Count - 1, yalnizcaBekleyen.Count);
        Assert.All(yalnizcaBekleyen, d => Assert.Equal(SutDuyuruDurumu.Bekliyor, d.Durum));
    }

    [Fact]
    public async Task E02_Taranan_Degisiklik_Onaylanana_Kadar_Kural_Motoruna_Girmez_Onaylaninca_Tarihinden_Itibaren_Girer()
    {
        Guid statinId;
        await using (var baglam = _vt.YeniBaglam())
        {
            var servis = await TakipAsync(baglam);
            Assert.Equal(3, (await servis.TaraAsync()).YeniSayisi);
            statinId = (await servis.OzetGetirAsync()).Bekleyenler.Single(b => b.Taslak.Kod == "STATIN-LDL").Duyuru.Id;
        }
        await using (var okuma = _vt.YeniBaglam())
        {
            var ocak = await new SutKuralRepository(okuma).TarihteGecerliKurallariGetirAsync(new DateOnly(2027, 1, 5));
            Assert.Equal("Statin için raporda ya da reçetede LDL kolesterol değeri bulunmalı", Assert.Single(ocak, k => k.Kod == "STATIN-LDL").Aciklama);
            Assert.DoesNotContain("G62.9", Assert.Single(ocak, k => k.Kod == "GABAPENTIN-TANI").Kosul);
        }

        await using (var baglam = _vt.YeniBaglam())
        {
            var servis = await TakipAsync(baglam);
            await servis.OnaylaAsync(statinId);
            Assert.Equal(0, (await servis.TaraAsync()).YeniSayisi);
        }

        await using var son = _vt.YeniBaglam();
        var depo = new SutKuralRepository(son);
        var aralik = await depo.TarihteGecerliKurallariGetirAsync(new DateOnly(2026, 12, 31));
        var ocakSonra = await depo.TarihteGecerliKurallariGetirAsync(new DateOnly(2027, 1, 5));
        Assert.DoesNotContain("son 6 ay", Assert.Single(aralik, k => k.Kod == "STATIN-LDL").Aciklama);
        Assert.Contains("son 6 ay", Assert.Single(ocakSonra, k => k.Kod == "STATIN-LDL").Aciklama);
        var ozet = await (await TakipAsync(son)).OzetGetirAsync();
        var karar = Assert.Single(ozet.SonKararlar);
        Assert.Equal("Resmî Gazete", karar.KaynakAdi);
        Assert.False(string.IsNullOrWhiteSpace(karar.KararVeren));
        Assert.Equal(2, ozet.Bekleyenler.Count);
    }

    [Fact]
    public async Task E02_Ayni_Duyuru_Iki_Kez_Eklenemez_Karar_Durumu_Tutarli_Olmali()
    {
        await using (var baglam = _vt.YeniBaglam())
        {
            await (await TakipAsync(baglam)).TaraAsync();
        }

        var tekrar = await Record.ExceptionAsync(() => _vt.KomutAsync(
            "INSERT INTO kural.sut_duyurulari SELECT gen_random_uuid(), kaynak_no, tur, yayin_tarihi, baslik, ne_degisti, kimi_etkiler, yururluk_tarihi, asil_metin, kural_id, onceki_kural_id, durum, alinma_zamani, karar_zamani, karar_veren_kullanici_id, hata_notu FROM kural.sut_duyurulari LIMIT 1"));
        var kararsizOnay = await Record.ExceptionAsync(() => _vt.KomutAsync("UPDATE kural.sut_duyurulari SET durum = 'Onaylandi'"));

        Assert.NotNull(tekrar);
        Assert.Contains("ix_sut_duyurulari", tekrar.Message);
        Assert.NotNull(kararsizOnay);
        Assert.Contains("ck_sut_duyurulari_karar", kararsizOnay.Message);
    }

    [Fact]
    public async Task E02_Hatali_Kural_Kaydedilir_Ve_Yeniden_Incelemeye_Alinir()
    {
        await using var baglam = _vt.YeniBaglam();
        var servis = await TakipAsync(baglam);
        await servis.TaraAsync();
        var id = (await servis.OzetGetirAsync()).Bekleyenler[0].Duyuru.Id;

        await servis.KuralHataliBildirAsync(id, "Tanı kodu listesi eksik");
        var hataliDurum = await _vt.TekDegerAsync<string>($"SELECT durum FROM kural.sut_duyurulari WHERE id = '{id}'");
        var not = await _vt.TekDegerAsync<string>($"SELECT hata_notu FROM kural.sut_duyurulari WHERE id = '{id}'");
        await servis.YenidenIncelemeyeAlAsync(id);

        Assert.Equal("KuralHatali", hataliDurum);
        Assert.Equal("Tanı kodu listesi eksik", not);
        Assert.Equal("Bekliyor", await _vt.TekDegerAsync<string>($"SELECT durum FROM kural.sut_duyurulari WHERE id = '{id}'"));
        Assert.Contains((await servis.OzetGetirAsync()).Bekleyenler, b => b.Duyuru.Id == id);
    }

    [Fact]
    public async Task E02_Ayni_Anda_Verilen_Iki_Karardan_Biri_Cakisma_Hatasi_Alir()
    {
        Guid id;
        await using (var baglam = _vt.YeniBaglam())
        {
            var servis = await TakipAsync(baglam);
            await servis.TaraAsync();
            id = (await servis.OzetGetirAsync()).Bekleyenler[0].Duyuru.Id;
        }
        await using var birinci = _vt.YeniBaglam();
        await using var ikinci = _vt.YeniBaglam();
        var a = await TakipAsync(birinci);
        var b = await TakipAsync(ikinci);
        var duyuruA = await birinci.SutDuyurulari.FirstAsync(d => d.Id == id);
        var duyuruB = await ikinci.SutDuyurulari.FirstAsync(d => d.Id == id);

        await a.OnaylaAsync(id);
        var hata = await Record.ExceptionAsync(() => b.KuralHataliBildirAsync(id, "Asıl metinle uyuşmuyor"));

        Assert.IsType<EszamanlilikHatasi>(hata);
        Assert.Equal("Onaylandi", await _vt.TekDegerAsync<string>($"SELECT durum FROM kural.sut_duyurulari WHERE id = '{id}'"));
        Assert.NotNull(duyuruA);
        Assert.NotNull(duyuruB);
    }

    [Fact]
    public async Task E03_Demo_Kesintileri_Strip_Kurali_Icin_Oneri_Verir_Yeni_Kesinti_Recete_Numarasiyla_Kaydedilir()
    {
        await using (var baglam = _vt.YeniBaglam())
        {
            var servis = await KesintiAsync(baglam);
            var oneri = Assert.Single(await servis.OnerileriGetirAsync());
            Assert.Equal(2, oneri.Sayi);
            Assert.Equal("STRIP-MIKTAR", oneri.KuralKodu);
            Assert.Equal(329.15m, oneri.ToplamTutar);

            var hata = await Assert.ThrowsAsync<SutHatasi>(() => servis.KaydetAsync(new KesintiGirdisi(new DateOnly(2026, 12, 20), 50m, DemoVeriYukleyici.DemoKesintiGerekcesi, "YOK1234")));
            Assert.Contains("YOK1234", hata.Message);
            await servis.KaydetAsync(new KesintiGirdisi(new DateOnly(2026, 12, 20), 50m, DemoVeriYukleyici.DemoKesintiGerekcesi));
        }

        await using var okuma = _vt.YeniBaglam();
        var son = Assert.Single(await (await KesintiAsync(okuma)).OnerileriGetirAsync());
        Assert.Equal(3, son.Sayi);
        Assert.Equal(3L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kural.kesinti_kayitlari"));
    }

    [Fact]
    public async Task Demo_Sifirlama_Duyurulari_Temizler_Kesintileri_Yeniden_Yukler()
    {
        await using (var baglam = _vt.YeniBaglam())
        {
            await (await TakipAsync(baglam)).TaraAsync();
            await PostgreSqlVeritabani.DemoYukleyici().SifirlaAsync(baglam, Simdi, null);
        }

        Assert.Equal(0L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kural.sut_duyurulari"));
        Assert.Equal(2L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kural.kesinti_kayitlari"));
        Assert.Equal(0L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kural.sut_kurallari WHERE onay_zamani IS NULL"));
    }
}
