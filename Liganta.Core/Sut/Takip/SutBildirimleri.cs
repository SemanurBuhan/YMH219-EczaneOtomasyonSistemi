namespace Liganta.Core.Sut.Takip;

public sealed class SutBildirimleri
{
    public const int EnFazlaRozetSayisi = 9;

    private readonly HashSet<Guid> _gosterilenler = [];
    private IReadOnlyList<SutDuyurusu> _bekleyenler = [];
    private DateTime? _gosterilenSiniri;

    public IReadOnlyList<SutDuyurusu> Okunmamislar => _bekleyenler.Where(OkunmamisMi).ToList();

    public int Sayi => _bekleyenler.Count(OkunmamisMi);

    public void Guncelle(IReadOnlyList<SutDuyurusu> bekleyenler)
    {
        ArgumentNullException.ThrowIfNull(bekleyenler);
        _bekleyenler = bekleyenler.Where(d => d.Durum == SutDuyuruDurumu.Bekliyor).ToList();
    }

    public void GosterildiIsaretle(IEnumerable<SutDuyurusu> duyurular)
    {
        ArgumentNullException.ThrowIfNull(duyurular);
        _gosterilenler.UnionWith(duyurular.Select(d => d.Id));
    }

    public void GosterildiIsaretle(DateTime alinmaSiniriUtc)
    {
        if (_gosterilenSiniri is not { } onceki || alinmaSiniriUtc > onceki)
        {
            _gosterilenSiniri = alinmaSiniriUtc;
        }
    }

    private bool OkunmamisMi(SutDuyurusu duyuru) =>
        !_gosterilenler.Contains(duyuru.Id) && !(_gosterilenSiniri is { } sinir && duyuru.AlinmaZamani <= sinir);

    public static string RozetMetni(int sayi) => sayi switch
    {
        <= 0 => string.Empty,
        > EnFazlaRozetSayisi => $"{EnFazlaRozetSayisi}+",
        _ => sayi.ToString(System.Globalization.CultureInfo.InvariantCulture)
    };
}
