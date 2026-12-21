using Liganta.Core.Urunler;

namespace Liganta.Core.Receteler;

public sealed record ElleReceteGirdisi(
    string EReceteNo,
    Guid HastaId,
    string DoktorAdi,
    string? DoktorBransi,
    DateOnly Tarih,
    ReceteTuru ReceteTuru,
    KatilimStatusu KatilimStatusu,
    IReadOnlyList<ElleReceteKalemi> Kalemler);

public sealed record ElleReceteKalemi(string IlacAdi, string EtkenMadde, string? AtcKodu, string Doz, int KutuAdedi, int KullanimSuresiGun);
