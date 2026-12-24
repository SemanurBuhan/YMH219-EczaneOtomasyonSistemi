using Liganta.Core.Isler;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Kimlik;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class KullanicilarBolumu : UserControl, IKullanicilarGorunumu
{
    private readonly TemaYoneticisi? _tema;
    private IsTakipcisi? _isler;
    private KullanicilarSunucusu? _sunucu;
    private bool _yukleniyor;

    public KullanicilarBolumu()
        : this(null)
    {
    }

    public KullanicilarBolumu(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        var aktarma = new DisaAktarmaCubugu { Tablo = tablo, EkranAdi = "Kullanıcılar" };
        Controls.Add(aktarma);
        Controls.SetChildIndex(aktarma, Controls.IndexOf(altPaneli));
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public void SunucuBagla(KullanicilarSunucusu sunucu, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        ArgumentNullException.ThrowIfNull(isler);
        _sunucu = sunucu;
        _isler = isler;
    }

    public void SatirlariGoster(IReadOnlyList<KullaniciSatiri> satirlar, Guid? seciliId)
    {
        if (IsDisposed)
        {
            return;
        }
        _yukleniyor = true;
        try
        {
            tablo.DataSource = satirlar.ToList();
            for (var i = 0; i < gorunum.DataRowCount; i++)
            {
                if (gorunum.GetRow(i) is KullaniciSatiri satir && satir.Id == seciliId)
                {
                    gorunum.FocusedRowHandle = i;
                    break;
                }
            }
        }
        finally
        {
            _yukleniyor = false;
        }
    }

    public void YetkileriGoster(KullaniciSatiri? satir)
    {
        if (IsDisposed)
        {
            return;
        }
        yetkiListesi.SuspendLayout();
        foreach (Control eski in yetkiListesi.Controls)
        {
            eski.Dispose();
        }
        yetkiListesi.Controls.Clear();
        if (satir is null)
        {
            yetkiBasligi.Text = "Bir kullanıcı seçin";
        }
        else
        {
            yetkiBasligi.Text = $"{satir.Rol} rolünün yetkileri";
            var yetkiler = RolYetkileri.Yetkileri(satir.Kayit.Rol);
            foreach (var yetki in Enum.GetValues<Yetki>())
            {
                var kutu = new CheckEdit
                {
                    Text = RolYetkileri.YetkiAdi(yetki),
                    Checked = yetkiler.Contains(yetki),
                    Margin = new Padding(0, 0, Olcu.Ol(this, 12), Olcu.Ol(this, 4))
                };
                kutu.Properties.ReadOnly = true;
                kutu.Properties.AllowFocused = false;
                yetkiListesi.Controls.Add(kutu);
            }
        }
        YetkiKutulariniBoyutla();
        yetkiListesi.ResumeLayout(true);
    }

    private void YetkiKutulariniBoyutla()
    {
        var kullanilabilir = yetkiListesi.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
        var sutun = Math.Max(1, kullanilabilir / Olcu.Ol(this, 220));
        var genislik = Math.Max(Olcu.Ol(this, 120), kullanilabilir / sutun - Olcu.Ol(this, 12));
        foreach (Control kutu in yetkiListesi.Controls)
        {
            kutu.Width = genislik;
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (baslikPaneli is null)
        {
            return;
        }
        var metinGen = Math.Max(Olcu.Ol(this, 120), baslikPaneli.ClientSize.Width - yeniKullaniciDugmesi.Width - Olcu.Ol(this, 16));
        baslikEtiketi.Width = metinGen;
        baslikEtiketi.Height = Olcu.Yukseklik(baslikEtiketi, metinGen);
        altBaslikEtiketi.Width = metinGen;
        altBaslikEtiketi.Top = baslikEtiketi.Bottom;
        altBaslikEtiketi.Height = Olcu.Yukseklik(altBaslikEtiketi, metinGen);
        yeniKullaniciDugmesi.Left = baslikPaneli.ClientSize.Width - yeniKullaniciDugmesi.Width;
        var panelYuk = Math.Max(altBaslikEtiketi.Bottom, yeniKullaniciDugmesi.Bottom) + Olcu.Ol(this, 4);
        if (baslikPaneli.Height != panelYuk)
        {
            baslikPaneli.Height = panelYuk;
        }
    }

    public void DugmeleriAyarla(bool parolaSifirlanabilir, bool aktiflestirilebilir, bool silinebilir)
    {
        sifirlaDugmesi.Enabled = parolaSifirlanabilir;
        aktiflestirDugmesi.Visible = aktiflestirilebilir;
        silDugmesi.Enabled = silinebilir;
    }

    public void BildirimGoster(string mesaj, bool hata)
    {
        if (IsDisposed)
        {
            return;
        }
        bildirimEtiketi.Text = mesaj;
        bildirimEtiketi.Height = string.IsNullOrEmpty(mesaj) ? 0 : 38;
        bildirimEtiketi.Visible = !string.IsNullOrEmpty(mesaj);
        if (_tema is not null)
        {
            var renk = _tema.DurumRenginiGetir(hata ? DurumRengi.Risk : DurumRengi.Uygun);
            bildirimEtiketi.Appearance.BackColor = renk.Zemin;
            bildirimEtiketi.Appearance.ForeColor = renk.Yazi;
            bildirimEtiketi.Appearance.Options.UseBackColor = true;
            bildirimEtiketi.Appearance.Options.UseForeColor = true;
        }
    }

    public void MesgulGoster(bool mesgul)
    {
        if (!IsDisposed)
        {
            Enabled = !mesgul;
        }
    }

    public bool OnayIste(string metin, string onayMetni) => OnayPenceresi.Sor(FindForm(), metin, onayMetni);

    public void Yukle()
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(iptal => sunucu.YukleAsync(iptal), "yukle");
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            Yukle();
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
        AnaDugmeBicimi.Uygula(yeniKullaniciDugmesi, _tema.Etkin);
        altBaslikEtiketi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
        altBaslikEtiketi.Appearance.Options.UseForeColor = true;
        yetkiListesi.BackColor = Color.Transparent;
    }

    private void SeciliSatirDegisti(object? gonderen, DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs e)
    {
        if (!_yukleniyor)
        {
            _sunucu?.SecimDegisti(gorunum.GetRow(e.FocusedRowHandle) as KullaniciSatiri);
        }
    }

    private void SatirHucresiBoyaniyor(object? gonderen, RowCellStyleEventArgs e)
    {
        if (_tema is not null && gorunum.GetRow(e.RowHandle) is KullaniciSatiri { Kayit.Aktif: false })
        {
            e.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
        }
    }

    private void YeniKullaniciTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(iptal => sunucu.EkleAsync(iptal), "YeniKullaniciTiklandi");
        }
    }

    private void SifirlaTiklandi(object? gonderen, EventArgs e) => _sunucu?.ParolaSifirla();

    private void AktiflestirTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(iptal => sunucu.AktiflestirAsync(iptal), "AktiflestirTiklandi");
        }
    }

    private void SilTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(iptal => sunucu.SilAsync(iptal), "SilTiklandi");
        }
    }
}
