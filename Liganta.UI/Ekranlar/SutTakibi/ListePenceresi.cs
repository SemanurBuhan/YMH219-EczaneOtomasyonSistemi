using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class ListePenceresi : XtraForm
{
    private readonly LabelControl _aciklama = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private readonly GridControl _tablo = new();
    private readonly GridView _gorunum = new();
    private readonly DisaAktarmaCubugu? _aktarma;
    private readonly SimpleButton _kapat = new() { Text = "Kapat", DialogResult = DialogResult.OK };

    public ListePenceresi(string baslik, string aciklama, object satirlar, IReadOnlyList<TabloSutunu> sutunlar, bool aktarilabilir)
    {
        ArgumentNullException.ThrowIfNull(satirlar);
        ArgumentNullException.ThrowIfNull(sutunlar);
        Text = baslik;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowIcon = false;
        ShowInTaskbar = false;
        _aciklama.Text = aciklama;
        _aciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        TabloSutunlari.Kur(_gorunum, sutunlar);
        _tablo.DataSource = satirlar;
        CancelButton = AcceptButton = _kapat;
        Controls.AddRange([_aciklama, _tablo, _kapat]);
        if (aktarilabilir)
        {
            _aktarma = new DisaAktarmaCubugu { Tablo = _tablo, EkranAdi = baslik, Dock = DockStyle.None };
            Controls.Add(_aktarma);
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var calisma = Screen.FromControl(Owner ?? this).WorkingArea;
        var enAzTablo = TabloSutunlari.BolunmeyenGenislikleriAyarla(_gorunum) + Olcu.Ol(this, 60);
        var istenen = Math.Max(Olcu.Ol(this, 860), enAzTablo);
        ClientSize = new Size(Math.Min(istenen, calisma.Width - Olcu.Ol(this, 40)), Math.Min(Olcu.Ol(this, 520), calisma.Height - Olcu.Ol(this, 80)));
        MinimumSize = new Size(Olcu.Ol(this, 420), Olcu.Ol(this, 320));
        _gorunum.OptionsView.ColumnAutoWidth = ClientSize.Width >= enAzTablo;
        Yerlestir();
        CenterToParent();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Yerlestir();
    }

    private void Yerlestir()
    {
        var kenar = Olcu.Ol(this, 16);
        var genislik = ClientSize.Width - 2 * kenar;
        var aciklamaYuk = Olcu.Yukseklik(_aciklama, genislik);
        _aciklama.SetBounds(kenar, kenar, genislik, aciklamaYuk);
        var dugmeGen = Olcu.DugmeGenisligi(_kapat);
        var dugmeYuk = Olcu.DugmeYuksekligi(_kapat);
        var tabloUst = kenar + aciklamaYuk + Olcu.Ol(this, 8);
        var dugmeUst = ClientSize.Height - kenar - dugmeYuk;
        _tablo.SetBounds(kenar, tabloUst, genislik, Math.Max(Olcu.Ol(this, 80), dugmeUst - Olcu.Ol(this, 10) - tabloUst));
        _aktarma?.SetBounds(kenar, dugmeUst + dugmeYuk - Olcu.Ol(this, 48), genislik - dugmeGen - Olcu.Ol(this, 8), Olcu.Ol(this, 48));
        _kapat.SetBounds(kenar + genislik - dugmeGen, dugmeUst, dugmeGen, dugmeYuk);
    }
}
