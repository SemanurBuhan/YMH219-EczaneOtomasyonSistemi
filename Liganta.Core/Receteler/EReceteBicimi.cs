using System.Text.RegularExpressions;

namespace Liganta.Core.Receteler;

public static partial class EReceteBicimi
{
    public const int Uzunluk = 7;

    public const int UzunBicim = 8;

    public const int EnFazlaGirisUzunlugu = UzunBicim + 1 + Uzunluk;

    public const string Ornek = "1MK2601";

    public const string IkiParcaliOrnek = "ZXZC5KTS/3OPLSL7";

    public static string Aciklama { get; } =
        $"E-reçete numarası {Uzunluk} ya da {UzunBicim} karakterdir; harf ve rakamdan oluşur (ör. {Ornek}). SMS'te {IkiParcaliOrnek} gibi iki parça varsa {Uzunluk} karakterli kısım kullanılır. Türkçe harf kullanılmaz.";

    public static bool UyarMi(string? ham, out string temiz)
    {
        var metin = (ham ?? string.Empty).Trim();
        var ikiParca = IkiParcaliBicim().Match(metin);
        if (ikiParca.Success)
        {
            temiz = ikiParca.Groups[2].Value.ToUpperInvariant();
            return true;
        }
        if (TekParcaliBicim().IsMatch(metin))
        {
            temiz = metin.ToUpperInvariant();
            return true;
        }
        temiz = metin;
        return false;
    }

    public static string Dogrula(string? ham) =>
        UyarMi(ham, out var temiz) ? temiz : throw new ReceteHatasi($"{Aciklama} Reçetedeki numarayı kontrol edin.");

    [GeneratedRegex(@"^[A-Za-z0-9]{7,8}$", RegexOptions.CultureInvariant)]
    private static partial Regex TekParcaliBicim();

    [GeneratedRegex(@"^([A-Za-z0-9]{8})\s*/\s*([A-Za-z0-9]{7})$", RegexOptions.CultureInvariant)]
    private static partial Regex IkiParcaliBicim();
}
