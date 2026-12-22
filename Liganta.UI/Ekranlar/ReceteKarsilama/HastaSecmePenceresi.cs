using DevExpress.XtraEditors;
using Liganta.UI.Ortak;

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
        var ic = Olcu.Ol(this, 16);
        var listeFontu = _liste.Appearance.GetFont();
        var genislik = Math.Clamp(adaylar.Select(a => Olcu.Genislik(a.ToString(), listeFontu)).DefaultIfEmpty(0).Max() + Olcu.Ol(this, 40), Olcu.Ol(this, 480), Olcu.Ol(this, 760));
        var etiket = new LabelControl { Text = aciklama, AutoSizeMode = LabelAutoSizeMode.None };
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        etiket.Appearance.Options.UseTextOptions = true;
        foreach (var aday in adaylar)
        {
            _liste.Items.Add(aday);
        }
        var etiketYuk = Olcu.Yukseklik(aciklama, Olcu.Yazi(etiket), genislik);
        etiket.SetBounds(ic, ic, genislik, etiketYuk);
        _liste.ItemHeight = Olcu.SatirYuksekligi(listeFontu) + Olcu.Ol(this, 10);
        var listeY = ic + etiketYuk + Olcu.Ol(this, 8);
        var listeYuk = Math.Clamp(adaylar.Count, 3, 8) * _liste.ItemHeight + Olcu.Ol(this, 8);
        _liste.SetBounds(ic, listeY, genislik, listeYuk);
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
        var sec = new SimpleButton { Text = "Seç", DialogResult = DialogResult.OK };
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel };
        var dugmeY = listeY + listeYuk + Olcu.Ol(this, 12);
        var dugmeYuk = Olcu.DugmeYuksekligi(vazgec);
        var dugmeGen = Math.Max(Olcu.DugmeGenisligi(sec), Olcu.DugmeGenisligi(vazgec));
        vazgec.SetBounds(ic + genislik - dugmeGen, dugmeY, dugmeGen, dugmeYuk);
        sec.SetBounds(vazgec.Left - Olcu.Ol(this, 8) - dugmeGen, dugmeY, dugmeGen, dugmeYuk);
        ClientSize = new Size(genislik + 2 * ic, dugmeY + dugmeYuk + ic);
        Controls.AddRange([etiket, _liste, sec, vazgec]);
        AcceptButton = sec;
        CancelButton = vazgec;
    }

    public Guid? SecilenId => (_liste.SelectedItem as HastaSecenegi)?.Id;
}
