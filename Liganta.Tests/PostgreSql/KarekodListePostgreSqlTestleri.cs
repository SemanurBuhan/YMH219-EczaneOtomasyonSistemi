using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Its;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data;
using Liganta.Data.Isler;
using Liganta.Data.Its;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class KarekodListePostgreSqlTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";
    private static readonly DateOnly Skt = new(2028, 12, 31);

    private readonly PostgreSqlVeritabani _vt;
    private readonly SimulatorAyarlari _ayarlar = new() { YanitGecikmesi = TimeSpan.Zero };
    private ServiceProvider _hizmetler = null!;
    private Guid _urunId;

    public KarekodListePostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kasiyer", olusturma: DateTime.UtcNow);
        await using (var baglam = _vt.YeniBaglam())
        {
            var urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 0, UrunKategorisi.Diger);
            _urunId = urun.Id;
            var parti = new StokPartisi(urun.Id, "LOT1", Skt, 3, 90m, DateTime.UtcNow);
            baglam.Kullanicilar.Add(kullanici);
            baglam.Urunler.Add(urun);
            baglam.StokPartileri.Add(parti);
            for (var i = 1; i <= 3; i++)
            {
                baglam.KarekodKutulari.Add(new KarekodKutu(urun.Barkod, $"SN{i}", "LOT1", Skt, parti.Id));
                baglam.ItsSimulatorKutulari.Add(new ItsSimulatorKutusu(new ItsKutuKaydi(Gtin14, $"SN{i}", "LOT1", Skt, ItsKutuDurumu.Eczanede)));
            }
            await baglam.SaveChangesAsync();
        }

        var hizmetler = new ServiceCollection();
        hizmetler.AddSingleton(TimeProvider.System);
        hizmetler.AddSingleton<ISimulatorAyarlari>(_ayarlar);
        hizmetler.AddSingleton<IPosServisi>(sp => new PosSimulatoru(_ayarlar, TimeProvider.System));
        hizmetler.AddSingleton<IKarekodCozucu, KarekodCozucu>();
        hizmetler.AddDbContextFactory<LigantaDbContext>(s => s.UseNpgsql(_vt.BaglantiCumlesi));
        hizmetler.AddScoped<ISiraliIslem, PostgreSqlSiraliIslem>();
        hizmetler.AddSingleton<OturumYoneticisi>();
        hizmetler.AddSingleton<IOturum>(sp => sp.GetRequiredService<OturumYoneticisi>());
        hizmetler.AddSingleton<IYetkiDenetleyici, OturumYetkiDenetleyicisi>();
        hizmetler.AddScoped<IDenetimKaydiRepository, DenetimKaydiRepository>();
        hizmetler.AddScoped<IDenetimKaydedici, Liganta.Core.Denetim.DenetimKaydedici>();
        hizmetler.AddScoped<IUrunRepository, UrunRepository>();
        hizmetler.AddScoped<IStokRepository, StokRepository>();
        hizmetler.AddScoped<IKarekodKutuRepository, KarekodKutuRepository>();
        hizmetler.AddSingleton<IItsSimulatorDeposu, ItsSimulatorDeposu>();
        hizmetler.AddSingleton<IItsServisi, ItsSimulatoru>();
        hizmetler.AddScoped<IItsRepository, ItsRepository>();
        hizmetler.AddScoped<IItsBildirimKuyrugu, ItsBildirimKuyrugu>();
        hizmetler.AddScoped<IItsKarsilastirmaServisi, ItsKarsilastirmaServisi>();
        hizmetler.AddScoped<IKarekodListeRepository, KarekodListeRepository>();
        hizmetler.AddScoped<IDeaktivasyonServisi, DeaktivasyonServisi>();
        hizmetler.AddScoped<IBozukKarekodServisi, BozukKarekodServisi>();
        hizmetler.AddScoped<IStokServisi, StokServisi>();
        hizmetler.AddScoped<ISatisRepository, SatisRepository>();
        hizmetler.AddScoped<ISatisServisi, SatisServisi>();
        _hizmetler = hizmetler.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        _hizmetler.GetRequiredService<OturumYoneticisi>().Baslat(kullanici, DateTime.UtcNow);
    }

    public async Task DisposeAsync() => await _hizmetler.DisposeAsync();

    private async Task<T> ServisteAsync<TServis, T>(Func<TServis, Task<T>> islem) where TServis : notnull
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        return await islem(kapsam.ServiceProvider.GetRequiredService<TServis>());
    }

    private Task<DeaktivasyonAdayi> BulAsync(string metin) => ServisteAsync<IDeaktivasyonServisi, DeaktivasyonAdayi>(s => s.KutuBulAsync(metin));

    private Task KapatAsync(Guid kutuId, DeaktivasyonNedeni neden = DeaktivasyonNedeni.Kirildi, string? aciklama = null) =>
        ServisteAsync<IDeaktivasyonServisi, bool>(async s =>
        {
            await s.DeaktiveEtAsync(kutuId, neden, aciklama);
            return true;
        });

    private Task<int> MiktarAsync() => _vt.TekDegerAsync<int>($"SELECT sum(miktar)::int FROM stok.partiler WHERE urun_id = '{_urunId}'");

    private static string Karekod(string seriNo) => $"01{Gtin14}1728123110LOT1{GS}21{seriNo}";

    [Fact]
    public async Task E11_Miadi_Gecmemis_Kutu_Miadi_Gecti_Diye_Deaktive_Edilemez()
    {
        var aday = await BulAsync(Karekod("SN1"));
        var onceki = await MiktarAsync();

        var hata = await Assert.ThrowsAsync<ItsHatasi>(() => KapatAsync(aday.KutuId, DeaktivasyonNedeni.MiadiGecti));

        Assert.DoesNotContain(DeaktivasyonNedeni.MiadiGecti, aday.Nedenler);
        Assert.Contains("seçilemez", hata.Message);
        Assert.Equal(onceki, await MiktarAsync());
    }

    [Fact]
    public async Task E11_Deaktive_Edilen_Kutu_Stoktan_Duser_Ve_Itse_Bildirilir()
    {
        var aday = await BulAsync(Karekod("SN1"));
        Assert.Equal("Bepanthen Krem 30 g", aday.UrunAdi);

        await KapatAsync(aday.KutuId, DeaktivasyonNedeni.Kirildi, "Raftan düştü");
        await ServisteAsync<IItsBildirimKuyrugu, ItsGonderimSonucu>(k => k.BekleyenleriGonderAsync());

        Assert.Equal(2, await MiktarAsync());
        Assert.Equal("ImhaEdildi", await _vt.TekDegerAsync<string>("SELECT durum FROM stok.karekod_kutulari WHERE seri_no = 'SN1'"));
        Assert.Equal("Deaktif", await _vt.TekDegerAsync<string>("SELECT durum FROM its.simulator_kutulari WHERE seri_no = 'SN1'"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.hareketler WHERE tur = 'Imha'"));
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kimlik.denetim_kayitlari WHERE islem = 47"));
        var satir = Assert.Single(await ServisteAsync<IDeaktivasyonServisi, IReadOnlyList<DeaktivasyonSatiri>>(s => s.ListeleAsync()));
        Assert.Equal(("SN1", "Raftan düştü", ItsBildirimDurumu.Gonderildi), (satir.SeriNo, satir.Aciklama, satir.BildirimDurumu!.Value));
    }

    [Fact]
    public async Task E11_Ayni_Kutu_Ayni_Anda_Iki_Kez_Deaktive_Edilemez()
    {
        var kutu = (await BulAsync("SN2")).KutuId;

        var hatalar = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ => await Record.ExceptionAsync(() => KapatAsync(kutu))));

        Assert.Single(hatalar, h => h is null);
        Assert.All(hatalar.Where(h => h is not null), h => Assert.IsType<ItsHatasi>(h));
        Assert.Equal(2, await MiktarAsync());
        Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM its.deaktivasyonlar"));
    }

    [Fact]
    public async Task E11_Sepetteki_Ve_Bilinmeyen_Kutu_Deaktive_Edilemez()
    {
        var kutu = (await BulAsync("SN3")).KutuId;
        Assert.True(await ServisteAsync<IKarekodKutuRepository, bool>(k => k.AyirAsync(kutu, DateTime.UtcNow)));

        Assert.Contains("sepetinde", (await Assert.ThrowsAsync<ItsHatasi>(() => BulAsync("SN3"))).Message);
        Assert.Contains("sepetinde", (await Assert.ThrowsAsync<ItsHatasi>(() => KapatAsync(kutu))).Message);
        Assert.Contains("kayıtlı değil", (await Assert.ThrowsAsync<ItsHatasi>(() => BulAsync("YOK"))).Message);
        Assert.Equal(3, await MiktarAsync());
    }

    [Fact]
    public async Task E11_Bozuk_Karekod_Depoya_Bildirilip_Cozuluncaya_Kadar_Izlenir()
    {
        Assert.Equal(_urunId, Assert.Single(await ServisteAsync<IBozukKarekodServisi, IReadOnlyList<Urun>>(s => s.UrunAraAsync("bepanthen"))).Id);
        await ServisteAsync<IBozukKarekodServisi, bool>(async s =>
        {
            await s.EkleAsync(new BozukKarekodGirdisi(_urunId, BozukKarekodSorunu.Okunmuyor, "Örnek Depo", " "));
            return true;
        });
        var kayit = Assert.Single(await ListeAsync());
        Assert.Equal((BozukKarekodDurumu.Bekliyor, "Örnek Depo", null), (kayit.Durum, kayit.DepoAdi, kayit.Not));

        await IlerletAsync(kayit.Id, BozukKarekodDurumu.Bekliyor);
        await Assert.ThrowsAsync<ItsHatasi>(() => IlerletAsync(kayit.Id, BozukKarekodDurumu.Bekliyor));
        await IlerletAsync(kayit.Id, BozukKarekodDurumu.DepoyaBildirildi);

        Assert.Equal(BozukKarekodDurumu.Cozuldu, Assert.Single(await ListeAsync()).Durum);
        await Assert.ThrowsAsync<ItsHatasi>(() => IlerletAsync(kayit.Id, BozukKarekodDurumu.Cozuldu));

        Task<IReadOnlyList<BozukKarekodSatiri>> ListeAsync() => ServisteAsync<IBozukKarekodServisi, IReadOnlyList<BozukKarekodSatiri>>(s => s.ListeleAsync());

        Task IlerletAsync(Guid id, BozukKarekodDurumu gorulen) => ServisteAsync<IBozukKarekodServisi, bool>(async s =>
        {
            await s.IlerletAsync(id, gorulen);
            return true;
        });
    }

    [Fact]
    public async Task E11_Muhasebeci_Karekod_Listelerini_Goremez()
    {
        _hizmetler.GetRequiredService<OturumYoneticisi>().Baslat(KimlikYardimcisi.KullaniciOlustur(Rol.Muhasebeci), DateTime.UtcNow);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => ServisteAsync<IDeaktivasyonServisi, IReadOnlyList<DeaktivasyonSatiri>>(s => s.ListeleAsync()));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => ServisteAsync<IBozukKarekodServisi, IReadOnlyList<BozukKarekodSatiri>>(s => s.ListeleAsync()));
    }
}
