using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using Liganta.Core.Arayuzler;

namespace Liganta.Core.Kimlik;

public sealed class Pbkdf2ParolaOzetleyici : IParolaOzetleyici
{
    public const string BicimOneki = "PBKDF2-SHA256";

    public const int EnAzTekrar = 100_000;

    public const int VarsayilanTekrar = 600_000;

    public const int EnFazlaTekrar = 5_000_000;

    public const int TuzUzunlugu = 16;

    public const int OzetUzunlugu = 32;

    private const char Ayirici = '$';

    public int Tekrar { get; }

    public Pbkdf2ParolaOzetleyici()
        : this(VarsayilanTekrar)
    {
    }

    public Pbkdf2ParolaOzetleyici(int tekrar)
    {
        if (tekrar is < EnAzTekrar or > EnFazlaTekrar)
        {
            throw new ArgumentOutOfRangeException(nameof(tekrar), tekrar, $"Tekrar sayısı {EnAzTekrar} ile {EnFazlaTekrar} arasında olmalıdır.");
        }
        Tekrar = tekrar;
    }

    public string Ozetle(string parola)
    {
        if (string.IsNullOrEmpty(parola))
        {
            throw new ArgumentException("Özetlenecek parola boş olamaz.", nameof(parola));
        }

        var tuz = RandomNumberGenerator.GetBytes(TuzUzunlugu);
        var ozet = Rfc2898DeriveBytes.Pbkdf2(parola, tuz, Tekrar, HashAlgorithmName.SHA256, OzetUzunlugu);
        return string.Join(
            Ayirici,
            BicimOneki,
            Tekrar.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(tuz),
            Convert.ToBase64String(ozet));
    }

    public bool Dogrula(string parola, string saklananOzet)
    {
        if (string.IsNullOrEmpty(parola) || !Coz(saklananOzet, out var tekrar, out var tuz, out var beklenen))
        {
            return false;
        }

        var hesaplanan = Rfc2898DeriveBytes.Pbkdf2(parola, tuz, tekrar, HashAlgorithmName.SHA256, beklenen.Length);
        return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
    }

    public bool YenidenOzetlenmeliMi(string saklananOzet) => !Coz(saklananOzet, out var tekrar, out _, out _) || tekrar < Tekrar;

    public static bool BicimGecerliMi([NotNullWhen(true)] string? saklananOzet) => Coz(saklananOzet, out _, out _, out _);

    private static bool Coz(
        [NotNullWhen(true)] string? saklananOzet,
        out int tekrar,
        [NotNullWhen(true)] out byte[]? tuz,
        [NotNullWhen(true)] out byte[]? ozet)
    {
        tekrar = 0;
        tuz = null;
        ozet = null;
        if (string.IsNullOrEmpty(saklananOzet))
        {
            return false;
        }

        var parcalar = saklananOzet.Split(Ayirici);
        if (parcalar.Length != 4 || parcalar[0] != BicimOneki)
        {
            return false;
        }
        if (!int.TryParse(parcalar[1], NumberStyles.None, CultureInfo.InvariantCulture, out tekrar)
            || tekrar is < EnAzTekrar or > EnFazlaTekrar)
        {
            return false;
        }

        var tuzTampon = new byte[TuzUzunlugu];
        var ozetTampon = new byte[OzetUzunlugu];
        if (!Convert.TryFromBase64String(parcalar[2], tuzTampon, out var tuzUzunlugu) || tuzUzunlugu != TuzUzunlugu
            || !Convert.TryFromBase64String(parcalar[3], ozetTampon, out var ozetUzunlugu) || ozetUzunlugu != OzetUzunlugu)
        {
            return false;
        }

        tuz = tuzTampon;
        ozet = ozetTampon;
        return true;
    }
}
