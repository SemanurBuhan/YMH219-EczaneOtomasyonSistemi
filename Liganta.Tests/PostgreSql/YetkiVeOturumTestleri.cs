using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sayim;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data.Demo;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class YetkiVeOturumTestleri : IAsyncLifetime
{
    private const string GS = "\u001D";
    private const string Parola = "Deneme2026";

    private readonly PostgreSqlVeritabani _vt;
    private Guid _urunId;

    public YetkiVeOturumTestleri(PostgreSqlVeritabani vt)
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
        var ozet = new Pbkdf2ParolaOzetleyici(Bilgisayar.TestParolaTekrari).Ozetle(Parola);
        baglam.Kullanicilar.Add(new Kullanici("eczaci", "Yakup Buhan", Rol.Eczaci, ozet, DateTime.UtcNow));
        baglam.Kullanicilar.Add(new Kullanici("kalfa", "Kalfa Kişi", Rol.Kalfa, ozet, DateTime.UtcNow));
        baglam.Kullanicilar.Add(new Kullanici("muhasebe", "Muhasebe Kişi", Rol.Muhasebeci, ozet, DateTime.UtcNow));
        await baglam.SaveChangesAsync();
        _urunId = urun.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Karekod(string seri) => $"01086995040100151728013110LOT1{GS}21{seri}";

    private Task<int> StokAsync() => _vt.TekDegerAsync<int>("SELECT sum(miktar)::int FROM stok.partiler");

    [Fact]
    public async Task Muhasebeci_Ekrani_Acmadan_Mal_Kabul_Servisini_Cagirinca_Reddedilir_Ve_Stok_Degismez()
    {
        await using var muhasebe = new Bilgisayar(_vt);
        await muhasebe.GirisAsync("muhasebe", Parola);

        var hata = await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => muhasebe.CalistirAsync<IStokServisi, StokGirisSonucu>(s => s.KarekodlaGirisYapAsync(Karekod("SN1"), 90m)));

        Assert.Equal(Yetki.MalKabul, hata.Yetki);
        Assert.Equal(10, await StokAsync());
    }

    [Fact]
    public async Task Muhasebeci_Stoktan_Dusum_Servisini_Dogrudan_Cagirinca_Reddedilir()
    {
        await using var muhasebe = new Bilgisayar(_vt);
        await muhasebe.GirisAsync("muhasebe", Parola);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => muhasebe.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 1)));

        Assert.Equal(10, await StokAsync());
    }

    [Fact]
    public async Task Oturum_Acmadan_Stok_Servisleri_Cagirilinca_Reddedilir()
    {
        await using var kimse = new Bilgisayar(_vt);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => kimse.CalistirAsync<IStokServisi, StokGirisSonucu>(s => s.KarekodlaGirisYapAsync(Karekod("SN1"), 90m)));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => kimse.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 1)));
        Assert.Equal(10, await StokAsync());
    }

    [Fact]
    public async Task Kalfa_Kullanici_Yonetimini_Ve_Muhasebeci_Sayimi_Dogrudan_Cagirinca_Reddedilir()
    {
        await using var kalfa = new Bilgisayar(_vt);
        await using var muhasebe = new Bilgisayar(_vt);
        await kalfa.GirisAsync("kalfa", Parola);
        await muhasebe.GirisAsync("muhasebe", Parola);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => kalfa.CalistirAsync<IKullaniciYonetimServisi, KullaniciIslemSonucu>(s => s.EkleAsync(new YeniKullaniciBilgisi("Sızma Deneme", "sizma", Rol.Eczaci, Parola, Parola))));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => muhasebe.CalistirAsync<IStokSayimServisi, StokSayimi>(s => s.SayimBaslatAsync()));

        Assert.Equal(0L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM kimlik.kullanicilar WHERE kullanici_adi = 'sizma'"));
    }

    [Fact]
    public async Task Pasiflestirilen_Kalfa_Acik_Oturumuyla_Satis_Yapmaya_Calisinca_Reddedilir_Ve_Stok_Dusmez()
    {
        await using var kalfa = new Bilgisayar(_vt);
        await using var eczaci = new Bilgisayar(_vt);
        await kalfa.GirisAsync("kalfa", Parola);
        await eczaci.GirisAsync("eczaci", Parola);
        await kalfa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 1));
        var kalfaId = kalfa.Oturum.KullaniciId!.Value;
        await _vt.KomutAsync($"INSERT INTO kimlik.denetim_kayitlari (id, tarih, kullanici_id, kullanici_adi, islem, sira, onceki_ozet, ozet, ozet_surumu) VALUES ('{Guid.NewGuid()}', now(), '{kalfaId}', 'kalfa', {(int)Core.Denetim.DenetimIslemi.UrunEklendi}, (SELECT coalesce(max(sira), 0) + 1 FROM kimlik.denetim_kayitlari), 'ilk', 'ilk', 1)");

        var pasif = await eczaci.CalistirAsync<IKullaniciYonetimServisi, KullaniciSilmeSonucu>(s => s.SilAsync(kalfaId));
        Assert.Equal(KullaniciSilmeTuru.Pasiflestirildi, pasif.Tur);

        var bildirimSayisi = 0;
        kalfa.Oturum.GecersizKaldi += (_, _) => bildirimSayisi++;

        var hata = await Assert.ThrowsAsync<OturumGecersizHatasi>(() => kalfa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 1)));

        Assert.Equal("Hesabınız pasifleştirildi. Eczacınızla görüşün.", hata.Message);
        Assert.Equal(9, await StokAsync());
        Assert.Equal(1, bildirimSayisi);
    }

    [Fact]
    public async Task Pasiflestirilen_Kullanicinin_Oturumu_Kapatilir_Ve_Olay_Denetim_Kaydina_Yazilir()
    {
        await using var kalfa = new Bilgisayar(_vt);
        await using var eczaci = new Bilgisayar(_vt);
        await kalfa.GirisAsync("kalfa", Parola);
        await eczaci.GirisAsync("eczaci", Parola);
        var kalfaId = kalfa.Oturum.KullaniciId!.Value;
        await _vt.KomutAsync($"INSERT INTO kimlik.denetim_kayitlari (id, tarih, kullanici_id, kullanici_adi, islem, sira, onceki_ozet, ozet, ozet_surumu) VALUES ('{Guid.NewGuid()}', now(), '{kalfaId}', 'kalfa', {(int)Core.Denetim.DenetimIslemi.UrunEklendi}, (SELECT coalesce(max(sira), 0) + 1 FROM kimlik.denetim_kayitlari), 'ilk', 'ilk', 1)");
        await eczaci.CalistirAsync<IKullaniciYonetimServisi, KullaniciSilmeSonucu>(s => s.SilAsync(kalfaId));
        await Assert.ThrowsAsync<OturumGecersizHatasi>(() => kalfa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(_urunId, 1)));

        await kalfa.CalistirAsync<IGirisServisi>(s => s.PasifOturumuKapatAsync());

        Assert.False(kalfa.Oturum.AcikMi);
        Assert.Equal(
            [$"kalfa|{kalfaId}"],
            await _vt.SatirlarAsync($"SELECT kullanici_adi, kullanici_id FROM kimlik.denetim_kayitlari WHERE islem = {(int)Core.Denetim.DenetimIslemi.PasifHesapIslemDenedi}"));
    }

    [Fact]
    public async Task Silinen_Kullanicinin_Acik_Oturumuyla_Mal_Kabul_Yapilamaz()
    {
        await using var kalfa = new Bilgisayar(_vt);
        await using var eczaci = new Bilgisayar(_vt);
        await kalfa.GirisAsync("kalfa", Parola);
        await eczaci.GirisAsync("eczaci", Parola);
        var kalfaId = kalfa.Oturum.KullaniciId!.Value;

        var silme = await eczaci.CalistirAsync<IKullaniciYonetimServisi, KullaniciSilmeSonucu>(s => s.SilAsync(kalfaId));
        Assert.Equal(KullaniciSilmeTuru.Silindi, silme.Tur);

        await Assert.ThrowsAsync<OturumGecersizHatasi>(() => kalfa.CalistirAsync<IStokServisi, StokGirisSonucu>(s => s.KarekodlaGirisYapAsync(Karekod("SN9"), 90m)));
        Assert.Equal(0L, await _vt.TekDegerAsync<long>("SELECT count(*) FROM stok.karekod_kutulari"));
    }

    [Fact]
    public async Task Demo_Sifirlanirken_Iceride_Olan_Kalfanin_Sonraki_Islemi_Yeniden_Giris_Istenerek_Reddedilir()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync();
        var kalfaHesabi = DemoVeriYukleyici.DemoHesaplari.Single(h => h.Rol == Rol.Kalfa);
        await using var kalfa = new Bilgisayar(_vt);
        await kalfa.GirisAsync(kalfaHesabi.KullaniciAdi, kalfaHesabi.Parola);
        var urunId = await _vt.TekDegerAsync<Guid>("SELECT p.urun_id FROM stok.partiler p WHERE p.miktar > 5 AND p.son_kullanma_tarihi > now() + interval '60 days' LIMIT 1");

        await using (var baglam = _vt.YeniBaglam())
        {
            await new DemoVeriYukleyici(new Pbkdf2ParolaOzetleyici(Bilgisayar.TestParolaTekrari), DemoVeriBoyutu.Kucuk).SifirlaAsync(baglam, DateTime.UtcNow, "eczaci");
        }
        var sonrakiStok = await _vt.TekDegerAsync<long>("SELECT sum(miktar) FROM stok.partiler");

        await Assert.ThrowsAsync<OturumGecersizHatasi>(() => kalfa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(urunId, 1)));

        Assert.Equal(sonrakiStok, await _vt.TekDegerAsync<long>("SELECT sum(miktar) FROM stok.partiler"));
        await using var yeniden = new Bilgisayar(_vt);
        await yeniden.GirisAsync(kalfaHesabi.KullaniciAdi, kalfaHesabi.Parola);
    }

    [Fact]
    public async Task Demo_Sifirlama_Satislarla_Ayni_Anda_Calisinca_Veri_Tutarli_Kalir_Ve_Ham_Veritabani_Hatasi_Cikmaz()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync();
        var kalfaHesabi = DemoVeriYukleyici.DemoHesaplari.Single(h => h.Rol == Rol.Kalfa);
        var urunIdler = (await _vt.SatirlarAsync("SELECT DISTINCT urun_id::text FROM stok.partiler WHERE miktar > 3 AND son_kullanma_tarihi > now() + interval '60 days'")).Select(Guid.Parse).Take(10).ToList();
        await using var kasa = new Bilgisayar(_vt);
        await kasa.GirisAsync(kalfaHesabi.KullaniciAdi, kalfaHesabi.Parola);

        var satislar = Task.Run(async () =>
        {
            var hatalar = new List<Exception>();
            foreach (var id in urunIdler.Concat(urunIdler))
            {
                try
                {
                    await kasa.CalistirAsync<IStokServisi, IReadOnlyList<StokDusumu>>(s => s.StokDusAsync(id, 1));
                }
                catch (Exception hata)
                {
                    hatalar.Add(hata);
                }
            }
            return hatalar;
        });
        await using (var baglam = _vt.YeniBaglam())
        {
            await new DemoVeriYukleyici(new Pbkdf2ParolaOzetleyici(Bilgisayar.TestParolaTekrari), DemoVeriBoyutu.Kucuk).SifirlaAsync(baglam, DateTime.UtcNow, "eczaci");
        }
        var satisHatalari = await satislar;

        Assert.All(satisHatalari, h => Assert.True(h is OturumGecersizHatasi or Core.Stok.Hatalar.UrunBulunamadiHatasi, h.ToString()));
        Assert.Empty(await _vt.SatirlarAsync("""
            SELECT p.id::text FROM stok.partiler p LEFT JOIN stok.hareketler h ON h.stok_partisi_id = p.id
            GROUP BY p.id, p.miktar HAVING p.miktar <> coalesce(sum(h.isaretli_miktar), 0)
            """));
    }
}
