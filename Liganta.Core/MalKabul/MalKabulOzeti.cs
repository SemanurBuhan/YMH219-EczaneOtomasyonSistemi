namespace Liganta.Core.MalKabul;

public sealed record MalKabulOzeti(int OkutulanSayisi, int KabulSayisi, int HataSayisi, int BekleyenSayisi)
{
    public static MalKabulOzeti Bos { get; } = new(0, 0, 0, 0);

    public bool TumuIslendiMi => BekleyenSayisi == 0;
}
