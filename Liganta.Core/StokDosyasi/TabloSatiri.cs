namespace Liganta.Core.StokDosyasi;

public sealed record TabloSatiri(int SatirNo, IReadOnlyList<string> Hucreler)
{
    public string Hucre(int sira) => sira >= 0 && sira < Hucreler.Count ? Hucreler[sira].Trim() : string.Empty;

    public bool BosMu => Hucreler.All(string.IsNullOrWhiteSpace);
}
