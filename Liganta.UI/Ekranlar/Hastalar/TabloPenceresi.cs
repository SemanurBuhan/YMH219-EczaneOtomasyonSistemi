using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.Hastalar;

public sealed class TabloPenceresi : XtraForm
{
    public TabloPenceresi(string baslik, string aciklama, System.Collections.IEnumerable satirlar, IReadOnlyDictionary<string, (string Baslik, int Genislik)> sutunlar)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        ArgumentNullException.ThrowIfNull(satirlar);
        ArgumentNullException.ThrowIfNull(sutunlar);
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(820, 480);

        var etiket = new LabelControl { Text = aciklama, Location = new Point(16, 14), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(780, 22) };
        var tablo = new GridControl();
        var gorunum = new GridView();
        tablo.MainView = gorunum;
        tablo.ViewCollection.Add(gorunum);
        gorunum.GridControl = tablo;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.RowHeight = 32;
        tablo.DataSource = satirlar;
        gorunum.PopulateColumns();
        foreach (GridColumn sutun in gorunum.Columns)
        {
            if (sutunlar.TryGetValue(sutun.FieldName, out var tanim))
            {
                sutun.Caption = tanim.Baslik;
                sutun.Width = tanim.Genislik;
            }
            else
            {
                sutun.Visible = false;
            }
        }
        Load += (_, _) => ParaSutunlari.Sigdir(gorunum);
        tablo.SetBounds(16, 44, 788, 380);
        tablo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        var kapat = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.Cancel, Size = new Size(100, 32), Location = new Point(704, 436), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        Controls.AddRange([etiket, tablo, kapat]);
        CancelButton = kapat;
    }
}
