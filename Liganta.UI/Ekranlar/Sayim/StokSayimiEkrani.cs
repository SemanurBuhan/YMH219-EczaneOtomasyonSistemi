using Liganta.Core.Isler;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.UI.Menu;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.Sayim;

public partial class StokSayimiEkrani : UserControl, IStokSayimiGorunumu, IEkranKisayollari
{
    private readonly TemaYoneticisi? _tema;
    private IsTakipcisi? _isler;
    private StokSayimiSunucusu? _sunucu;
    private SayimOzeti _sonOzet = SayimOzeti.Bos;
    private bool _programatikSecim;
    private bool _satirKullaniciSecti;

    public StokSayimiEkrani()
        : this(null)
    {
    }

    public StokSayimiEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public void SunucuBagla(StokSayimiSunucusu sunucu, IsTakipcisi isler)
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

    public void SatirlariGoster(IReadOnlyList<SayimSatiriGorunumu> satirlar)
    {
        if (IsDisposed)
        {
            return;
        }
        _programatikSecim = true;
        try
        {
            kayitTablosu.DataSource = satirlar;
            kayitGorunumu.MoveFirst();
        }
        finally
        {
            _programatikSecim = false;
            _satirKullaniciSecti = false;
        }
    }

    public void SatirlariYenile()
    {
        if (!IsDisposed)
        {
            kayitGorunumu.CloseEditor();
            kayitGorunumu.RefreshData();
        }
    }

    public void SatiriSec(SayimSatiriGorunumu satir)
    {
        if (IsDisposed)
        {
            return;
        }
        for (var i = 0; i < kayitGorunumu.DataRowCount; i++)
        {
            if (ReferenceEquals(kayitGorunumu.GetRow(i), satir))
            {
                _programatikSecim = true;
                try
                {
                    kayitGorunumu.FocusedRowHandle = i;
                    kayitGorunumu.MakeRowVisible(i);
                }
                finally
                {
                    _programatikSecim = false;
                }
                return;
            }
        }
    }

    public void OzetGoster(SayimOzeti ozet)
    {
        if (IsDisposed)
        {
            return;
        }
        _sonOzet = ozet;
        sayilanEtiketi.Text = $"Sayılan parti  {ozet.SayilanSatir} / {ozet.ToplamSatir}";
        fazlaEtiketi.Text = $"Fazla  {ozet.Fazla} adet";
        eksikEtiketi.Text = $"Eksik  {ozet.Eksik} adet";
        tutarEtiketi.Text = $"Tutar farkı  {StokSayimiSunucusu.TutarMetni(ozet.TutarFarki)}";
        RenkleriUygula();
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

    public void EylemleriAyarla(bool baslatilabilir, bool uygulanabilir, bool duzenlenebilir)
    {
        if (IsDisposed)
        {
            return;
        }
        baslatDugmesi.Enabled = baslatilabilir;
        uygulaDugmesi.Enabled = uygulanabilir;
        okutmaKutusu.Enabled = duzenlenebilir;
        SayilanSutunuAyarla(duzenlenebilir);
    }

    public bool OnayIste(string metin, string onayMetni) => OnayPenceresi.Sor(FindForm(), metin, onayMetni);

    public void OkutmayiTemizle()
    {
        if (!IsDisposed)
        {
            okutmaKutusu.Text = string.Empty;
        }
    }

    public void OkutmayaOdaklan()
    {
        if (!IsDisposed && okutmaKutusu.Enabled)
        {
            okutmaKutusu.Focus();
        }
    }

    public bool KisayolIsle(Keys tus)
    {
        switch (tus)
        {
            case Keys.F2:
                aramaKutusu.Focus();
                aramaKutusu.SelectAll();
                return true;
            case Keys.F3 when baslatDugmesi.Enabled:
                BaslatDugmesiTiklandi(this, EventArgs.Empty);
                return true;
            case Keys.F6 when uygulaDugmesi.Enabled:
                UygulaDugmesiTiklandi(this, EventArgs.Empty);
                return true;
            default:
                return false;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is not null && !DesignMode)
        {
            _sunucu.Baslat();
            aramaKutusu.Focus();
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

    private void SayilanSutunuAyarla(bool duzenlenebilir) => sutunSayilan.OptionsColumn.AllowEdit = duzenlenebilir;

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        AnaDugmeBicimi.Uygula(uygulaDugmesi, _tema.Etkin);
        KartRenkle(sayilanEtiketi, DurumRengi.Bilgi);
        KartRenkle(fazlaEtiketi, DurumRengi.Bilgi);
        KartRenkle(eksikEtiketi, _sonOzet.Eksik > 0 ? DurumRengi.Risk : DurumRengi.Uygun);
        KartRenkle(tutarEtiketi, _sonOzet.TutarFarki < 0 ? DurumRengi.Risk : _sonOzet.TutarFarki > 0 ? DurumRengi.Bilgi : DurumRengi.Uygun);
    }

    private void KartRenkle(DevExpress.XtraEditors.LabelControl kart, DurumRengi renk)
    {
        var cift = _tema!.DurumRenginiGetir(renk);
        kart.Appearance.BackColor = cift.Zemin;
        kart.Appearance.ForeColor = cift.Yazi;
        kart.Appearance.Options.UseBackColor = true;
        kart.Appearance.Options.UseForeColor = true;
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        RenkleriUygula();
        kayitGorunumu.RefreshData();
    }

    private void BaslatDugmesiTiklandi(object? gonderen, EventArgs e) => SayimiBaslat();

    private void SayimiBaslat()
    {
        if (_sunucu is { } sunucu)
        {
            var arama = aramaKutusu.Text;
            _isler?.Baslat(iptal => sunucu.BaslatAsync(arama, iptal), "baslat");
        }
    }

    private void UygulaDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            kayitGorunumu.CloseEditor();
            _isler?.Baslat(iptal => sunucu.UygulaAsync(iptal), "uygula");
        }
    }

    private void AramaTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
        SayimiBaslat();
    }

    private void OkutmaTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
        var secilen = _satirKullaniciSecti ? kayitGorunumu.GetRow(kayitGorunumu.FocusedRowHandle) as SayimSatiriGorunumu : null;
        _satirKullaniciSecti = false;
        _sunucu?.Okut(okutmaKutusu.Text, secilen);
    }

    private void SeciliSatirDegisti(object? gonderen, FocusedRowChangedEventArgs e)
    {
        if (!_programatikSecim)
        {
            _satirKullaniciSecti = true;
        }
    }

    private void SatirTiklandi(object? gonderen, RowClickEventArgs e) => _satirKullaniciSecti = true;

    private void SayilanDegisti(object? gonderen, CellValueChangedEventArgs e)
    {
        kayitGorunumu.RefreshRow(e.RowHandle);
        _sunucu?.SayilanDegisti();
    }

    private void SayilanDogrulaniyor(object? gonderen, BaseContainerValidateEditorEventArgs e)
    {
        if (kayitGorunumu.FocusedColumn != sutunSayilan)
        {
            return;
        }
        if (e.Value is not null && decimal.TryParse(e.Value.ToString(), out var miktar) && miktar < 0)
        {
            e.Valid = false;
            e.ErrorText = "Sayılan miktar negatif olamaz. Sıfır ya da daha büyük bir sayı yazın.";
        }
    }

    private void HucreBoyaniyor(object? gonderen, RowCellStyleEventArgs e)
    {
        if (_tema is null || (e.Column != sutunFark && e.Column != sutunTutarFarki) || kayitGorunumu.GetRow(e.RowHandle) is not SayimSatiriGorunumu satir)
        {
            return;
        }
        if (satir.Fark is not { } fark || fark == 0)
        {
            return;
        }
        var cift = _tema.DurumRenginiGetir(fark > 0 ? DurumRengi.Bilgi : DurumRengi.Risk);
        e.Appearance.BackColor = cift.Zemin;
        e.Appearance.ForeColor = cift.Yazi;
        e.Appearance.Options.UseBackColor = true;
        e.Appearance.Options.UseForeColor = true;
    }
}
