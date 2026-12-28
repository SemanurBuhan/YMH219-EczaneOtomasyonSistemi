using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using Microsoft.Win32;

namespace Liganta.UI.Tema;

public sealed class TemaYoneticisi : IDisposable
{
    private const string SkinAdi = "WXI";
    private const string KisiselestirmeAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private readonly KullaniciAyarDeposu _depo;
    private readonly KullaniciAyarlari _ayarlar;
    private bool _baslatildi;

    public TemaYoneticisi(KullaniciAyarDeposu depo)
    {
        ArgumentNullException.ThrowIfNull(depo);
        _depo = depo;
        _ayarlar = depo.Oku();
        Etkin = Cozumle(_ayarlar.Tema);
    }

    public event EventHandler? TemaDegisti;

    public TemaSecimi Secim => _ayarlar.Tema;

    public TemaPaleti Etkin { get; private set; }

    public static DurumRenkCifti DurumRenkleri(TemaPaleti tema, DurumRengi durum) => tema.Durum(durum);

    public DurumRenkCifti DurumRenginiGetir(DurumRengi durum) => Etkin.Durum(durum);

    public void Baslat()
    {
        if (_baslatildi)
        {
            return;
        }
        _baslatildi = true;

        WindowsFormsSettings.DefaultFont = new Font(YaziTipiBul(), 10.5f);
        WindowsFormsSettings.DefaultMenuFont = WindowsFormsSettings.DefaultFont;
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        var skin = CommonSkins.GetSkin(UserLookAndFeel.Default);
        skin.CustomSvgPalettes.Add(new SvgPaletteKey(0, TemaPaleti.Aydinlik.Ad), SvgPaletiUretici.Uret(TemaPaleti.Aydinlik));
        skin.CustomSvgPalettes.Add(new SvgPaletteKey(1, TemaPaleti.Karanlik.Ad), SvgPaletiUretici.Uret(TemaPaleti.Karanlik));
        Uygula();
        OnayKutusuBicimi.Uygula();
        SystemEvents.UserPreferenceChanged += SistemTercihiDegisti;
    }

    public void SecimYap(TemaSecimi secim)
    {
        if (_ayarlar.Tema == secim)
        {
            return;
        }
        _ayarlar.Tema = secim;
        _depo.Yaz(_ayarlar);
        YenidenCozumle();
    }

    public void AydinlikKaranlikGecisYap() =>
        SecimYap(Etkin.KaranlikMi ? TemaSecimi.Aydinlik : TemaSecimi.Karanlik);

    public void Dispose() => SystemEvents.UserPreferenceChanged -= SistemTercihiDegisti;

    private void SistemTercihiDegisti(object? gonderen, UserPreferenceChangedEventArgs e)
    {
        if (_ayarlar.Tema == TemaSecimi.WindowsaUy && e.Category is UserPreferenceCategory.General or UserPreferenceCategory.VisualStyle)
        {
            YenidenCozumle();
        }
    }

    private void YenidenCozumle()
    {
        var yeni = Cozumle(_ayarlar.Tema);
        var eski = Etkin;
        var degisti = !ReferenceEquals(yeni, eski);
        Etkin = yeni;
        if (_baslatildi)
        {
            Uygula();
        }
        if (degisti)
        {
            AcikPencereleriBoya(eski, yeni);
            TemaDegisti?.Invoke(this, EventArgs.Empty);
        }
    }

    private static void AcikPencereleriBoya(TemaPaleti eski, TemaPaleti yeni)
    {
        var eslesme = TemaRenkGecisi.Eslesme(eski, yeni);
        foreach (Form pencere in Application.OpenForms)
        {
            if (!pencere.IsDisposed)
            {
                TemaRenkGecisi.Uygula(pencere, eslesme);
            }
        }
    }

    private void Uygula() => UserLookAndFeel.Default.SetSkinStyle(SkinAdi, Etkin.Ad);

    private static TemaPaleti Cozumle(TemaSecimi secim) => secim switch
    {
        TemaSecimi.Aydinlik => TemaPaleti.Aydinlik,
        TemaSecimi.Karanlik => TemaPaleti.Karanlik,
        _ => WindowsKaranlikMi() ? TemaPaleti.Karanlik : TemaPaleti.Aydinlik
    };

    private static bool WindowsKaranlikMi()
    {
        try
        {
            using var anahtar = Registry.CurrentUser.OpenSubKey(KisiselestirmeAnahtari);
            return anahtar?.GetValue("AppsUseLightTheme") is int deger && deger == 0;
        }
        catch (Exception hata) when (hata is System.Security.SecurityException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string YaziTipiBul()
    {
        using var koleksiyon = new System.Drawing.Text.InstalledFontCollection();
        return koleksiyon.Families.Any(a => a.Name == "Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
    }
}
