using Liganta.UI.Ekranlar.MalKabul;
using Liganta.UI.Menu;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.SiparisVeAlim;

public partial class SiparisVeAlimEkrani : UserControl, IEkranKisayollari
{
    private MalKabulEkrani? _malKabul;

    private readonly TemaYoneticisi? _tema;

    public SiparisVeAlimEkrani()
        : this(null)
    {
    }

    public SiparisVeAlimEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        var palet = _tema.Etkin;
        sekmeCizgisi.Appearance.BackColor = palet.AnaDugme;
        sekmeCizgisi.Appearance.Options.UseBackColor = true;
        sekmeAyiraci.Appearance.BackColor = palet.Cizgi;
        sekmeAyiraci.Appearance.Options.UseBackColor = true;
        sekmeBasligi.Appearance.ForeColor = palet.Baslik;
        sekmeBasligi.Appearance.Options.UseForeColor = true;
    }

    public void MalKabulBagla(MalKabulEkrani malKabul)
    {
        ArgumentNullException.ThrowIfNull(malKabul);
        _malKabul = malKabul;
        malKabul.SekmeIciGorunumunuAyarla();
        malKabul.Dock = DockStyle.Fill;
        sekmeMalKabul.Controls.Add(malKabul);
    }

    public void MalKabulSekmesiniAc()
    {
        _malKabul?.OkutmayaOdaklan();
    }

    public bool KisayolIsle(Keys tus) => _malKabul?.KisayolIsle(tus) == true;
}
