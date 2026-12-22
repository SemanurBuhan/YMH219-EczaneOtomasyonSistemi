using Liganta.Core.Receteler;
using Liganta.Core.Urunler;

namespace Liganta.Core.DisSistemler;

public sealed record EReceteBilgisi(
    string EReceteNo,
    string HastaAdSoyad,
    string DoktorAdi,
    string? DoktorBransi,
    DateOnly Tarih,
    ReceteTuru ReceteTuru,
    KatilimStatusu KatilimStatusu,
    IReadOnlyList<EReceteIlacBilgisi> Ilaclar,
    string? HastaTcKimlikNo = null,
    DateOnly? HastaDogumTarihi = null);

public sealed record EReceteIlacBilgisi(
    string IlacAdi,
    string EtkenMadde,
    string? AtcKodu,
    string Doz,
    int KutuAdedi,
    int KullanimSuresiGun,
    EReceteRaporBilgisi? Rapor = null);

public sealed record EReceteRaporBilgisi(string RaporNo, string TaniKodu, string TaniAdi, DateOnly Baslangic, DateOnly Bitis);
