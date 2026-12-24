namespace Liganta.Core.Siparisler;

public sealed record StokHizi(Guid UrunId, string UrunAdi, string Barkod, bool IlacMi, int Stok, int KritikSeviye, int SatilanAdet);
