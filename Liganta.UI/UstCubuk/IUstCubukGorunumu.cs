namespace Liganta.UI.UstCubuk;

public interface IUstCubukGorunumu
{
    void SablonuUygula(string html, string css, IReadOnlyDictionary<string, string> simgeler);
}
