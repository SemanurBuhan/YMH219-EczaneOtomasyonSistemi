using System.ComponentModel;
using DevExpress.XtraGrid;

namespace Liganta.UI.Ortak;

public partial class DisaAktarmaCubugu : UserControl
{
    public DisaAktarmaCubugu()
    {
        InitializeComponent();
    }

    [DefaultValue(null)]
    public GridControl? Tablo { get; set; }

    [DefaultValue("Liste")]
    public string EkranAdi { get; set; } = "Liste";

    public static void YetkiyiUygula(Control kok, bool yetkiVar)
    {
        ArgumentNullException.ThrowIfNull(kok);
        foreach (Control alt in kok.Controls)
        {
            if (alt is DisaAktarmaCubugu cubuk)
            {
                cubuk.Visible = yetkiVar;
            }
            else
            {
                YetkiyiUygula(alt, yetkiVar);
            }
        }
    }

    private void ExcelDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (Tablo is not null)
        {
            ListeDisaAktarici.Aktar(Tablo, EkranAdi, DisaAktarmaBicimi.Excel, FindForm());
        }
    }

    private void PdfDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (Tablo is not null)
        {
            ListeDisaAktarici.Aktar(Tablo, EkranAdi, DisaAktarmaBicimi.Pdf, FindForm());
        }
    }
}
