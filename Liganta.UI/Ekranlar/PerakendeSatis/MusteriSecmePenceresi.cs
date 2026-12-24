using DevExpress.XtraEditors;
using Liganta.Core.Metin;
using Liganta.UI.Ekranlar.ReceteKarsilama;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.PerakendeSatis;

public sealed class MusteriSecmePenceresi : XtraForm
{
    private readonly IReadOnlyList<HastaSecenegi> _musteriler;
    private readonly TextEdit _arama = new();
    private readonly ListBoxControl _liste = new();
    private readonly LabelControl _bos = new() { Text = "Bu ada uyan hasta yok. Yeni hasta Hastalar ekranından eklenir.", Visible = false };
    private readonly SimpleButton _sec = new() { Text = "Seç", DialogResult = DialogResult.OK };
    private readonly SimpleButton _vazgec = new() { Text = "Vazgeç", DialogResult = DialogResult.Cancel };

    public MusteriSecmePenceresi(IReadOnlyList<HastaSecenegi> musteriler)
    {
        ArgumentNullException.ThrowIfNull(musteriler);
        _musteriler = musteriler;
        Text = "Müşteri seç";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        _arama.Properties.NullValuePrompt = "Ad soyad yazın";
        _arama.Properties.NullValuePromptShowForEmptyValue = true;
        _arama.EditValueChanged += (_, _) => Suz();
        _arama.KeyDown += AramaTusuBasildi;
        _liste.DoubleClick += (_, _) => Onayla();
        Yerlestir();
        Controls.AddRange([_arama, _bos, _liste, _sec, _vazgec]);
        AcceptButton = _sec;
        CancelButton = _vazgec;
        Suz();
    }

    public Guid? SecilenId => (_liste.SelectedItem as HastaSecenegi)?.Id;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _arama.Focus();
    }

    private void Yerlestir()
    {
        var kenar = Olcu.Ol(this, 16);
        var genislik = Olcu.Ol(this, 520);
        var yazi = _liste.Appearance.GetFont();
        var aramaYuk = Olcu.DugmeYuksekligi(_sec);
        _arama.SetBounds(kenar, kenar, genislik, aramaYuk);
        _liste.ItemHeight = Olcu.SatirYuksekligi(yazi) + Olcu.Ol(this, 10);
        var listeY = _arama.Bottom + Olcu.Ol(this, 10);
        _liste.SetBounds(kenar, listeY, genislik, 9 * _liste.ItemHeight + Olcu.Ol(this, 6));
        _bos.Location = new Point(kenar + Olcu.Ol(this, 10), listeY + Olcu.Ol(this, 10));
        var dugmeY = _liste.Bottom + Olcu.Ol(this, 12);
        var dugmeYuk = Olcu.DugmeYuksekligi(_vazgec);
        var dugmeGen = Math.Max(Olcu.DugmeGenisligi(_sec), Olcu.DugmeGenisligi(_vazgec));
        _vazgec.SetBounds(kenar + genislik - dugmeGen, dugmeY, dugmeGen, dugmeYuk);
        _sec.SetBounds(_vazgec.Left - Olcu.Ol(this, 8) - dugmeGen, dugmeY, dugmeGen, dugmeYuk);
        ClientSize = new Size(genislik + 2 * kenar, dugmeY + dugmeYuk + kenar);
    }

    private void Suz()
    {
        var uyanlar = _musteriler.Where(m => TurkceArama.Iceriyor(m.Ad, _arama.Text)).ToArray();
        _liste.Items.BeginUpdate();
        _liste.Items.Clear();
        _liste.Items.AddRange(uyanlar);
        _liste.Items.EndUpdate();
        _liste.SelectedIndex = uyanlar.Length > 0 ? 0 : -1;
        _bos.Visible = uyanlar.Length == 0;
        _bos.BringToFront();
        _sec.Enabled = uyanlar.Length > 0;
    }

    private void Onayla()
    {
        if (SecilenId is not null)
        {
            DialogResult = DialogResult.OK;
        }
    }

    private void AramaTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        var yon = e.KeyCode switch
        {
            Keys.Down => 1,
            Keys.Up => -1,
            _ => 0
        };
        if (yon == 0 || _liste.ItemCount == 0)
        {
            return;
        }
        _liste.SelectedIndex = Math.Clamp(_liste.SelectedIndex + yon, 0, _liste.ItemCount - 1);
        e.Handled = true;
    }
}
