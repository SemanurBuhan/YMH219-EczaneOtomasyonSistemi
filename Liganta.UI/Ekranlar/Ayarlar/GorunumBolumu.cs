using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class GorunumBolumu : UserControl
{
    private readonly TemaYoneticisi? _tema;
    private bool _kuruluyor;

    public GorunumBolumu()
        : this(null)
    {
    }

    public GorunumBolumu(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        if (_tema is not null)
        {
            _kuruluyor = true;
            aydinlikDugmesi.Checked = _tema.Secim == TemaSecimi.Aydinlik;
            karanlikDugmesi.Checked = _tema.Secim == TemaSecimi.Karanlik;
            sistemDugmesi.Checked = _tema.Secim == TemaSecimi.WindowsaUy;
            _kuruluyor = false;
            altBaslikEtiketi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            altBaslikEtiketi.Appearance.Options.UseForeColor = true;
            notEtiketi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
            notEtiketi.Appearance.Options.UseForeColor = true;
        }
    }

    private void SecimDegisti(object? gonderen, EventArgs e)
    {
        if (_kuruluyor || _tema is null || gonderen is not DevExpress.XtraEditors.CheckButton { Checked: true } dugme)
        {
            return;
        }
        var secim = dugme == aydinlikDugmesi ? TemaSecimi.Aydinlik : dugme == karanlikDugmesi ? TemaSecimi.Karanlik : TemaSecimi.WindowsaUy;
        _tema.SecimYap(secim);
    }
}
