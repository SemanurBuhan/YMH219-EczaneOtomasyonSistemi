namespace Liganta.Core.Sut.Takip;

public enum SutDuyuruTuru
{
    ResmiGazete = 0,
    SgkDuyurusu = 1
}

public static class SutDuyuruTuruUzantilari
{
    public static string Ad(this SutDuyuruTuru tur) => tur switch
    {
        SutDuyuruTuru.ResmiGazete => "Resmî Gazete",
        SutDuyuruTuru.SgkDuyurusu => "SGK duyurusu",
        _ => tur.ToString()
    };
}
