namespace Liganta.UI.Tema;

public sealed class TemaPaleti
{
    public required string Ad { get; init; }
    public required bool KaranlikMi { get; init; }
    public required Color MenuZemini { get; init; }
    public required Color SayfaZemini { get; init; }
    public required Color Yuzey { get; init; }
    public required Color IkinciYuzey { get; init; }
    public required Color Cizgi { get; init; }
    public required Color Metin { get; init; }
    public required Color Baslik { get; init; }
    public required Color IkincilMetin { get; init; }
    public required Color AnaDugme { get; init; }
    public required Color AnaDugmeUstunde { get; init; }
    public required Color Baglanti { get; init; }
    public required Color Asistan { get; init; }
    public required IReadOnlyDictionary<DurumRengi, DurumRenkCifti> Durumlar { get; init; }

    public DurumRenkCifti Durum(DurumRengi durum) => Durumlar[durum];

    private static Color Renk(string onaltilik) => ColorTranslator.FromHtml(onaltilik);

    public static TemaPaleti Aydinlik { get; } = new()
    {
        Ad = "Liganta Aydınlık",
        KaranlikMi = false,
        MenuZemini = Renk("#12332F"),
        SayfaZemini = Renk("#EDF1EE"),
        Yuzey = Renk("#FFFFFF"),
        IkinciYuzey = Renk("#F6F8F7"),
        Cizgi = Renk("#D8E0DB"),
        Metin = Renk("#22332F"),
        Baslik = Renk("#12332F"),
        IkincilMetin = Renk("#3E4C46"),
        AnaDugme = Renk("#12332F"),
        AnaDugmeUstunde = Renk("#0B221F"),
        Baglanti = Renk("#0B6B5D"),
        Asistan = Renk("#E6B13C"),
        Durumlar = new Dictionary<DurumRengi, DurumRenkCifti>
        {
            [DurumRengi.Uygun] = new(Renk("#DFF2E7"), Renk("#1E5C3E")),
            [DurumRengi.Uyari] = new(Renk("#FDF0D5"), Renk("#7A4600")),
            [DurumRengi.Risk] = new(Renk("#FCE4E1"), Renk("#9B1C12")),
            [DurumRengi.Bilgi] = new(Renk("#E3EDF7"), Renk("#1F4E79"))
        }
    };

    public static TemaPaleti Karanlik { get; } = new()
    {
        Ad = "Liganta Karanlık",
        KaranlikMi = true,
        MenuZemini = Renk("#131918"),
        SayfaZemini = Renk("#171B1B"),
        Yuzey = Renk("#1F2423"),
        IkinciYuzey = Renk("#262C2B"),
        Cizgi = Renk("#363E3C"),
        Metin = Renk("#E1E6E4"),
        Baslik = Renk("#F1F4F3"),
        IkincilMetin = Renk("#C3CCC9"),
        AnaDugme = Renk("#1A8270"),
        AnaDugmeUstunde = Renk("#156C5D"),
        Baglanti = Renk("#5CC7AE"),
        Asistan = Renk("#E6B13C"),
        Durumlar = new Dictionary<DurumRengi, DurumRenkCifti>
        {
            [DurumRengi.Uygun] = new(Renk("#1A2F26"), Renk("#86D4A8")),
            [DurumRengi.Uyari] = new(Renk("#352B15"), Renk("#F2C46B")),
            [DurumRengi.Risk] = new(Renk("#3A1F1C"), Renk("#F4A39A")),
            [DurumRengi.Bilgi] = new(Renk("#1A2A3A"), Renk("#9CC4EE"))
        }
    };
}
