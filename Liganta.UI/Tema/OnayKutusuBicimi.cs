using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;

namespace Liganta.UI.Tema;

public static class OnayKutusuBicimi
{
    private const int OdaktaIsaretsiz = 12;
    private const int OdaktaIsaretli = 13;
    private const int OdaktaBelirsiz = 14;
    private const string BeyazZemin = "Primary Foreground 100";
    private const string KutuZemini = "Background 200";

    public static void Uygula()
    {
        if (EditorsSkins.GetSkin(UserLookAndFeel.Default)[EditorsSkins.SkinCheckBox]?.Image is not { } kutu)
        {
            return;
        }
        foreach (var anahtar in kutu.SvgPalettes.Keys.Where(a => a.Index is OdaktaIsaretsiz or OdaktaIsaretli or OdaktaBelirsiz).ToList())
        {
            var renkler = kutu.SvgPalettes[anahtar].Colors;
            for (var i = 0; i < renkler.Count; i++)
            {
                if (renkler[i].SkinColorId == BeyazZemin)
                {
                    renkler[i] = new SvgColor(renkler[i].Name, renkler[i].Value, KutuZemini);
                }
            }
        }
    }
}
