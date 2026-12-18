using Liganta.Core.Eczane;

namespace Liganta.Core.Kimlik;

public sealed record GirisEkraniBilgisi(EczaneBilgisi? Eczane, IReadOnlyList<GirisKutucugu> Kutucuklar, bool KurulumGerekli)
{
    public string EczaneMetni => Eczane is null ? string.Empty : $"{Eczane.Ad}, {Eczane.Ilce}/{Eczane.Il}";
}
