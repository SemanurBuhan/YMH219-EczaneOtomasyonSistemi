using Liganta.UI.Ekranlar.MalKabul;
using Liganta.UI.Menu;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.SiparisVeAlim;

public partial class SiparisVeAlimEkrani : UserControl, IEkranKisayollari
{
    private MalKabulEkrani? _malKabul;
    private Func<Control>? _oneriFabrikasi;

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
        var oneriAcik = sekmeler.SelectedTabPage == sekmeOneri;
        SekmeRenkle(sekmeBasligi, sekmeCizgisi, !oneriAcik, palet);
        SekmeRenkle(oneriBasligi, oneriCizgisi, oneriAcik, palet);
        sekmeAyiraci.Appearance.BackColor = palet.Cizgi;
        sekmeAyiraci.Appearance.Options.UseBackColor = true;
    }

    private static void SekmeRenkle(DevExpress.XtraEditors.LabelControl baslik, DevExpress.XtraEditors.PanelControl cizgi, bool secili, TemaPaleti palet)
    {
        baslik.Appearance.ForeColor = secili ? palet.Baslik : palet.IkincilMetin;
        baslik.Appearance.Options.UseForeColor = true;
        baslik.Appearance.FontStyleDelta = secili ? FontStyle.Bold : FontStyle.Regular;
        cizgi.Appearance.BackColor = secili ? palet.AnaDugme : Color.Transparent;
        cizgi.Appearance.Options.UseBackColor = true;
        cizgi.Visible = secili;
    }

    public void OneriBagla(Func<Control> fabrika)
    {
        ArgumentNullException.ThrowIfNull(fabrika);
        _oneriFabrikasi = fabrika;
        oneriOgesi.Visible = true;
    }

    private void MalKabulSekmesiTiklandi(object? gonderen, EventArgs e)
    {
        sekmeler.SelectedTabPage = sekmeMalKabul;
        RenkleriUygula();
        MalKabulSekmesiniAc();
    }

    private void OneriSekmesiTiklandi(object? gonderen, EventArgs e) => OneriyiAc();

    public void OneriyiAc()
    {
        if (_oneriFabrikasi is not { } fabrika)
        {
            return;
        }
        foreach (var eski in sekmeOneri.Controls.Cast<Control>().ToList())
        {
            eski.Dispose();
        }
        var bolum = fabrika();
        bolum.Dock = DockStyle.Fill;
        sekmeOneri.Controls.Add(bolum);
        sekmeler.SelectedTabPage = sekmeOneri;
        RenkleriUygula();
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

    public bool KisayolIsle(Keys tus) => sekmeler.SelectedTabPage == sekmeMalKabul && _malKabul?.KisayolIsle(tus) == true;
}
