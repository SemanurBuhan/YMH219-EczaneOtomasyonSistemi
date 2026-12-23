using Liganta.Core.Arayuzler;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Npgsql;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class BaglantiKopmasiTestleri : IAsyncLifetime
{
    private const string Parola = "Deneme2026";

    private readonly PostgreSqlVeritabani _vt;
    private Guid _urunId;

    public BaglantiKopmasiTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await using var baglam = _vt.YeniBaglam();
        var urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 2, UrunKategorisi.Diger);
        var parti = new StokPartisi(urun.Id, "LOT0", new DateOnly(2028, 1, 31), 10, 90m, DateTime.UtcNow);
        baglam.Urunler.Add(urun);
        baglam.StokPartileri.Add(parti);
        baglam.StokHareketleri.Add(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.MalKabul, 10, DateTime.UtcNow, "açılış"));
        baglam.Kullanicilar.Add(new Kullanici("kasa", "Kasa", Rol.Kalfa, new Pbkdf2ParolaOzetleyici(Bilgisayar.TestParolaTekrari).Ozetle(Parola), DateTime.UtcNow));
        await baglam.SaveChangesAsync();
        _urunId = urun.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private Task<int> StokAsync() => _vt.TekDegerAsync<int>("SELECT miktar FROM stok.partiler");

    private async Task<int> DigerBaglantilariKesAsync() =>
        (int)await _vt.TekDegerAsync<long>($"SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '{_vt.VeritabaniAdi}' AND pid <> pg_backend_pid()");

    [Fact]
    public async Task Satis_Kilit_Beklerken_Baglanti_Koparsa_Stok_Dusmez_Mesaj_Yol_Gosterir_Ve_Sonraki_Satis_Calisir()
    {
        await using var kasa = new Bilgisayar(_vt);
        await kasa.GirisAsync("kasa", Parola);
        await using var tutucu = new NpgsqlConnection(_vt.BaglantiCumlesi);
        await tutucu.OpenAsync();
        await using var tutucuIslem = await tutucu.BeginTransactionAsync();
        await using (var kilit = new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtextextended(@a, 0))", tutucu, tutucuIslem))
        {
            kilit.Parameters.AddWithValue("a", SiraAnahtarlari.UrunStogu(_urunId));
            await kilit.ExecuteNonQueryAsync();
        }

        var satis = kasa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 3));
        long bekleyenPid = 0;
        for (var i = 0; i < 100 && bekleyenPid == 0; i++)
        {
            await Task.Delay(50);
            bekleyenPid = await _vt.TekDegerAsync<long>($"SELECT coalesce(max(pid), 0)::bigint FROM pg_stat_activity WHERE datname = '{_vt.VeritabaniAdi}' AND wait_event_type = 'Lock' AND pid <> {tutucu.ProcessID}");
        }
        Assert.NotEqual(0, bekleyenPid);
        await _vt.KomutAsync($"SELECT pg_terminate_backend({bekleyenPid})");

        var hata = await Assert.ThrowsAnyAsync<Exception>(() => satis);
        await tutucuIslem.RollbackAsync();

        Assert.Equal(KullaniciHataMesaji.BaglantiMesaji, KullaniciHataMesaji.Olustur(hata));
        Assert.Equal(10, await StokAsync());
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler"));

        var sonraki = await kasa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 2));
        Assert.Equal(2, sonraki.Sum(d => d.Adet));
        Assert.Equal(8, await StokAsync());
    }

    [Fact]
    public async Task Bosta_Bekleyen_Baglantilar_Kesilince_Ilk_Islem_Yol_Gosteren_Mesajla_Biter_Ya_Da_Calisir_Ikincisi_Kesin_Calisir()
    {
        await using var kasa = new Bilgisayar(_vt);
        await kasa.GirisAsync("kasa", Parola);
        await kasa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 1));

        Assert.True(await DigerBaglantilariKesAsync() > 0);

        try
        {
            await kasa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 1));
        }
        catch (Exception hata)
        {
            Assert.Contains(KullaniciHataMesaji.Olustur(hata), new[] { KullaniciHataMesaji.BaglantiMesaji, KullaniciHataMesaji.VeritabaniMesaji });
        }
        var stokIlkDenemeSonrasi = await StokAsync();
        Assert.Contains(stokIlkDenemeSonrasi, new[] { 8, 9 });

        await kasa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 1));
        Assert.Equal(stokIlkDenemeSonrasi - 1, await StokAsync());
    }

    [Fact]
    public async Task Veritabani_Adresine_Ulasilamazsa_Giris_Yol_Gosteren_Veritabani_Mesajiyla_Biter()
    {
        var kapali = new NpgsqlConnectionStringBuilder(_vt.BaglantiCumlesi) { Port = 1, Timeout = 2 }.ConnectionString;
        await using var kasa = new Bilgisayar(_vt, baglantiCumlesi: kapali);

        var hata = await Assert.ThrowsAnyAsync<Exception>(() => kasa.CalistirAsync<IGirisServisi, GirisSonucu>(s => s.GirisYapAsync("kasa", Parola)));

        Assert.Contains(KullaniciHataMesaji.Olustur(hata), new[] { KullaniciHataMesaji.VeritabaniMesaji, KullaniciHataMesaji.BaglantiMesaji });
        Assert.DoesNotContain(Parola, KullaniciHataMesaji.Olustur(hata));
        Assert.DoesNotContain("Password", KullaniciHataMesaji.Olustur(hata), StringComparison.OrdinalIgnoreCase);
    }
}
