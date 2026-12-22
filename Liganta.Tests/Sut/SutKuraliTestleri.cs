using Liganta.Core.Sut;

namespace Liganta.Tests.Sut;

public class SutKuraliTestleri
{
    private static readonly DateOnly Baslangic = new(2026, 1, 1);

    private static SutKurali Kural(string kosul = "{\"enFazlaKutu\":1}") =>
        new("stn-01", RiskliIlacGrubu.Statin, "Statin tek kutu", SutKuralTipi.MiktarSiniri, SutKapsamTipi.Atc, "C10AA", kosul, SutKuralSonucu.Uyari, Baslangic, "Örnek kural");

    [Fact]
    public void E02_Onaysiz_Kural_Hicbir_Tarihte_Gecerli_Degildir()
    {
        var kural = Kural();

        Assert.False(kural.TarihteGecerliMi(new DateOnly(2026, 6, 1)));

        kural.Onayla(DateTime.UtcNow, Guid.NewGuid());
        Assert.True(kural.TarihteGecerliMi(new DateOnly(2026, 6, 1)));
    }

    [Fact]
    public void E02_Kural_Silinmez_Sonlandirilir_Ve_Eski_Tarih_Eski_Kurala_Gore_Gecerli_Kalir()
    {
        var kural = Kural();
        kural.OnayiSistemdenVer(DateTime.UtcNow);

        kural.Sonlandir(new DateOnly(2026, 6, 30));

        Assert.True(kural.TarihteGecerliMi(new DateOnly(2026, 6, 30)));
        Assert.False(kural.TarihteGecerliMi(new DateOnly(2026, 7, 1)));
        Assert.False(kural.TarihteGecerliMi(new DateOnly(2025, 12, 31)));
        Assert.Throws<SutHatasi>(() => kural.Sonlandir(new DateOnly(2025, 1, 1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("kosul degil")]
    [InlineData("[1,2]")]
    public void Gecersiz_Kosul_Reddedilir(string kosul)
    {
        Assert.Throws<SutHatasi>(() => Kural(kosul));
    }

    [Fact]
    public void Kod_Buyuk_Harfe_Cevrilir_Ve_Bos_Alanlar_Reddedilir()
    {
        Assert.Equal("STN-01", Kural().Kod);
        Assert.Throws<SutHatasi>(() => new SutKurali(" ", null, "açıklama", SutKuralTipi.Doz, SutKapsamTipi.Atc, "C10AA", "{}", SutKuralSonucu.Risk, Baslangic, "kaynak"));
    }

    [Fact]
    public void On_Kural_Tipi_Vardir()
    {
        Assert.Equal(10, Enum.GetValues<SutKuralTipi>().Length);
        Assert.Equal(11, Enum.GetValues<RiskliIlacGrubu>().Length);
    }

    [Fact]
    public void E03_Kesinti_Kaydi_Gerekce_Tutar_Ve_Itiraz_Kurallarina_Uyar()
    {
        var kayit = new KesintiKaydi(null, new DateOnly(2026, 12, 1), 125.50m, "Raporda LDL değeri yok", null, DateTime.UtcNow, Guid.NewGuid());

        kayit.ItirazDurumunuGuncelle(KesintiItirazDurumu.ItirazEdildi);
        kayit.ItirazDurumunuGuncelle(KesintiItirazDurumu.Kabul);

        Assert.Throws<SutHatasi>(() => kayit.ItirazDurumunuGuncelle(KesintiItirazDurumu.Red));
        Assert.Throws<SutHatasi>(() => new KesintiKaydi(null, new DateOnly(2026, 12, 1), 0m, "Raporda LDL değeri yok", null, DateTime.UtcNow, Guid.NewGuid()));
        Assert.Throws<SutHatasi>(() => new KesintiKaydi(null, new DateOnly(2026, 12, 1), 10m, "yok", null, DateTime.UtcNow, Guid.NewGuid()));
    }
}

public class RiskliGrupKurallariTestleri
{
    [Fact]
    public void E01_Her_Riskli_Grup_Icin_Onayli_Ve_Benzersiz_Kodlu_Kural_Vardir()
    {
        var kurallar = RiskliGrupKurallari.Olustur(new DateOnly(2026, 1, 1), DateTime.UtcNow);

        Assert.Equal(Enum.GetValues<RiskliIlacGrubu>().Order(), kurallar.Select(k => k.RiskliGrup!.Value).Distinct().Order());
        Assert.Equal(kurallar.Count, kurallar.Select(k => k.Kod).Distinct().Count());
        Assert.All(kurallar, k => Assert.True(k.TarihteGecerliMi(new DateOnly(2026, 12, 20))));
        Assert.All(kurallar, k => Assert.Contains("Örnek kural", k.Kaynak));
    }
}
