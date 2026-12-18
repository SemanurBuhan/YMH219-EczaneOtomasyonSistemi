using System.Reflection;
using System.Text;
using DevExpress.Utils.Svg;

namespace Liganta.UI.Kaynaklar;

public static class Simgeler
{
    private const string LigantaSimgeKaynagi = "liganta-simge.svg";

    private const string LigantaKucukSimgeKaynagi = "liganta-simge-kucuk.svg";

    public static SvgImage LigantaSimgesi(int boyut = 36)
    {
        var kaynak = boyut <= 32 ? LigantaKucukSimgeKaynagi : LigantaSimgeKaynagi;
        using var akis = Assembly.GetExecutingAssembly().GetManifestResourceStream(kaynak)
            ?? throw new InvalidOperationException("Liganta simgesi uygulamaya gömülü bulunamadı.");
        return SvgImage.FromStream(akis);
    }

    public static SvgImage MetindenSvg(string svg)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(svg);
        return SvgImage.FromStream(new MemoryStream(Encoding.UTF8.GetBytes(svg)));
    }
}
