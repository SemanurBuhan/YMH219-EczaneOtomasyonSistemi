using System.Diagnostics.CodeAnalysis;

namespace Liganta.Core.Karekod;

public interface IKarekodCozucu
{
    KarekodBilgisi Coz(string hamVeri);

    bool TryCoz(string? hamVeri, [NotNullWhen(true)] out KarekodBilgisi? bilgi);
}
