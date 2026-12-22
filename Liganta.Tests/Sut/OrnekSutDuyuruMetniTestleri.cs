using System.Text.RegularExpressions;
using Liganta.Core.Asistan;
using Liganta.Core.DisSistemler;

namespace Liganta.Tests.Sut;

public class OrnekSutDuyuruMetniTestleri
{
    private static readonly DateOnly Bugun = new(2026, 12, 22);

    [Fact]
    public async Task Ornek_Duyurularda_Gercek_Sut_Madde_Numarasi_Gecmez()
    {
        var duyurular = await new OrnekSutDuyuruKaynagi().DuyurulariGetirAsync(Bugun);

        foreach (var duyuru in duyurular)
        {
            var metin = string.Join(' ', duyuru.Baslik, duyuru.NeDegisti, duyuru.KimiEtkiler, duyuru.AsilMetin, duyuru.Kural.Kaynak);
            Assert.DoesNotMatch(new Regex(@"\b\d\.\d{1,2}\.\d{1,2}(\.[A-Z])?\b(?!\.\d{4})"), metin);
            Assert.DoesNotContain("maddesinde", metin);
            Assert.StartsWith(OrnekSutDuyuruKaynagi.OrnekNotu, duyuru.AsilMetin);
        }
    }

    [Fact]
    public async Task Kaynak_Metninde_Duyuru_Sozcugu_Tekrarlanmaz()
    {
        var duyurular = await new OrnekSutDuyuruKaynagi().DuyurulariGetirAsync(Bugun);

        foreach (var duyuru in duyurular)
        {
            Assert.DoesNotContain("duyurusu örnek duyurusu", duyuru.Kural.Kaynak);
            Assert.Equal(1, Regex.Matches(duyuru.Kural.Kaynak, "duyuru|Gazete").Count);
        }
    }

    [Fact]
    public void Sozluk_Sut_In_Sik_Sik_Degistigini_Soyler()
    {
        var madde = Assert.Single(EczaneSozlugu.Bul("SUT nedir"));

        Assert.Contains("sık sık değişir", madde.Tanim);
        Assert.DoesNotContain("yılda birkaç", madde.Tanim);
    }
}
