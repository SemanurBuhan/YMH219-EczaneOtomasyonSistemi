using Liganta.UI.Tema;

namespace Liganta.UI.UstCubuk;

public sealed class UstCubukSunucusu
{
    private readonly IUstCubukGorunumu _gorunum;
    private readonly IDurumKaynagi _durumKaynagi;
    private readonly TemaYoneticisi _tema;

    public UstCubukSunucusu(IUstCubukGorunumu gorunum, IDurumKaynagi durumKaynagi, TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(durumKaynagi);
        ArgumentNullException.ThrowIfNull(tema);
        _gorunum = gorunum;
        _durumKaynagi = durumKaynagi;
        _tema = tema;
        _durumKaynagi.DurumDegisti += (_, _) => Yenile();
        _tema.TemaDegisti += (_, _) => Yenile();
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
