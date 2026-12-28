using System.Text;
using Liganta.Core.Metin;

namespace Liganta.Core.Asistan;

public static class AsistanMetni
{
    private static readonly string[] NasilKokleri =
    [
        "nasil", "nerede", "nereden", "nereye", "hangi ekran", "yapabilir", "yaparim", "yapilir", "yapacag",
        "edilir", "ederim", "edebilir", "istiyorum", "ogren", "adim", "gosterir mi", "yardim"
    ];

    public static string Duzle(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return string.Empty;
        }
        var katli = TurkceArama.Katla(metin);
        var sonuc = new StringBuilder(katli.Length);
        var bosluk = true;
        foreach (var harf in katli)
        {
            if (char.IsLetterOrDigit(harf))
            {
                sonuc.Append(SapkasizHarf(harf));
                bosluk = false;
            }
            else if (!bosluk)
            {
                sonuc.Append(' ');
                bosluk = true;
            }
        }
        return sonuc.ToString().Trim();
    }

    private static char SapkasizHarf(char harf) => harf switch
    {
        'â' => 'a',
        'î' => 'i',
        'û' => 'u',
        _ => harf
    };

    public static IReadOnlyList<string> Kelimeler(string? metin) =>
        Duzle(metin).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    public static bool KokVarMi(string duzMetin, string kok)
    {
        ArgumentNullException.ThrowIfNull(duzMetin);
        ArgumentNullException.ThrowIfNull(kok);
        var arama = " " + duzMetin + " ";
        return arama.Contains(" " + kok, StringComparison.Ordinal);
    }

    public static bool HerhangiKokVarMi(string duzMetin, IEnumerable<string> kokler) =>
        kokler.Any(k => KokVarMi(duzMetin, k));

    public static bool NasilSorusuMu(string duzMetin) => HerhangiKokVarMi(duzMetin, NasilKokleri);
}
