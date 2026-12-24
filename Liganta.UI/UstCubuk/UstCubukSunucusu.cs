using Liganta.UI.Tema;

namespace Liganta.UI.UstCubuk;

public sealed class UstCubukSunucusu : IDisposable
{
    private readonly IUstCubukGorunumu _gorunum;
    private readonly IDurumKaynagi _durumKaynagi;
    private readonly TemaYoneticisi _tema;
    private readonly EventHandler _degisti;
    private string _sonHtml = string.Empty;

    public UstCubukSunucusu(IUstCubukGorunumu gorunum, IDurumKaynagi durumKaynagi, TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(durumKaynagi);
        ArgumentNullException.ThrowIfNull(tema);
        _gorunum = gorunum;
        _durumKaynagi = durumKaynagi;
        _tema = tema;
        _degisti = (_, _) => Yenile();
        _durumKaynagi.DurumDegisti += _degisti;
        _tema.TemaDegisti += _degisti;
    }

    public void Dispose()
    {
        _durumKaynagi.DurumDegisti -= _degisti;
        _tema.TemaDegisti -= _degisti;
    }

    public void Yenile()
    {
        var etkin = _tema.Etkin;
        _sonHtml = UstCubukSablonu.Html(_durumKaynagi.Durumlar, etkin, _gorunum.CubukGenisligi);
        _gorunum.SablonuUygula(_sonHtml, UstCubukSablonu.Css(etkin), UstCubukSablonu.Simgeler(etkin));
    }

    public void GenislikDegisti()
    {
        if (UstCubukSablonu.Html(_durumKaynagi.Durumlar, _tema.Etkin, _gorunum.CubukGenisligi) != _sonHtml)
        {
            Yenile();
        }
    }

    public void ElemanTiklandi(string? elemanKimligi)
    {
        if (elemanKimligi == UstCubukSablonu.TemaDugmesiKimligi)
        {
            _tema.AydinlikKaranlikGecisYap();
        }
    }
}
