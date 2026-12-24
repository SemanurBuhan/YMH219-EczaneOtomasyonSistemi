using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public sealed class ReceteListesiPenceresi : XtraForm
{
    private readonly GridView _gorunum = new();

    public ReceteListesiPenceresi(string baslik, string aciklama, IReadOnlyList<ReceteListeSatiri> satirlar, string? acmaMetni, bool aktarilabilir)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        ArgumentNullException.ThrowIfNull(satirlar);
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        ShowInTaskbar = false;

        var ic = Olcu.Ol(this, 16);
        var genislik = Olcu.Ol(this, 860);
        var etiket = new LabelControl { Text = aciklama, AutoSizeMode = LabelAutoSizeMode.None };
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
        _gorunum.OptionsBehavior.AutoPopulateColumns = false;
        _gorunum.OptionsView.ColumnAutoWidth = true;
        _gorunum.OptionsView.RowAutoHeight = true;
        var notlar = new DevExpress.XtraEditors.Repository.RepositoryItemMemoEdit { WordWrap = true };
        tablo.RepositoryItems.Add(notlar);
        var satirFontu = _gorunum.Appearance.Row.GetFont();
        foreach (var (alan, sutunBasligi, sabit) in new[]
        {
            (nameof(ReceteListeSatiri.EReceteNo), "E-reçete no", true),
            (nameof(ReceteListeSatiri.Hasta), "Hasta", false),
            (nameof(ReceteListeSatiri.Durum), "Durum", true),
            (nameof(ReceteListeSatiri.Zaman), "Son işlem", true),
            (nameof(ReceteListeSatiri.Aciklama), "Açıklama", false)
        })
        {
            var sutun = _gorunum.Columns.AddVisible(alan, sutunBasligi);
            var enGenis = satirlar.Select(s => Olcu.Genislik(alan switch
            {
                nameof(ReceteListeSatiri.EReceteNo) => s.EReceteNo,
                nameof(ReceteListeSatiri.Hasta) => s.Hasta,
                nameof(ReceteListeSatiri.Durum) => s.Durum,
                nameof(ReceteListeSatiri.Zaman) => s.Zaman,
                _ => string.Empty
            }, satirFontu)).DefaultIfEmpty(0).Max();
            var sutunGenisligi = Math.Max(enGenis, Olcu.Genislik(sutunBasligi, _gorunum.Appearance.HeaderPanel.GetFont())) + Olcu.Ol(this, 24);
            if (sabit)
            {
                sutun.MinWidth = sutunGenisligi;
                sutun.Width = sutunGenisligi;
                sutun.OptionsColumn.FixedWidth = true;
            }
            else
            {
                sutun.MinWidth = Olcu.Ol(this, 120);
                sutun.Width = alan == nameof(ReceteListeSatiri.Aciklama) ? Olcu.Ol(this, 320) : Math.Max(sutunGenisligi, Olcu.Ol(this, 160));
                sutun.ColumnEdit = notlar;
            }
        }
        tablo.DataSource = satirlar.ToList();
        var etiketYuk = Olcu.Yukseklik(aciklama, Olcu.Yazi(etiket), genislik);
        etiket.SetBounds(ic, ic, genislik, etiketYuk);
        var tabloY = ic + etiketYuk + Olcu.Ol(this, 8);
        var tabloYuk = Olcu.Ol(this, 340);
        tablo.SetBounds(ic, tabloY, genislik, tabloYuk);
        tablo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        var kapat = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        var dugmeY = tabloY + tabloYuk + Olcu.Ol(this, 12);
        var dugmeYuk = Olcu.DugmeYuksekligi(kapat);
        var kapatGen = Olcu.DugmeGenisligi(kapat);
        kapat.SetBounds(ic + genislik - kapatGen, dugmeY, kapatGen, dugmeYuk);
        ClientSize = new Size(genislik + 2 * ic, dugmeY + dugmeYuk + ic);
        Controls.AddRange([etiket, tablo, kapat]);
        CancelButton = kapat;
        if (aktarilabilir)
        {
            var aktarma = new DisaAktarmaCubugu { Tablo = tablo, EkranAdi = baslik, Dock = DockStyle.None, Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            aktarma.SetBounds(0, dugmeY + dugmeYuk - Olcu.Ol(this, 48), Olcu.Ol(this, 348), Olcu.Ol(this, 48));
            Controls.Add(aktarma);
        }
        if (acmaMetni is not null)
        {
            var ac = new SimpleButton { Text = acmaMetni, DialogResult = DialogResult.OK, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            var acGen = Olcu.DugmeGenisligi(ac);
            ac.SetBounds(kapat.Left - Olcu.Ol(this, 8) - acGen, kapat.Top, acGen, kapat.Height);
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
