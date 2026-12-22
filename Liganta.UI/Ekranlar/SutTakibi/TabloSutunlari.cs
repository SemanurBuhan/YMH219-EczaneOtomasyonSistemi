using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed record TabloSutunu(string Alan, string Baslik, int Genislik, int EnAz = 70);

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
            gorunum.Columns.Add(new GridColumn
            {
                FieldName = sutun.Alan,
                Caption = sutun.Baslik,
                Width = sutun.Genislik,
                MinWidth = sutun.EnAz,
                ColumnEdit = metin,
                Visible = true,
                VisibleIndex = sira++
            });
        }
    }
}
