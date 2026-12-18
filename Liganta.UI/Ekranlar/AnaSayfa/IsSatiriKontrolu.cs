using Liganta.Core.AnaSayfa;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.AnaSayfa;

public partial class IsSatiriKontrolu : UserControl
{
    public IsSatiriKontrolu()
    {
        InitializeComponent();
    }

    public IlgilenilecekIs? Is { get; private set; }

    public event EventHandler? BaglantiTikladi;

    public void Doldur(IlgilenilecekIs isBilgisi, TemaPaleti palet)
    {
        ArgumentNullException.ThrowIfNull(isBilgisi);
        ArgumentNullException.ThrowIfNull(palet);
        Is = isBilgisi;
        baslikEtiketi.Text = isBilgisi.Baslik;
        aciklamaEtiketi.Text = isBilgisi.Aciklama;
        baglantiEtiketi.Text = isBilgisi.BaglantiMetni;
        var onem = isBilgisi.Onem switch
        {
            IsOnemi.Yuksek => DurumRengi.Risk,
            IsOnemi.Orta => DurumRengi.Uyari,
            _ => DurumRengi.Bilgi
        };
        onemSeridi.Appearance.BackColor = palet.Durum(onem).Yazi;
        onemSeridi.Appearance.Options.UseBackColor = true;
        baglantiEtiketi.Appearance.ForeColor = palet.Baglanti;
        baglantiEtiketi.Appearance.Options.UseForeColor = true;
    }

    private void BaglantiTiklandi(object? gonderen, EventArgs e) => BaglantiTikladi?.Invoke(this, EventArgs.Empty);
}
