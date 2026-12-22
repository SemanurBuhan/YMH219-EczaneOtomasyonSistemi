using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace Liganta.UI.Tema;

public static class TemaRenkGecisi
{
    public static IReadOnlyList<Func<TemaPaleti, Color>> YaziRolleri { get; } =
    [
        p => p.Metin,
        p => p.Baslik,
        p => p.IkincilMetin,
        p => p.Baglanti,
        p => p.Asistan,
        .. Enum.GetValues<DurumRengi>().Select(d => (Func<TemaPaleti, Color>)(p => p.Durum(d).Yazi))
    ];

    public static IReadOnlyList<Func<TemaPaleti, Color>> ZeminRolleri { get; } =
    [
        .. Enum.GetValues<DurumRengi>().Select(d => (Func<TemaPaleti, Color>)(p => p.Durum(d).Zemin)),
        p => p.AnaDugme,
        p => p.AnaDugmeUstunde,
        p => p.Yuzey,
        p => p.IkinciYuzey,
        p => p.SayfaZemini,
        p => p.MenuZemini,
        p => p.Asistan
    ];

    public static IReadOnlyList<Func<TemaPaleti, Color>> CerceveRolleri { get; } =
    [
        p => p.Cizgi,
        p => p.AnaDugme,
        p => p.Asistan,
        p => p.Baglanti,
        .. Enum.GetValues<DurumRengi>().Select(d => (Func<TemaPaleti, Color>)(p => p.Durum(d).Yazi))
    ];

    public static RenkEslesmesi Eslesme(TemaPaleti eski, TemaPaleti yeni)
    {
        ArgumentNullException.ThrowIfNull(eski);
        ArgumentNullException.ThrowIfNull(yeni);
        return new RenkEslesmesi(Sozluk(eski, yeni, YaziRolleri), Sozluk(eski, yeni, ZeminRolleri), Sozluk(eski, yeni, CerceveRolleri));
    }

    private static Dictionary<int, Color> Sozluk(TemaPaleti eski, TemaPaleti yeni, IEnumerable<Func<TemaPaleti, Color>> roller)
    {
        var eslesme = new Dictionary<int, Color>();
        foreach (var rol in roller)
        {
            eslesme.TryAdd(rol(eski).ToArgb(), rol(yeni));
        }
        return eslesme;
    }

    public static int Uygula(Control kok, RenkEslesmesi eslesme)
    {
        ArgumentNullException.ThrowIfNull(kok);
        ArgumentNullException.ThrowIfNull(eslesme);
        var degisen = 0;
        if (kok is BaseStyleControl stilli)
        {
            degisen += Uygula(stilli.Appearance, eslesme);
        }
        if (kok is BaseEdit kutu)
        {
            degisen += Uygula(kutu.Properties.Appearance, eslesme);
        }
        foreach (Control cocuk in kok.Controls)
        {
            degisen += Uygula(cocuk, eslesme);
        }
        return degisen;
    }

    private static int Uygula(AppearanceObject gorunum, RenkEslesmesi eslesme)
    {
        var degisen = 0;
        if (gorunum.Options.UseForeColor && Bul(gorunum.ForeColor, eslesme.Yazi) is { } yazi)
        {
            gorunum.ForeColor = yazi;
            degisen++;
        }
        if (gorunum.Options.UseBackColor && Bul(gorunum.BackColor, eslesme.Zemin) is { } zemin)
        {
            gorunum.BackColor = zemin;
            degisen++;
        }
        if (gorunum.Options.UseBorderColor && Bul(gorunum.BorderColor, eslesme.Cerceve) is { } cerceve)
        {
            gorunum.BorderColor = cerceve;
            degisen++;
        }
        return degisen;
    }

    private static Color? Bul(Color renk, IReadOnlyDictionary<int, Color> eslesme) =>
        !renk.IsEmpty && eslesme.TryGetValue(renk.ToArgb(), out var yeni) && yeni.ToArgb() != renk.ToArgb() ? yeni : null;
}

public sealed record RenkEslesmesi(
    IReadOnlyDictionary<int, Color> Yazi,
    IReadOnlyDictionary<int, Color> Zemin,
    IReadOnlyDictionary<int, Color> Cerceve);
