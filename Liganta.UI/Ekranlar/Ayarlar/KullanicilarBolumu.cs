using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Kimlik;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Ayarlar;

public partial class KullanicilarBolumu : UserControl, IKullanicilarGorunumu
{
    private readonly TemaYoneticisi? _tema;
    private readonly CancellationTokenSource _iptal = new();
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
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public void SunucuBagla(KullanicilarSunucusu sunucu)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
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
                    Width = 280,
                    Margin = new Padding(0, 0, 12, 4)
                };
                kutu.Properties.ReadOnly = true;
                kutu.Properties.AllowFocused = false;
                yetkiListesi.Controls.Add(kutu);
            }
        }
        yetkiListesi.ResumeLayout(true);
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

    public async Task YukleAsync()
    {
        if (_sunucu is not null)
        {
            await _sunucu.YukleAsync(_iptal.Token);
        }
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            await YukleAsync();
        }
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

    private async void YeniKullaniciTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is not null)
        {
            await _sunucu.EkleAsync(_iptal.Token);
        }
    }

    private void SifirlaTiklandi(object? gonderen, EventArgs e) => _sunucu?.ParolaSifirla();

    private async void AktiflestirTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is not null)
        {
            await _sunucu.AktiflestirAsync(_iptal.Token);
        }
    }

    private async void SilTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is not null)
        {
            await _sunucu.SilAsync(_iptal.Token);
        }
    }
}
