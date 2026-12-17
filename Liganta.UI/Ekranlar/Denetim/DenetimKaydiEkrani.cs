using Liganta.Core.Denetim;
using Liganta.UI.Menu;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Denetim;

public partial class DenetimKaydiEkrani : UserControl, IDenetimKaydiGorunumu, IEkranKisayollari
{
    private readonly TemaYoneticisi? _tema;
    private readonly CancellationTokenSource _iptal = new();
    private DenetimKaydiSunucusu? _sunucu;
    private bool _hazirlaniyor;

    public DenetimKaydiEkrani()
        : this(null)
    {
    }

    public DenetimKaydiEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            AnaDugmeBicimi.Uygula(listeleDugmesi, _tema.Etkin);
        }
    }

    public void SunucuBagla(DenetimKaydiSunucusu sunucu)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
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

    public void ListeleDugmesiniAyarla(bool etkin)
    {
        if (!IsDisposed)
        {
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

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is not null && !DesignMode)
        {
            await _sunucu.YukleAsync(_iptal.Token);
        }
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tus) =>
        KisayolIsle(tus) || base.ProcessCmdKey(ref mesaj, tus);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iptal.Cancel();
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
            _iptal.Dispose();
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

    private async Task ListeleAsync()
    {
        if (_sunucu is null || _hazirlaniyor || IsDisposed)
        {
            return;
        }
        var islem = (islemSecimi.SelectedItem as IslemSecenegi)?.Islem;
        await _sunucu.ListeleAsync(Gun(ilkGunKutusu.EditValue), Gun(sonGunKutusu.EditValue), kullaniciSecimi.Text, islem, _iptal.Token);
    }

    private async void ListeleDugmesiTiklandi(object? gonderen, EventArgs e) => await ListeleAsync();

    private async void FiltreDegisti(object? gonderen, EventArgs e) => await ListeleAsync();
}
