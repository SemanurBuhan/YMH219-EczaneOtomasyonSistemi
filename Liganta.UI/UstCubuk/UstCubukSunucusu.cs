using Liganta.UI.Tema;

namespace Liganta.UI.UstCubuk;

public sealed class UstCubukSunucusu : IDisposable
{
    private readonly IUstCubukGorunumu _gorunum;
    private readonly IDurumKaynagi _durumKaynagi;
    private readonly TemaYoneticisi _tema;
    private readonly EventHandler _degisti;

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
        _gorunum.SablonuUygula(UstCubukSablonu.Html(_durumKaynagi.Durumlar, etkin), UstCubukSablonu.Css(etkin), UstCubukSablonu.Simgeler(etkin));
    }

    public void ElemanTiklandi(string? elemanKimligi)
    {
        if (elemanKimligi == UstCubukSablonu.TemaDugmesiKimligi)
        {
            _tema.AydinlikKaranlikGecisYap();
        }
    }
}
