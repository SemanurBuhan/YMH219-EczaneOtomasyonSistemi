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
            Renk(karanlik ? "#8D9894" : "#86A49B"),
            Renk(karanlik ? "#D9DEDC" : "#D5E3DE"),
            Renk(karanlik ? "#1F2625" : "#1C4640"),
            tema.SayfaZemini,
            karanlik ? Color.White : Renk("#12332F"),
            Renk(karanlik ? "#7FA99F" : "#9FB9B1"),
            Renk(karanlik ? "#252C2B" : "#23504A"),
            Renk(karanlik ? "#A7B0AD" : "#9FB9B1"),
            Color.White,
            Renk(karanlik ? "#1F5A50" : "#2E6158"),
            Renk(karanlik ? "#3E4846" : "#3B6A62"),
            Renk(karanlik ? "#343D3B" : "#2F5A52"));
    }
}
