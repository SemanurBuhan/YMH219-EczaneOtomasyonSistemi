using Liganta.Core.Karekod;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Stok;

public class StokServisiTestleri
{
    private const string GS = "\u001D";
    private const string Barkod13 = "8699504010015";
    private const string Gtin14 = "08699504010015";
    private static readonly DateTime Simdi = new(2026, 12, 16, 10, 0, 0);
    private static readonly DateOnly Bugun = new(2026, 12, 16);

    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();
    private readonly StokServisi _servis;

    public StokServisiTestleri()
    {
        _servis = new StokServisi(_urunler, _stok, new KarekodCozucu(), new SabitSaat(Simdi));
    }

    private static string Karekod(string gtin = Gtin14, string skt = "271231", string parti = "LOT1", string seri = "SN1")
        => $"01{gtin}17{skt}10{parti}{GS}21{seri}";

    private static string BarkodUret(string onEk12)
        => onEk12 + Barkod.KontrolHanesiHesapla(onEk12);

    private IlacDisiUrun UrunEkle(string ad = "Test Ürünü", string barkod = Barkod13, int kritik = 0)
    {
        var urun = new IlacDisiUrun(ad, new Barkod(barkod), 100m, 20, kritik, UrunKategorisi.Diger);
        _urunler.Urunler.Add(urun);
        return urun;
    }

    private StokPartisi PartiEkle(Urun urun, string partiNo, DateOnly skt, int miktar)
    {
        var parti = new StokPartisi(urun.Id, partiNo, skt, miktar, 50m, new DateTime(2026, 1, 1));
        _stok.Partiler.Add(parti);
        return parti;
    }

    [Fact]
    public async Task F01_Giris_Yeni_Parti_Acar_Ve_Kutu_Ile_Giris_Hareketi_Kaydeder()
    {
        var urun = UrunEkle();

        var sonuc = await _servis.KarekodlaGirisYapAsync(Karekod(), 40m);

        Assert.True(sonuc.YeniPartiOlusturuldu);
        Assert.Equal(1, sonuc.PartidekiMiktar);
        Assert.Equal(urun.Id, sonuc.UrunId);
        Assert.Equal("LOT1", sonuc.PartiNo);
        var parti = Assert.Single(_stok.Partiler);
        Assert.Equal(1, parti.Miktar);
        Assert.Equal(40m, parti.AlisFiyati);
        var kutu = Assert.Single(_stok.Kutular);
        Assert.Equal("SN1", kutu.SeriNo);
        Assert.Equal(parti.Id, kutu.StokPartisiId);
        Assert.True(kutu.StoktaMi);
        var hareket = Assert.Single(_stok.Hareketler);
        Assert.Equal(StokHareketTuru.MalKabul, hareket.Tur);
        Assert.Equal(1, hareket.Miktar);
        Assert.Equal(1, _stok.KaydetSayisi);
    }

    [Fact]
    public async Task F01_Ayni_Parti_Ikinci_Kutu_Miktari_Artirir_Yeni_Parti_Acmaz()
    {
        UrunEkle();
        await _servis.KarekodlaGirisYapAsync(Karekod(seri: "SN1"), 40m);

        var sonuc = await _servis.KarekodlaGirisYapAsync(Karekod(seri: "SN2"), 40m);

        Assert.False(sonuc.YeniPartiOlusturuldu);
        Assert.Equal(2, sonuc.PartidekiMiktar);
        Assert.Single(_stok.Partiler);
        Assert.Equal(2, _stok.Kutular.Count);
        Assert.Equal(2, _stok.Hareketler.Count);
    }

    [Fact]
    public async Task F01_Farkli_Parti_Numarasi_Ayri_Parti_Acar()
    {
        UrunEkle();
        await _servis.KarekodlaGirisYapAsync(Karekod(parti: "LOT1", seri: "SN1"), 40m);

        var sonuc = await _servis.KarekodlaGirisYapAsync(Karekod(parti: "LOT2", seri: "SN2"), 40m);

        Assert.True(sonuc.YeniPartiOlusturuldu);
        Assert.Equal(2, _stok.Partiler.Count);
    }

    [Fact]
    public async Task F01_Karekoddaki_14_Haneli_Gtin_13_Haneli_Urun_Barkoduyla_Eslesir()
    {
        var urun = UrunEkle(barkod: Barkod13);

        var sonuc = await _servis.KarekodlaGirisYapAsync(Karekod(gtin: Gtin14), 40m);

        Assert.Equal(urun.Id, sonuc.UrunId);
    }

    [Fact]
    public async Task F01_Urun_14_Haneli_Kayitliysa_Da_Eslesir()
    {
        var urun = UrunEkle(barkod: Gtin14);

        var sonuc = await _servis.KarekodlaGirisYapAsync(Karekod(gtin: Gtin14), 40m);

        Assert.Equal(urun.Id, sonuc.UrunId);
    }

    [Fact]
    public async Task F01_Ayni_Karekod_Ikinci_Kez_KarekodTekrarHatasi_Verir()
    {
        UrunEkle();
        await _servis.KarekodlaGirisYapAsync(Karekod(), 40m);

        await Assert.ThrowsAsync<KarekodTekrarHatasi>(() => _servis.KarekodlaGirisYapAsync(Karekod(), 40m));

        Assert.Single(_stok.Kutular);
        Assert.Equal(1, Assert.Single(_stok.Partiler).Miktar);
    }

    [Fact]
    public async Task F01_Satilmis_Kutu_Tekrar_Okutulunca_InvalidOperationException_Verir()
    {
        var urun = UrunEkle();
        var parti = PartiEkle(urun, "LOT1", new DateOnly(2027, 12, 31), 5);
        var kutu = new KarekodKutu(new Barkod(Gtin14), "SN1", "LOT1", new DateOnly(2027, 12, 31), parti.Id);
        kutu.SatisaCik(DateTime.UtcNow);
        _stok.Kutular.Add(kutu);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _servis.KarekodlaGirisYapAsync(Karekod(), 40m));

        Assert.Equal(5, parti.Miktar);
    }

    [Fact]
    public async Task F01_Miadi_Gecmis_Karekod_MiadiGecmisUrunHatasi_Verir()
    {
        UrunEkle();

        await Assert.ThrowsAsync<MiadiGecmisUrunHatasi>(() => _servis.KarekodlaGirisYapAsync(Karekod(skt: "261215"), 40m));

        Assert.Empty(_stok.Partiler);
        Assert.Empty(_stok.Kutular);
        Assert.Equal(0, _stok.KaydetSayisi);
    }

    [Fact]
    public async Task F01_Miadi_Bugun_Dolan_Karekod_Kabul_Edilir()
    {
        UrunEkle();

        var sonuc = await _servis.KarekodlaGirisYapAsync(Karekod(skt: "261216"), 40m);

        Assert.Equal(Bugun, sonuc.SonKullanmaTarihi);
    }

    [Fact]
    public async Task F01_Kayitsiz_Urun_UrunBulunamadiHatasi_Verir()
    {
        await Assert.ThrowsAsync<UrunBulunamadiHatasi>(() => _servis.KarekodlaGirisYapAsync(Karekod(), 40m));

        Assert.Empty(_stok.Partiler);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("0108699504010015")]
    public async Task F01_Bozuk_Karekod_GecersizKarekodHatasi_Verir(string veri)
    {
        UrunEkle();

        await Assert.ThrowsAsync<GecersizKarekodHatasi>(() => _servis.KarekodlaGirisYapAsync(veri, 40m));
    }

    [Fact]
    public async Task F01_Negatif_Alis_Fiyati_ArgumentOutOfRangeException_Verir()
    {
        UrunEkle();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _servis.KarekodlaGirisYapAsync(Karekod(), -1m));

        Assert.Empty(_stok.Partiler);
    }

    [Fact]
    public async Task F01_Sifir_Alis_Fiyati_Kabul_Edilir()
    {
        UrunEkle();

        await _servis.KarekodlaGirisYapAsync(Karekod(), 0m);

        Assert.Equal(0m, Assert.Single(_stok.Partiler).AlisFiyati);
    }

    [Fact]
    public async Task F03_FefoIleIlkBitenPartidenDusulur()
    {
        var urun = UrunEkle();
        var gec = PartiEkle(urun, "GEC", new DateOnly(2028, 6, 1), 10);
        var erken = PartiEkle(urun, "ERKEN", new DateOnly(2027, 6, 1), 10);

        var dusumler = await _servis.StokDusAsync(urun.Id, 3);

        Assert.Equal(7, erken.Miktar);
        Assert.Equal(10, gec.Miktar);
        var dusum = Assert.Single(dusumler);
        Assert.Equal(erken.Id, dusum.StokPartisiId);
        Assert.Equal(3, dusum.Adet);
    }

    [Fact]
    public async Task F03_Dusum_Birden_Cok_Partiye_Yayilir()
    {
        var urun = UrunEkle();
        var birinci = PartiEkle(urun, "A", new DateOnly(2027, 1, 1), 4);
        var ikinci = PartiEkle(urun, "B", new DateOnly(2027, 2, 1), 4);
        var ucuncu = PartiEkle(urun, "C", new DateOnly(2027, 3, 1), 4);

        var dusumler = await _servis.StokDusAsync(urun.Id, 6);

        Assert.Equal(0, birinci.Miktar);
        Assert.Equal(2, ikinci.Miktar);
        Assert.Equal(4, ucuncu.Miktar);
        Assert.Equal(2, dusumler.Count);
        Assert.Equal(6, dusumler.Sum(d => d.Adet));
    }

    [Fact]
    public async Task F03_Ayni_SKT_De_Once_Giren_Parti_Once_Dusulur()
    {
        var urun = UrunEkle();
        var sonra = new StokPartisi(urun.Id, "SONRA", new DateOnly(2027, 1, 1), 5, 50m, new DateTime(2026, 6, 1));
        var once = new StokPartisi(urun.Id, "ONCE", new DateOnly(2027, 1, 1), 5, 50m, new DateTime(2026, 3, 1));
        _stok.Partiler.Add(sonra);
        _stok.Partiler.Add(once);

        await _servis.StokDusAsync(urun.Id, 2);

        Assert.Equal(3, once.Miktar);
        Assert.Equal(5, sonra.Miktar);
    }

    [Fact]
    public async Task F03_Miadi_Gecmis_Parti_Atlanir()
    {
        var urun = UrunEkle();
        var gecmis = PartiEkle(urun, "ESKI", new DateOnly(2026, 12, 1), 10);
        var gecerli = PartiEkle(urun, "YENI", new DateOnly(2027, 12, 1), 10);

        await _servis.StokDusAsync(urun.Id, 4);

        Assert.Equal(10, gecmis.Miktar);
        Assert.Equal(6, gecerli.Miktar);
    }

    [Fact]
    public async Task F03_Miadi_Bugun_Dolan_Parti_Dusulebilir()
    {
        var urun = UrunEkle();
        var parti = PartiEkle(urun, "BUGUN", Bugun, 3);

        await _servis.StokDusAsync(urun.Id, 3);

        Assert.Equal(0, parti.Miktar);
    }

    [Fact]
    public async Task F03_Yetersiz_Stokta_YetersizStokHatasi_Verir_Hicbir_Parti_Degismez()
    {
        var urun = UrunEkle();
        var birinci = PartiEkle(urun, "A", new DateOnly(2027, 1, 1), 3);
        var ikinci = PartiEkle(urun, "B", new DateOnly(2027, 2, 1), 2);

        var hata = await Assert.ThrowsAsync<YetersizStokHatasi>(() => _servis.StokDusAsync(urun.Id, 6));

        Assert.Equal(6, hata.IstenenAdet);
        Assert.Equal(5, hata.MevcutAdet);
        Assert.Equal(3, birinci.Miktar);
        Assert.Equal(2, ikinci.Miktar);
        Assert.Empty(_stok.Hareketler);
        Assert.Equal(0, _stok.KaydetSayisi);
    }

    [Fact]
    public async Task F03_Stok_Sifirken_YetersizStokHatasi_Verir()
    {
        var urun = UrunEkle();

        var hata = await Assert.ThrowsAsync<YetersizStokHatasi>(() => _servis.StokDusAsync(urun.Id, 1));

        Assert.Equal(0, hata.MevcutAdet);
    }

    [Fact]
    public async Task F03_Sadece_Miadi_Gecmis_Stok_Varsa_YetersizStokHatasi_Verir()
    {
        var urun = UrunEkle();
        PartiEkle(urun, "ESKI", new DateOnly(2026, 1, 1), 10);

        var hata = await Assert.ThrowsAsync<YetersizStokHatasi>(() => _servis.StokDusAsync(urun.Id, 1));

        Assert.Equal(0, hata.MevcutAdet);
    }

    [Fact]
    public async Task F03_Her_Parti_Icin_Arti_Miktarli_Cikis_Yonlu_Satis_Hareketi_Yazilir()
    {
        var urun = UrunEkle();
        var birinci = PartiEkle(urun, "A", new DateOnly(2027, 1, 1), 4);
        var ikinci = PartiEkle(urun, "B", new DateOnly(2027, 2, 1), 4);

        await _servis.StokDusAsync(urun.Id, 6, "Satış no 1");

        Assert.Equal(2, _stok.Hareketler.Count);
        Assert.All(_stok.Hareketler, h => Assert.Equal(StokHareketTuru.Satis, h.Tur));
        var ilk = _stok.Hareketler.Single(h => h.StokPartisiId == birinci.Id);
        var son = _stok.Hareketler.Single(h => h.StokPartisiId == ikinci.Id);
        Assert.Equal(4, ilk.Miktar);
        Assert.Equal(-4, ilk.IsaretliMiktar);
        Assert.Equal(2, son.Miktar);
        Assert.Equal(-2, son.IsaretliMiktar);
        Assert.All(_stok.Hareketler, h => Assert.Equal(HareketYonu.Cikis, h.Yon));
        Assert.All(_stok.Hareketler, h => Assert.Equal("Satış no 1", h.Aciklama));
        Assert.Equal(1, _stok.KaydetSayisi);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task F03_Adet_Sifir_Ya_Da_Negatifse_ArgumentOutOfRangeException_Verir(int adet)
    {
        var urun = UrunEkle();
        var parti = PartiEkle(urun, "A", new DateOnly(2027, 1, 1), 4);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _servis.StokDusAsync(urun.Id, adet));

        Assert.Equal(4, parti.Miktar);
    }

    [Fact]
    public async Task F03_Kayitsiz_Urun_Dusumunde_UrunBulunamadiHatasi_Verir()
    {
        await Assert.ThrowsAsync<UrunBulunamadiHatasi>(() => _servis.StokDusAsync(Guid.NewGuid(), 1));
    }

    [Fact]
    public void F03_StokPartisi_Dus_Fazla_Adette_YetersizStokHatasi_Verir()
    {
        var parti = new StokPartisi(Guid.NewGuid(), "A", new DateOnly(2027, 1, 1), 3, 10m, new DateTime(2026, 1, 1));

        Assert.Throws<YetersizStokHatasi>(() => parti.Dus(4));

        Assert.Equal(3, parti.Miktar);
    }

    [Fact]
    public void F03_StokPartisi_Tum_Miktar_Dusulunce_Tukenir()
    {
        var parti = new StokPartisi(Guid.NewGuid(), "A", new DateOnly(2027, 1, 1), 3, 10m, new DateTime(2026, 1, 1));

        parti.Dus(3);

        Assert.True(parti.TukendiMi);
    }

    [Fact]
    public async Task F04_Miadi_Yaklasanlarda_Gun_Siniri_Dahildir()
    {
        var urun = UrunEkle();
        PartiEkle(urun, "SINIRDA", Bugun.AddDays(30), 2);
        PartiEkle(urun, "DISARIDA", Bugun.AddDays(31), 2);

        var liste = await _servis.MiadiYaklasanlarAsync(30);

        var parti = Assert.Single(liste);
        Assert.Equal("SINIRDA", parti.PartiNo);
        Assert.Equal(30, parti.KalanGun);
    }

    [Fact]
    public async Task F04_Miadi_Gecmis_Partiler_Negatif_Kalan_Gunle_Listelenir()
    {
        var urun = UrunEkle();
        PartiEkle(urun, "GECMIS", Bugun.AddDays(-5), 2);

        var liste = await _servis.MiadiYaklasanlarAsync(30);

        Assert.Equal(-5, Assert.Single(liste).KalanGun);
    }

    [Fact]
    public async Task F04_Tukenmis_Parti_Listelenmez()
    {
        var urun = UrunEkle();
        var parti = PartiEkle(urun, "BOS", Bugun.AddDays(5), 2);
        parti.Dus(2);

        var liste = await _servis.MiadiYaklasanlarAsync(30);

        Assert.Empty(liste);
    }

    [Fact]
    public async Task F04_Miadi_Yaklasanlar_SKT_Sirasiyla_Gelir()
    {
        var urun = UrunEkle();
        PartiEkle(urun, "UC", Bugun.AddDays(20), 1);
        PartiEkle(urun, "BIR", Bugun.AddDays(-3), 1);
        PartiEkle(urun, "IKI", Bugun.AddDays(10), 1);

        var liste = await _servis.MiadiYaklasanlarAsync(60);

        Assert.Equal(["BIR", "IKI", "UC"], liste.Select(m => m.PartiNo).ToArray());
    }

    [Fact]
    public async Task F04_Ayni_SKT_Urun_Adina_Gore_Siralanir()
    {
        var b = UrunEkle("Beta", BarkodUret("869950401002"));
        var a = UrunEkle("Alfa", BarkodUret("869950401003"));
        PartiEkle(b, "B1", Bugun.AddDays(10), 1);
        PartiEkle(a, "A1", Bugun.AddDays(10), 1);

        var liste = await _servis.MiadiYaklasanlarAsync(30);

        Assert.Equal(["Alfa", "Beta"], liste.Select(m => m.UrunAdi).ToArray());
    }

    [Fact]
    public async Task F04_Gun_Sifirken_Sadece_Bugun_Ve_Oncesi_Listelenir()
    {
        var urun = UrunEkle();
        PartiEkle(urun, "BUGUN", Bugun, 1);
        PartiEkle(urun, "YARIN", Bugun.AddDays(1), 1);

        var liste = await _servis.MiadiYaklasanlarAsync(0);

        Assert.Equal("BUGUN", Assert.Single(liste).PartiNo);
    }

    [Fact]
    public async Task F04_Negatif_Gun_ArgumentOutOfRangeException_Verir()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _servis.MiadiYaklasanlarAsync(-1));
    }

    [Fact]
    public async Task F05_Seviye_Altindaki_Urun_Listelenir()
    {
        var urun = UrunEkle(kritik: 10);
        PartiEkle(urun, "A", new DateOnly(2027, 1, 1), 4);

        var liste = await _servis.KritikStoktakilerAsync();

        var kritik = Assert.Single(liste);
        Assert.Equal(urun.Id, kritik.UrunId);
        Assert.Equal(4, kritik.MevcutMiktar);
        Assert.Equal(6, kritik.Eksik);
    }

    [Fact]
    public async Task F05_Seviyeye_Esit_Urun_Listelenmez()
    {
        var urun = UrunEkle(kritik: 5);
        PartiEkle(urun, "A", new DateOnly(2027, 1, 1), 5);

        var liste = await _servis.KritikStoktakilerAsync();

        Assert.Empty(liste);
    }

    [Fact]
    public async Task F05_Seviye_Sifir_Olan_Urun_Listelenmez()
    {
        UrunEkle(kritik: 0);

        var liste = await _servis.KritikStoktakilerAsync();

        Assert.Empty(liste);
    }

    [Fact]
    public async Task F05_Hic_Partisi_Olmayan_Urun_Mevcut_Sifirla_Listelenir()
    {
        UrunEkle(kritik: 8);

        var liste = await _servis.KritikStoktakilerAsync();

        var kritik = Assert.Single(liste);
        Assert.Equal(0, kritik.MevcutMiktar);
        Assert.Equal(8, kritik.Eksik);
    }

    [Fact]
    public async Task F05_Eksik_Miktara_Gore_Sirali_Gelir()
    {
        var a = UrunEkle("A Ürünü", BarkodUret("869950401002"), kritik: 10);
        UrunEkle("D Ürünü", BarkodUret("869950401003"), kritik: 8);
        var e = UrunEkle("E Ürünü", BarkodUret("869950401004"), kritik: 20);
        PartiEkle(a, "A", new DateOnly(2027, 1, 1), 4);
        PartiEkle(e, "E", new DateOnly(2027, 1, 1), 15);

        var liste = await _servis.KritikStoktakilerAsync();

        Assert.Equal(["D Ürünü", "A Ürünü", "E Ürünü"], liste.Select(k => k.UrunAdi).ToArray());
        Assert.Equal([8, 6, 5], liste.Select(k => k.Eksik).ToArray());
    }
}
