using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace Liganta.UI.Ortak;

public static class ParaSutunlari
{
    public const string UzunFiyatOrnegi = "₺999.999,99";

    public static void Sigdir(GridView gorunum)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        foreach (GridColumn sutun in gorunum.Columns)
        {
            if (EnUzunTutar(gorunum, sutun) is { } tutar)
            {
                Genislet(gorunum, sutun, tutar);
            }
        }
    }

    public static void Genislet(GridView gorunum, GridColumn sutun, string ornek)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(sutun);
        var tablo = gorunum.GridControl;
        var yazi = gorunum.PaintAppearance.Row.GetFont() ?? Olcu.Yazi(tablo);
        var enAz = Olcu.Genislik(ornek, yazi) + Olcu.Ol(tablo, 20);
        if (sutun.MinWidth < enAz)
        {
            sutun.MinWidth = enAz;
        }
        if (sutun.Width < enAz)
        {
            sutun.Width = enAz;
        }
    }

    public static string? EnUzunTutar(GridView gorunum, GridColumn sutun)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        string? enUzun = null;
        for (var i = 0; i < gorunum.DataRowCount; i++)
        {
            var metin = gorunum.GetRowCellDisplayText(i, sutun);
            if (TutarMi(metin) && metin.Length > (enUzun?.Length ?? 0))
            {
                enUzun = metin;
            }
        }
        return enUzun;
    }

    public static bool TutarMi(string? metin) =>
        !string.IsNullOrEmpty(metin) && metin.Contains('₺') && !metin.Any(char.IsLetter) && !metin.Trim().Contains(' ');
}
