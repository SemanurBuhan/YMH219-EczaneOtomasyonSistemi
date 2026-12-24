using Liganta.UI.Pencere;
using Liganta.UI.Uygulama;
using Liganta.Core.Isler;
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
    private readonly PencereCercevesi _cerceve;
    private readonly IsTakipcisi _isler;
    private readonly List<GirisKutucuguDenetimi> _kutucuklar = [];
    private readonly Dictionary<string, LabelControl> _kurulumHatalari = [];
    private GirisSunucusu? _sunucu;
    private GirisKutucugu? _seciliKisi;
    private readonly IlkAcilisSecimi _secim = new() { Visible = false };
    private readonly SimpleButton _geriDugmesi = new() { Text = "Geri", TabIndex = 25 };
    private bool _kurulumModu;
    private bool _secimModu;

    public GirisEkrani()
        : this(null)
    {
    }

    public GirisEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        _isler = FormIsleri.Bagla(this, "Giriş");
        _cerceve = new PencereCercevesi(this, sagPanel);
        _cerceve.GecirgenYap(solPanel);
        _cerceve.GecirgenYap(sagPanel);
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
            simgeResmi.SizeChanged += (_, _) => AmblemiCiz();
            AmblemiCiz();
            surumEtiketi.Text = $"Sürüm {SurumMetni()}";
        }
        KurulumGeriDugmesiniEkle();
        sagPanel.Controls.Add(_secim);
        _secim.YeniEczaneSecildi += (_, _) => _sunucu?.YeniEczaneSec();
        _secim.OrnekVeriSecildi += (_, _) => OrnekVeriSecildi();
        _secim.SizeChanged += (_, _) => DuzeniOrtala();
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

    private void AmblemiCiz()
    {
        if (simgeResmi.Width < 8)
        {
            return;
        }
        var eski = simgeResmi.EditValue as Image;
        simgeResmi.EditValue = Simgeler.CerceveliAmblem(simgeResmi.Width);
        eski?.Dispose();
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
        _secimModu = false;
        _secim.Visible = false;
        girisDuzeni.Visible = false;
        kurulumDuzeni.Visible = true;
        _cerceve.IstemciYuksekliginiAyarla((int)Math.Round(720 * DeviceDpi / 96f));
        CenterToScreen();
        eczaneAdiKutusu.Focus();
    }

    public void SecimiGoster()
    {
        if (IsDisposed)
        {
            return;
        }
        _kurulumModu = false;
        _secimModu = true;
        girisDuzeni.Visible = false;
        kurulumDuzeni.Visible = false;
        _secim.PaletiUygula(_tema?.Etkin ?? TemaPaleti.Aydinlik);
        _secim.MesajGoster(string.Empty, DurumRengi.Bilgi);
        _secim.MesgulGoster(false);
        _secim.Visible = true;
        DuzeniOrtala();
    }

    public void GirisiGoster(string altBaslik)
    {
        if (IsDisposed)
        {
            return;
        }
        _kurulumModu = false;
        _secimModu = false;
        _secim.Visible = false;
        kurulumDuzeni.Visible = false;
        altBaslikEtiketi.Text = altBaslik;
        girisDuzeni.Visible = true;
        DuzeniOrtala();
    }

    public void OrnekVeriDurumuGoster(string mesaj, bool mesgul, bool hata)
    {
        if (IsDisposed)
        {
            return;
        }
        _secim.MesgulGoster(mesgul);
        _secim.MesajGoster(mesaj, hata ? DurumRengi.Risk : DurumRengi.Bilgi);
    }

    private void OrnekVeriSecildi()
    {
        if (_sunucu is { } sunucu)
        {
            _isler.Baslat(iptal => sunucu.OrnekVerileriYukleAsync(iptal), "ornek-veri");
        }
    }

    private void KurulumGeriDugmesiniEkle()
    {
        var satir = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            Size = kurulumDugmesi.Size,
            Margin = kurulumDugmesi.Margin
        };
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72F));
        satir.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        kurulumDuzeni.Controls.Remove(kurulumDugmesi);
        _geriDugmesi.Dock = DockStyle.Fill;
        _geriDugmesi.Margin = new Padding(0, 0, 8, 0);
        _geriDugmesi.Click += (_, _) => _sunucu?.SecimeDon();
        kurulumDugmesi.Dock = DockStyle.Fill;
        kurulumDugmesi.Margin = Padding.Empty;
        satir.Controls.Add(_geriDugmesi, 0, 0);
        satir.Controls.Add(kurulumDugmesi, 1, 0);
        kurulumDuzeni.Controls.Add(satir, 0, 24);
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

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        CapsLockUyarisiniGuncelle();
        if (_sunucu is { } sunucu && !DesignMode)
        {
            _isler.Baslat(iptal => sunucu.YukleAsync(iptal), "yukle");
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
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void DuzeniOrtala()
    {
        Control etkin = _secimModu ? _secim : _kurulumModu ? kurulumDuzeni : girisDuzeni;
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
        _secim.PaletiUygula(palet);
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
        _cerceve.RenkleriAyarla(palet.SayfaZemini, palet.Metin, palet.KaranlikMi);
        sagPanel.Appearance.BackColor = palet.SayfaZemini;
        sagPanel.Appearance.Options.UseBackColor = true;
        girisDuzeni.BackColor = palet.SayfaZemini;
        kurulumDuzeni.BackColor = palet.SayfaZemini;
        kutucukListesi.BackColor = palet.SayfaZemini;
        var beyaz = Color.FromArgb(0xF4, 0xF8, 0xF6);
        var ikincil = Color.FromArgb(0xBD, 0xD0, 0xC9);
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

    private void GirisDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is not { } sunucu || !girisDugmesi.Enabled)
        {
            return;
        }
        var kullaniciAdi = _seciliKisi?.KullaniciAdi ?? kullaniciKutusu.Text;
        var parola = parolaKutusu.Text;
        _isler.Baslat(async iptal =>
        {
            var basarili = await sunucu.GirisYapAsync(kullaniciAdi, parola, iptal);
            if (basarili && !IsDisposed)
            {
                parolaKutusu.Text = string.Empty;
                DialogResult = DialogResult.OK;
            }
        }, "giris");
    }

    private void KurulumDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is not { } sunucu || !_kurulumModu)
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
        _isler.Baslat(async iptal =>
        {
            var basarili = await sunucu.KurAsync(bilgi, iptal);
            if (basarili && !IsDisposed)
            {
                kurulumParolaKutusu.Text = string.Empty;
                kurulumParolaTekrarKutusu.Text = string.Empty;
                DialogResult = DialogResult.OK;
            }
        }, "kurulum");
    }
}
