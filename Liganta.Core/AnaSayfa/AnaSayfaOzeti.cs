namespace Liganta.Core.AnaSayfa;

public sealed record AnaSayfaOzeti(
    DateTime Zaman,
    string Selam,
    string TarihMetni,
    StokOzeti Stok,
    IReadOnlyList<IlgilenilecekIs> Isler,
    GunSatisi? Satis = null)
{
    public int IsSayisi => Isler.Count;

    public string IsSayisiMetni => IsSayisi == 0
        ? "Bugün bekleyen iş yok."
        : $"Bugün sizi {IsSayisi} iş bekliyor.";
}
