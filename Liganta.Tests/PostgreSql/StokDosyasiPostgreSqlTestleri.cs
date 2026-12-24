using System.Text;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.Its;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.StokDosyasi;
using Liganta.Core.Urunler;
using Liganta.Data;
using Liganta.Data.Demo;
using Liganta.Data.Isler;
using Liganta.Data.Its;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class StokDosyasiPostgreSqlTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";
    private const string Baslik = "Barkod;Ürün adı;Tür;Etken madde;Satış fiyatı;KDV;Miktar;Parti no;Son kullanma tarihi;Alış fiyatı;Seri numaraları";
    private const string Parol = "8699504010015;Parol 500 mg;İlaç;Parasetamol;45,50;10;2;P1;31.08.2030;30;SN1 SN2";
    private const string Krem = "8690000000012;Krem;İlaç dışı;;99,90;20;3;;08.2030;50;";

    private readonly PostgreSqlVeritabani _vt;
    private readonly Kullanici _eczaci = KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci, "eczaci", olusturma: DateTime.UtcNow);
    private readonly Kullanici _kalfa = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kalfa", olusturma: DateTime.UtcNow);
    private ServiceProvider _hizmetler = null!;

    public StokDosyasiPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await using (var baglam = _vt.YeniBaglam())
        {
            baglam.Kullanicilar.AddRange(_eczaci, _kalfa);
            await baglam.SaveChangesAsync();
        }
        var ayarlar = new SimulatorAyarlari { YanitGecikmesi = TimeSpan.Zero };
        var hizmetler = new ServiceCollection();
        hizmetler.AddSingleton(TimeProvider.System);
        hizmetler.AddSingleton<ISimulatorAyarlari>(ayarlar);
        hizmetler.AddSingleton<IPosServisi>(_ => new PosSimulatoru(ayarlar, TimeProvider.System));
        hizmetler.AddSingleton<IKarekodCozucu, KarekodCozucu>();
        hizmetler.AddDbContextFactory<LigantaDbContext>(s => s.UseNpgsql(_vt.BaglantiCumlesi));
        hizmetler.AddScoped<ISiraliIslem, PostgreSqlSiraliIslem>();
        hizmetler.AddSingleton<OturumYoneticisi>();
        hizmetler.AddSingleton<IOturum>(sp => sp.GetRequiredService<OturumYoneticisi>());
        hizmetler.AddSingleton<IYetkiDenetleyici, OturumYetkiDenetleyicisi>();
        hizmetler.AddScoped<IDenetimKaydiRepository, DenetimKaydiRepository>();
        hizmetler.AddScoped<IDenetimKaydedici, DenetimKaydedici>();
        hizmetler.AddScoped<IUrunRepository, UrunRepository>();
        hizmetler.AddScoped<IStokRepository, StokRepository>();
        hizmetler.AddScoped<IKarekodKutuRepository, KarekodKutuRepository>();
        hizmetler.AddScoped<IStokServisi, StokServisi>();
        hizmetler.AddScoped<ISatisRepository, SatisRepository>();
        hizmetler.AddScoped<ISatisServisi, SatisServisi>();
        hizmetler.AddScoped<IStokDosyasiRepository, StokDosyasiRepository>();
        hizmetler.AddScoped<IStokDosyasiServisi, StokDosyasiServisi>();
        _hizmetler = hizmetler.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        _hizmetler.GetRequiredService<OturumYoneticisi>().Baslat(_eczaci, DateTime.UtcNow);
    }

    public async Task DisposeAsync() => await _hizmetler.DisposeAsync();

    private static MemoryStream Dosya(params string[] satirlar) => new(Encoding.UTF8.GetBytes(string.Join("\n", satirlar)));

    private async Task<StokDosyasiOnizleme> KontrolAsync(Stream dosya, string ad = "stok.csv")
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        return await kapsam.ServiceProvider.GetRequiredService<IStokDosyasiServisi>().KontrolEtAsync(dosya, ad);
    }

    private async Task<StokDosyasiSonucu> YukleAsync(StokDosyasiOnizleme onizleme)
    {
        await using var kapsam = _hizmetler.CreateAsyncScope();
        return await kapsam.ServiceProvider.GetRequiredService<IStokDosyasiServisi>().YukleAsync(onizleme);
    }

    [Fact]
    public async Task Yuklenen_Dosya_Stoga_Itse_Ve_Denetime_Yazilir_Ikinci_Yukleme_Stogu_Artirmaz()
    {
        var sonuc = await YukleAsync(await KontrolAsync(Dosya(Baslik, Parol, Krem)));

        Assert.Equal(new StokDosyasiSonucu(2, 2, 5, 0), sonuc);
        await using var baglam = _vt.YeniBaglam();
        Assert.Equal(5, await baglam.StokPartileri.SumAsync(p => p.Miktar));
        Assert.Equal(2, await baglam.KarekodKutulari.CountAsync());
        Assert.Equal(2, await baglam.ItsSimulatorKutulari.CountAsync(k => k.Durum == ItsKutuDurumu.Eczanede));
        Assert.Equal(5, await baglam.StokHareketleri.Where(h => h.Tur == StokHareketTuru.MalKabul).SumAsync(h => h.Miktar));
        var denetim = await baglam.DenetimKayitlari.SingleAsync(k => k.Islem == DenetimIslemi.StokDosyasiYuklendi);
        Assert.Equal(_eczaci.Id, denetim.KullaniciId);
        Assert.Contains("stok.csv", denetim.Aciklama);

        var ikinci = await KontrolAsync(Dosya(Baslik, Parol, Krem), "baska-ad.csv");

        Assert.Equal(2, ikinci.ZatenKayitliSayisi);
        Assert.False(ikinci.YuklenebilirMi);
        await Assert.ThrowsAsync<InvalidOperationException>(() => YukleAsync(ikinci));
        Assert.Equal(5, await baglam.StokPartileri.SumAsync(p => p.Miktar));
    }

    [Fact]
    public async Task Ayni_Onay_Iki_Kez_Ya_Da_Ayni_Anda_Gelirse_Stok_Bir_Kez_Artar()
    {
        var onizleme = await KontrolAsync(Dosya(Baslik, Parol, Krem));

        var denemeler = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Record.ExceptionAsync(() => YukleAsync(onizleme))));

        Assert.IsType<StokDosyasiOkunamadiHatasi>(Assert.Single(denemeler, h => h is not null));
        await using var baglam = _vt.YeniBaglam();
        Assert.Equal(5, await baglam.StokPartileri.SumAsync(p => p.Miktar));
        Assert.Equal(1, await baglam.DenetimKayitlari.CountAsync(k => k.Islem == DenetimIslemi.StokDosyasiYuklendi));
    }

    [Fact]
    public async Task Yukleme_Yarida_Kesilirse_Hicbir_Sey_Yuklenmez()
    {
        var onizleme = await KontrolAsync(Dosya(Baslik, Parol, Krem));
        await _vt.KomutAsync("CREATE FUNCTION public.deneme_hata() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'deneme'; END $$; CREATE TRIGGER deneme_hata BEFORE INSERT ON stok.karekod_kutulari FOR EACH ROW EXECUTE FUNCTION public.deneme_hata()");
        try
        {
            Assert.NotNull(await Record.ExceptionAsync(() => YukleAsync(onizleme)));
        }
        finally
        {
            await _vt.KomutAsync("DROP TRIGGER deneme_hata ON stok.karekod_kutulari; DROP FUNCTION public.deneme_hata()");
        }

        await using var baglam = _vt.YeniBaglam();
        Assert.False(await baglam.Urunler.AnyAsync());
        Assert.False(await baglam.StokPartileri.AnyAsync());
        Assert.False(await baglam.DenetimKayitlari.AnyAsync(k => k.Islem == DenetimIslemi.StokDosyasiYuklendi));
    }

    [Fact]
    public async Task Hatali_Satir_Varken_Dogru_Satirlar_Da_Yuklenemez()
    {
        var onizleme = await KontrolAsync(Dosya(Baslik, Krem, Parol.Replace("SN1 SN2", "SN1")));

        Assert.Equal(1, onizleme.HataliSatirSayisi);
        Assert.Single(onizleme.Satirlar);
        Assert.False(onizleme.YuklenebilirMi);
        await Assert.ThrowsAsync<InvalidOperationException>(() => YukleAsync(onizleme));
    }

    [Fact]
    public async Task Kayitli_Urunun_Karti_Degismez_Yeni_Partisi_Eklenir_Baska_Partideki_Seri_No_Hata_Verir()
    {
        await YukleAsync(await KontrolAsync(Dosya(Baslik, Parol)));

        await YukleAsync(await KontrolAsync(Dosya(Baslik, "8699504010015;Başka Ad;İlaç;X;999;10;1;P2;09.2030;30;SN3")));
        var cakisan = await KontrolAsync(Dosya(Baslik, "8699504010015;Parol;İlaç;X;45,50;10;1;P3;09.2030;30;SN1"));

        await using var baglam = _vt.YeniBaglam();
        var urun = await baglam.Urunler.SingleAsync();
        Assert.Equal("Parol 500 mg", urun.Ad);
        Assert.Equal(45.50m, urun.SatisFiyati);
        Assert.Equal(3, await baglam.StokPartileri.SumAsync(p => p.Miktar));
        Assert.Equal(StokDosyasiSutunlari.SeriNumaralari, Assert.Single(cakisan.Hatalar).Sutun);
    }

    [Fact]
    public async Task Kalfa_Stok_Dosyasi_Kontrol_Edemez_Ve_Yukleyemez()
    {
        var onizleme = await KontrolAsync(Dosya(Baslik, Parol));
        var oturum = _hizmetler.GetRequiredService<OturumYoneticisi>();
        oturum.Baslat(_kalfa, DateTime.UtcNow);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => KontrolAsync(Dosya(Baslik, Parol)));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => YukleAsync(onizleme));
    }

    [Fact]
    public async Task Ornek_Dosya_Yuklenince_Recetesiz_Ilac_Karekoduyla_Satilir()
    {
        using var akis = new MemoryStream();
        new ExcelTabloBicimi().Yaz(akis, OrnekStokDosyasi.Satirlar());
        akis.Position = 0;

        var sonuc = await YukleAsync(await KontrolAsync(akis, "ornek.xlsx"));

        Assert.Equal(OrnekStokDosyasi.UrunSayisi, sonuc.UrunSayisi);
        await using var baglam = _vt.YeniBaglam();
        var gtin = new Barkod(new Barkod(DemoUrunKatalogu.Ilaclar.First(i => !i.Receteli).Barkod).Gtin14);
        var kutu = await baglam.KarekodKutulari.FirstAsync(k => k.Gtin == gtin);
        await using var kapsam = _hizmetler.CreateAsyncScope();
        var satis = kapsam.ServiceProvider.GetRequiredService<ISatisServisi>();
        var acilan = await satis.YeniSatisBaslatAsync();
        var karekod = $"01{kutu.Gtin.Deger}17{kutu.SonKullanmaTarihi:yyMMdd}10{kutu.PartiNo}{GS}21{kutu.SeriNo}";

        var kalem = await satis.KarekodlaEkleAsync(acilan.Id, karekod);
        var odeme = await satis.OdemeAlAsync(acilan.Id, OdemeTipi.Nakit, kalem.BirimFiyat);

        Assert.True(odeme.SatisTamamlandi);
        Assert.Equal(SatisDurumu.Tamamlandi, (await baglam.Satislar.AsNoTracking().SingleAsync(s => s.Id == acilan.Id)).Durum);
    }
}
