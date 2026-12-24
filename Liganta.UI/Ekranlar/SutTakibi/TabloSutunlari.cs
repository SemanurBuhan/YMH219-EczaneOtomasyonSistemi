using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed record TabloSutunu(string Alan, string Baslik, int Genislik, int EnAz = 70, string? Bicim = null, bool Sagda = false);

public static class TabloSutunlari
{
    public static void Kur(GridView gorunum, IEnumerable<TabloSutunu> sutunlar)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(sutunlar);
        var metin = new RepositoryItemMemoEdit();
        metin.WordWrap = true;
        gorunum.GridControl.RepositoryItems.Add(metin);
        gorunum.OptionsBehavior.AutoPopulateColumns = false;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ColumnAutoWidth = true;
        gorunum.OptionsView.RowAutoHeight = true;
        gorunum.OptionsCustomization.AllowFilter = false;
        gorunum.Columns.Clear();
        var sira = 0;
        foreach (var sutun in sutunlar)
        {
            var kolon = new GridColumn
            {
                FieldName = sutun.Alan,
                Caption = sutun.Baslik,
                Width = sutun.Genislik,
                MinWidth = sutun.EnAz,
                ColumnEdit = metin,
                Visible = true,
                VisibleIndex = sira++
            };
            if (sutun.Sagda)
            {
                kolon.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
                kolon.AppearanceCell.Options.UseTextOptions = true;
            }
            if (sutun.Bicim is { } bicim)
            {
                kolon.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Custom;
                kolon.DisplayFormat.FormatString = bicim;
            }
            gorunum.Columns.Add(kolon);
        }
    }

    public static int BolunmeyenGenislikleriAyarla(GridView gorunum)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        var tablo = gorunum.GridControl;
        tablo.ForceInitialize();
        var yazi = gorunum.PaintAppearance.Row.GetFont() ?? Olcu.Yazi(tablo);
        var bosluk = Olcu.Ol(tablo, 18);
        var toplam = 0;
        foreach (GridColumn sutun in gorunum.Columns)
        {
            var enUzun = EnUzunSozcuk(sutun.Caption, yazi);
            for (var i = 0; i < gorunum.DataRowCount; i++)
            {
                enUzun = Math.Max(enUzun, EnUzunSozcuk(gorunum.GetRowCellDisplayText(i, sutun), yazi));
            }
            sutun.MinWidth = Math.Max(sutun.MinWidth, enUzun + bosluk);
            if (sutun.Width < sutun.MinWidth)
            {
                sutun.Width = sutun.MinWidth;
            }
            toplam += sutun.MinWidth;
        }
        return toplam;
    }

    private static int EnUzunSozcuk(string? metin, Font yazi) =>
        string.IsNullOrEmpty(metin)
            ? 0
            : metin.Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries).Max(s => Olcu.Genislik(s, yazi));
}
