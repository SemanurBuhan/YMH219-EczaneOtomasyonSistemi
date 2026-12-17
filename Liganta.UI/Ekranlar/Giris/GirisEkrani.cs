using DevExpress.XtraEditors;
using Liganta.UI.Kaynaklar;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Giris;

public partial class GirisEkrani : XtraForm, IGirisGorunumu
{
    private readonly TemaYoneticisi? _tema;
    private readonly CancellationTokenSource _iptal = new();
    private GirisSunucusu? _sunucu;

    public GirisEkrani()
        : this(null)
    {
    }

    public GirisEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        if (!DesignMode)
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon;
            simgeResmi.EditValue = Simgeler.LigantaSimgesi();
        }
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public void SunucuBagla(GirisSunucusu sunucu)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
    }

    public void MesgulGoster(bool mesgul)
    {
        if (IsDisposed)
        {
            return;
        }
        girisDugmesi.Enabled = !mesgul;
        kullaniciKutusu.Enabled = !mesgul;
        parolaKutusu.Enabled = !mesgul;
        girisDugmesi.Text = mesgul ? "Giriş yapılıyor..." : "Giriş yap";
        if (!mesgul)
        {
            parolaKutusu.Focus();
        }
    }

    public void HataGoster(string mesaj)
    {
        if (IsDisposed)
        {
            return;
        }
        hataEtiketi.Text = mesaj;
    }

    public void HatayiTemizle()
    {
        if (IsDisposed)
        {
            return;
        }
        hataEtiketi.Text = string.Empty;
    }

    public void ParolayiTemizle()
    {
        if (IsDisposed)
        {
            return;
        }
        parolaKutusu.Text = string.Empty;
    }

    public void ParolayaOdaklan()
    {
        if (!IsDisposed)
        {
            parolaKutusu.Focus();
        }
    }

    public void KullaniciAdinaOdaklan()
    {
        if (!IsDisposed)
        {
            kullaniciKutusu.Focus();
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        CapsLockUyarisiniGuncelle();
        kullaniciKutusu.Focus();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        CapsLockUyarisiniGuncelle();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iptal.Cancel();
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
            _iptal.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        var palet = _tema.Etkin;
        AnaDugmeBicimi.Uygula(girisDugmesi, palet);
        hataEtiketi.Appearance.ForeColor = _tema.DurumRenginiGetir(DurumRengi.Risk).Yazi;
        hataEtiketi.Appearance.Options.UseForeColor = true;
        capsLockEtiketi.Appearance.ForeColor = _tema.DurumRenginiGetir(DurumRengi.Uyari).Yazi;
        capsLockEtiketi.Appearance.Options.UseForeColor = true;
        markaEtiketi.Appearance.ForeColor = palet.Baslik;
        markaEtiketi.Appearance.Options.UseForeColor = true;
        altBaslikEtiketi.Appearance.ForeColor = palet.IkincilMetin;
        altBaslikEtiketi.Appearance.Options.UseForeColor = true;
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void CapsLockUyarisiniGuncelle()
    {
        capsLockEtiketi.Text = IsKeyLocked(Keys.CapsLock)
            ? "Caps Lock açık.\nParolayı doğru yazmak için Caps Lock tuşuna basıp kapatın."
            : string.Empty;
    }

    private void TusBirakildi(object? gonderen, KeyEventArgs e) => CapsLockUyarisiniGuncelle();

    private async void GirisDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is null)
        {
            return;
        }
        var basarili = await _sunucu.GirisYapAsync(kullaniciKutusu.Text, parolaKutusu.Text, _iptal.Token);
        if (basarili && !IsDisposed)
        {
            parolaKutusu.Text = string.Empty;
            DialogResult = DialogResult.OK;
        }
    }
}
