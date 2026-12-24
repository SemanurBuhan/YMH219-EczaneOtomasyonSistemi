using Liganta.Core.Isler;
using Liganta.Core.Denetim;
using Liganta.UI.Menu;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.Denetim;

public partial class DenetimKaydiEkrani : UserControl, IDenetimKaydiGorunumu, IEkranKisayollari, IEnAzYukseklikBildiren
{
    private readonly TemaYoneticisi? _tema;
    private IsTakipcisi? _isler;
    private DenetimKaydiSunucusu? _sunucu;
    private bool _hazirlaniyor;
    private Guid? _bozukKayit;

    public DenetimKaydiEkrani()
        : this(null)
    {
    }

    public DenetimKaydiEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
        kayitGorunumu.RowStyle += SatirBicimi;
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            AnaDugmeBicimi.Uygula(listeleDugmesi, _tema.Etkin);
        }
    }

    public void SunucuBagla(DenetimKaydiSunucusu sunucu, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        ArgumentNullException.ThrowIfNull(isler);
        _sunucu = sunucu;
        _isler = isler;
    }

    public void YukleniyorGoster(bool yukleniyor)
    {
        if (IsDisposed)
        {
            return;
        }
        if (yukleniyor)
        {
            kayitGorunumu.ShowLoadingPanel();
        }
        else
        {
            kayitGorunumu.HideLoadingPanel();
        }
    }

    public void FiltreleriHazirla(DateOnly ilkGun, DateOnly sonGun, IReadOnlyList<string> kullanicilar, IReadOnlyList<IslemSecenegi> islemler)
    {
        if (IsDisposed)
        {
            return;
        }
        _hazirlaniyor = true;
        try
        {
            ilkGunKutusu.DateTime = ilkGun.ToDateTime(TimeOnly.MinValue);
            sonGunKutusu.DateTime = sonGun.ToDateTime(TimeOnly.MinValue);
            kullaniciSecimi.Properties.Items.Clear();
            kullaniciSecimi.Properties.Items.Add(DenetimKaydiSunucusu.TumKullanicilar);
            kullaniciSecimi.Properties.Items.AddRange(kullanicilar.ToArray());
            kullaniciSecimi.SelectedIndex = 0;
            islemSecimi.Properties.Items.Clear();
            islemSecimi.Properties.Items.AddRange(islemler.ToArray());
            islemSecimi.SelectedIndex = 0;
        }
        finally
        {
            _hazirlaniyor = false;
        }
    }

    public void KayitlariGoster(IReadOnlyList<DenetimSatiri> satirlar)
    {
        if (!IsDisposed)
        {
            kayitTablosu.DataSource = satirlar;
            kayitGorunumu.RefreshData();
        }
    }

    public void MesajGoster(string mesaj, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        mesajEtiketi.Text = mesaj;
        if (_tema is not null)
        {
            var cift = _tema.DurumRenginiGetir(renk);
            mesajEtiketi.Appearance.BackColor = cift.Zemin;
            mesajEtiketi.Appearance.ForeColor = cift.Yazi;
            mesajEtiketi.Appearance.Options.UseBackColor = true;
            mesajEtiketi.Appearance.Options.UseForeColor = true;
        }
    }

    public void BozukKaydiIsaretle(Guid? kayitId)
    {
        if (IsDisposed)
        {
            return;
        }
        _bozukKayit = kayitId;
        kayitGorunumu.RefreshData();
        for (var i = 0; kayitId is not null && i < kayitGorunumu.DataRowCount; i++)
        {
            if (kayitGorunumu.GetRow(i) is DenetimSatiri satir && satir.KayitId == kayitId)
            {
                kayitGorunumu.MakeRowVisible(i);
            }
        }
    }

    public int EnAzYukseklik(int genislik) => Olcu.Ol(this, 460);

    private void SatirBicimi(object? gonderen, DevExpress.XtraGrid.Views.Grid.RowStyleEventArgs e)
    {
        if (_bozukKayit is not { } bozuk || _tema is null || kayitGorunumu.GetRow(e.RowHandle) is not DenetimSatiri satir || satir.KayitId != bozuk)
        {
            return;
        }
        var cift = _tema.DurumRenginiGetir(DurumRengi.Risk);
        e.Appearance.BackColor = cift.Zemin;
        e.Appearance.ForeColor = cift.Yazi;
        e.HighPriority = true;
    }

    private void DogrulaDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler?.Baslat(sunucu.ZinciriDogrulaAsync, "dogrula");
        }
    }

    public void ListeleDugmesiniAyarla(bool etkin)
    {
        if (!IsDisposed)
        {
            dogrulaDugmesi.Enabled = etkin;
            listeleDugmesi.Enabled = etkin;
        }
    }

    public bool KisayolIsle(Keys tus)
    {
        if (tus == Keys.F6 && listeleDugmesi.Enabled)
        {
            ListeleDugmesiTiklandi(this, EventArgs.Empty);
            return true;
        }
        return false;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is { } sunucu && !DesignMode)
        {
            _isler?.Baslat(sunucu.YukleAsync, "OnLoad");
        }
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tus) =>
        KisayolIsle(tus) || base.ProcessCmdKey(ref mesaj, tus);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        kayitGorunumu.RefreshData();
        if (_tema is not null)
        {
            AnaDugmeBicimi.Uygula(listeleDugmesi, _tema.Etkin);
        }
    }

    private static DateOnly? Gun(object? deger) => deger is DateTime tarih ? DateOnly.FromDateTime(tarih) : null;

    private void Listele()
    {
        if (_sunucu is not { } sunucu || _hazirlaniyor || IsDisposed)
        {
            return;
        }
        var islem = (islemSecimi.SelectedItem as IslemSecenegi)?.Islem;
        var ilk = Gun(ilkGunKutusu.EditValue);
        var son = Gun(sonGunKutusu.EditValue);
        var kullanici = kullaniciSecimi.Text;
        _isler?.Baslat(iptal => sunucu.ListeleAsync(ilk, son, kullanici, islem, iptal));
    }

    private void ListeleDugmesiTiklandi(object? gonderen, EventArgs e) => Listele();

    private void FiltreDegisti(object? gonderen, EventArgs e) => Listele();
}
