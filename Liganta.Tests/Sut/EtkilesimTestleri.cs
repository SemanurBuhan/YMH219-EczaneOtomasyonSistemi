using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Etkilesimler;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Sut;

public class EtkilesimTestleri
{
    private static readonly DateOnly ReceteTarihi = new(2026, 12, 22);
    private static readonly Guid HastaId = Guid.NewGuid();
    private readonly SutKuralMotoru _motor = new();

    private static Recete Recete() =>
        new("1MK2601", HastaId, "Dr. Ayşe Yılmaz", "Kardiyoloji", ReceteTarihi, ReceteTuru.Normal, KatilimStatusu.Calisan, DateTime.UtcNow, Guid.NewGuid());

    private static GecmisIlac Gecmis(int gunOnce, string ad, string etken, string atc) =>
        new(ReceteTarihi.AddDays(-gunOnce), ad, etken, atc, 1, 28, ReceteTuru.Normal);

    private ReceteKontrolSonucu Kontrol(Recete recete, params GecmisIlac[] gecmis) =>
        _motor.KontrolEt(new SutKontrolBaglami(recete, gecmis: gecmis), []);

    [Fact]
    public void E05_Ayni_Recetedeki_Iki_Ilacin_Etkilesimi_Iki_Kalemde_De_Gorunur()
    {
        var recete = Recete();
        recete.KalemEkle("Klopidogrel 75 mg 28 film tablet", "Klopidogrel", "B01AC04", "1x1", 1, 28);
        recete.KalemEkle("Omeprazol 20 mg 28 kapsül", "Omeprazol", "A02BC01", "1x1", 1, 28);

        var sonuc = Kontrol(recete);

        Assert.All(sonuc.Kalemler, k =>
        {
            var bulgu = Assert.Single(k.Etkilesimler);
            Assert.Equal("KLOPIDOGREL-PPI", bulgu.Kod);
            Assert.Equal(KontrolDurumu.Uyari, k.Durum);
        });
        Assert.Contains("Omeprazol", sonuc.Kalemler[0].Etkilesimler[0].Gerekce);
    }

    [Fact]
    public void E05_Elle_Girilen_Iki_NSAII_Risk_Olarak_Yakalanir()
    {
        var recete = Recete();
        recete.KalemEkle("Dikloron 75 mg 20 tablet", "Diklofenak", "M01AB05", "2x1", 1, 10);
        recete.KalemEkle("Brufen 400 mg 20 film tablet", "İbuprofen", "M01AE01", "2x1", 1, 10);

        var sonuc = Kontrol(recete);

        Assert.All(sonuc.Kalemler, k =>
        {
            var bulgu = Assert.Single(k.Etkilesimler);
            Assert.Equal("NSAII-NSAII", bulgu.Kod);
            Assert.Equal(KontrolDurumu.Risk, bulgu.Durum);
        });
    }

    [Fact]
    public void E05_Tek_NSAII_Etkilesim_Vermez()
    {
        var recete = Recete();
        recete.KalemEkle("Brufen 400 mg 20 film tablet", "İbuprofen", "M01AE01", "2x1", 1, 10);
        recete.KalemEkle("Parol 500 mg 20 tablet", "Parasetamol", "N02BE01", "3x1", 1, 6);

        Assert.All(Kontrol(recete).Kalemler, k => Assert.Empty(k.Etkilesimler));
    }

    [Fact]
    public void E05_Son_90_Gunde_Verilen_Ilacla_Etkilesim_Tarihiyle_Yakalanir()
    {
        var recete = Recete();
        recete.KalemEkle("Klaritromisin 500 mg 14 film tablet", "Klaritromisin", "J01FA09", "2x1", 1, 7);

        var sonuc = Kontrol(recete, Gecmis(40, "Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05"));

        var bulgu = Assert.Single(sonuc.Kalemler[0].Etkilesimler);
        Assert.Equal(KontrolDurumu.Risk, bulgu.Durum);
        Assert.Equal(EtkilesimTuru.IlacIlac, bulgu.Tur);
        Assert.Contains(ReceteTarihi.AddDays(-40).ToString("dd.MM.yyyy"), bulgu.Gerekce);
        Assert.True(bulgu.OrnekKural);
    }

    [Fact]
    public void E05_90_Gunden_Eski_Ilac_Karsilastirmaya_Girmez()
    {
        var recete = Recete();
        recete.KalemEkle("Klaritromisin 500 mg 14 film tablet", "Klaritromisin", "J01FA09", "2x1", 1, 7);

        var sonuc = Kontrol(recete, Gecmis(91, "Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05"));

        Assert.Empty(sonuc.Kalemler[0].Etkilesimler);
        Assert.Equal(KontrolDurumu.Uygun, sonuc.Durum);
    }

    [Fact]
    public void E05_Besin_Etkilesimi_Uyari_Olarak_Doner()
    {
        var recete = Recete();
        recete.KalemEkle("Levotiroksin sodyum 100 mcg 50 tablet", "Levotiroksin sodyum", "H03AA01", "1x1", 1, 50);

        var bulgu = Assert.Single(Kontrol(recete).Kalemler[0].Etkilesimler);

        Assert.Equal(EtkilesimTuru.IlacBesin, bulgu.Tur);
        Assert.Equal(KontrolDurumu.Uyari, bulgu.Durum);
        Assert.Equal("Kahve ve süt ürünleri", bulgu.KarsiTaraf);
        Assert.Contains("aç karnına", bulgu.Gerekce);
    }

    [Fact]
    public void Ayni_Ilacin_Gecmisteki_Kopyasi_Kendisiyle_Etkilesim_Sayilmaz_Ve_Tekrarlanmaz()
    {
        var recete = Recete();
        recete.KalemEkle("Varfarin 5 mg 25 tablet", "Varfarin", "B01AA03", "1x1", 1, 25);
        recete.KalemEkle("Naproksen 550 mg 20 tablet", "Naproksen", "M01AE02", "2x1", 1, 10);

        var sonuc = Kontrol(recete,
            Gecmis(10, "Varfarin 5 mg 25 tablet", "Varfarin", "B01AA03"),
            Gecmis(20, "Naproksen 550 mg 20 tablet", "Naproksen", "M01AE02"),
            Gecmis(50, "Naproksen 550 mg 20 tablet", "Naproksen", "M01AE02"));

        var varfarin = sonuc.KalemSonucu(recete.Kalemler[0].Id)!;
        Assert.Single(varfarin.Etkilesimler, e => e.Kod == "VARFARIN-NSAII");
        Assert.Single(varfarin.Etkilesimler, e => e.Tur == EtkilesimTuru.IlacBesin);
        Assert.Equal(KontrolDurumu.Risk, varfarin.Durum);
        Assert.Equal(KontrolDurumu.Risk, sonuc.Durum);
    }

    [Fact]
    public void Atc_Kodu_Olmayan_Ilac_Hata_Vermeden_Etkilesimsiz_Kalir()
    {
        var recete = Recete();
        recete.KalemEkle("Elle girilen şurup", "Bilinmiyor", null, "3x1", 1, 7);

        var sonuc = Kontrol(recete, Gecmis(5, "Varfarin 5 mg 25 tablet", "Varfarin", "B01AA03"));

        Assert.Empty(sonuc.Kalemler[0].Etkilesimler);
    }

    [Fact]
    public void Etkilesim_Kurali_Eksik_Ya_Da_Gecersiz_Tanimlanamaz()
    {
        Assert.Throws<SutHatasi>(() => new EtkilesimKurali("X", [], ["A"], KontrolDurumu.Risk, "açıklama"));
        Assert.Throws<SutHatasi>(() => new EtkilesimKurali("X", ["A"], ["B"], KontrolDurumu.Uygun, "açıklama"));
        Assert.Throws<SutHatasi>(() => new BesinEtkilesimi("X", ["A"], " ", KontrolDurumu.Uyari, "açıklama"));
    }

    [Fact]
    public void Ornek_Etkilesim_Listesinde_Kodlar_Benzersizdir()
    {
        Assert.Equal(OrnekEtkilesimler.IlacIlac.Count, OrnekEtkilesimler.IlacIlac.Select(e => e.Kod).Distinct().Count());
        Assert.Equal(OrnekEtkilesimler.IlacBesin.Count, OrnekEtkilesimler.IlacBesin.Select(e => e.Kod).Distinct().Count());
        Assert.StartsWith("Örnek kural", OrnekEtkilesimler.Kaynak);
    }
}
