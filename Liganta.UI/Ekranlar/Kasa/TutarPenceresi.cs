using DevExpress.XtraEditors;

namespace Liganta.UI.Ekranlar.Kasa;

public sealed class TutarPenceresi : XtraForm
{
    private readonly SpinEdit _tutar = new();
    private readonly TextEdit _aciklama = new();

    public TutarPenceresi(string baslik, string aciklamaEtiketi, bool aciklamaZorunlu)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(380, 190);
        AciklamaZorunlu = aciklamaZorunlu;

        _tutar.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _tutar.Properties.DisplayFormat.FormatString = "N2";
        _tutar.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _tutar.Properties.EditFormat.FormatString = "N2";
        _tutar.Properties.MinValue = 0;
        _tutar.Properties.MaxValue = 100000000;
        _tutar.Properties.Increment = 10;
        _tutar.Properties.MaskSettings.Set("mask", "n2");
        _tutar.SetBounds(20, 40, 340, 28);
        _aciklama.SetBounds(20, 100, 340, 28);

        var tutarEtiketi = new LabelControl { Text = "Tutar (₺)", Location = new Point(20, 18) };
        var metinEtiketi = new LabelControl { Text = aciklamaEtiketi, Location = new Point(20, 78) };
        var tamam = new SimpleButton { Text = "Kaydet", DialogResult = DialogResult.OK, Location = new Point(180, 140), Size = new Size(85, 30) };
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Location = new Point(275, 140), Size = new Size(85, 30) };
        Controls.AddRange([tutarEtiketi, _tutar, metinEtiketi, _aciklama, tamam, vazgec]);
        AcceptButton = tamam;
        CancelButton = vazgec;
    }

    public bool AciklamaZorunlu { get; }

    public decimal Tutar => _tutar.Value;

    public string? Aciklama => string.IsNullOrWhiteSpace(_aciklama.Text) ? null : _aciklama.Text.Trim();

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult != DialogResult.OK)
        {
            return;
        }
        if (Tutar <= 0)
        {
            XtraMessageBox.Show(this, "Tutar sıfırdan büyük olmalı.", "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            e.Cancel = true;
        }
        else if (AciklamaZorunlu && Aciklama is null)
        {
            XtraMessageBox.Show(this, "Masrafın ne için olduğunu kısaca yazın.", "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            e.Cancel = true;
        }
    }
}
