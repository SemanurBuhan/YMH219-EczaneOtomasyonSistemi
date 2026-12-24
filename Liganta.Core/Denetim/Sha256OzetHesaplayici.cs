using System.Security.Cryptography;
using System.Text;
using Liganta.Core.Arayuzler;

namespace Liganta.Core.Denetim;

public sealed class Sha256OzetHesaplayici : IOzetHesaplayici
{
    public static Sha256OzetHesaplayici Ornek { get; } = new();

    public string Hesapla(string metin)
    {
        ArgumentNullException.ThrowIfNull(metin);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(metin)));
    }
}
