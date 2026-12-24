using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sayim;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.UrunKarti;
using Liganta.Core.Urunler;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class EszamanlilikTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";
    private const string Barkod13 = "8699504010015";
    private const string Gtin14 = "08699504010015";
    private const string Parola = "Deneme2026";
    private const int Tur = 8;

    private readonly PostgreSqlVeritabani _vt;

    public EszamanlilikTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await KullaniciEkleAsync("kasa", Rol.Kalfa);
    }

    private async Task<Bilgisayar> KasaAsync()
    {
        var kasa = new Bilgisayar(_vt);
        await kasa.GirisAsync("kasa", Parola);
        return kasa;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Karekod(string seri, string parti = "LOT1") => $"01{Gtin14}1727123110{parti}{GS}21{seri}";

    private async Task<Guid> UrunEkleAsync(int partiMiktari = 0)
    {
        await using var baglam = _vt.YeniBaglam();
        var urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod(Barkod13), 150m, 20, 2, UrunKategorisi.Diger);
        baglam.Urunler.Add(urun);
        if (partiMiktari > 0)
        {
            var parti = new StokPartisi(urun.Id, "LOT0", new DateOnly(2028, 1, 31), partiMiktari, 90m, DateTime.UtcNow);
            baglam.StokPartileri.Add(parti);
            baglam.StokHareketleri.Add(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.MalKabul, partiMiktari, DateTime.UtcNow, "açılış"));
        }
        await baglam.SaveChangesAsync();
        return urun.Id;
    }

    private async Task KullaniciEkleAsync(string ad, Rol rol)
    {
        await using var baglam = _vt.YeniBaglam();
        var ozet = new Pbkdf2ParolaOzetleyici(Bilgisayar.TestParolaTekrari).Ozetle(Parola);
        baglam.Kullanicilar.Add(new Kullanici(ad, ad, rol, ozet, DateTime.UtcNow));
        await baglam.SaveChangesAsync();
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

    private static async Task<object?> SonucuYakalaAsync(Func<Task<object?>> is_)
    {
        try
        {
            return await is_();
        }
        catch (Exception hata)
        {
            return hata;
        }
    }

    private async Task StokDefteriTutarliMiAsync()
    {
        var tutarsiz = await _vt.SatirlarAsync("""
            SELECT p.parti_no || ' parti=' || p.miktar || ' hareket=' || coalesce(sum(h.isaretli_miktar), 0)
            FROM stok.partiler p LEFT JOIN stok.hareketler h ON h.stok_partisi_id = p.id
            GROUP BY p.id, p.parti_no, p.miktar
            HAVING p.miktar <> coalesce(sum(h.isaretli_miktar), 0)
            """);
        Assert.Empty(tutarsiz);
    }

    [Fact]
    public async Task Iki_Kasada_Ayni_Karekod_Ayni_Anda_Okutulunca_Bir_Kutu_Girer_Digeri_Tekrar_Uyarisi_Alir()
    {
        await UrunEkleAsync();
        await using var kasa1 = await KasaAsync();
        await using var kasa2 = await KasaAsync();

        for (var i = 0; i < Tur; i++)
        {
            var karekod = Karekod($"SN{i}");
            var sonuclar = await AyniAndaAsync(
                () => SonucuYakalaAsync(async () => await kasa1.CalistirAsync<IStokServisi, StokGirisSonucu>(s => s.KarekodlaGirisYapAsync(karekod, 90m))),
                () => SonucuYakalaAsync(async () => await kasa2.CalistirAsync<IStokServisi, StokGirisSonucu>(s => s.KarekodlaGirisYapAsync(karekod, 90m))));

            Assert.Equal(1, sonuclar.Count(s => s is StokGirisSonucu));
            Assert.Equal(1, sonuclar.Count(s => s is KarekodTekrarHatasi));
        }

        Assert.Equal((long)Tur, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.karekod_kutulari"));
        Assert.Equal(Tur, await _vt.TekDegerAsync<int>("SELECT miktar FROM stok.partiler"));
        await StokDefteriTutarliMiAsync();
    }

    [Fact]
    public async Task Ayni_Yeni_Partinin_Iki_Farkli_Kutusu_Ayni_Anda_Okutulunca_Ikisi_De_Tek_Partiye_Girer()
    {
        await UrunEkleAsync();
        await using var kasa1 = await KasaAsync();
        await using var kasa2 = await KasaAsync();

        for (var i = 0; i < Tur; i++)
        {
            var parti = $"YENI{i}";
            var sonuclar = await AyniAndaAsync(
                () => SonucuYakalaAsync(async () => await kasa1.CalistirAsync<IStokServisi, StokGirisSonucu>(s => s.KarekodlaGirisYapAsync(Karekod($"A{i}", parti), 90m))),
                () => SonucuYakalaAsync(async () => await kasa2.CalistirAsync<IStokServisi, StokGirisSonucu>(s => s.KarekodlaGirisYapAsync(Karekod($"B{i}", parti), 90m))));

            Assert.All(sonuclar, s => Assert.IsType<StokGirisSonucu>(s));
            Assert.Equal(2, await _vt.TekDegerAsync<int>($"SELECT miktar FROM stok.partiler WHERE parti_no = '{parti}'"));
        }

        await StokDefteriTutarliMiAsync();
    }

    [Fact]
    public async Task Iki_Kasa_Ayni_Urunden_Ayni_Anda_Satinca_Iki_Dusum_De_Stoktan_Duser()
    {
        await UrunEkleAsync(partiMiktari: 100);
        var urunId = await _vt.TekDegerAsync<Guid>("SELECT id FROM katalog.urunler");
        await using var kasa1 = await KasaAsync();
        await using var kasa2 = await KasaAsync();

        for (var i = 0; i < Tur; i++)
        {
            var sonuclar = await AyniAndaAsync(
                () => SonucuYakalaAsync(async () => await kasa1.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(urunId, 3))),
                () => SonucuYakalaAsync(async () => await kasa2.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(urunId, 2))));
            Assert.All(sonuclar, s => Assert.IsAssignableFrom<IReadOnlyList<StokDusumu>>(s));
        }

        Assert.Equal(100 - Tur * 5, await _vt.TekDegerAsync<int>("SELECT miktar FROM stok.partiler"));
    }

    [Fact]
    public async Task Sayim_Uygulanirken_Ayni_Urunden_Satis_Yapilinca_Iki_Degisiklik_De_Kaybolmaz()
    {
        await UrunEkleAsync(partiMiktari: 200);
        var urunId = await _vt.TekDegerAsync<Guid>("SELECT id FROM katalog.urunler");
        await KullaniciEkleAsync("eczaci", Rol.Eczaci);
        await using var depo = new Bilgisayar(_vt);
        await using var kasa = await KasaAsync();
        await depo.GirisAsync("eczaci", Parola);

        var beklenen = 200;
        for (var i = 0; i < Tur; i++)
        {
            var sayim = await depo.CalistirAsync<IStokSayimServisi, StokSayimi>(s => s.SayimBaslatAsync());
            var satir = Assert.Single(sayim.Satirlar);
            sayim.Say(satir.StokPartisiId, satir.SistemMiktari - 1);

            var sonuclar = await AyniAndaAsync(
                () => SonucuYakalaAsync(async () => await depo.CalistirAsync<IStokSayimServisi, SayimUygulamaSonucu>(s => s.SayimiUygulaAsync(sayim))),
                () => SonucuYakalaAsync(async () => await kasa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(urunId, 2))));
            Assert.All(sonuclar, s => Assert.IsNotAssignableFrom<Exception>(s));
            beklenen -= 3;
        }

        Assert.Equal(beklenen, await _vt.TekDegerAsync<int>("SELECT miktar FROM stok.partiler"));
        await StokDefteriTutarliMiAsync();
    }

    [Fact]
    public async Task Iki_Kisi_Ayni_Urun_Kartini_Acip_Kaydedince_Ikinci_Kayit_Reddedilir_Ve_Ilk_Degisiklik_Korunur()
    {
        var urunId = await UrunEkleAsync();
        await KullaniciEkleAsync("eczaci", Rol.Eczaci);
        await KullaniciEkleAsync("kalfa", Rol.Kalfa);
        await using var eczaci = new Bilgisayar(_vt);
        await using var kalfa = new Bilgisayar(_vt);
        await eczaci.GirisAsync("eczaci", Parola);
        await kalfa.GirisAsync("kalfa", Parola);

        var kart1 = await eczaci.CalistirAsync<IUrunKartiServisi, UrunKartiBilgisi?>(s => s.KartiGetirAsync(urunId));
        var kart2 = await kalfa.CalistirAsync<IUrunKartiServisi, UrunKartiBilgisi?>(s => s.KartiGetirAsync(urunId));
        kart1!.KritikStokSeviyesi = 11;
        kart2!.Marka = "Bayer";

        var ilk = await eczaci.CalistirAsync<IUrunKartiServisi, UrunKartiKayitSonucu>(s => s.GuncelleAsync(urunId, kart1));
        var ikinci = await kalfa.CalistirAsync<IUrunKartiServisi, UrunKartiKayitSonucu>(s => s.GuncelleAsync(urunId, kart2));

        Assert.True(ilk.Basarili);
        Assert.False(ikinci.Basarili);
        Assert.Contains("başka biri", string.Join(" ", ikinci.Dogrulama.Hatalar.Select(h => h.Mesaj)));
        Assert.Equal(["11|"], await _vt.SatirlarAsync("SELECT kritik_stok_seviyesi || '|' || coalesce(marka, '') FROM katalog.urunler"));
    }

    [Fact]
    public async Task Iki_Kisi_Ayni_Urun_Kartini_Ayni_Anda_Kaydedince_Biri_Kaydeder_Digeri_Yeniden_Acmasi_Gerektigini_Ogrenir()
    {
        var urunId = await UrunEkleAsync();
        await KullaniciEkleAsync("eczaci", Rol.Eczaci);
        await KullaniciEkleAsync("kalfa", Rol.Kalfa);
        await using var eczaci = new Bilgisayar(_vt);
        await using var kalfa = new Bilgisayar(_vt);
        await eczaci.GirisAsync("eczaci", Parola);
        await kalfa.GirisAsync("kalfa", Parola);

        for (var i = 0; i < Tur; i++)
        {
            var kart1 = await eczaci.CalistirAsync<IUrunKartiServisi, UrunKartiBilgisi?>(s => s.KartiGetirAsync(urunId));
            var kart2 = await kalfa.CalistirAsync<IUrunKartiServisi, UrunKartiBilgisi?>(s => s.KartiGetirAsync(urunId));
            kart1!.KritikStokSeviyesi = 100 + i;
            kart2!.KritikStokSeviyesi = 200 + i;

            var sonuclar = await AyniAndaAsync(
                () => SonucuYakalaAsync(async () => await eczaci.CalistirAsync<IUrunKartiServisi, UrunKartiKayitSonucu>(s => s.GuncelleAsync(urunId, kart1))),
                () => SonucuYakalaAsync(async () => await kalfa.CalistirAsync<IUrunKartiServisi, UrunKartiKayitSonucu>(s => s.GuncelleAsync(urunId, kart2))));

            var kayitlar = sonuclar.Select(s => Assert.IsType<UrunKartiKayitSonucu>(s)).ToList();
            Assert.Equal(1, kayitlar.Count(k => k.Basarili));
            var kazanan = kayitlar[0].Basarili ? 100 + i : 200 + i;
            Assert.Equal(kazanan, await _vt.TekDegerAsync<int>("SELECT kritik_stok_seviyesi FROM katalog.urunler"));
        }
    }

    [Fact]
    public async Task Iki_Eczaci_Ayni_Anda_Birbirini_Pasiflestirince_En_Az_Bir_Aktif_Eczaci_Kalir()
    {
        for (var i = 0; i < Tur; i++)
        {
            await _vt.TemizleAsync();
            await KullaniciEkleAsync("ayse", Rol.Eczaci);
            await KullaniciEkleAsync("mehmet", Rol.Eczaci);
            var ayseId = await _vt.TekDegerAsync<Guid>("SELECT id FROM kimlik.kullanicilar WHERE kullanici_adi = 'ayse'");
            var mehmetId = await _vt.TekDegerAsync<Guid>("SELECT id FROM kimlik.kullanicilar WHERE kullanici_adi = 'mehmet'");
            await _vt.KomutAsync($"INSERT INTO kimlik.denetim_kayitlari (id, tarih, kullanici_id, kullanici_adi, islem, sira, onceki_ozet, ozet, ozet_surumu) VALUES ('{Guid.NewGuid()}', now(), '{ayseId}', 'ayse', {(int)DenetimIslemiIcinUrunEklendi()}, 1, 'ilk', 'ilk', 1), ('{Guid.NewGuid()}', now(), '{mehmetId}', 'mehmet', {(int)DenetimIslemiIcinUrunEklendi()}, 2, 'ilk', 'iki', 1)");
            await using var ayse = new Bilgisayar(_vt);
            await using var mehmet = new Bilgisayar(_vt);
            await ayse.GirisAsync("ayse", Parola);
            await mehmet.GirisAsync("mehmet", Parola);

            var sonuclar = await AyniAndaAsync(
                () => SonucuYakalaAsync(async () => await ayse.CalistirAsync<IKullaniciYonetimServisi, KullaniciSilmeSonucu>(s => s.SilAsync(mehmetId))),
                () => SonucuYakalaAsync(async () => await mehmet.CalistirAsync<IKullaniciYonetimServisi, KullaniciSilmeSonucu>(s => s.SilAsync(ayseId))));

            Assert.Equal(1, sonuclar.Count(s => s is KullaniciSilmeSonucu { Basarili: true }));
            var reddedilen = Assert.Single(sonuclar, s => s is not KullaniciSilmeSonucu { Basarili: true });
            if (reddedilen is not OturumGecersizHatasi)
            {
                Assert.Contains("son aktif eczacı", Assert.IsType<KullaniciSilmeSonucu>(reddedilen).Mesaj);
            }
            Assert.Equal(1L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kimlik.kullanicilar WHERE aktif AND rol = 0"));
        }
    }

    [Fact]
    public async Task Ayni_Kullaniciya_Ayni_Anda_Bes_Yanlis_Parola_Denenince_Hepsi_Sayilir_Ve_Hesap_Kilitlenir()
    {
        await KullaniciEkleAsync("kalfa", Rol.Kalfa);
        var bilgisayarlar = Enumerable.Range(0, Core.Kimlik.Kullanici.EnFazlaHataliGiris).Select(_ => new Bilgisayar(_vt)).ToList();
        try
        {
            var sonuclar = await AyniAndaAsync(bilgisayarlar
                .Select(b => (Func<Task<GirisSonucu>>)(() => b.CalistirAsync<IGirisServisi, GirisSonucu>(s => s.GirisYapAsync("kalfa", "YanlisParola1"))))
                .ToArray());

            Assert.All(sonuclar, s => Assert.False(s.Basarili));
            Assert.Equal(
                [$"{Core.Kimlik.Kullanici.EnFazlaHataliGiris}|true"],
                await _vt.SatirlarAsync("SELECT hatali_giris_sayisi || '|' || (kilit_bitis_zamani > now())::text FROM kimlik.kullanicilar WHERE kullanici_adi = 'kalfa'"));
            var dogruParolaIle = await bilgisayarlar[0].CalistirAsync<IGirisServisi, GirisSonucu>(s => s.GirisYapAsync("kalfa", Parola));
            Assert.False(dogruParolaIle.Basarili);
            Assert.Equal(GirisHataTuru.HesapKilitli, dogruParolaIle.HataTuru);
        }
        finally
        {
            foreach (var b in bilgisayarlar)
            {
                await b.DisposeAsync();
            }
        }
    }

    private static Core.Denetim.DenetimIslemi DenetimIslemiIcinUrunEklendi() => Core.Denetim.DenetimIslemi.UrunEklendi;
}
