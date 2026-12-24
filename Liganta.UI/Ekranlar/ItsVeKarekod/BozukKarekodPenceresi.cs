using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Liganta.Core.Isler;
using Liganta.Core.Its;
using Liganta.Core.Urunler;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ItsVeKarekod;

public sealed class BozukKarekodPenceresi : IslemliPencere
{
    private readonly Func<string, Task<IReadOnlyList<Urun>>> _ara;
    private readonly Func<BozukKarekodGirdisi, Task> _kaydet;
    private readonly TextEdit _arama = new() { Name = "arama" };
    private readonly SimpleButton _araDugmesi = new() { Text = "Ürünü ara" };
    private readonly ComboBoxEdit _urun = new() { Name = "urun" };
    private readonly ComboBoxEdit _sorun = new() { Name = "sorun" };
    private readonly TextEdit _depo = new() { Name = "depo" };
    private readonly MemoEdit _not = new() { Name = "not" };
    private readonly SimpleButton _onay;
    private IReadOnlyList<Urun> _urunler = [];

    public BozukKarekodPenceresi(TemaYoneticisi tema, IsTakipcisi isler, Func<string, Task<IReadOnlyList<Urun>>> ara, Func<BozukKarekodGirdisi, Task> kaydet)
        : base(tema, isler, "Bozuk karekod ekle", 480)
    {
        ArgumentNullException.ThrowIfNull(ara);
        ArgumentNullException.ThrowIfNull(kaydet);
        _ara = ara;
        _kaydet = kaydet;
        EtiketEkle("Ürünün barkodunu ya da adını yazın");
        _arama.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = e.SuppressKeyPress = true;
                Ara();
            }
        };
        KutuEkle(_arama);
        _araDugmesi.Click += (_, _) => Ara();
        SatirEkle(_araDugmesi, _ => Olcu.DugmeYuksekligi(_araDugmesi));
        EtiketEkle("Ürün");
        _urun.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _urun.Properties.NullText = "Önce ürünü arayın";
        KutuEkle(_urun);
        EtiketEkle("Sorun");
        _sorun.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var sorun in Enum.GetValues<BozukKarekodSorunu>())
        {
            _sorun.Properties.Items.Add(BozukKarekod.SorunAdi(sorun));
        }
        _sorun.SelectedIndex = 0;
        KutuEkle(_sorun);
        EtiketEkle("Gelen depo (isteğe bağlı)");
        _depo.Properties.MaxLength = BozukKarekod.DepoEnFazlaUzunluk;
        KutuEkle(_depo);
        EtiketEkle("Not (isteğe bağlı)");
        _not.Properties.MaxLength = BozukKarekod.NotEnFazlaUzunluk;
        SatirEkle(_not, _ => Ol(64));
        MesajSatiriEkle();
        _onay = DugmeEkle("Kaydet", DialogResult.None);
        _onay.Enabled = false;
        _onay.Click += (_, _) => Kaydet();
        CancelButton = DugmeEkle("Vazgeç", DialogResult.Cancel);
    }

    protected override void MesgulDegisti(bool mesgul)
    {
        _araDugmesi.Enabled = !mesgul;
        _onay.Enabled = !mesgul && _urunler.Count > 0;
    }

    private void Ara() => Calistir(async () =>
    {
        MesajGoster(string.Empty, DurumRengi.Bilgi);
        UrunleriAyarla([]);
        UrunleriAyarla(await _ara(_arama.Text));
        _urun.Focus();
    }, "bozuk-ara");

    private void UrunleriAyarla(IReadOnlyList<Urun> urunler)
    {
        _urunler = urunler;
        _urun.Properties.Items.Clear();
        foreach (var urun in urunler)
        {
            _urun.Properties.Items.Add(urun.Ad);
        }
        _urun.SelectedIndex = urunler.Count > 0 ? 0 : -1;
    }

    private void Kaydet() => Calistir(async () =>
    {
        if (_urun.SelectedIndex < 0)
        {
            return;
        }
        await _kaydet(new BozukKarekodGirdisi(_urunler[_urun.SelectedIndex].Id, (BozukKarekodSorunu)_sorun.SelectedIndex, _depo.Text, _not.Text));
        DialogResult = DialogResult.OK;
    }, "bozuk-kaydet");
}
