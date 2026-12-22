using System.Runtime.InteropServices;
using DevExpress.XtraEditors;

namespace Liganta.UI.Ortak;

public static class KaydirmaCubuklari
{
    private const string KaranlikTema = "DarkMode_Explorer";
    private const string AydinlikTema = "Explorer";

    private static readonly HashSet<Control> Bekleyenler = [];
    private static readonly HashSet<Control> Izlenenler = [];

    public static bool Karanlik { get; private set; }

    public static void Uygula(Control kok, bool karanlik)
    {
        ArgumentNullException.ThrowIfNull(kok);
        Karanlik = karanlik;
        Dolas(kok);
    }

    public static bool YerelKaydirmaliMi(Control kontrol) =>
        kontrol is EkranKabi || (kontrol is ScrollableControl { AutoScroll: true } && kontrol is not XtraScrollableControl);

    private static void Dolas(Control kontrol)
    {
        if (Izlenenler.Add(kontrol))
        {
            kontrol.ControlAdded += AltEklendi;
            kontrol.Disposed += (_, _) => Izlenenler.Remove(kontrol);
        }
        if (YerelKaydirmaliMi(kontrol))
        {
            TemaVer(kontrol);
        }
        foreach (Control alt in kontrol.Controls)
        {
            Dolas(alt);
        }
    }

    private static void TemaVer(Control kontrol)
    {
        if (kontrol.IsHandleCreated)
        {
            _ = SetWindowTheme(kontrol.Handle, Karanlik ? KaranlikTema : AydinlikTema, null);
            return;
        }
        if (Bekleyenler.Add(kontrol))
        {
            kontrol.HandleCreated += TutamakOlustu;
            kontrol.Disposed += (_, _) => Bekleyenler.Remove(kontrol);
        }
    }

    private static void AltEklendi(object? gonderen, ControlEventArgs e)
    {
        if (e.Control is { } alt)
        {
            Dolas(alt);
        }
    }

    private static void TutamakOlustu(object? gonderen, EventArgs e)
    {
        if (gonderen is Control kontrol)
        {
            _ = SetWindowTheme(kontrol.Handle, Karanlik ? KaranlikTema : AydinlikTema, null);
        }
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr pencere, string? uygulamaAdi, string? kimlikListesi);
}
