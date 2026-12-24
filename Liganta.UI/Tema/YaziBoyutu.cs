namespace Liganta.UI.Tema;

public static class YaziBoyutu
{
    public const float EnAz = 10f;

    public const float EnAzPiksel = EnAz * 96f / 72f;

    private const float KucukOrani = 0.9f;

    public static Font Kucuk(Font temel, FontStyle? stil = null)
    {
        ArgumentNullException.ThrowIfNull(temel);
        return new Font(temel.FontFamily, Math.Max(EnAz, temel.SizeInPoints * KucukOrani), stil ?? temel.Style);
    }
}
