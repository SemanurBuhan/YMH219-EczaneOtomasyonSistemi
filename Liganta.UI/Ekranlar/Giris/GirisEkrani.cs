using DevExpress.XtraEditors;
using Liganta.Core.Dogrulama;
using Liganta.Core.Eczane;
using Liganta.Core.Kimlik;
using Liganta.UI.Kaynaklar;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Giris;

public partial class GirisEkrani : XtraForm, IGirisGorunumu
{
    private const int EnFazlaKutucuk = 6;

    private readonly TemaYoneticisi? _tema;
    private readonly CancellationTokenSource _iptal = new();
    private readonly List<GirisKutucuguDenetimi> _kutucuklar = [];
    private readonly Dictionary<string, LabelControl> _kurulumHatalari = [];
    private GirisSunucusu? _sunucu;
    private GirisKutucugu? _seciliKisi;
    private bool _kurulumModu;

    public GirisEkrani()
        : this(null)
    {
    }

    public GirisEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        _kurulumHatalari[EczaneBilgisi.AdAlani] = eczaneAdiHatasi;
        _kurulumHatalari[EczaneBilgisi.IlAlani] = ilHatasi;
        _kurulumHatalari[EczaneBilgisi.IlceAlani] = ilceHatasi;
        _kurulumHatalari[KullaniciAlanlari.AdSoyad] = adSoyadHatasi;
        _kurulumHatalari[KullaniciAlanlari.KullaniciAdi] = kullaniciAdiHatasi;
        _kurulumHatalari[KullaniciAlanlari.Parola] = parolaHatasi;
        _kurulumHatalari[KullaniciAlanlari.ParolaTekrar] = parolaTekrarHatasi;
        _kurulumHatalari[DogrulamaSonucu.GenelAlan] = kurulumGenelHata;
        if (!DesignMode)
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon;
            simgeResmi.EditValue = Simgeler.LigantaSimgesi(48);
            surumEtiketi.Text = $"Sürüm {SurumMetni()}";
        }
        sagPanel.Resize += (_, _) => DuzeniOrtala();
        girisDuzeni.SizeChanged += (_, _) => DuzeniOrtala();
        kurulumDuzeni.SizeChanged += (_, _) => DuzeniOrtala();
        girisDuzeni.VisibleChanged += (_, _) => DuzeniOrtala();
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
        girisDugmesi.Text = mesgul ? "Giriş yapılıyor..." : (_seciliKisi?.GirisDugmesiMetni ?? "Giriş yap");
        if (!mesgul && parolaKutusu.Visible)
        {
            parolaKutusu.Focus();
        }
    }

    public void HataGoster(string mesaj)
    {
        if (!IsDisposed)
        {
            hataEtiketi.Text = mesaj;
        }
    }

    public void HatayiTemizle()
    {
        if (!IsDisposed)
        {
            hataEtiketi.Text = string.Empty;
        }
    }

    public void ParolayiTemizle()
    {
        if (!IsDisposed)
        {
            parolaKutusu.Text = string.Empty;
        }
    }

    public void ParolayaOdaklan()
    {
        if (!IsDisposed && parolaKutusu.Visible)
        {
            parolaKutusu.Focus();
        }
    }

    public void KullaniciAdinaOdaklan()
    {
        if (!IsDisposed && kullaniciKutusu.Visible)
        {
            kullaniciKutusu.Focus();
        }
    }

    public void EczaneGoster(string eczaneMetni)
    {
        if (!IsDisposed)
        {
            eczaneEtiketi.Text = eczaneMetni;
        }
    }

    public void SolPaneliGoster(string selam, string isSayisiMetni, IReadOnlyList<string> maddeler)
    {
        if (IsDisposed)
        {
            return;
        }
        selamEtiketi.Text = $"{selam}{Environment.NewLine}{isSayisiMetni}";
        maddeEtiketi.Text = string.Join(Environment.NewLine, maddeler.Select(m => $"\u2022  {m}"));
    }

    public void KutucuklariGoster(IReadOnlyList<GirisKutucugu> kutucuklar)
    {
        if (IsDisposed)
        {
            return;
        }
        foreach (var eski in _kutucuklar)
        {
            kutucukListesi.Controls.Remove(eski);
            eski.Dispose();
        }
        _kutucuklar.Clear();

        var fazla = kutucuklar.Count > EnFazlaKutucuk;
        foreach (var kisi in fazla ? kutucuklar.Take(EnFazlaKutucuk - 1) : kutucuklar)
        {
            KutucukEkle(kisi.BasHarfler, kisi.IlkAd, kisi.KilitliMi ? $"{kisi.RolAdi}, kilitli" : kisi.RolAdi, kisi);
        }
        if (fazla)
        {
            KutucukEkle("+", "Başka", "kullanıcı", null);
        }
        if (kutucuklar.Count == 0)
        {
            BaskaKullaniciSec();
        }
    }

    public void KurulumuGoster()
    {
        if (IsDisposed)
        {
            return;
        }
        _kurulumModu = true;
        girisDuzeni.Visible = false;
        kurulumDuzeni.Visible = true;
        ClientSize = new Size(ClientSize.Width, (int)Math.Round(720 * DeviceDpi / 96f));
        CenterToScreen();
        eczaneAdiKutusu.Focus();
    }

    public void KurulumHatalariniTemizle()
    {
        foreach (var etiket in _kurulumHatalari.Values)
        {
            etiket.Text = string.Empty;
        }
    }

    public void KurulumHatasiGoster(string alan, string mesaj)
    {
        if (!IsDisposed && _kurulumHatalari.TryGetValue(alan, out var etiket))
        {
            etiket.Text = mesaj;
        }
    }

    public void KurulumMesgulGoster(bool mesgul)
    {
        if (IsDisposed)
        {
            return;
        }
        kurulumDuzeni.Enabled = !mesgul;
        kurulumDugmesi.Text = mesgul ? "Kuruluyor..." : "Kurulumu tamamla";
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        CapsLockUyarisiniGuncelle();
        if (_sunucu is not null && !DesignMode)
        {
            await _sunucu.YukleAsync(_iptal.Token);
        }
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

    private void DuzeniOrtala()
    {
        TableLayoutPanel etkin = _kurulumModu ? kurulumDuzeni : girisDuzeni;
        var x = Math.Max(0, (sagPanel.ClientSize.Width - etkin.Width) / 2);
        var y = Math.Max(0, (sagPanel.ClientSize.Height - etkin.Height) / 2);
        etkin.Location = new Point(x, y);
    }

    private static string SurumMetni()
    {
        var surum = typeof(GirisEkrani).Assembly.GetName().Version;
        return surum is null ? "0.1" : $"{surum.Major}.{surum.Minor}.{surum.Build}";
    }

    private void KutucukEkle(string basHarfler, string ad, string alt, GirisKutucugu? kisi)
    {
        var kutucuk = new GirisKutucuguDenetimi
        {
            BasHarfler = basHarfler,
            Ad = ad,
            Alt = alt,
            Veri = kisi,
            Font = Font,
            Margin = new Padding(0, 0, 14, 14)
        };
        kutucuk.PaletiUygula(_tema?.Etkin ?? TemaPaleti.Aydinlik);
        kutucuk.Click += KutucukTiklandi;
        _kutucuklar.Add(kutucuk);
        kutucukListesi.Controls.Add(kutucuk);
    }

    private void KutucukTiklandi(object? gonderen, EventArgs e)
    {
        if (gonderen is not GirisKutucuguDenetimi kutucuk)
        {
            return;
        }
        foreach (var digeri in _kutucuklar)
        {
            digeri.Secili = ReferenceEquals(digeri, kutucuk);
        }
        HatayiTemizle();
        ParolayiTemizle();
        if (kutucuk.Veri is GirisKutucugu kisi)
        {
            _seciliKisi = kisi;
            kullaniciKutusu.Visible = false;
            girisParolaEtiketi.Visible = true;
            parolaKutusu.Visible = true;
            girisDugmesi.Visible = true;
            girisDugmesi.Text = kisi.GirisDugmesiMetni;
            parolaKutusu.Focus();
        }
        else
        {
            BaskaKullaniciSec();
        }
    }

    private void BaskaKullaniciSec()
    {
        _seciliKisi = null;
        kullaniciKutusu.Visible = true;
        girisParolaEtiketi.Visible = true;
        parolaKutusu.Visible = true;
        girisDugmesi.Visible = true;
        girisDugmesi.Text = "Giriş yap";
        kullaniciKutusu.Focus();
    }

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        var palet = _tema.Etkin;
        AnaDugmeBicimi.Uygula(girisDugmesi, palet);
        AnaDugmeBicimi.Uygula(kurulumDugmesi, palet);
        var risk = _tema.DurumRenginiGetir(DurumRengi.Risk).Yazi;
        foreach (var etiket in _kurulumHatalari.Values.Append(hataEtiketi))
        {
            etiket.Appearance.ForeColor = risk;
            etiket.Appearance.Options.UseForeColor = true;
        }
        capsLockEtiketi.Appearance.ForeColor = _tema.DurumRenginiGetir(DurumRengi.Uyari).Yazi;
        capsLockEtiketi.Appearance.Options.UseForeColor = true;
        solPanel.Appearance.BackColor = palet.MenuZemini;
        solPanel.Appearance.Options.UseBackColor = true;
        sagPanel.Appearance.BackColor = palet.SayfaZemini;
        sagPanel.Appearance.Options.UseBackColor = true;
        girisDuzeni.BackColor = palet.SayfaZemini;
        kurulumDuzeni.BackColor = palet.SayfaZemini;
        kutucukListesi.BackColor = palet.SayfaZemini;
        var beyaz = Color.White;
        var ikincil = Color.FromArgb(0x9F, 0xB9, 0xB1);
        markaEtiketi.Appearance.ForeColor = beyaz;
        selamEtiketi.Appearance.ForeColor = beyaz;
        maddeEtiketi.Appearance.ForeColor = Color.FromArgb(0xD5, 0xE3, 0xDE);
        eczaneEtiketi.Appearance.ForeColor = ikincil;
        surumEtiketi.Appearance.ForeColor = ikincil;
        foreach (var etiket in new[] { markaEtiketi, selamEtiketi, maddeEtiketi, eczaneEtiketi, surumEtiketi })
        {
            etiket.Appearance.Options.UseForeColor = true;
        }
        foreach (var etiket in new[] { baslikEtiketi, kurulumBasligi })
        {
            etiket.Appearance.ForeColor = palet.Baslik;
            etiket.Appearance.Options.UseForeColor = true;
        }
        foreach (var etiket in new[] { altBaslikEtiketi, kurulumAltBasligi })
        {
            etiket.Appearance.ForeColor = palet.IkincilMetin;
            etiket.Appearance.Options.UseForeColor = true;
        }
        foreach (var kutucuk in _kutucuklar)
        {
            kutucuk.PaletiUygula(palet);
        }
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void CapsLockUyarisiniGuncelle()
    {
        capsLockEtiketi.Text = IsKeyLocked(Keys.CapsLock)
            ? "Caps Lock açık. Parolayı doğru yazmak için Caps Lock tuşuna basıp kapatın."
            : string.Empty;
    }

    private void TusBirakildi(object? gonderen, KeyEventArgs e) => CapsLockUyarisiniGuncelle();

    private void ParolaTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            GirisDugmesiTiklandi(this, EventArgs.Empty);
        }
    }

    private async void GirisDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is null || !girisDugmesi.Enabled)
        {
            return;
        }
        var kullaniciAdi = _seciliKisi?.KullaniciAdi ?? kullaniciKutusu.Text;
        var basarili = await _sunucu.GirisYapAsync(kullaniciAdi, parolaKutusu.Text, _iptal.Token);
        if (basarili && !IsDisposed)
        {
            parolaKutusu.Text = string.Empty;
            DialogResult = DialogResult.OK;
        }
    }

    private async void KurulumDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is null || !_kurulumModu)
        {
            return;
        }
        var bilgi = new IlkKurulumBilgisi(
            eczaneAdiKutusu.Text,
            ilKutusu.Text,
            ilceKutusu.Text,
            adSoyadKutusu.Text,
            kurulumKullaniciKutusu.Text,
            kurulumParolaKutusu.Text,
            kurulumParolaTekrarKutusu.Text);
        var basarili = await _sunucu.KurAsync(bilgi, _iptal.Token);
        if (basarili && !IsDisposed)
        {
            kurulumParolaKutusu.Text = string.Empty;
            kurulumParolaTekrarKutusu.Text = string.Empty;
            DialogResult = DialogResult.OK;
        }
    }
}
