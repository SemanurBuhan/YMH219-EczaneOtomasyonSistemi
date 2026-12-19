using Liganta.UI.Pencere;
using Liganta.UI.Uygulama;
using Liganta.Core.Isler;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using Liganta.Core.Dogrulama;
using Liganta.Core.UrunKarti;
using Liganta.Core.Urunler;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.UrunKarti;

public partial class UrunKartiFormu : XtraForm, IUrunKartiGorunumu
{
    private readonly TemaYoneticisi? _tema;
    private readonly PencereCercevesi _cerceve;
    private readonly IsTakipcisi _isler;
    private readonly Dictionary<string, BaseEdit> _alanlar = [];
    private readonly Dictionary<string, string> _hatalar = [];
    private UrunKartiSunucusu? _sunucu;
    private bool _doldurulurken;

    public UrunKartiFormu()
        : this(null)
    {
    }

    public UrunKartiFormu(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        _isler = FormIsleri.Bagla(this, "Ürün kartı");
        _cerceve = DiyalogCercevesi.Uygula(this, duzen, _tema);
        AlanlariEsle();
        if (!DesignMode)
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon;
        }
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
    }

    public Guid? KaydedilenUrunId { get; private set; }

    public void SunucuBagla(UrunKartiSunucusu sunucu)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
    }

    public void MesgulGoster(bool mesgul)
    {
        if (IsDisposed)
        {
            return;
        }
        kaydetDugmesi.Enabled = !mesgul;
        kaydetDugmesi.Text = mesgul ? "Kaydediliyor..." : "Kaydet";
    }

    public void KartiGoster(UrunKartiBilgisi bilgi, bool yeniUrun, bool fiyatDegistirilebilir)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        if (IsDisposed)
        {
            return;
        }
        _doldurulurken = true;
        try
        {
            Text = yeniUrun ? "Yeni ürün" : "Ürün kartı";
            turSecimi.SelectedIndex = (int)bilgi.Tur;
            turSecimi.Enabled = yeniUrun;
            adKutusu.Text = bilgi.Ad ?? string.Empty;
            barkodKutusu.Text = bilgi.BarkodMetni ?? string.Empty;
            fiyatKutusu.Value = bilgi.SatisFiyati;
            fiyatKutusu.Properties.ReadOnly = !fiyatDegistirilebilir;
            fiyatOgesi.Text = fiyatDegistirilebilir ? "Satış fiyatı (₺)" : "Satış fiyatı (₺) - yalnızca eczacı değiştirir";
            kdvKutusu.Value = bilgi.KdvOrani;
            kritikKutusu.Value = bilgi.KritikStokSeviyesi;
            etkenKutusu.Text = bilgi.EtkenMadde ?? string.Empty;
            atcKutusu.Text = bilgi.AtcKodu ?? string.Empty;
            receteTuruKutusu.SelectedIndex = (int)bilgi.ReceteTuru;
            recetelimiKutusu.Checked = bilgi.Receteli;
            kategoriKutusu.SelectedIndex = (int)bilgi.Kategori;
            markaKutusu.Text = bilgi.Marka ?? string.Empty;
            TureGoreGrupGoster(bilgi.Tur);
        }
        finally
        {
            _doldurulurken = false;
        }
        ((yeniUrun ? barkodKutusu : adKutusu) as Control).Focus();
    }

    public UrunKartiBilgisi BilgiOku() => new()
    {
        Tur = turSecimi.SelectedIndex == (int)UrunKartiTuru.IlacDisi ? UrunKartiTuru.IlacDisi : UrunKartiTuru.Ilac,
        Ad = adKutusu.Text,
        BarkodMetni = barkodKutusu.Text,
        SatisFiyati = fiyatKutusu.Value,
        KdvOrani = (int)kdvKutusu.Value,
        KritikStokSeviyesi = (int)kritikKutusu.Value,
        EtkenMadde = etkenKutusu.Text,
        AtcKodu = atcKutusu.Text,
        ReceteTuru = (ReceteTuru)Math.Max(0, receteTuruKutusu.SelectedIndex),
        Receteli = recetelimiKutusu.Checked,
        Kategori = (UrunKategorisi)Math.Max(0, kategoriKutusu.SelectedIndex),
        Marka = markaKutusu.Text
    };

    public void DogrulamaGoster(DogrulamaSonucu sonuc)
    {
        ArgumentNullException.ThrowIfNull(sonuc);
        if (IsDisposed)
        {
            return;
        }
        TumHatalariTemizle();
        BaseEdit? ilkHataliAlan = null;
        foreach (var hata in sonuc.Hatalar)
        {
            if (!hata.GenelMi && _alanlar.TryGetValue(hata.Alan, out var alan))
            {
                var mesaj = _hatalar.TryGetValue(hata.Alan, out var onceki) ? $"{onceki} {hata.Mesaj}" : hata.Mesaj;
                _hatalar[hata.Alan] = mesaj;
                hataSaglayici.SetError(alan, mesaj, ErrorType.Critical);
                ilkHataliAlan ??= alan;
            }
            else
            {
                _hatalar[$"genel{_hatalar.Count}"] = hata.Mesaj;
            }
        }
        OzetiYenile();
        ilkHataliAlan?.Focus();
    }

    public void AlanHatasiniTemizle(string alan)
    {
        if (IsDisposed || !_hatalar.Remove(alan))
        {
            return;
        }
        if (_alanlar.TryGetValue(alan, out var kutu))
        {
            hataSaglayici.SetError(kutu, string.Empty);
        }
        OzetiYenile();
    }

    public void GenelHataGoster(string mesaj)
    {
        if (IsDisposed)
        {
            return;
        }
        TumHatalariTemizle();
        _hatalar["genel0"] = mesaj;
        OzetiYenile();
    }

    public void KdvOner(int kdvOrani)
    {
        if (IsDisposed)
        {
            return;
        }
        _doldurulurken = true;
        try
        {
            kdvKutusu.Value = kdvOrani;
        }
        finally
        {
            _doldurulurken = false;
        }
    }

    public void Kapat(Guid urunId)
    {
        KaydedilenUrunId = urunId;
        DialogResult = DialogResult.OK;
    }

    public bool OnayIste(string metin, string onayMetni) => Ortak.OnayPenceresi.Sor(this, metin, onayMetni);

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is { } sunucu && !DesignMode)
        {
            _isler.Baslat(sunucu.YukleAsync, "OnLoad");
        }
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tus)
    {
        if (tus == (Keys.Control | Keys.S))
        {
            KaydetDugmesiTiklandi(this, EventArgs.Empty);
            return true;
        }
        return base.ProcessCmdKey(ref mesaj, tus);
    }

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

    private void AlanlariEsle()
    {
        _alanlar[nameof(UrunKartiBilgisi.Ad)] = adKutusu;
        _alanlar[nameof(UrunKartiBilgisi.BarkodMetni)] = barkodKutusu;
        _alanlar[nameof(UrunKartiBilgisi.SatisFiyati)] = fiyatKutusu;
        _alanlar[nameof(UrunKartiBilgisi.KdvOrani)] = kdvKutusu;
        _alanlar[nameof(UrunKartiBilgisi.KritikStokSeviyesi)] = kritikKutusu;
        _alanlar[nameof(UrunKartiBilgisi.EtkenMadde)] = etkenKutusu;
        _alanlar[nameof(UrunKartiBilgisi.AtcKodu)] = atcKutusu;
        _alanlar[nameof(UrunKartiBilgisi.ReceteTuru)] = receteTuruKutusu;
        _alanlar[nameof(UrunKartiBilgisi.Kategori)] = kategoriKutusu;
        _alanlar[nameof(UrunKartiBilgisi.Marka)] = markaKutusu;
        _alanlar[nameof(UrunKartiBilgisi.Tur)] = turSecimi;
    }

    private void TumHatalariTemizle()
    {
        foreach (var kutu in _alanlar.Values)
        {
            hataSaglayici.SetError(kutu, string.Empty);
        }
        _hatalar.Clear();
    }

    private void BoyutuIcerigeUydur()
    {
        var gereken = duzen.Root.MinSize.Height;
        if (gereken > 0 && gereken != ClientSize.Height)
        {
            _cerceve.IstemciYuksekliginiAyarla(gereken);
        }
    }

    private void OzetiYenile()
    {
        if (_hatalar.Count == 0)
        {
            ozetOgesi.Visibility = LayoutVisibility.Never;
            ozetEtiketi.Text = string.Empty;
            BoyutuIcerigeUydur();
            return;
        }
        var satirlar = _hatalar.Values.Select(m => $"•  {m}");
        ozetEtiketi.Text = "Ürün kaydedilemedi. Aşağıdakileri düzeltip yeniden Kaydet'e basın:" + Environment.NewLine + string.Join(Environment.NewLine, satirlar);
        ozetOgesi.Visibility = LayoutVisibility.Always;
        BoyutuIcerigeUydur();
    }

    private void TureGoreGrupGoster(UrunKartiTuru tur)
    {
        var ilacMi = tur == UrunKartiTuru.Ilac;
        ilacGrubu.Visibility = ilacMi ? LayoutVisibility.Always : LayoutVisibility.Never;
        ilacDisiGrubu.Visibility = ilacMi ? LayoutVisibility.Never : LayoutVisibility.Always;
        BoyutuIcerigeUydur();
    }

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        AnaDugmeBicimi.Uygula(kaydetDugmesi, _tema.Etkin);
        var risk = _tema.DurumRenginiGetir(DurumRengi.Risk);
        ozetEtiketi.Appearance.BackColor = risk.Zemin;
        ozetEtiketi.Appearance.ForeColor = risk.Yazi;
        ozetEtiketi.Appearance.Options.UseBackColor = true;
        ozetEtiketi.Appearance.Options.UseForeColor = true;
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void AlanDegisti(object? gonderen, EventArgs e)
    {
        if (_doldurulurken || gonderen is not BaseEdit kutu)
        {
            return;
        }
        var alan = _alanlar.FirstOrDefault(c => ReferenceEquals(c.Value, kutu)).Key;
        if (alan is not null)
        {
            _sunucu?.AlanDegisti(alan);
        }
    }

    private void TurDegisti(object? gonderen, EventArgs e)
    {
        if (_doldurulurken)
        {
            return;
        }
        var tur = turSecimi.SelectedIndex == (int)UrunKartiTuru.IlacDisi ? UrunKartiTuru.IlacDisi : UrunKartiTuru.Ilac;
        TureGoreGrupGoster(tur);
        _sunucu?.TurDegisti(tur);
        _sunucu?.AlanDegisti(nameof(UrunKartiBilgisi.Tur));
    }

    private void KdvDegisti(object? gonderen, EventArgs e)
    {
        if (_doldurulurken)
        {
            return;
        }
        _sunucu?.KdvElleDegistirildi();
        _sunucu?.AlanDegisti(nameof(UrunKartiBilgisi.KdvOrani));
    }

    private void KaydetDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            _isler.Baslat(iptal => sunucu.KaydetAsync(iptal), "KaydetDugmesiTiklandi");
        }
    }
}
