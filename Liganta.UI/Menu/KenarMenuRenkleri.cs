using Liganta.UI.Tema;

namespace Liganta.UI.Menu;

public sealed record KenarMenuRenkleri(
    Color Zemin,
    Color GrupEtiketi,
    Color OgeYazisi,
    Color OgeUstunde,
    Color SecimZemini,
    Color SecimYazisi,
    Color SecimKisayolu,
    Color Cizgi,
    Color IkincilYazi,
    Color Vurgu,
    Color AvatarZemini,
    Color KisayolCercevesi,
    Color MarkaCercevesi)
{
    private static Color Renk(string onaltilik) => ColorTranslator.FromHtml(onaltilik);

    public static KenarMenuRenkleri Uret(TemaPaleti tema)
    {
        ArgumentNullException.ThrowIfNull(tema);
        var karanlik = tema.KaranlikMi;
        return new KenarMenuRenkleri(
            tema.MenuZemini,
            Renk("#86A49B"),
            Renk("#D5E3DE"),
            Renk(karanlik ? "#17282A" : "#1C4640"),
            tema.SayfaZemini,
            karanlik ? Color.White : Renk("#12332F"),
            Renk(karanlik ? "#5C8A80" : "#9FB9B1"),
            Renk(karanlik ? "#1E302C" : "#23504A"),
            Renk("#9FB9B1"),
            Color.White,
            Renk("#2E6158"),
            Renk("#3B6A62"),
            Renk("#2F5A52"));
    }
}
