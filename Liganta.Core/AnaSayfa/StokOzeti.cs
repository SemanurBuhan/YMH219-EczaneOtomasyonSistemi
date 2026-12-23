namespace Liganta.Core.AnaSayfa;

public sealed record StokOzeti(
    int ToplamUrunSayisi,
    int KritikStokUrunSayisi,
    int TukenenUrunSayisi,
    int MiadiYaklasanKutuSayisi,
    int MiadiYaklasanPartiSayisi,
    decimal MiadiYaklasanToplamDeger,
    int MiadGunu)
{
    public string KritikVeTukenenMetni => $"{KritikStokUrunSayisi} kritik, {TukenenUrunSayisi} tükenmiş";
}
