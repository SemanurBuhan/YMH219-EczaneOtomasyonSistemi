using Liganta.Core.Asistan;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Asistan;

public class KritikStokSorusuTestleri
{
    private readonly SahteAsistanSorgulari _sorgular = new();

    private Task<AsistanYaniti> SorAsync() =>
        new AsistanServisi(null, _sorgular, new SabitSaat(new DateTime(2026, 12, 28, 9, 0, 0))).SorAsync("Kritik stokta ne var?", new AsistanSohbeti());

    private void Ekle(int adet, int kutu, int kritik)
    {
        for (var i = 0; i < adet; i++)
        {
            _sorgular.Urunler.Add(new UrunStokSatiri($"Ürün {_sorgular.Urunler.Count + 1}", kutu, kritik));
        }
    }

    [Fact]
    public async Task Tukenenler_Kritikten_Ayri_Soylenir()
    {
        Ekle(86, 1, 5);
        Ekle(60, 0, 5);
        Ekle(16, 0, 0);
        Ekle(20, 9, 5);

        var yanit = await SorAsync();

        Assert.StartsWith("Kritik seviyede 86 ürün var, 76 ürün de tükenmiş.", yanit.Metin, StringComparison.Ordinal);
        Assert.Equal(AsistanSorguYanitlayici.ListeSiniri, yanit.Maddeler.Count);
        Assert.DoesNotContain(yanit.Maddeler, m => m.Contains(": 0 kutu", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 0, "Kritik seviyenin altında ürün yok.")]
    [InlineData(0, 3, "Kritik seviyede ürün yok, 3 ürün tükenmiş.")]
    [InlineData(2, 0, "Kritik seviyede 2 ürün var.")]
    public async Task Bos_Kalan_Taraf_Dogru_Yazilir(int kritik, int tukenen, string beklenen)
    {
        Ekle(kritik, 1, 5);
        Ekle(tukenen, 0, 5);

        var yanit = await SorAsync();

        Assert.Equal(beklenen, yanit.Metin);
    }
}
