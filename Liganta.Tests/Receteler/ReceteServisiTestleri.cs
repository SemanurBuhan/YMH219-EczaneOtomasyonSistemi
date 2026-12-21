using Liganta.Core.DisSistemler;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Hastalar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Receteler;

public class ReceteServisiTestleri
{
    private const string GS = "\u001D";
    private static readonly DateTime Baslangic = new(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Bekleme = TimeSpan.FromSeconds(5);

    private readonly ZamanlayiciliSahteSaat _saat = new(Baslangic);
    private readonly SimulatorAyarlari _ayarlar = new() { YanitGecikmesi = TimeSpan.Zero };
    private readonly SahteReceteRepository _receteler = new();
    private readonly SahteGidenKutusuRepository _giden = new();
    private readonly SahteHastaRepository _hastalar = new();
    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();
    private readonly ReceteServisi _servis;

    public ReceteServisiTestleri()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var medula = new ZamanAsimliMedulaServisi(new MedulaSimulatoru(_ayarlar, _saat), _saat);
        _servis = new ReceteServisi(_receteler, _giden, new GidenKutusuServisi(_giden, _receteler, medula, _saat), _hastalar, _urunler, _stok, new KarekodCozucu(),
            medula, new OturumYetkiDenetleyicisi(oturum), oturum, _saat);
        _hastalar.Hastalar.Add(new Hasta("Mehmet Kaya", null, null, new DateOnly(1959, 3, 15), Baslangic.AddDays(-60)));
    }

    private (Ilac Ilac, string Gtin) IlacEkle(string ad, string etkenMadde, string atc, string barkod, decimal fiyat, ReceteTuru tur = ReceteTuru.Normal)
    {
        var ilac = new Ilac(ad, new Barkod(barkod[..12] + Barkod.KontrolHanesiHesapla(barkod[..12])), fiyat, 10, 0, etkenMadde, tur, atc);
        _urunler.Urunler.Add(ilac);
        _stok.Partiler.Add(new StokPartisi(ilac.Id, "LOT1", new DateOnly(2027, 12, 31), 5, fiyat / 2, Baslangic.AddDays(-10)));
        return (ilac, ilac.Barkod.Gtin14);
    }

    private string Kutu((Ilac Ilac, string Gtin) urun, string seri, string skt = "271231")
    {
        var parti = _stok.Partiler.First(p => p.UrunId == urun.Ilac.Id);
        _stok.Kutular.Add(new KarekodKutu(urun.Ilac.Barkod, seri, "LOT1", DateOnly.ParseExact(skt, "yyMMdd"), parti.Id));
        return $"01{urun.Gtin}17{skt}10LOT1{GS}21{seri}";
    }

    [Fact]
    public async Task ERecete_Sorgulaninca_Hasta_Eslenir_Kalemler_Ve_Raporlar_Kaydedilir()
    {
        var sonuc = await _servis.EReceteSorgulaAsync("1mk2601").WaitAsync(Bekleme);

        var recete = Assert.IsType<Recete>(sonuc.Recete);
        Assert.Equal(_hastalar.Hastalar[0].Id, recete.HastaId);
        Assert.Single(_hastalar.Hastalar);
        Assert.Equal(2, recete.Kalemler.Count);
        Assert.All(recete.Kalemler, k => Assert.True(k.RaporluMu));
        Assert.Equal(2, _receteler.Raporlar.Count);
        Assert.Contains("Kutuların karekodunu okutun", sonuc.Mesaj);
    }

    [Fact]
    public async Task Ayni_ERecete_Ikinci_Kez_Sorgulaninca_Kayitli_Recete_Doner()
    {
        var ilk = await _servis.EReceteSorgulaAsync("2FS2601").WaitAsync(Bekleme);

        var ikinci = await _servis.EReceteSorgulaAsync("2FS2601").WaitAsync(Bekleme);

        Assert.True(ikinci.YereldenGeldi);
        Assert.Same(ilk.Recete, ikinci.Recete);
        Assert.Single(_receteler.Receteler);
    }

    [Fact]
    public async Task Tanimsiz_Hasta_Ilk_Recetesinde_Hasta_Olarak_Eklenir()
    {
        var sonuc = await _servis.EReceteSorgulaAsync("3AD2601").WaitAsync(Bekleme);

        Assert.Contains(_hastalar.Hastalar, h => h.AdSoyad == "Ali Demir" && h.Id == sonuc.Recete!.HastaId);
    }

    [Fact]
    public async Task E10_MEDULA_Coktugunde_Sorgu_Elle_Giris_Onerir_Ve_Kayit_Yapmaz()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);

        var sonuc = await _servis.EReceteSorgulaAsync("2FS2601").WaitAsync(Bekleme);

        Assert.False(sonuc.BulunduMu);
        Assert.True(sonuc.ElleGirilebilirMi);
        Assert.Contains("elle girebilirsiniz", sonuc.Mesaj);
        Assert.Empty(_receteler.Receteler);
    }

    [Fact]
    public async Task E12_Karekod_Okutulunca_Uyan_Kaleme_Eslenir_Esdeger_Ilac_Da_Kabul_Edilir()
    {
        var recete = (await _servis.EReceteSorgulaAsync("2FS2601")).Recete!;
        var esdeger = IlacEkle("Delix 5 mg 28 tablet", "Ramipril", "C09AA05", "8699111111116", 64.50m);

        var kutu = await _servis.KarekodEsleAsync(recete.Id, Kutu(esdeger, "SN1"));

        Assert.Equal("Delix 5 mg 28 tablet", kutu.UrunAdi);
        Assert.Equal(64.50m, kutu.BirimFiyat);
        Assert.Equal(1, recete.Kalemler.Single(k => k.AtcKodu == "C09AA05").EslenenAdet);
    }

    [Fact]
    public async Task Recetede_Olmayan_Ilac_Ve_Fazla_Kutu_Reddedilir()
    {
        var recete = (await _servis.EReceteSorgulaAsync("2FS2601")).Recete!;
        var yok = IlacEkle("Parol 500 mg", "Parasetamol", "N02BE01", "8699222222229", 30m);
        var ramipril = IlacEkle("Delix 5 mg", "Ramipril", "C09AA05", "8699111111116", 64.50m);

        var olmayan = await Assert.ThrowsAsync<ReceteHatasi>(() => _servis.KarekodEsleAsync(recete.Id, Kutu(yok, "SN1")));
        await _servis.KarekodEsleAsync(recete.Id, Kutu(ramipril, "SN2"));
        var fazla = await Assert.ThrowsAsync<ReceteHatasi>(() => _servis.KarekodEsleAsync(recete.Id, Kutu(ramipril, "SN3")));

        Assert.Contains("bu reçetede yok", olmayan.Message);
        Assert.Contains("zaten okutuldu", fazla.Message);
    }

    [Fact]
    public async Task Miadi_Gecmis_Stokta_Olmayan_Ve_Yanlis_Renkli_Kutu_Reddedilir()
    {
        var recete = (await _servis.EReceteSorgulaAsync("2FS2601")).Recete!;
        var ramipril = IlacEkle("Delix 5 mg", "Ramipril", "C09AA05", "8699111111116", 64.50m);
        var kirmizi = IlacEkle("Ramipril kırmızı deneme", "Ramipril", "C09AA05", "8699333333332", 64.50m, ReceteTuru.Kirmizi);

        await Assert.ThrowsAsync<MiadiGecmisUrunHatasi>(() => _servis.KarekodEsleAsync(recete.Id, Kutu(ramipril, "ESKI", "261101")));
        await Assert.ThrowsAsync<ReceteHatasi>(() => _servis.KarekodEsleAsync(recete.Id, $"01{ramipril.Gtin}1727123110LOT1{GS}21KAYITSIZ"));
        var renk = await Assert.ThrowsAsync<ReceteHatasi>(() => _servis.KarekodEsleAsync(recete.Id, Kutu(kirmizi, "K1")));
        Assert.Contains("kırmızı reçeteyle verilir", renk.Message);
    }

    [Fact]
    public async Task Eslenen_Kutu_Kaldirilinca_Yeniden_Okutulabilir()
    {
        var recete = (await _servis.EReceteSorgulaAsync("2FS2601")).Recete!;
        var ramipril = IlacEkle("Delix 5 mg", "Ramipril", "C09AA05", "8699111111116", 64.50m);
        var karekod = Kutu(ramipril, "SN1");
        var kutu = await _servis.KarekodEsleAsync(recete.Id, karekod);

        await _servis.KutuEslemesiniKaldirAsync(recete.Id, kutu.Id);
        await _servis.KarekodEsleAsync(recete.Id, karekod);

        Assert.Equal(1, recete.Kalemler.Sum(k => k.EslenenAdet));
    }

    [Fact]
    public async Task Raporlu_Ilaclarda_Emekli_Hasta_Yalnizca_Recete_Basi_Pay_Oder()
    {
        var recete = (await _servis.EReceteSorgulaAsync("1MK2601")).Recete!;
        var ator = IlacEkle("Ator 20 mg", "Atorvastatin", "C10AA05", "8699444444441", 120m);
        var glifor = IlacEkle("Glifor 1000 mg", "Metformin hidroklorür", "A10BA02", "8699555555551", 80m);
        await _servis.KarekodEsleAsync(recete.Id, Kutu(ator, "A1"));
        await _servis.KarekodEsleAsync(recete.Id, Kutu(glifor, "G1"));

        var hesap = await _servis.KatilimPayiHesaplaAsync(recete.Id);

        Assert.All(hesap.Kalemler, k => Assert.True(k.RaporluMu));
        Assert.Equal(3.76m, hesap.ToplamKatilimPayi);
        Assert.Equal(3.76m, recete.ToplamKatilimPayi);
        Assert.Equal(196.24m, recete.KurumPayi);
    }

    [Fact]
    public async Task Demo_Icin_Stoktaki_Uygun_Kutunun_Karekodu_Onerilir_Ve_Okutulabilir()
    {
        var recete = (await _servis.EReceteSorgulaAsync("2FS2601")).Recete!;
        var ramipril = IlacEkle("Delix 5 mg", "Ramipril", "C09AA05", "8699111111116", 64.50m);
        var amlodipin = IlacEkle("Norvasc 10 mg", "Amlodipin besilat", "C08CA01", "8699666666661", 95m);
        Kutu(ramipril, "R1");
        Kutu(amlodipin, "A1");

        var ilk = await _servis.DemoKarekodOnerAsync(recete.Id);
        await _servis.KarekodEsleAsync(recete.Id, ilk!);
        var ikinci = await _servis.DemoKarekodOnerAsync(recete.Id);
        await _servis.KarekodEsleAsync(recete.Id, ikinci!);

        Assert.Contains("<GS>21", ilk);
        Assert.NotEqual(ilk, ikinci);
        Assert.True(recete.TumKalemlerEslendiMi);
        Assert.Null(await _servis.DemoKarekodOnerAsync(recete.Id));
    }

    [Fact]
    public async Task Muhasebeci_Recete_Sorgulayamaz()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Muhasebeci);
        var medula = new MedulaSimulatoru(_ayarlar, _saat);
        var servis = new ReceteServisi(_receteler, _giden, new GidenKutusuServisi(_giden, _receteler, medula, _saat), _hastalar, _urunler, _stok, new KarekodCozucu(),
            medula, new OturumYetkiDenetleyicisi(oturum), oturum, _saat);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.EReceteSorgulaAsync("2FS2601"));
    }
}
