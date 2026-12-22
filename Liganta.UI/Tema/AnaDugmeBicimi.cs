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
        dugme.Appearance.Font = new Font(dugme.Font, FontStyle.Bold);
        dugme.Appearance.Options.UseFont = true;
        var etkin = dugme.Enabled;
        var yazi = Color.White;
        dugme.Appearance.BackColor = palet.AnaDugme;
        dugme.Appearance.ForeColor = yazi;
        dugme.Appearance.BorderColor = palet.AnaDugme;
        dugme.Appearance.Options.UseBackColor = etkin;
        dugme.Appearance.Options.UseForeColor = etkin;
        dugme.Appearance.Options.UseBorderColor = etkin;
        dugme.AppearanceDisabled.Options.UseBackColor = false;
        dugme.AppearanceDisabled.Options.UseForeColor = false;
        dugme.AppearanceDisabled.Options.UseBorderColor = false;
        dugme.AppearanceHovered.BackColor = palet.AnaDugmeUstunde;
        dugme.AppearanceHovered.ForeColor = yazi;
        dugme.AppearanceHovered.Options.UseBackColor = etkin;
        dugme.AppearanceHovered.Options.UseForeColor = etkin;
        dugme.AppearancePressed.BackColor = palet.AnaDugmeUstunde;
        dugme.AppearancePressed.ForeColor = yazi;
        dugme.AppearancePressed.Options.UseBackColor = etkin;
        dugme.AppearancePressed.Options.UseForeColor = etkin;
    }
}
