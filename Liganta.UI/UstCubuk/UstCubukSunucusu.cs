using Liganta.UI.Tema;

namespace Liganta.UI.UstCubuk;

public sealed class UstCubukSunucusu
{
    private readonly IUstCubukGorunumu _gorunum;
    private readonly IDurumKaynagi _durumKaynagi;
    private readonly TemaYoneticisi _tema;
    private string? _kullaniciAdi;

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

    public string? KullaniciAdi
    {
        get => _kullaniciAdi;
        set
        {
            _kullaniciAdi = value;
            Yenile();
        }
    }

    public void Yenile()
    {
        var etkin = _tema.Etkin;
        _gorunum.SablonuUygula(UstCubukSablonu.Html(_durumKaynagi.Durumlar, etkin, _kullaniciAdi), UstCubukSablonu.Css(etkin));
    }

    public void ElemanTiklandi(string? elemanKimligi)
    {
        if (elemanKimligi == UstCubukSablonu.TemaDugmesiKimligi)
        {
            _tema.AydinlikKaranlikGecisYap();
        }
    }
}
