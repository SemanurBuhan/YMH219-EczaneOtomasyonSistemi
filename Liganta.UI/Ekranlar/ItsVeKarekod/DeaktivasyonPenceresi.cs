using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Liganta.Core.Isler;
using Liganta.Core.Its;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ItsVeKarekod;

public sealed class DeaktivasyonPenceresi : IslemliPencere
{
    private readonly Func<string, Task<DeaktivasyonAdayi>> _bul;
    private readonly Func<Guid, DeaktivasyonNedeni, string?, Task> _kaydet;
    private readonly TextEdit _okutma = new() { Name = "okutma" };
    private readonly SimpleButton _bulDugmesi = new() { Text = "Kutuyu bul" };
    private readonly LabelControl _kutuBilgisi;
    private readonly ComboBoxEdit _neden = new() { Name = "neden" };
    private readonly MemoEdit _aciklama = new() { Name = "aciklama" };
    private readonly SimpleButton _onay;
    private DeaktivasyonAdayi? _aday;

    public DeaktivasyonPenceresi(TemaYoneticisi tema, IsTakipcisi isler, Func<string, Task<DeaktivasyonAdayi>> bul, Func<Guid, DeaktivasyonNedeni, string?, Task> kaydet)
        : base(tema, isler, "Kutu deaktive et", 480)
    {
        ArgumentNullException.ThrowIfNull(bul);
        ArgumentNullException.ThrowIfNull(kaydet);
        _bul = bul;
        _kaydet = kaydet;
        EtiketEkle("Kutunun karekodunu okutun ya da seri numarasını yazın");
        _okutma.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = e.SuppressKeyPress = true;
                KutuyuBul();
            }
        };
        _okutma.EditValueChanged += (_, _) => AdayAyarla(null);
        KutuEkle(_okutma);
        _bulDugmesi.Click += (_, _) => KutuyuBul();
        SatirEkle(_bulDugmesi, _ => Olcu.DugmeYuksekligi(_bulDugmesi));
        _kutuBilgisi = EtiketEkle(string.Empty, FontStyle.Bold);
        EtiketEkle("Neden");
        _neden.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        KutuEkle(_neden);
        EtiketEkle("Açıklama (Diğer seçilirse zorunlu)");
        _aciklama.Properties.MaxLength = Deaktivasyon.AciklamaEnFazlaUzunluk;
        SatirEkle(_aciklama, _ => Ol(64));
        MesajSatiriEkle();
        _onay = DugmeEkle("Deaktive et", DialogResult.None);
        _onay.Click += (_, _) => Kaydet();
        CancelButton = DugmeEkle("Vazgeç", DialogResult.Cancel);
        AdayAyarla(null);
    }

    protected override void MesgulDegisti(bool mesgul)
    {
        _bulDugmesi.Enabled = !mesgul;
        _okutma.Properties.ReadOnly = mesgul;
        _onay.Enabled = !mesgul && _aday is not null;
    }

    private void AdayAyarla(DeaktivasyonAdayi? aday)
    {
        _aday = aday;
        _kutuBilgisi.Text = aday is null
            ? "Kutu henüz seçilmedi."
            : $"{aday.UrunAdi}\nSeri no {aday.SeriNo}, parti {aday.PartiNo}, miad {aday.SonKullanmaTarihi:MM.yyyy}";
        _onay.Enabled = aday is not null;
        _neden.Properties.Items.Clear();
        foreach (var neden in aday?.Nedenler ?? [])
        {
            _neden.Properties.Items.Add(Deaktivasyon.NedenAdi(neden));
        }
        _neden.Enabled = aday is not null;
        _neden.SelectedIndex = aday is null ? -1 : 0;
        Yerlestir();
    }

    private void KutuyuBul() => Calistir(async () =>
    {
        MesajGoster(string.Empty, DurumRengi.Bilgi);
        AdayAyarla(null);
        AdayAyarla(await _bul(_okutma.Text));
        _neden.Focus();
    }, "deaktivasyon-bul");

    private void Kaydet() => Calistir(async () =>
    {
        if (_aday is not { } aday)
        {
            return;
        }
        await _kaydet(aday.KutuId, aday.Nedenler[_neden.SelectedIndex], _aciklama.Text);
        DialogResult = DialogResult.OK;
    }, "deaktivasyon-kaydet");
}
