using DevExpress.XtraEditors;

namespace Liganta.UI.Ekranlar.Hastalar;

public sealed class IlacPenceresi : XtraForm
{
    private readonly TextEdit _ad = new();
    private readonly DateEdit _alim = new();
    private readonly SpinEdit _sure = new();
    private readonly DateEdit _rapor = new();

    public IlacPenceresi(string baslik, string? sabitIlacAdi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        var raporlu = sabitIlacAdi is null;
        ClientSize = new Size(400, raporlu ? 330 : 230);

        _ad.SetBounds(20, 36, 360, 28);
        _ad.Text = sabitIlacAdi ?? string.Empty;
        _ad.Enabled = raporlu;
        _alim.SetBounds(20, 96, 360, 28);
        _alim.DateTime = DateTime.Today;
        _alim.Properties.MaxValue = DateTime.Today;
        _sure.SetBounds(20, 156, 360, 28);
        _sure.Properties.MinValue = 1;
        _sure.Properties.MaxValue = 365;
        _sure.Properties.IsFloatValue = false;
        _sure.Value = 30;
        _rapor.SetBounds(20, 216, 360, 28);
        _rapor.Properties.NullText = string.Empty;
        _rapor.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _rapor.EditValue = null;

        var kaydet = new SimpleButton { Text = "Kaydet", DialogResult = DialogResult.OK, Location = new Point(190, raporlu ? 286 : 186), Size = new Size(90, 30) };
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Location = new Point(290, raporlu ? 286 : 186), Size = new Size(90, 30) };
        Controls.AddRange([
            new LabelControl { Text = "İlaç adı", Location = new Point(20, 14) }, _ad,
            new LabelControl { Text = "Alım tarihi", Location = new Point(20, 74) }, _alim,
            new LabelControl { Text = "Kutu kaç gün yetiyor?", Location = new Point(20, 134) }, _sure,
            kaydet, vazgec]);
        if (raporlu)
        {
            Controls.AddRange([new LabelControl { Text = "Rapor bitiş tarihi (raporluysa)", Location = new Point(20, 194) }, _rapor]);
        }
        AcceptButton = kaydet;
        CancelButton = vazgec;
    }

    public string IlacAdi => _ad.Text.Trim();

    public DateOnly AlimTarihi => DateOnly.FromDateTime(_alim.DateTime);

    public int SureGun => (int)_sure.Value;

    public DateOnly? RaporBitis => _rapor.EditValue is DateTime tarih ? DateOnly.FromDateTime(tarih) : null;
}
