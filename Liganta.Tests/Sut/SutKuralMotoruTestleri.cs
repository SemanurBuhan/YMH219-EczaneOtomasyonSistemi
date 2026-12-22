using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Degerlendiriciler;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Sut;

public class SutKuralMotoruTestleri
{
    private static readonly DateOnly ReceteTarihi = new(2026, 12, 22);
    private static readonly Guid HastaId = Guid.NewGuid();
    private readonly SutKuralMotoru _motor = new();

    private static SutKurali Kural(SutKuralTipi tip, string kosul, SutKapsamTipi kapsam = SutKapsamTipi.Atc, string deger = "N03AX", SutKuralSonucu sonuc = SutKuralSonucu.Uyari, string kod = "TEST-01")
    {
        var kural = new SutKurali(kod, null, "Test kuralı", tip, kapsam, deger, kosul, sonuc, new DateOnly(2026, 1, 1), RiskliGrupKurallari.OrnekKaynak);
        kural.OnayiSistemdenVer(DateTime.UtcNow);
        return kural;
    }

    private static Recete Recete(string? brans = "Nöroloji", ReceteTuru tur = ReceteTuru.Normal) =>
        new("1MK2601", HastaId, "Dr. Ayşe Yılmaz", brans, ReceteTarihi, tur, KatilimStatusu.Calisan, DateTime.UtcNow, Guid.NewGuid());

    private static Rapor Rapor(int basGun = -30, int bitisGun = 150, string tani = "G40") =>
        new(HastaId, "RP-1", tani, null, ReceteTarihi.AddDays(basGun), ReceteTarihi.AddDays(bitisGun));

    private static GecmisIlac Gecmis(int gunOnce, string ad = "Gabapentin 300 mg 50 kapsül", string atc = "N03AX12", int kutu = 1, int sure = 30) =>
        new(ReceteTarihi.AddDays(-gunOnce), ad, "Gabapentin", atc, kutu, sure, ReceteTuru.Normal);

    private KuralBulgusu TekBulgu(SutKurali kural, Recete recete, IEnumerable<Rapor>? raporlar = null, IEnumerable<GecmisIlac>? gecmis = null, Dictionary<string, decimal>? lab = null)
    {
        var sonuc = _motor.KontrolEt(new SutKontrolBaglami(recete, raporlar, gecmis, lab), [kural]);
        return Assert.Single(Assert.Single(sonuc.Kalemler).Bulgular);
    }

    [Theory]
    [InlineData("3x1", KontrolDurumu.Uyari)]
    [InlineData("2x1", KontrolDurumu.Uygun)]
    public void E01_Doz_Gunluk_Mg_Sinira_Gore_Degerlendirilir(string doz, KontrolDurumu beklenen)
    {
        var recete = Recete();
        recete.KalemEkle("Gabapentin 1500 mg 50 tablet", "Gabapentin", "N03AX12", doz, 1, 30);

        var bulgu = TekBulgu(Kural(SutKuralTipi.Doz, """{"gunlukEnFazlaMg":3600}"""), recete);

        Assert.Equal(beklenen, bulgu.Durum);
        Assert.Contains("mg", bulgu.Gerekce);
    }

    [Fact]
    public void Doz_Okunamayan_Kullanimda_Kontrol_Edilemedi_Doner()
    {
        var recete = Recete();
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "gerektikçe", 1, 30);

        var bulgu = TekBulgu(Kural(SutKuralTipi.Doz, """{"gunlukEnFazlaMg":3600}"""), recete);

        Assert.Equal(KontrolDurumu.KontrolEdilemedi, bulgu.Durum);
    }

    [Theory]
    [InlineData(-30, 150, KontrolDurumu.Uygun)]
    [InlineData(-30, 400, KontrolDurumu.Risk)]
    [InlineData(-200, -1, KontrolDurumu.Risk)]
    public void E01_Rapor_Gecerlilik_Suresi_Ve_Tarihi_Denetlenir(int bas, int bitis, KontrolDurumu beklenen)
    {
        var recete = Recete();
        var rapor = Rapor(bas, bitis);
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30, rapor.Id);

        var bulgu = TekBulgu(Kural(SutKuralTipi.RaporGecerlilikSuresi, """{"enFazlaAy":6}""", sonuc: SutKuralSonucu.Risk), recete, [rapor]);

        Assert.Equal(beklenen, bulgu.Durum);
    }

    [Fact]
    public void Rapor_Gerektiren_Ilac_Raporsuzsa_Kuralin_Sonucu_Doner()
    {
        var recete = Recete();
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30);

        var bulgu = TekBulgu(Kural(SutKuralTipi.RaporGecerlilikSuresi, """{"enFazlaAy":6}""", sonuc: SutKuralSonucu.Risk), recete);

        Assert.Equal(KontrolDurumu.Risk, bulgu.Durum);
        Assert.Contains("rapor yok", bulgu.Gerekce);
    }

    [Theory]
    [InlineData("G40", KontrolDurumu.Uygun)]
    [InlineData("M54", KontrolDurumu.Uyari)]
    public void E01_Tani_Endikasyon_Listesiyle_Eslesir(string tani, KontrolDurumu beklenen)
    {
        var recete = Recete();
        var rapor = Rapor(tani: tani);
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30, rapor.Id);

        var bulgu = TekBulgu(Kural(SutKuralTipi.TaniEndikasyonEslesmesi, """{"endikasyonGerekli":true,"taniKodlari":["G40","G62"]}"""), recete, [rapor]);

        Assert.Equal(beklenen, bulgu.Durum);
    }

    [Theory]
    [InlineData(10, 30, KontrolDurumu.Uyari)]
    [InlineData(40, 30, KontrolDurumu.Uygun)]
    public void E01_Ilac_Gecmisi_Bitmemis_Tedaviyi_Yakalar(int gunOnce, int sure, KontrolDurumu beklenen)
    {
        var recete = Recete();
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30);

        var bulgu = TekBulgu(Kural(SutKuralTipi.IlacGecmisiOnKosulu, """{"gecmisGun":60}"""), recete, gecmis: [Gecmis(gunOnce, sure: sure)]);

        Assert.Equal(beklenen, bulgu.Durum);
    }

    [Fact]
    public void Ilac_Gecmisi_On_Kosul_Ilaci_Yoksa_Ihlal_Olur()
    {
        var recete = Recete();
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30);
        var kural = Kural(SutKuralTipi.IlacGecmisiOnKosulu, """{"gecmisGun":90,"oncekiAtc":["N02BE"]}""");

        Assert.Equal(KontrolDurumu.Uyari, TekBulgu(kural, recete).Durum);
        Assert.Equal(KontrolDurumu.Uygun, TekBulgu(kural, recete, gecmis: [Gecmis(20, "Parasetamol 500 mg 20 tablet", "N02BE01")]).Durum);
    }

    [Theory]
    [InlineData(150, KontrolDurumu.Uygun)]
    [InlineData(110, KontrolDurumu.Uyari)]
    public void E01_Laboratuvar_Esigi_Degere_Gore_Degerlendirilir(int ldl, KontrolDurumu beklenen)
    {
        var recete = Recete();
        recete.KalemEkle("Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05", "1x1", 1, 30);
        var kural = Kural(SutKuralTipi.LaboratuvarEsigi, """{"test":"LDL","birim":"mg/dL","enAz":130}""", deger: "C10AA");

        var bulgu = TekBulgu(kural, recete, lab: new() { ["ldl"] = ldl });

        Assert.Equal(beklenen, bulgu.Durum);
    }

    [Fact]
    public void Laboratuvar_Degeri_Yoksa_Uyari_Gerekceyle_Doner()
    {
        var recete = Recete();
        recete.KalemEkle("Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05", "1x1", 1, 30);

        var bulgu = TekBulgu(Kural(SutKuralTipi.LaboratuvarEsigi, """{"test":"LDL","enAz":130}""", deger: "C10AA"), recete);

        Assert.Equal(KontrolDurumu.Uyari, bulgu.Durum);
        Assert.Contains("LDL değeri", bulgu.Gerekce);
    }

    [Fact]
    public void E01_Raporsuz_Kombinasyon_Yalnizca_Birlikte_Yazilinca_Ihlaldir()
    {
        var kural = Kural(SutKuralTipi.RaporsuzKombinasyonYasagi, """{"raporGerekli":true,"birlikteAtc":["R03BB"]}""", deger: "R03AK", sonuc: SutKuralSonucu.Risk);
        var tek = Recete();
        tek.KalemEkle("Salmeterol flutikazon inhaler", "Salmeterol, flutikazon", "R03AK06", "2x1", 1, 30);
        var birlikte = Recete();
        birlikte.KalemEkle("Salmeterol flutikazon inhaler", "Salmeterol, flutikazon", "R03AK06", "2x1", 1, 30);
        birlikte.KalemEkle("Tiotropyum inhaler", "Tiotropyum", "R03BB04", "1x1", 1, 30);

        Assert.Equal(KontrolDurumu.Uygun, TekBulgu(kural, tek).Durum);
        var sonuc = _motor.KontrolEt(new SutKontrolBaglami(birlikte), [kural]);
        Assert.Equal(KontrolDurumu.Risk, sonuc.Kalemler[0].Durum);
    }

    [Theory]
    [InlineData(2, 0, KontrolDurumu.Uygun)]
    [InlineData(2, 5, KontrolDurumu.Uyari)]
    public void E01_Miktar_Siniri_Gecmisle_Toplanir(int kutu, int gecmisKutu, KontrolDurumu beklenen)
    {
        var recete = Recete();
        recete.KalemEkle("Kan şekeri stribi 50'li", "Glukoz test stribi", null, "3x1", kutu, 30);
        var kural = Kural(SutKuralTipi.MiktarSiniri, """{"enFazlaAdet":300,"gunAraligi":90}""", SutKapsamTipi.UrunGrubu, "kan-sekeri-stribi");
        var gecmis = gecmisKutu == 0 ? [] : new[] { new GecmisIlac(ReceteTarihi.AddDays(-20), "Kan şekeri stribi 50'li", "Glukoz test stribi", null, gecmisKutu, 30, ReceteTuru.Normal) };

        Assert.Equal(beklenen, TekBulgu(kural, recete, gecmis: gecmis).Durum);
    }

    [Fact]
    public void E01_Belge_Sarti_Rapor_Yoksa_Ihlal_Varsa_Uygundur()
    {
        var kural = Kural(SutKuralTipi.BelgeSarti, """{"belge":"uzman hekim raporu"}""", sonuc: SutKuralSonucu.Risk);
        var raporsuz = Recete();
        raporsuz.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30);
        var raporlu = Recete();
        var rapor = Rapor();
        raporlu.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30, rapor.Id);

        Assert.Equal(KontrolDurumu.Risk, TekBulgu(kural, raporsuz).Durum);
        Assert.Equal(KontrolDurumu.Uygun, TekBulgu(kural, raporlu, [rapor]).Durum);
    }

    [Theory]
    [InlineData("Üroloji", KontrolDurumu.Uygun)]
    [InlineData("Aile hekimliği", KontrolDurumu.Uyari)]
    [InlineData(null, KontrolDurumu.Uyari)]
    public void E01_Uzman_Hekim_Bransi_Turkce_Harf_Farkina_Bakmadan_Eslesir(string? brans, KontrolDurumu beklenen)
    {
        var recete = Recete(brans);
        recete.KalemEkle("Finasterid 5 mg 30 tablet", "Finasterid", "G04CB01", "1x1", 1, 30);

        var bulgu = TekBulgu(Kural(SutKuralTipi.UzmanHekimBransi, """{"branslar":["üroloji"]}""", deger: "G04CB"), recete);

        Assert.Equal(beklenen, bulgu.Durum);
    }

    [Theory]
    [InlineData(10, KontrolDurumu.Uyari)]
    [InlineData(30, KontrolDurumu.Uygun)]
    public void E01_Sure_Ve_Ara_Son_Verilisten_Gecen_Gune_Bakar(int gunOnce, KontrolDurumu beklenen)
    {
        var recete = Recete();
        recete.KalemEkle("Montelukast 10 mg 28 film tablet", "Montelukast", "R03DC03", "1x1", 1, 28);
        var kural = Kural(SutKuralTipi.SureVeAra, """{"enAzGunAraligi":25}""", deger: "R03DC");

        var bulgu = TekBulgu(kural, recete, gecmis: [Gecmis(gunOnce, "Montelukast 10 mg 28 film tablet", "R03DC03")]);

        Assert.Equal(beklenen, bulgu.Durum);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"gunlukEnFazlaMg":"çok"}""")]
    [InlineData("""{"gunlukEnFazlaMg":-5}""")]
    public void Eksik_Ya_Da_Bozuk_Kosul_Motoru_Cokertmez_Kontrol_Edilemedi_Doner(string kosul)
    {
        var recete = Recete();
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30);

        var bulgu = TekBulgu(Kural(SutKuralTipi.Doz, kosul), recete);

        Assert.Equal(KontrolDurumu.KontrolEdilemedi, bulgu.Durum);
        Assert.Contains("elle kontrol", bulgu.Gerekce);
    }

    [Fact]
    public void Degerlendiricisi_Olmayan_Tip_Kontrol_Edilemedi_Doner()
    {
        var motor = new SutKuralMotoru([new DozDegerlendirici()]);
        var recete = Recete();
        recete.KalemEkle("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", "1x1", 1, 30);

        var sonuc = motor.KontrolEt(new SutKontrolBaglami(recete), [Kural(SutKuralTipi.BelgeSarti, """{"belge":"rapor"}""")]);

        Assert.Equal(KontrolDurumu.KontrolEdilemedi, sonuc.Durum);
    }

    [Fact]
    public void Degerlendiricisiz_Motor_Kurulamaz()
    {
        Assert.Throws<SutHatasi>(() => new SutKuralMotoru([]));
    }

    [Fact]
    public void Ayni_Tip_Icin_Iki_Degerlendirici_Verilemez()
    {
        Assert.Throws<SutHatasi>(() => new SutKuralMotoru([new DozDegerlendirici(), new DozDegerlendirici()]));
    }

    [Fact]
    public void Kapsam_Disindaki_Ilaca_Kural_Uygulanmaz_Ve_Kalem_Uygun_Kalir()
    {
        var recete = Recete();
        recete.KalemEkle("Pantoprazol 40 mg 28 enterik tablet", "Pantoprazol", "A02BC02", "1x1", 1, 28);

        var sonuc = _motor.KontrolEt(new SutKontrolBaglami(recete), [Kural(SutKuralTipi.Doz, """{"gunlukEnFazlaMg":10}""")]);

        Assert.Empty(sonuc.Kalemler[0].Bulgular);
        Assert.Equal(KontrolDurumu.Uygun, sonuc.Durum);
    }

    [Fact]
    public void E01_Ornek_Kurallarla_Her_Ilac_Icin_Durum_Gerekce_Ve_Kaynak_Doner()
    {
        var recete = Recete("Aile hekimliği");
        recete.KalemEkle("Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05", "1x1", 1, 30);
        recete.KalemEkle("Finasterid 5 mg 30 tablet", "Finasterid", "G04CB01", "1x1", 1, 30);
        recete.KalemEkle("Pantoprazol 40 mg 28 enterik tablet", "Pantoprazol", "A02BC02", "1x1", 1, 28);
        var kurallar = RiskliGrupKurallari.Olustur(new DateOnly(2026, 1, 1), DateTime.UtcNow);

        var sonuc = _motor.KontrolEt(new SutKontrolBaglami(recete), kurallar);

        Assert.Equal(3, sonuc.Kalemler.Count);
        Assert.Equal(KontrolDurumu.Uyari, sonuc.Kalemler[0].Durum);
        Assert.Equal(KontrolDurumu.Uyari, sonuc.Kalemler[1].Durum);
        Assert.Equal(KontrolDurumu.Uygun, sonuc.Kalemler[2].Durum);
        Assert.All(sonuc.Kalemler.SelectMany(k => k.Bulgular), b =>
        {
            Assert.True(b.OrnekKural);
            Assert.False(string.IsNullOrWhiteSpace(b.Gerekce));
            Assert.StartsWith("Örnek kural", b.Kaynak);
        });
    }
}
