using DevExpress.XtraEditors;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public sealed class HastaSecmePenceresi : XtraForm
{
    private readonly ListBoxControl _liste = new();

    public HastaSecmePenceresi(string baslik, string aciklama, IReadOnlyList<HastaSecenegi> adaylar)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        ArgumentNullException.ThrowIfNull(adaylar);
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(480, 330);

        var etiket = new LabelControl { Text = aciklama, Location = new Point(16, 14), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(448, 40) };
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        etiket.Appearance.Options.UseTextOptions = true;
        foreach (var aday in adaylar)
        {
            _liste.Items.Add(aday);
        }
        _liste.SetBounds(16, 60, 448, 214);
        _liste.ItemHeight = 30;
        if (adaylar.Count > 0)
        {
            _liste.SelectedIndex = 0;
        }
        _liste.DoubleClick += (_, _) =>
        {
            if (_liste.SelectedItem is not null)
            {
                DialogResult = DialogResult.OK;
            }
        };
        var sec = new SimpleButton { Text = "Seç", DialogResult = DialogResult.OK, Location = new Point(270, 286), Size = new Size(94, 32) };
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Location = new Point(370, 286), Size = new Size(94, 32) };
        Controls.AddRange([etiket, _liste, sec, vazgec]);
        AcceptButton = sec;
        CancelButton = vazgec;
    }

    public Guid? SecilenId => (_liste.SelectedItem as HastaSecenegi)?.Id;
}
