using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Asistan;

public sealed record SutOzeti(string Metin, bool YapayZekaMi)
{
    public static SutOzeti Hazir(SutDuyurusu duyuru)
    {
        ArgumentNullException.ThrowIfNull(duyuru);
        return new SutOzeti(duyuru.NeDegisti, false);
    }
}
