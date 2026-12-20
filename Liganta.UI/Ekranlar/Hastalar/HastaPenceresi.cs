using DevExpress.XtraEditors;
using Liganta.Core.Hastalar;

namespace Liganta.UI.Ekranlar.Hastalar;

public sealed class HastaPenceresi : XtraForm
{
    private readonly TextEdit _ad = new();
    private readonly TextEdit _tc = new();
    private readonly TextEdit _telefon = new();
    private readonly DateEdit _dogum = new();
    private readonly LabelControl _hata = new();

    public HastaPenceresi(string baslik, Hasta? mevcut)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(400, 330);

        _ad.SetBounds(20, 36, 360, 28);
        _tc.SetBounds(20, 96, 360, 28);
        _tc.Properties.MaxLength = TcKimlikNo.Uzunluk;
        _telefon.SetBounds(20, 156, 360, 28);
        _telefon.Properties.MaxLength = 20;
        _dogum.SetBounds(20, 216, 360, 28);
        _dogum.Properties.NullText = string.Empty;
        _dogum.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _dogum.Properties.MaxValue = DateTime.Today;
        _dogum.EditValue = null;
        _hata.AutoSizeMode = LabelAutoSizeMode.None;
        _hata.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hata.Appearance.ForeColor = Color.FromArgb(0x9B, 0x1C, 0x12);
        _hata.SetBounds(20, 250, 360, 36);

        if (mevcut is not null)
        {
            _ad.Text = mevcut.AdSoyad;
            _tc.Text = mevcut.TcKimlikNo?.Deger ?? string.Empty;
            _telefon.Text = mevcut.Telefon?.Deger ?? string.Empty;
            _dogum.EditValue = mevcut.DogumTarihi is { } d ? d.ToDateTime(TimeOnly.MinValue) : null;
        }

        var kaydet = new SimpleButton { Text = "Kaydet", Location = new Point(190, 290), Size = new Size(90, 30) };
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Location = new Point(290, 290), Size = new Size(90, 30) };
        kaydet.Click += (_, _) => Tamamla();
        Controls.AddRange([
            new LabelControl { Text = "Ad soyad", Location = new Point(20, 14) }, _ad,
            new LabelControl { Text = "T.C. kimlik no (isteğe bağlı)", Location = new Point(20, 74) }, _tc,
            new LabelControl { Text = "Telefon (isteğe bağlı, ör. 532 123 45 67)", Location = new Point(20, 134) }, _telefon,
            new LabelControl { Text = "Doğum tarihi (isteğe bağlı)", Location = new Point(20, 194) }, _dogum,
            _hata, kaydet, vazgec]);
        AcceptButton = kaydet;
        CancelButton = vazgec;
    }

    public HastaGirdisi Girdi { get; private set; } = new(null, null, null, null);

    private void Tamamla()
    {
        DateOnly? dogum = _dogum.EditValue is DateTime tarih ? DateOnly.FromDateTime(tarih) : null;
        var girdi = new HastaGirdisi(_ad.Text, _tc.Text, _telefon.Text, dogum);
        try
        {
            _ = new Hasta(girdi.AdSoyad ?? string.Empty, string.IsNullOrWhiteSpace(girdi.TcKimlikNo) ? null : TcKimlikNo.Olustur(girdi.TcKimlikNo), string.IsNullOrWhiteSpace(girdi.Telefon) ? null : TelefonNumarasi.Olustur(girdi.Telefon), dogum, DateTime.UtcNow);
        }
        catch (HastaHatasi hata)
        {
            _hata.Text = hata.Message;
            return;
        }
        Girdi = girdi;
        DialogResult = DialogResult.OK;
    }
}
