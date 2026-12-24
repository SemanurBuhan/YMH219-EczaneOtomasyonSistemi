using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Siparisler;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.SiparisVeAlim;

public sealed record SiparisOnerisiSatiri(SiparisOnerisi Oneri)
{
    public string Urun => Oneri.Hiz.UrunAdi;

    public string Barkod => Oneri.Hiz.Barkod;

    public int Stok => Oneri.Hiz.Stok;

    public string Gunluk => Oneri.GunlukOrtalama == 0 ? "0" : Oneri.GunlukOrtalama.ToString("0.0#", CultureInfo.GetCultureInfo("tr-TR"));

    public string KacGunYeter => Oneri.KacGunYeterMetni;

    public int Siparis => Oneri.Miktar;

    public string Neden => Oneri.Neden;
}

public sealed class SiparisOnerisiBolumu : TabloBolumu<SiparisOnerisiSatiri>
{
    private readonly ISiparisOnerisiServisi _servis;
    private readonly ComboBoxEdit _hedef;
    private readonly CheckEdit _hepsi;

    public SiparisOnerisiBolumu(TemaYoneticisi tema, ISiparisOnerisiServisi servis, SemaphoreSlim kilit, IsTakipcisi isler)
        : this(tema, servis, kilit, isler, new ComboBoxEdit(), new CheckEdit { Text = "Stoku yeten ürünleri de göster" })
    {
    }

    private SiparisOnerisiBolumu(TemaYoneticisi tema, ISiparisOnerisiServisi servis, SemaphoreSlim kilit, IsTakipcisi isler, ComboBoxEdit hedef, CheckEdit hepsi)
        : base(tema, kilit, isler, "Sipariş önerisi", string.Empty,
        [
            new(nameof(SiparisOnerisiSatiri.Urun), "Ürün", 300, 140),
            new(nameof(SiparisOnerisiSatiri.Stok), "Stok", 60, 50),
            new(nameof(SiparisOnerisiSatiri.Gunluk), "Günlük", 70, 60),
            new(nameof(SiparisOnerisiSatiri.KacGunYeter), "Kaç gün yeter", 110, 80),
            new(nameof(SiparisOnerisiSatiri.Siparis), "Sipariş", 70, 60),
            new(nameof(SiparisOnerisiSatiri.Neden), "Neden", 200, 110),
            new(nameof(SiparisOnerisiSatiri.Barkod), "Barkod", 120, 90)
        ], hedef, hepsi)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _servis = servis;
        _hedef = hedef;
        _hepsi = hepsi;
        hedef.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        hedef.Properties.Items.AddRange(SiparisOnerisiServisi.HedefGunler.Select(g => $"{g} günlük stok").ToArray());
        hedef.SelectedIndex = SiparisOnerisiServisi.HedefGunler.ToList().IndexOf(SiparisOnerisiServisi.VarsayilanHedefGun);
        hedef.MinimumSize = new Size(170, 0);
        hedef.SelectedIndexChanged += (_, _) => Calistir(YukleAsync, "yukle");
        hepsi.MinimumSize = new Size(260, 0);
        hepsi.CheckedChanged += (_, _) => Calistir(YukleAsync, "yukle");
        Aciklama = "Son 30 günün ortalama satışına göre stokun kaç gün yeteceği hesaplanır. Miadı geçmiş kutular sayılmaz. Sipariş vermek için listeyi Excel ya da PDF olarak alabilirsiniz.";
    }

    protected override async Task YukleAsync()
    {
        var gun = SiparisOnerisiServisi.HedefGunler[Math.Max(0, _hedef.SelectedIndex)];
        var hepsi = _hepsi.Checked;
        var oneriler = await KilitliAsync(() => _servis.OnerileriGetirAsync(gun, !hepsi, Iptal));
        if (IsDisposed)
        {
            return;
        }
        SatirlariGoster(oneriler.Select(o => new SiparisOnerisiSatiri(o)).ToList(), hepsi ? "Kayıtlı ürün yok." : $"Bütün ürünlerin stoku {gun} gün yetiyor; sipariş gerekmiyor.");
        var gereken = oneriler.Count(o => o.SiparisGerekliMi);
        MesajGoster(gereken == 0 ? string.Empty : $"{gereken} ürün için sipariş öneriliyor, toplam {oneriler.Sum(o => o.Miktar).ToString("N0", Turkce)} kutu.", DurumRengi.Bilgi);
    }
}
