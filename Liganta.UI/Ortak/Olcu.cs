using DevExpress.XtraEditors;

namespace Liganta.UI.Ortak;

public static class Olcu
{
    private const double Pay = 1.08;

    public static int Ol(Control kontrol, int piksel)
    {
        ArgumentNullException.ThrowIfNull(kontrol);
        return (int)Math.Round(piksel * kontrol.DeviceDpi / 96f);
    }

    public static Font Yazi(Control kontrol)
    {
        ArgumentNullException.ThrowIfNull(kontrol);
        return kontrol switch
        {
            LabelControl etiket => etiket.Appearance.GetFont(),
            SimpleButton dugme => dugme.Appearance.GetFont(),
            BaseEdit duzenleyici => duzenleyici.Properties.Appearance.GetFont(),
            _ => kontrol.Font
        };
    }

    public static int Genislik(string? metin, Font yazi)
    {
        ArgumentNullException.ThrowIfNull(yazi);
        if (string.IsNullOrEmpty(metin))
        {
            return 0;
        }
        var olcu = TextRenderer.MeasureText(metin, yazi, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        return (int)Math.Ceiling(olcu.Width * Pay);
    }

    public static int Genislik(Control kontrol) => Genislik(kontrol.Text, Yazi(kontrol));

    public static int SatirYuksekligi(Font yazi)
    {
        ArgumentNullException.ThrowIfNull(yazi);
        return TextRenderer.MeasureText("Ağıçşğ", yazi, Size.Empty, TextFormatFlags.NoPadding).Height + 4;
    }

    public static int Yukseklik(string? metin, Font yazi, int genislik)
    {
        ArgumentNullException.ThrowIfNull(yazi);
        if (string.IsNullOrEmpty(metin))
        {
            return SatirYuksekligi(yazi);
        }
        var sinir = Math.Max(1, (int)Math.Floor(genislik / Pay));
        var olcu = TextRenderer.MeasureText(metin, yazi, new Size(sinir, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl);
        return Math.Max(olcu.Height, SatirYuksekligi(yazi)) + 4;
    }

    public static int Yukseklik(Control kontrol, int genislik) => Yukseklik(kontrol.Text, Yazi(kontrol), genislik);

    public static int DugmeGenisligi(SimpleButton dugme)
    {
        ArgumentNullException.ThrowIfNull(dugme);
        if (dugme is KisayolluDugme kisayollu)
        {
            return kisayollu.IstenenGenislik();
        }
        return Genislik(dugme) + Ol(dugme, 32);
    }

    public static int DugmeYuksekligi(SimpleButton dugme)
    {
        ArgumentNullException.ThrowIfNull(dugme);
        return Math.Max(Ol(dugme, 36), SatirYuksekligi(Yazi(dugme)) + Ol(dugme, 14));
    }
}
