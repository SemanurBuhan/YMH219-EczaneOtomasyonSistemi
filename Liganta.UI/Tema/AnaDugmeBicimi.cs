using DevExpress.XtraEditors;

namespace Liganta.UI.Tema;

public static class AnaDugmeBicimi
{
    public static void Uygula(SimpleButton dugme, TemaPaleti palet)
    {
        ArgumentNullException.ThrowIfNull(dugme);
        ArgumentNullException.ThrowIfNull(palet);
        var ana = palet.AnaDugme;
        var ustunde = Color.FromArgb(
            Math.Max(0, ana.R - 14),
            Math.Max(0, ana.G - 14),
            Math.Max(0, ana.B - 14));

        dugme.Appearance.BackColor = ana;
        dugme.Appearance.ForeColor = Color.White;
        dugme.Appearance.BorderColor = ana;
        dugme.Appearance.Font = new Font(dugme.Font, FontStyle.Bold);
        dugme.Appearance.Options.UseBackColor = true;
        dugme.Appearance.Options.UseForeColor = true;
        dugme.Appearance.Options.UseBorderColor = true;
        dugme.Appearance.Options.UseFont = true;
        dugme.AppearanceHovered.BackColor = ustunde;
        dugme.AppearanceHovered.ForeColor = Color.White;
        dugme.AppearanceHovered.Options.UseBackColor = true;
        dugme.AppearanceHovered.Options.UseForeColor = true;
        dugme.AppearancePressed.BackColor = ustunde;
        dugme.AppearancePressed.ForeColor = Color.White;
        dugme.AppearancePressed.Options.UseBackColor = true;
        dugme.AppearancePressed.Options.UseForeColor = true;
    }
}
