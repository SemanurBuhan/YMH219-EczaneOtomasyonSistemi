using Liganta.Core.Denetim;

namespace Liganta.Tests.Veri;

public class DenetimIslemAdiTestleri
{
    public static TheoryData<DenetimIslemi> Islemler()
    {
        var veri = new TheoryData<DenetimIslemi>();
        foreach (var islem in Enum.GetValues<DenetimIslemi>())
        {
            veri.Add(islem);
        }
        return veri;
    }

    [Theory]
    [MemberData(nameof(Islemler))]
    public void Her_Islem_Turunun_Turkce_Adi_Var(DenetimIslemi islem)
    {
        var ad = DenetimKaydi.IslemAdiGetir(islem);

        Assert.NotEqual(islem.ToString(), ad);
        Assert.Contains(' ', ad);
        Assert.True(char.IsUpper(ad[0]), ad);
    }

    [Fact]
    public void Islem_Adlari_Birbirinden_Farkli()
    {
        var adlar = Enum.GetValues<DenetimIslemi>().Select(DenetimKaydi.IslemAdiGetir).ToList();

        Assert.Equal(adlar.Count, adlar.Distinct().Count());
    }

    [Fact]
    public void Sut_Ve_Kesinti_Islemleri_Kod_Adiyla_Gorunmez()
    {
        Assert.Equal("SGK kesintisi kaydedildi", DenetimKaydi.IslemAdiGetir(DenetimIslemi.KesintiKaydedildi));
        Assert.Equal("SUT kuralı onaylandı", DenetimKaydi.IslemAdiGetir(DenetimIslemi.SutDegisikligiOnaylandi));
    }
}
