using DevExpress.Utils.Svg;

namespace Liganta.UI.Tema;

public static class SvgPaletiUretici
{
    public static SvgPalette Uret(TemaPaleti tema)
    {
        ArgumentNullException.ThrowIfNull(tema);
        var palet = new SvgPalette();
        var karanlik = tema.KaranlikMi;

        var ikincilMetinSolu = Karistir(tema.Yuzey, tema.IkincilMetin, 0.55);
        var anaKoyu1 = tema.AnaDugmeUstunde;
        var anaKoyu2 = Karistir(tema.AnaDugme, Color.Black, 0.24);
        var anaAcik = karanlik ? tema.Baglanti : Karistir(tema.AnaDugme, Color.White, 0.8);
        var anaYaziSolu = Karistir(tema.AnaDugme, Color.White, 0.5);

        void Ekle(string ad, Color renk) => palet.Colors.Add(new SvgColor(ad, renk));

        Ekle("Background 200", tema.Yuzey);
        Ekle("Background 100", tema.IkinciYuzey);
        Ekle("Background 0", tema.SayfaZemini);
        Ekle("Background -100", Karistir(tema.SayfaZemini, tema.Metin, 0.06));
        Ekle("Background -200", tema.Cizgi);
        Ekle("Foreground 100", tema.Metin);
        Ekle("Foreground 50", tema.IkincilMetin);
        Ekle("Foreground 25", ikincilMetinSolu);

        Ekle("Edit Background 0", karanlik ? tema.IkinciYuzey : tema.Yuzey);
        Ekle("Edit Background -50", karanlik ? tema.Yuzey : tema.IkinciYuzey);
        Ekle("Edit Background -100", Karistir(tema.Yuzey, tema.AnaDugme, 0.10));
        Ekle("Edit Background -200", Karistir(tema.Yuzey, tema.AnaDugme, 0.16));
        Ekle("Edit Background -300", tema.Cizgi);
        Ekle("Edit Foreground 100", tema.Metin);
        Ekle("Edit Foreground 50", tema.IkincilMetin);
        Ekle("Edit Foreground 25", ikincilMetinSolu);

        Ekle("Line 100", Karistir(tema.Cizgi, tema.IkincilMetin, 0.5));
        Ekle("Line 50", tema.Cizgi);
        Ekle("Line 25", karanlik ? Karistir(tema.Cizgi, tema.Yuzey, 0.5) : Karistir(tema.Cizgi, tema.IkincilMetin, 0.3));

        Ekle("Primary Background 100", anaAcik);
        Ekle("Primary Background 0", tema.AnaDugme);
        Ekle("Primary Background -100", anaKoyu1);
        Ekle("Primary Background -200", anaKoyu2);
        Ekle("Primary Foreground 100", Color.White);
        Ekle("Primary Foreground 25", anaYaziSolu);

        Ekle("Secondary Background 0", tema.AnaDugme);
        Ekle("Secondary Background -100", anaKoyu1);
        Ekle("Secondary Background -200", anaKoyu2);
        Ekle("Secondary Foreground 100", Color.White);
        Ekle("Secondary Foreground 25", anaYaziSolu);

        Ekle("Red", tema.Durum(DurumRengi.Risk).Yazi);
        Ekle("Green", tema.Durum(DurumRengi.Uygun).Yazi);
        Ekle("Blue", tema.Durum(DurumRengi.Bilgi).Yazi);
        Ekle("Yellow", tema.Asistan);
        Ekle("Black", tema.Baslik);
        Ekle("Gray", tema.Cizgi);
        Ekle("White", tema.Yuzey);

        return palet;
    }

    public static Color Karistir(Color birinci, Color ikinci, double oran)
    {
        var ters = 1 - oran;
        return Color.FromArgb(
            255,
            (int)Math.Round(birinci.R * ters + ikinci.R * oran),
            (int)Math.Round(birinci.G * ters + ikinci.G * oran),
            (int)Math.Round(birinci.B * ters + ikinci.B * oran));
    }
}
