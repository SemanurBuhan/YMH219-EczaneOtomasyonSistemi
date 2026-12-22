namespace Liganta.Core.DisSistemler.EReceteUretimi;

public sealed record IlacGrubu(string AtcOneki, string TaniKodu, string TaniAdi, bool Raporlu, IReadOnlyList<string> Dozlar)
{
    public bool Kapsar(UretimIlaci ilac) =>
        ilac.AtcKodu is { } atc && atc.StartsWith(AtcOneki, StringComparison.OrdinalIgnoreCase);
}

public sealed record ReceteBolumu(string Ad, IReadOnlyList<string> Hekimler, IReadOnlyList<IlacGrubu> Gruplar);
