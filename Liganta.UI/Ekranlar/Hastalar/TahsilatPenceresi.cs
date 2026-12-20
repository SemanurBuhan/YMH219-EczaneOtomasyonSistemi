using DevExpress.XtraEditors;
using Liganta.Core.Satislar;

namespace Liganta.UI.Ekranlar.Hastalar;

public sealed class TahsilatPenceresi : XtraForm
{
    private readonly SpinEdit _tutar = new();
    private readonly RadioGroup _tip = new();

    public TahsilatPenceresi(string baslik, decimal borc)
    {
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(380, 230);

        _tutar.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _tutar.Properties.DisplayFormat.FormatString = "N2";
        _tutar.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _tutar.Properties.EditFormat.FormatString = "N2";
        _tutar.Properties.MinValue = 0;
        _tutar.Properties.MaxValue = borc;
        _tutar.Properties.Increment = 10;
        _tutar.Properties.MaskSettings.Set("mask", "n2");
        _tutar.Value = borc;
        _tutar.SetBounds(20, 40, 340, 28);

        _tip.Properties.Items.AddRange([
            new DevExpress.XtraEditors.Controls.RadioGroupItem(OdemeTipi.Nakit, "Nakit"),
            new DevExpress.XtraEditors.Controls.RadioGroupItem(OdemeTipi.Kart, "Kart")]);
        _tip.SelectedIndex = 0;
        _tip.SetBounds(20, 100, 340, 50);

        var tamam = new SimpleButton { Text = "Tahsil et", DialogResult = DialogResult.OK, Location = new Point(170, 180), Size = new Size(95, 30) };
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Location = new Point(275, 180), Size = new Size(85, 30) };
        Controls.AddRange([new LabelControl { Text = "Tahsil edilen tutar (₺)", Location = new Point(20, 18) }, _tutar,
            new LabelControl { Text = "Ödeme şekli", Location = new Point(20, 78) }, _tip, tamam, vazgec]);
        AcceptButton = tamam;
        CancelButton = vazgec;
    }

    public decimal Tutar => _tutar.Value;

    public OdemeTipi Tip => _tip.EditValue is OdemeTipi tip ? tip : OdemeTipi.Nakit;
}
