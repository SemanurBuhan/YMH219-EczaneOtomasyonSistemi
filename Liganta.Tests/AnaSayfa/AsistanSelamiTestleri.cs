using Liganta.Core.AnaSayfa;

namespace Liganta.Tests.AnaSayfa;

public sealed class AsistanSelamiTestleri
{
    [Theory]
    [InlineData(9, "Yakup Demir", "Günaydın, Yakup. Size nasıl yardımcı olabilirim?")]
    [InlineData(14, "Yakup Demir", "İyi günler, Yakup. Size nasıl yardımcı olabilirim?")]
    [InlineData(20, "Elif Kaya", "İyi akşamlar, Elif. Size nasıl yardımcı olabilirim?")]
    [InlineData(14, null, "İyi günler. Size nasıl yardımcı olabilirim?")]
    public void Asistan_Selami_Saate_Ve_Giris_Yapan_Kisiye_Gore_Degisir(int saat, string? adSoyad, string beklenen)
    {
        Assert.Equal(beklenen, GunSelami.AsistanSelami(new DateTime(2026, 12, 24, saat, 0, 0), adSoyad));
    }
}
