namespace Liganta.UI.UstCubuk;

public interface IUstCubukGorunumu
{
    int CubukGenisligi { get; }

    void SablonuUygula(string html, string css, IReadOnlyDictionary<string, string> simgeler);
}
