using Liganta.Core.Receteler;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Receteler;

public class ReceteTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);

    private static Recete Olustur() =>
        new("3k7r9ta", Guid.NewGuid(), "Dr. Ayşe Tan", "Dahiliye", new DateOnly(2026, 12, 21), ReceteTuru.Normal, KatilimStatusu.Emekli, Simdi, Guid.NewGuid());

    [Fact]
    public void EReceteNo_Buyuk_Harfe_Cevrilir_Ve_Gecersiz_Numara_Reddedilir()
    {
        Assert.Equal("3K7R9TA", Olustur().EReceteNo);
        Assert.Throws<ReceteHatasi>(() => Recete.EReceteNoDogrula("12"));
        Assert.Throws<ReceteHatasi>(() => Recete.EReceteNoDogrula("3K7-R9T"));
    }

    [Fact]
    public void Kutular_Okutulmadan_Recete_Gonderilmez()
    {
        var recete = Olustur();
        var kalem = recete.KalemEkle("Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05", "1x1", 2, 60);
        recete.KutuEsle(kalem.Id, Guid.NewGuid(), Guid.NewGuid(), "Atorvastatin 20 mg", "karekod-1", 100m, Simdi);

        var hata = Assert.Throws<ReceteHatasi>(() => recete.GidenKutusunaAl(Simdi));
        Assert.Contains("1 kutu daha", hata.Message);
    }

    [Fact]
    public void Ayni_Kutu_Iki_Kez_Eslenmez_Ve_Fazla_Kutu_Verilmez()
    {
        var recete = Olustur();
        var kalem = recete.KalemEkle("Metformin 1000 mg", "Metformin hidroklorür", "A10BA02", "2x1", 1, 50);
        var kutuId = Guid.NewGuid();
        recete.KutuEsle(kalem.Id, Guid.NewGuid(), kutuId, "Metformin", "k1", 80m, Simdi);

        Assert.Throws<ReceteHatasi>(() => recete.KutuEsle(kalem.Id, Guid.NewGuid(), kutuId, "Metformin", "k1", 80m, Simdi));
        Assert.Throws<ReceteHatasi>(() => recete.KutuEsle(kalem.Id, Guid.NewGuid(), Guid.NewGuid(), "Metformin", "k2", 80m, Simdi));
    }

    [Fact]
    public void Durum_Gecisleri_Provizyon_Ve_Ret_Ile_Ilerler()
    {
        var recete = Olustur();
        var kalem = recete.KalemEkle("Ramipril 5 mg", "Ramipril", "C09AA05", "1x1", 1, 28);
        recete.KutuEsle(kalem.Id, Guid.NewGuid(), Guid.NewGuid(), "Ramipril", "k", 60m, Simdi);

        recete.GidenKutusunaAl(Simdi);
        Assert.True(recete.OdenebilirMi);
        Assert.Throws<ReceteHatasi>(() => recete.KalemEkle("x", "y", null, "1x1", 1, 1));

        recete.ProvizyonAl("P-123", Simdi.AddMinutes(1));
        recete.ProvizyonAl("P-123", Simdi.AddMinutes(2));
        Assert.Equal(ReceteDurumu.Karsilandi, recete.Durum);
        Assert.Throws<ReceteHatasi>(() => recete.Reddet("geç geldi", Simdi));

        recete.SatisaBagla(Guid.NewGuid(), Simdi);
        Assert.False(recete.OdenebilirMi);
        Assert.Throws<ReceteHatasi>(() => recete.SatisaBagla(Guid.NewGuid(), Simdi));
    }

    [Fact]
    public void Ilac_Uygunlugu_Once_Atc_Sonra_Etken_Madde_Ile_Bakilir()
    {
        var recete = Olustur();
        var atcli = recete.KalemEkle("Atorvastatin 20 mg", "Atorvastatin", "c10aa05", "1x1", 1, 30);
        var atcsiz = recete.KalemEkle("Levotiroksin 100 mcg", "Levotiroksin sodyum", null, "1x1", 1, 50);

        Assert.True(atcli.IlacUyarMi("başka ad", "C10AA05"));
        Assert.False(atcli.IlacUyarMi("Atorvastatin", "C10AA07"));
        Assert.True(atcsiz.IlacUyarMi("LEVOTİROKSİN SODYUM", null));
    }

    [Fact]
    public void Rapor_Tarih_Araliginda_Gecerlidir()
    {
        var rapor = new Rapor(Guid.NewGuid(), "R-1", "e11", "Tip 2 diyabet", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        Assert.Equal("E11", rapor.TaniKodu);
        Assert.True(rapor.GecerliMi(new DateOnly(2026, 12, 21)));
        Assert.False(rapor.GecerliMi(new DateOnly(2027, 1, 1)));
        Assert.Equal(10, rapor.KalanGun(new DateOnly(2026, 12, 21)));
        Assert.Throws<ReceteHatasi>(() => new Rapor(Guid.NewGuid(), "R-2", "E11", null, new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1)));
    }
}
