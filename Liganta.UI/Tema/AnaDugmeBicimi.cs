using System.Runtime.CompilerServices;
using DevExpress.XtraEditors;

namespace Liganta.UI.Tema;

public static class AnaDugmeBicimi
{
    private static readonly ConditionalWeakTable<SimpleButton, StrongBox<TemaPaleti>> Paletler = new();

    public static void Uygula(SimpleButton dugme, TemaPaleti palet)
    {
        ArgumentNullException.ThrowIfNull(dugme);
        ArgumentNullException.ThrowIfNull(palet);
        if (Paletler.TryGetValue(dugme, out var kayitli))
        {
            kayitli.Value = palet;
        }
        else
        {
            Paletler.Add(dugme, new StrongBox<TemaPaleti>(palet));
            dugme.EnabledChanged += (gonderen, _) =>
            {
                if (gonderen is SimpleButton b && Paletler.TryGetValue(b, out var kutu))
                {
                    Boya(b, kutu.Value!);
                }
            };
        }
        Boya(dugme, palet);
    }

    private static void Boya(SimpleButton dugme, TemaPaleti palet)
    {
        var ana = dugme.Enabled ? palet.AnaDugme : palet.IkinciYuzey;
        var yazi = dugme.Enabled ? Color.White : palet.IkincilMetin;
        var cerceve = dugme.Enabled ? palet.AnaDugme : palet.Cizgi;
        var ustunde = Color.FromArgb(
            Math.Max(0, ana.R - 14),
            Math.Max(0, ana.G - 14),
            Math.Max(0, ana.B - 14));

        dugme.Appearance.BackColor = ana;
        dugme.Appearance.ForeColor = yazi;
        dugme.Appearance.BorderColor = cerceve;
        dugme.Appearance.Font = new Font(dugme.Font, FontStyle.Bold);
        dugme.Appearance.Options.UseBackColor = true;
        dugme.Appearance.Options.UseForeColor = true;
        dugme.Appearance.Options.UseBorderColor = true;
        dugme.Appearance.Options.UseFont = true;
        dugme.AppearanceDisabled.BackColor = ana;
        dugme.AppearanceDisabled.ForeColor = yazi;
        dugme.AppearanceDisabled.BorderColor = cerceve;
        dugme.AppearanceDisabled.Options.UseBackColor = true;
        dugme.AppearanceDisabled.Options.UseForeColor = true;
        dugme.AppearanceDisabled.Options.UseBorderColor = true;
        dugme.AppearanceHovered.BackColor = ustunde;
        dugme.AppearanceHovered.ForeColor = yazi;
        dugme.AppearanceHovered.Options.UseBackColor = true;
        dugme.AppearanceHovered.Options.UseForeColor = true;
        dugme.AppearancePressed.BackColor = ustunde;
        dugme.AppearancePressed.ForeColor = yazi;
        dugme.AppearancePressed.Options.UseBackColor = true;
        dugme.AppearancePressed.Options.UseForeColor = true;
    }

}
