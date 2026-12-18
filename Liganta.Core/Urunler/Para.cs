namespace Liganta.Core.Urunler;

public static class Para
{
    public const decimal EnFazla = 9999999999999999.99m;

    public static decimal Kurusa(decimal tutar) => Math.Round(tutar, 2, MidpointRounding.AwayFromZero);

    public static bool SinirdaMi(decimal tutar) => tutar is >= 0 and <= EnFazla;
}
