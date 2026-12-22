namespace Liganta.Core.DisSistemler.EReceteUretimi;

public sealed record IlacGrubu(string AtcOneki, string TaniKodu, string TaniAdi, bool Raporlu, IReadOnlyList<string> Dozlar, HastaCinsiyeti? Cinsiyet = null)
{
    public bool Kapsar(UretimIlaci ilac) =>
        ilac.AtcKodu is { } atc && atc.StartsWith(AtcOneki, StringComparison.OrdinalIgnoreCase);

    public bool HastayaUyarMi(UretimHastasi hasta) =>
        Cinsiyet is not { } gereken || hasta.Cinsiyet == gereken;
}

public sealed record ReceteBolumu(string Ad, IReadOnlyList<string> Hekimler, IReadOnlyList<IlacGrubu> Gruplar, bool CocukBolumu = false)
{
    public const int YetiskinYasi = 18;

    public bool HastayaUyarMi(UretimHastasi hasta, DateOnly bugun) =>
        CocukBolumu == hasta.CocukMu(bugun);
}
