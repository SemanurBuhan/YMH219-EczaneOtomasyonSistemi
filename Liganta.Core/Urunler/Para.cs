using System.Globalization;

namespace Liganta.Core.Urunler;

public static class Para
{
    public const string SutunBicimi = "'₺'#,##0.00;'-₺'#,##0.00";

    public const string IsaretliSutunBicimi = "'+₺'#,##0.00;'-₺'#,##0.00;'₺'0.00";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string Metin(decimal tutar) => Kurusa(tutar).ToString(SutunBicimi, Turkce);

    public static string IsaretliMetin(decimal tutar) => Kurusa(tutar).ToString(IsaretliSutunBicimi, Turkce);

    public const decimal EnFazla = 9999999999999999.99m;

    public static decimal Kurusa(decimal tutar) => Math.Round(tutar, 2, MidpointRounding.AwayFromZero);

    public static bool SinirdaMi(decimal tutar) => tutar is >= 0 and <= EnFazla;
}
