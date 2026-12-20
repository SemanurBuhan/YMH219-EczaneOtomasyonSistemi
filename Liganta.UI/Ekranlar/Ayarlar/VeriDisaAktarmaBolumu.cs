using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class VeriDisaAktarmaBolumu : UserControl
{
    private readonly TemaYoneticisi _tema;
    private readonly IVeriDisaAktarmaServisi _servis;
    private readonly SemaphoreSlim _kilit;
    private readonly IsTakipcisi _isler;
    private readonly LabelControl _baslik = new() { Text = "Verilerim" };
    private readonly LabelControl _aciklama = new();
    private readonly SimpleButton _aktar = new() { Text = "Tüm veriyi dışa aktar" };
    private readonly LabelControl _sonuc = new();

    public VeriDisaAktarmaBolumu(TemaYoneticisi tema, IVeriDisaAktarmaServisi servis, SemaphoreSlim kilit, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(servis);
        ArgumentNullException.ThrowIfNull(kilit);
        ArgumentNullException.ThrowIfNull(isler);
        _tema = tema;
        _servis = servis;
        _kilit = kilit;
        _isler = isler;
        Name = "VeriDisaAktarmaBolumu";
        Size = new Size(800, 400);

        _baslik.Appearance.Font = new Font("Segoe UI Variable Display", 14F, FontStyle.Bold);
        _baslik.Appearance.Options.UseFont = true;
        _baslik.Location = new Point(24, 20);
        _aciklama.AutoSizeMode = LabelAutoSizeMode.None;
        _aciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _aciklama.Text = "Eczanenizin bütün kayıtları sizindir. Tek bir ZIP dosyasında her tablo ayrı bir CSV olarak, ücretsiz ve istediğiniz zaman alınır. Parola özetleri dosyaya konmaz; hasta T.C. numaraları açık yazılır, dosyayı güvenli yerde saklayın.";
        _aciklama.SetBounds(24, 56, 640, 70);
        _aktar.SetBounds(24, 140, 220, 38);
        _aktar.Click += (_, _) => AktarIstendi();
        _sonuc.AutoSizeMode = LabelAutoSizeMode.None;
        _sonuc.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _sonuc.SetBounds(24, 192, 640, 50);
        Controls.AddRange([_baslik, _aciklama, _aktar, _sonuc]);
        _tema.TemaDegisti += TemaDegisti;
        RenkleriUygula();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tema.TemaDegisti -= TemaDegisti;
        }
        base.Dispose(disposing);
    }

    private void RenkleriUygula()
    {
        var palet = _tema.Etkin;
        _baslik.Appearance.ForeColor = palet.Baslik;
        _baslik.Appearance.Options.UseForeColor = true;
        _aciklama.Appearance.ForeColor = palet.IkincilMetin;
        _aciklama.Appearance.Options.UseForeColor = true;
        AnaDugmeBicimi.Uygula(_aktar, palet);
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void Goster(string metin, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        _sonuc.Text = metin;
        _sonuc.Appearance.ForeColor = _tema.DurumRenginiGetir(renk).Yazi;
        _sonuc.Appearance.Options.UseForeColor = true;
    }

    private void AktarIstendi()
    {
        using var pencere = new SaveFileDialog
        {
            Title = "Tüm veriyi kaydet",
            Filter = "ZIP dosyası (*.zip)|*.zip",
            FileName = $"liganta-veri-{DateTime.Now:yyyy-MM-dd}.zip",
            OverwritePrompt = true
        };
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        var yol = pencere.FileName;
        _aktar.Enabled = false;
        Goster("Veriler hazırlanıyor...", DurumRengi.Bilgi);
        _isler.Baslat(async iptal =>
        {
            try
            {
                await _kilit.WaitAsync(_isler.Iptal);
                try
                {
                    await using var dosya = new FileStream(yol, FileMode.Create, FileAccess.Write, FileShare.None);
                    var ozet = await _servis.TumVeriyiAktarAsync(dosya, _isler.Iptal);
                    BeginInvoke(() => Goster($"{ozet.TabloSayisi} tablo, {ozet.SatirSayisi:N0} satır kaydedildi: {yol}", DurumRengi.Uygun));
                }
                finally
                {
                    _kilit.Release();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                var bilinen = hata is YetkisizIslemHatasi or OturumGecersizHatasi or IOException or UnauthorizedAccessException;
                if (!bilinen)
                {
                    HataYoneticisi.Gunluge("VeriDisaAktarma", hata);
                }
                var mesaj = bilinen ? $"Dosya kaydedilemedi: {hata.Message}" : KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru);
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(() => Goster(mesaj, DurumRengi.Risk));
                }
            }
            finally
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(() => _aktar.Enabled = true);
                }
            }
        }, "veri-disa-aktar");
    }
}
