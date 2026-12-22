namespace Liganta.Core.Receteler;

public static class EReceteBicimi
{
    public const int Uzunluk = 7;

    public const string Ornek = "1MK2601";

    public static string Aciklama { get; } =
        $"E-reçete numarası {Uzunluk} karakterdir; büyük harf ve rakam karışıktır, en az bir harf ve bir rakam vardır (ör. {Ornek}). Türkçe harf kullanılmaz.";

    public static bool UyarMi(string? ham, out string temiz)
    {
        temiz = (ham ?? string.Empty).Trim();
        if (temiz.Length != Uzunluk || !temiz.All(char.IsAsciiLetterOrDigit) || !temiz.Any(char.IsAsciiLetter) || !temiz.Any(char.IsAsciiDigit))
        {
            return false;
        }
        temiz = temiz.ToUpperInvariant();
        return true;
    }

    public static string Dogrula(string? ham) =>
        UyarMi(ham, out var temiz) ? temiz : throw new ReceteHatasi($"{Aciklama} Reçetedeki numarayı kontrol edin.");
}
