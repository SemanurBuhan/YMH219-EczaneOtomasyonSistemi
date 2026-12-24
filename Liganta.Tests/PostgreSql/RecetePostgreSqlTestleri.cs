using Liganta.Core.GidenKutusu;
using Liganta.Core.Receteler;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class RecetePostgreSqlTestleri : IAsyncLifetime
{
    private static readonly DateTime Simdi = new(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);

    private readonly PostgreSqlVeritabani _vt;

    public RecetePostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<Recete> KutusuEslenmisReceteAsync(string eReceteNo = "1MK2601")
    {
        await using var baglam = _vt.YeniBaglam();
        var hasta = await baglam.Hastalar.FirstAsync();
        var kullanici = await baglam.Kullanicilar.FirstAsync();
        var kutu = await baglam.KarekodKutulari.FirstAsync();
        var parti = await baglam.StokPartileri.FirstAsync(p => p.Id == kutu.StokPartisiId);
        var urun = await baglam.Urunler.FirstAsync(u => u.Id == parti.UrunId);
        var rapor = new Rapor(hasta.Id, "RP" + Guid.NewGuid().ToString("N")[..10], "E78.0", "Saf hiperkolesterolemi", new DateOnly(2026, 6, 1), new DateOnly(2027, 6, 1));
        var recete = new Recete(eReceteNo, hasta.Id, "Dr. Selim Ateş", "İç hastalıkları", new DateOnly(2026, 12, 21), ReceteTuru.Normal, KatilimStatusu.Emekli, Simdi, kullanici.Id);
        var kalem = recete.KalemEkle(urun.Ad, "Etken", null, "1x1", 1, 30, rapor.Id);
        recete.KutuEsle(kalem.Id, urun.Id, kutu.Id, urun.Ad, "ham-karekod", urun.SatisFiyati, Simdi);
        baglam.Raporlar.Add(rapor);
        baglam.Receteler.Add(recete);
        await baglam.SaveChangesAsync();
        return recete;
    }

    [Fact]
    public async Task Recete_Kalemi_Kutusu_Ve_Raporu_Kaydedilip_Geri_Okunur()
    {
        var recete = await KutusuEslenmisReceteAsync();

        await using var baglam = _vt.YeniBaglam();
        var okunan = await baglam.Receteler.Include(r => r.Kalemler).ThenInclude(k => k.Kutular).SingleAsync(r => r.Id == recete.Id);

        Assert.Equal("1MK2601", okunan.EReceteNo);
        Assert.True(okunan.TumKalemlerEslendiMi);
        Assert.NotNull(okunan.Kalemler[0].RaporId);
        Assert.Equal(recete.IlacToplami, okunan.IlacToplami);
    }

    [Fact]
    public async Task Eslemesi_Kaldirilan_Kutu_Veritabanindan_Da_Silinir()
    {
        var recete = await KutusuEslenmisReceteAsync();

        var kutuId = recete.Kalemler[0].Kutular[0].Id;
        var onceki = await _vt.TekDegerAsync<long>("SELECT count(*) FROM recete.eslenen_kutular");
        await using (var baglam = _vt.YeniBaglam())
        {
            var okunan = await baglam.Receteler.Include(r => r.Kalemler).ThenInclude(k => k.Kutular).SingleAsync(r => r.Id == recete.Id);
            okunan.KutuEslemesiniKaldir(kutuId, Simdi);
            await baglam.SaveChangesAsync();
        }

        Assert.Equal(0, await _vt.TekDegerAsync<long>($"SELECT count(*) FROM recete.eslenen_kutular WHERE id = '{kutuId}'"));
        Assert.Equal(onceki - 1, await _vt.TekDegerAsync<long>("SELECT count(*) FROM recete.eslenen_kutular"));
    }

    [Fact]
    public async Task Ayni_EReceteNo_Ikinci_Kez_Kaydedilemez()
    {
        await KutusuEslenmisReceteAsync();

        var hata = await Record.ExceptionAsync(() => KutusuEslenmisReceteAsync());

        Assert.NotNull(hata);
        Assert.Contains("ix_receteler_e_recete_no", hata.InnerException?.Message ?? hata.Message);
    }

    [Fact]
    public async Task E10_Giden_Mesaj_Jsonb_Icerikle_Saklanir_Ve_Bekleyenler_Indeksiyle_Okunur()
    {
        var recete = await KutusuEslenmisReceteAsync();
        await using (var baglam = _vt.YeniBaglam())
        {
            baglam.GidenMesajlar.Add(new GidenMesaj(GidenMesajTuru.MedulaReceteKaydi, recete.Id, "{\"eReceteNo\":\"1MK2601\"}", Simdi));
            await baglam.SaveChangesAsync();
        }

        Assert.Equal("1MK2601", await _vt.TekDegerAsync<string>("SELECT icerik->>'eReceteNo' FROM mesaj.giden_mesajlar"));
        Assert.Equal("Bekliyor", await _vt.TekDegerAsync<string>("SELECT durum FROM mesaj.giden_mesajlar"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM pg_indexes WHERE indexname = 'ix_giden_mesajlar_bekleyen_sirasi'"));
    }

    [Fact]
    public async Task Kesinti_Kaydi_Olmayan_Receteye_Baglanamaz()
    {
        var hata = await Record.ExceptionAsync(() => _vt.KomutAsync(
            "INSERT INTO kural.kesinti_kayitlari (id, recete_id, tarih, tutar, sgk_gerekcesi, itiraz_durumu, kayit_zamani, kaydeden_kullanici_id) " +
            "SELECT gen_random_uuid(), gen_random_uuid(), DATE '2026-12-21', 10, 'deneme gerekçe', 'Yok', now(), id FROM kimlik.kullanicilar LIMIT 1"));

        Assert.NotNull(hata);
        Assert.Contains("fk_kesinti_kayitlari_receteler_recete_id", hata.Message);
    }
}
