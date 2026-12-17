namespace Liganta.Core.Sayim;

public sealed record SayimUygulamaSonucu(
    int DuzeltilenPartiSayisi,
    int ToplamFazla,
    int ToplamEksik,
    decimal TutarFarki,
    int SayilmayanSatirSayisi)
{
    public bool FarkVarMi => DuzeltilenPartiSayisi > 0;
}
