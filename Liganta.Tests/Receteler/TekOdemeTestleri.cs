using Liganta.Core.DisSistemler;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Hastalar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Receteler;

public class TekOdemeTestleri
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
    private readonly SahteSatisRepository _satislar = new();
    private readonly SatisServisi _satisServisi;
    private readonly ReceteServisi _servis;
    private int _seri;

    public TekOdemeTestleri()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var yetki = new OturumYetkiDenetleyicisi(oturum);
        var cozucu = new KarekodCozucu();
        var medula = new ZamanAsimliMedulaServisi(new MedulaSimulatoru(_ayarlar, _saat), _saat);
        var pos = new ZamanAsimliPosServisi(new PosSimulatoru(_ayarlar, _saat), _saat);
        _satisServisi = new SatisServisi(_satislar, _urunler, _stok, new SahteKarekodKutuRepository(_stok), new StokServisi(_urunler, _stok, cozucu, _saat),
            cozucu, pos, yetki, oturum, _saat, new SahteDenetimKaydedici());
        _servis = new ReceteServisi(_receteler, _giden, new GidenKutusuServisi(_giden, _receteler, medula, _saat), _hastalar, _urunler, _stok, cozucu, medula,
            yetki, oturum, _saat, _satisServisi);
        _hastalar.Hastalar.Add(new Hasta("Mehmet Kaya", null, null, new DateOnly(1959, 3, 15), Baslangic.AddDays(-60)));
        _hastalar.Hastalar.Add(new Hasta("Hasan Çelik", null, null, new DateOnly(1948, 3, 15), Baslangic.AddDays(-60)));
        IlacEkle("Ator 20 mg 30 tablet", "Atorvastatin", "C10AA05", "869910000001", 120m);
        IlacEkle("Glifor 1000 mg 100 tablet", "Metformin hidroklorür", "A10BA02", "869910000002", 80m);
        IlacEkle("Pantpas 40 mg 28 tablet", "Pantoprazol", "A02BC02", "869910000003", 90m);
        IlacEkle("Augmentin BID 1000 mg 14 tablet", "Amoksisilin, klavulanik asit", "J01CR02", "869910000004", 150m);
        IlacEkle("Plavix 75 mg 28 tablet", "Klopidogrel", "B01AC04", "869910000005", 200m);
        IlacEkle("Crestor 10 mg 28 tablet", "Rosuvastatin", "C10AA07", "869910000006", 110m);
    }

    private void IlacEkle(string ad, string etken, string atc, string govde, decimal fiyat)
    {
        var ilac = new Ilac(ad, new Barkod(govde + Barkod.KontrolHanesiHesapla(govde)), fiyat, 10, 0, etken, ReceteTuru.Normal, atc);
        _urunler.Urunler.Add(ilac);
        _stok.Partiler.Add(new StokPartisi(ilac.Id, "LOT1", new DateOnly(2027, 12, 31), 10, fiyat / 2, Baslangic.AddDays(-10)));
    }

    private async Task<Recete> KarsilanmisReceteAsync(string no, bool medulaCokmusken = false)
    {
        var recete = (await _servis.EReceteSorgulaAsync(no).WaitAsync(Bekleme)).Recete!;
        foreach (var kalem in recete.Kalemler)
        {
            var ilac = _urunler.Urunler.OfType<Ilac>().Single(i => i.AtcKodu == kalem.AtcKodu);
            var parti = _stok.Partiler.First(p => p.UrunId == ilac.Id);
            var seri = $"SN{++_seri}";
            _stok.Kutular.Add(new KarekodKutu(ilac.Barkod, seri, "LOT1", new DateOnly(2027, 12, 31), parti.Id));
            await _servis.KarekodEsleAsync(recete.Id, $"01{ilac.Barkod.Gtin14}1727123110LOT1{GS}21{seri}");
        }
        if (medulaCokmusken)
        {
            _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        }
        await _servis.KarsilaAsync(recete.Id).WaitAsync(Bekleme);
        return recete;
    }

    private Guid HastaId(string ad) => _hastalar.Hastalar.Single(h => h.AdSoyad == ad).Id;

    [Fact]
    public async Task E09_Ayni_Hastanin_Uc_Recetesi_Tek_Odemede_Ve_Tek_Fiste_Toplanir()
    {
        var r1 = await KarsilanmisReceteAsync("1MK2601");
        var r2 = await KarsilanmisReceteAsync("1MK2602");
        var r3 = await KarsilanmisReceteAsync("1MK2603");
        var hastaId = HastaId("Mehmet Kaya");

        var odenecekler = await _servis.HastaninOdenecekReceteleriAsync(hastaId);
        var toplu = await _servis.TekOdemedeToplaAsync(hastaId, odenecekler.Select(r => r.Id).ToList()).WaitAsync(Bekleme);

        Assert.Equal(3, odenecekler.Count);
        Assert.Single(_satislar.Satislar);
        Assert.Equal(4, toplu.Satis.Kalemler.Count);
        Assert.Equal(r1.Id, toplu.Satis.ReceteId);
        Assert.Equal(hastaId, toplu.Satis.HastaId);
        Assert.Equal(440m, toplu.IlacToplami);
        Assert.Equal(r1.ToplamKatilimPayi + r2.ToplamKatilimPayi + r3.ToplamKatilimPayi, toplu.KatilimToplami);
        Assert.Equal(toplu.KatilimToplami, toplu.HastaninOdeyecegi);
        Assert.Equal(toplu.IlacToplami - toplu.KatilimToplami, toplu.KurumToplami);
        Assert.All([r1, r2, r3], r => Assert.Equal(toplu.Satis.Id, r.SatisId));
        Assert.Equal(7, toplu.FisSatirlari.Count);
        Assert.Empty(await _servis.HastaninOdenecekReceteleriAsync(hastaId));

        var odeme = await _satisServisi.OdemeAlAsync(toplu.Satis.Id, OdemeTipi.Nakit, toplu.HastaninOdeyecegi).WaitAsync(Bekleme);

        Assert.True(odeme.SatisTamamlandi);
        Assert.All(_stok.Kutular, k => Assert.Equal(KarekodKutuDurumu.Satildi, k.Durum));
    }

    [Fact]
    public async Task E09_E10_MEDULA_Yokken_Giden_Kutusundaki_Recetelerin_De_Odemesi_Tek_Seferde_Alinir()
    {
        var r1 = await KarsilanmisReceteAsync("1MK2601");
        var r2 = await KarsilanmisReceteAsync("1MK2602", medulaCokmusken: true);

        var toplu = await _servis.TekOdemedeToplaAsync(HastaId("Mehmet Kaya"), [r1.Id, r2.Id]).WaitAsync(Bekleme);

        Assert.Equal(ReceteDurumu.GidenKutusunda, r2.Durum);
        Assert.Equal(3, toplu.Satis.Kalemler.Count);
        Assert.Equal(toplu.KatilimToplami, toplu.HastaninOdeyecegi);
    }

    [Fact]
    public async Task E09_Muaf_Hastada_Tumu_Kuruma_Yazilir_Satis_Hemen_Tamamlanir()
    {
        var recete = await KarsilanmisReceteAsync("5HC2601");

        var toplu = await _servis.TekOdemedeToplaAsync(HastaId("Hasan Çelik"), [recete.Id]).WaitAsync(Bekleme);

        Assert.Equal(0m, toplu.HastaninOdeyecegi);
        Assert.Equal(310m, toplu.KurumToplami);
        Assert.Equal(SatisDurumu.Tamamlandi, toplu.Satis.Durum);
    }

    [Fact]
    public async Task E09_Baska_Hastanin_Recetesi_Ve_Odemesi_Alinmis_Recete_Toplanamaz()
    {
        var mehmet = await KarsilanmisReceteAsync("1MK2602");
        var hasan = await KarsilanmisReceteAsync("5HC2601");

        var baska = await Assert.ThrowsAsync<ReceteHatasi>(() => _servis.TekOdemedeToplaAsync(HastaId("Mehmet Kaya"), [mehmet.Id, hasan.Id]));
        await _servis.TekOdemedeToplaAsync(HastaId("Mehmet Kaya"), [mehmet.Id]);
        var tekrar = await Assert.ThrowsAsync<ReceteHatasi>(() => _servis.TekOdemedeToplaAsync(HastaId("Mehmet Kaya"), [mehmet.Id]));

        Assert.Contains("başka bir hastanın", baska.Message);
        Assert.Contains("zaten alındı", tekrar.Message);
        Assert.Single(_satislar.Satislar);
    }

    [Fact]
    public async Task E09_Kutu_Satisa_Eklenemezse_Satis_Iptal_Edilir_Recete_Odenmemis_Kalir()
    {
        var recete = await KarsilanmisReceteAsync("1MK2602");
        _stok.Kutular.Clear();

        await Assert.ThrowsAsync<SatisHatasi>(() => _servis.TekOdemedeToplaAsync(HastaId("Mehmet Kaya"), [recete.Id]));

        Assert.True(recete.OdenebilirMi);
        Assert.Equal(SatisDurumu.IptalEdildi, Assert.Single(_satislar.Satislar).Durum);
    }

    [Fact]
    public async Task E09_Hastanin_Bugunku_Diger_EReceteleri_Bulunur_Karsilananlar_Dusulur()
    {
        var ilk = (await _servis.EReceteSorgulaAsync("1MK2601")).Recete!;

        Assert.Equal(["1MK2602", "1MK2603"], await _servis.HastaninDigerEReceteleriAsync(ilk.Id));

        await KarsilanmisReceteAsync("1MK2602");

        Assert.Equal(["1MK2603"], await _servis.HastaninDigerEReceteleriAsync(ilk.Id));
    }

    [Fact]
    public async Task E09_Taslak_Recete_Odemeye_Alinmaz()
    {
        var taslak = (await _servis.EReceteSorgulaAsync("1MK2602")).Recete!;

        var hata = await Assert.ThrowsAsync<ReceteHatasi>(() => _servis.TekOdemedeToplaAsync(HastaId("Mehmet Kaya"), [taslak.Id]));

        Assert.Contains("henüz karşılanmadı", hata.Message);
        Assert.Empty(_satislar.Satislar);
    }
}
