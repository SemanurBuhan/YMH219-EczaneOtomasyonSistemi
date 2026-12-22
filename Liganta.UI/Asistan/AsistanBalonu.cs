using Liganta.Core.Asistan;

namespace Liganta.UI.Asistan;

public sealed record AsistanBalonu(
    bool KullaniciMi,
    string Metin,
    IReadOnlyList<string> Maddeler,
    bool Numarali,
    string? Not,
    string? KaynakMetni,
    ProgramEkrani? Hedef)
{
    public static AsistanBalonu Kullanici(string metin) => new(true, metin, [], false, null, null, null);

    public static AsistanBalonu Yanittan(AsistanYaniti yanit)
    {
        ArgumentNullException.ThrowIfNull(yanit);
        return new AsistanBalonu(false, yanit.Metin, yanit.Maddeler, yanit.Numarali, yanit.Not, yanit.KaynakMetni, yanit.Hedef);
    }

    public static AsistanBalonu Bilgi(string metin) => new(false, metin, [], false, null, null, null);
}
