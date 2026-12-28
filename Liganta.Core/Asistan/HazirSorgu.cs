using Liganta.Core.DisSistemler;

namespace Liganta.Core.Asistan;

public enum HazirSorgu
{
    StokDurumu,
    KritikStok,
    MiadiYaklasan,
    BugunkuSatis,
    DonemSatisi,
    EnCokSatanlar,
    ReceteSayisi,
    GidenKutusu,
    HastaSayisi,
    VeresiyeToplami,
    SutDegisiklikleri,
    BaglantiDurumu
}

public sealed record SorguIstegi(HazirSorgu Sorgu, string? Urun = null, int? Gun = null, DisSistemTuru? Sistem = null)
{
    public const int EnFazlaGun = 365;

    public int GunSayisi(int varsayilan) => Math.Clamp(Gun ?? varsayilan, 1, EnFazlaGun);
}
