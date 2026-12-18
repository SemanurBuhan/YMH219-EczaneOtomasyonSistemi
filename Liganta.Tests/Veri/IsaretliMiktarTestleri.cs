using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Sayim;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class IsaretliMiktarTestleri : IDisposable
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";
    private const string IsaretliOzellik = "IsaretliMiktarKolonu";
    private static readonly DateTime Simdi = new(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task<(Ilac Ilac, StokPartisi Parti)> IlacVePartiEkleAsync(int miktar = 10)
    {
        var ilac = new Ilac("Test İlacı", new Barkod("8699504010015"), 50m, 10, 0, "Etken");
        var parti = new StokPartisi(ilac.Id, "A", new DateOnly(2027, 12, 31), miktar, 20m, new DateTime(2026, 1, 1));
        await using var baglam = _veri.YeniBaglam();
        baglam.Urunler.Add(ilac);
        await baglam.SaveChangesAsync();
        baglam.Set<StokPartisi>().Add(parti);
        await baglam.SaveChangesAsync();
        return (ilac, parti);
    }

    private async Task HareketYazAsync(Guid urunId, Guid partiId, StokHareketTuru tur, int miktar)
    {
        await using var baglam = _veri.YeniBaglam();
        var repo = new StokRepository(baglam);
        await repo.HareketEkleAsync(new StokHareketi(urunId, partiId, tur, miktar, Simdi));
        await repo.KaydetAsync();
    }

    private async Task<List<int>> IsaretliMiktarlarAsync(Guid? urunId = null)
    {
        await using var baglam = _veri.YeniBaglam();
        return await baglam.Set<StokHareketi>()
            .Where(h => urunId == null || h.UrunId == urunId)
            .OrderBy(h => h.Tarih)
            .Select(h => EF.Property<int>(h, IsaretliOzellik))
            .ToListAsync();
    }

    private async Task<int> HareketSayisiAsync()
    {
        await using var baglam = _veri.YeniBaglam();
        return await baglam.Set<StokHareketi>().CountAsync();
    }

    [Theory]
    [InlineData(StokHareketTuru.MalKabul, 5, 5)]
    [InlineData(StokHareketTuru.IadeAlma, 3, 3)]
    [InlineData(StokHareketTuru.SayimFazlasi, 2, 2)]
    [InlineData(StokHareketTuru.TakasGirisi, 6, 6)]
    [InlineData(StokHareketTuru.Satis, 4, -4)]
    [InlineData(StokHareketTuru.Imha, 1, -1)]
    [InlineData(StokHareketTuru.TakasCikisi, 7, -7)]
    [InlineData(StokHareketTuru.SayimEksigi, 2, -2)]
    public async Task F39_Isaretli_Miktar_Giriste_Arti_Cikista_Eksi_Hesaplanir(StokHareketTuru tur, int miktar, int beklenen)
    {
        var (ilac, parti) = await IlacVePartiEkleAsync();
        await HareketYazAsync(ilac.Id, parti.Id, tur, miktar);

        var sonuc = await IsaretliMiktarlarAsync();

        Assert.Equal(beklenen, Assert.Single(sonuc));
    }

    [Fact]
    public async Task F39_Tur_Sutunu_Metin_Olarak_Saklanir_Ve_Geri_Okunur()
    {
        var (ilac, parti) = await IlacVePartiEkleAsync();
        await HareketYazAsync(ilac.Id, parti.Id, StokHareketTuru.SayimEksigi, 2);

        await using var baglam = _veri.YeniBaglam();
        var okunan = Assert.Single(await new StokRepository(baglam).HareketleriGetirAsync(ilac.Id));

        Assert.Equal(StokHareketTuru.SayimEksigi, okunan.Tur);
        Assert.Equal(2, okunan.Miktar);
        Assert.Equal(-2, okunan.IsaretliMiktar);
    }

    [Fact]
    public async Task F39_Veritabaninda_Miktar_Sifira_Cekilirse_Check_Kisiti_Reddeder()
    {
        var (ilac, parti) = await IlacVePartiEkleAsync();
        await HareketYazAsync(ilac.Id, parti.Id, StokHareketTuru.MalKabul, 5);

        await using var baglam = _veri.YeniBaglam();
        var tablo = baglam.Model.FindEntityType(typeof(StokHareketi))!.GetTableName();

        var hata = await Assert.ThrowsAnyAsync<Exception>(() =>
            baglam.Database.ExecuteSqlRawAsync(MiktarGuncellemeSql(tablo, 0)));

        Assert.True(hata is SqliteException || hata.InnerException is SqliteException);
        Assert.Equal(5, Assert.Single(await IsaretliMiktarlarAsync()));
    }

    [Fact]
    public async Task F39_Veritabaninda_Eksi_Miktar_Check_Kisitina_Takilir()
    {
        var (ilac, parti) = await IlacVePartiEkleAsync();
        await HareketYazAsync(ilac.Id, parti.Id, StokHareketTuru.Satis, 5);

        await using var baglam = _veri.YeniBaglam();
        var tablo = baglam.Model.FindEntityType(typeof(StokHareketi))!.GetTableName();

        await Assert.ThrowsAnyAsync<Exception>(() =>
            baglam.Database.ExecuteSqlRawAsync(MiktarGuncellemeSql(tablo, -5)));
    }

    [Fact]
    public async Task F39_Sifir_Miktarli_Hareket_Veritabanina_Hic_Ulasmaz()
    {
        var (ilac, parti) = await IlacVePartiEkleAsync();

        Assert.Throws<ArgumentOutOfRangeException>(() => new StokHareketi(ilac.Id, parti.Id, StokHareketTuru.MalKabul, 0, Simdi));

        Assert.Equal(0, await HareketSayisiAsync());
    }

    [Fact]
    public async Task F39_Mal_Kabul_Satis_Ve_Sayim_Sonrasi_Stok_Toplami_Isaretli_Miktar_Toplamina_Esittir()
    {
        await using var baglam = _veri.YeniBaglam();
        var urunler = new UrunRepository(baglam);
        var stok = new StokRepository(baglam);
        var ilac = new Ilac("Test İlacı", new Barkod("8699504010015"), 50m, 10, 0, "Etken");
        await urunler.EkleAsync(ilac);
        await urunler.KaydetAsync();
        var saat = new SabitSaat(Simdi);
        var stokServisi = new StokServisi(urunler, stok, new KarekodCozucu(), saat);

        string Karekod(string parti, string seri) => $"01{Gtin14}17281231{"10"}{parti}{GS}21{seri}";
        for (var i = 1; i <= 6; i++)
        {
            await stokServisi.KarekodlaGirisYapAsync(Karekod(i <= 3 ? "A" : "B", $"S{i}"), 30m);
        }
        await stokServisi.StokDusAsync(ilac.Id, 4, "Satış");

        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var sayimServisi = new StokSayimServisi(urunler, stok, saat, oturum, new OturumYetkiDenetleyicisi(oturum), new SahteDenetimKaydedici());
        var sayim = await sayimServisi.SayimBaslatAsync();
        sayim.Say(sayim.Satirlar[0].StokPartisiId, sayim.Satirlar[0].SistemMiktari + 3);
        await sayimServisi.SayimiUygulaAsync(sayim);

        await using var kontrol = _veri.YeniBaglam();
        var partiToplami = await new StokRepository(kontrol).UrununToplamMiktariniGetirAsync(ilac.Id);
        var hareketToplami = (await IsaretliMiktarlarAsync(ilac.Id)).Sum();
        Assert.Equal(partiToplami, hareketToplami);
        Assert.Equal(5, partiToplami);
        Assert.Contains(await kontrol.Set<StokHareketi>().Select(h => h.Tur).ToListAsync(), t => t == StokHareketTuru.SayimFazlasi);
    }

    [Fact]
    public async Task F39_Eksik_Sayim_Sonrasi_Da_Toplamlar_Esit_Kalir()
    {
        await using var baglam = _veri.YeniBaglam();
        var urunler = new UrunRepository(baglam);
        var stok = new StokRepository(baglam);
        var ilac = new Ilac("Test İlacı", new Barkod("8699504010015"), 50m, 10, 0, "Etken");
        await urunler.EkleAsync(ilac);
        await urunler.KaydetAsync();
        var saat = new SabitSaat(Simdi);
        var stokServisi = new StokServisi(urunler, stok, new KarekodCozucu(), saat);
        for (var i = 1; i <= 5; i++)
        {
            await stokServisi.KarekodlaGirisYapAsync($"01{Gtin14}17281231{"10"}A{GS}21S{i}", 30m);
        }
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var sayimServisi = new StokSayimServisi(urunler, stok, saat, oturum, new OturumYetkiDenetleyicisi(oturum), new SahteDenetimKaydedici());
        var sayim = await sayimServisi.SayimBaslatAsync();
        sayim.Say(sayim.Satirlar[0].StokPartisiId, 2);
        await sayimServisi.SayimiUygulaAsync(sayim);

        await using var kontrol = _veri.YeniBaglam();
        var partiToplami = await new StokRepository(kontrol).UrununToplamMiktariniGetirAsync(ilac.Id);
        Assert.Equal(2, partiToplami);
        Assert.Equal(partiToplami, (await IsaretliMiktarlarAsync(ilac.Id)).Sum());
    }

    private static string MiktarGuncellemeSql(string? tablo, int miktar) =>
        string.Concat("UPDATE \"", tablo, "\" SET miktar = ", miktar.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
