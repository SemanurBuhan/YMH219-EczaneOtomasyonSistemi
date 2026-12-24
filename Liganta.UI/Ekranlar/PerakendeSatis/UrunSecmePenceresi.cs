using DevExpress.XtraEditors;
using Liganta.UI.Pencere;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.PerakendeSatis;

public partial class UrunSecmePenceresi : XtraForm
{
    public UrunSecmePenceresi()
        : this(null, [])
    {
    }

    public UrunSecmePenceresi(TemaYoneticisi? tema, IReadOnlyList<UrunSecenegi> secenekler)
    {
        ArgumentNullException.ThrowIfNull(secenekler);
        InitializeComponent();
        DiyalogCercevesi.Uygula(this, duzen, tema);
        if (tema is not null)
        {
            AnaDugmeBicimi.Uygula(secDugmesi, tema.Etkin);
        }
        tablo.DataSource = secenekler.ToList();
    }

    public Guid? SecilenUrunId { get; private set; }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ParaSutunlari.Sigdir(gorunum);
        tablo.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void Sec()
    {
        if (gorunum.GetFocusedRow() is UrunSecenegi secenek)
        {
            SecilenUrunId = secenek.UrunId;
            DialogResult = DialogResult.OK;
        }
    }

    private void SecDugmesiTiklandi(object? gonderen, EventArgs e) => Sec();

    private void SatirCiftTiklandi(object? gonderen, EventArgs e) => Sec();

    private void SatirTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            Sec();
        }
    }
}
