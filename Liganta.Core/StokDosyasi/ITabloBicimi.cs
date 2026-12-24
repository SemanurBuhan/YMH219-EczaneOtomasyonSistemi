namespace Liganta.Core.StokDosyasi;

public interface ITabloBicimi
{
    string Uzanti { get; }

    IReadOnlyList<TabloSatiri> Oku(Stream akis);

    void Yaz(Stream akis, IEnumerable<IReadOnlyList<string>> satirlar);
}
