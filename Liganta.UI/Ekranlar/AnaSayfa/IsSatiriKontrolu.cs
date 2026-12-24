using Liganta.Core.AnaSayfa;
using Liganta.UI.Ortak;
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

    public void Doldur(BaslangicAdimi adim, TemaPaleti palet)
    {
        ArgumentNullException.ThrowIfNull(adim);
        ArgumentNullException.ThrowIfNull(palet);
        baslikEtiketi.Text = adim.Baslik;
        aciklamaEtiketi.Text = adim.Aciklama;
        baglantiEtiketi.Text = adim.Tamam ? "Tamam" : adim.BaglantiMetni;
        baglantiEtiketi.Enabled = !adim.Tamam;
        onemSeridi.Appearance.BackColor = palet.Durum(adim.Tamam ? DurumRengi.Uygun : DurumRengi.Bilgi).Yazi;
        onemSeridi.Appearance.Options.UseBackColor = true;
        baglantiEtiketi.Appearance.ForeColor = adim.Tamam ? palet.Durum(DurumRengi.Uygun).Yazi : palet.Baglanti;
        baglantiEtiketi.Appearance.Options.UseForeColor = true;
    }

    public void GenisligiAyarla(int genislik)
    {
        var baglantiGen = Olcu.Genislik(baglantiEtiketi) + Olcu.Ol(this, 24);
        baglantiEtiketi.Width = baglantiGen;
        var icerikGen = Math.Max(Olcu.Ol(this, 80), genislik - onemSeridi.Width - baglantiGen - icerikPaneli.Padding.Horizontal);
        var baslikYuk = Olcu.Yukseklik(baslikEtiketi, icerikGen);
        baslikEtiketi.Height = baslikYuk + Olcu.Ol(this, 4);
        var aciklamaYuk = Olcu.Yukseklik(aciklamaEtiketi, icerikGen);
        Size = new Size(genislik, icerikPaneli.Padding.Vertical + baslikEtiketi.Height + aciklamaYuk + Olcu.Ol(this, 4));
    }

    private void BaglantiTiklandi(object? gonderen, EventArgs e) => BaglantiTikladi?.Invoke(this, EventArgs.Empty);
}
