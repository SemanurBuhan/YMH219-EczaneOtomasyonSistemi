namespace Liganta.Core.AnaSayfa;

public sealed record StokOzeti(
    int ToplamUrunSayisi,
    int KritikStokUrunSayisi,
    int MiadiYaklasanKutuSayisi,
    int MiadiYaklasanPartiSayisi,
    decimal MiadiYaklasanToplamDeger,
    int MiadGunu);
