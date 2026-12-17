using Liganta.Core.Dogrulama;

namespace Liganta.Core.Kimlik;

public static class ParolaKurali
{
    public const int EnAzUzunluk = 8;

    public const int EnFazlaUzunluk = 128;

    public const string VarsayilanAlanAdi = "Parola";

    public static DogrulamaSonucu Dogrula(string? parola, string alanAdi = VarsayilanAlanAdi)
    {
        var sonuc = new DogrulamaSonucu();
        if (string.IsNullOrEmpty(parola))
        {
            sonuc.HataEkle(alanAdi, $"Parola boş. En az {EnAzUzunluk} karakterlik, harf ve rakam içeren bir parola yazın.");
            return sonuc;
        }
        if (parola.Length < EnAzUzunluk)
        {
            sonuc.HataEkle(alanAdi, $"Parola en az {EnAzUzunluk} karakter olmalı. Daha uzun bir parola yazın.");
        }
        if (parola.Length > EnFazlaUzunluk)
        {
            sonuc.HataEkle(alanAdi, $"Parola en fazla {EnFazlaUzunluk} karakter olabilir. Daha kısa bir parola yazın.");
        }
        if (!parola.Any(char.IsLetter))
        {
            sonuc.HataEkle(alanAdi, "Parolada en az bir harf olmalı. Rakamların arasına harf ekleyin.");
        }
        if (!parola.Any(char.IsAsciiDigit))
        {
            sonuc.HataEkle(alanAdi, "Parolada en az bir rakam olmalı. Harflerin arasına bir rakam ekleyin.");
        }
        return sonuc;
    }

    public static bool UygunMu(string? parola) => Dogrula(parola).GecerliMi;
}
