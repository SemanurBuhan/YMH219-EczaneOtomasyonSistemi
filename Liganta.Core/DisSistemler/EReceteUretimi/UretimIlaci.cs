using Liganta.Core.Urunler;

namespace Liganta.Core.DisSistemler.EReceteUretimi;

public sealed record UretimIlaci(Guid UrunId, string Ad, string EtkenMadde, string? AtcKodu, ReceteTuru ReceteTuru);
