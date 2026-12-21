using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public sealed class ReceteListesiPenceresi : XtraForm
{
    private readonly GridView _gorunum = new();

    public ReceteListesiPenceresi(string baslik, string aciklama, IReadOnlyList<ReceteListeSatiri> satirlar, string? acmaMetni)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        ArgumentNullException.ThrowIfNull(satirlar);
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(860, 460);

        var etiket = new LabelControl { Text = aciklama, Location = new Point(16, 14), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(828, 40) };
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        etiket.Appearance.Options.UseTextOptions = true;
        etiket.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        var tablo = new GridControl();
        tablo.MainView = _gorunum;
        tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = tablo;
        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gorunum.RowHeight = 32;
        tablo.DataSource = satirlar.ToList();
        _gorunum.PopulateColumns();
        var tanimlar = new Dictionary<string, (string Baslik, int Genislik)>
        {
            [nameof(ReceteListeSatiri.EReceteNo)] = ("E-reçete no", 100),
            [nameof(ReceteListeSatiri.Hasta)] = ("Hasta", 160),
            [nameof(ReceteListeSatiri.Durum)] = ("Durum", 120),
            [nameof(ReceteListeSatiri.Zaman)] = ("Son işlem", 120),
            [nameof(ReceteListeSatiri.Aciklama)] = ("Açıklama", 300)
        };
        foreach (GridColumn sutun in _gorunum.Columns)
        {
            if (tanimlar.TryGetValue(sutun.FieldName, out var tanim))
            {
                sutun.Caption = tanim.Baslik;
                sutun.Width = tanim.Genislik;
            }
            else
            {
                sutun.Visible = false;
            }
        }
        tablo.SetBounds(16, 60, 828, 344);
        tablo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        var kapat = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.Cancel, Size = new Size(100, 32), Location = new Point(744, 416), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        Controls.AddRange([etiket, tablo, kapat]);
        CancelButton = kapat;
        if (acmaMetni is not null)
        {
            var ac = new SimpleButton { Text = acmaMetni, DialogResult = DialogResult.OK, Size = new Size(100, 32), Location = new Point(636, 416), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            Controls.Add(ac);
            AcceptButton = ac;
            tablo.DoubleClick += (_, _) =>
            {
                if (SecilenId is not null)
                {
                    DialogResult = DialogResult.OK;
                }
            };
        }
    }

    public Guid? SecilenId => (_gorunum.GetFocusedRow() as ReceteListeSatiri)?.Id;
}
