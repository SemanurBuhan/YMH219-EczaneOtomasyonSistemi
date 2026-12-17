namespace Liganta.UI.Ekranlar.Sayim;

public sealed record SayimOzeti(int SayilanSatir, int ToplamSatir, int Fazla, int Eksik, decimal TutarFarki)
{
    public static SayimOzeti Bos { get; } = new(0, 0, 0, 0, 0m);
}
