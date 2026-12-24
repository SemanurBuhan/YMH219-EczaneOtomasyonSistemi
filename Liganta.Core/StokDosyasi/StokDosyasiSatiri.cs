using Liganta.Core.Urunler;

namespace Liganta.Core.StokDosyasi;

public sealed record StokDosyasiSatiri(
    int SatirNo,
    Barkod Barkod,
    string UrunAdi,
    bool IlacMi,
    string? EtkenMadde,
    string? AtcKodu,
    ReceteTuru ReceteTuru,
    bool Receteli,
    UrunKategorisi Kategori,
    string? Marka,
    decimal SatisFiyati,
    int KdvOrani,
    int KritikStok,
    int Miktar,
    string? PartiNo,
    DateOnly? SonKullanmaTarihi,
    decimal AlisFiyati,
    IReadOnlyList<string> SeriNumaralari)
{
    public Urun UrunOlustur() => IlacMi
        ? new Ilac(UrunAdi, Barkod, SatisFiyati, KdvOrani, KritikStok, EtkenMadde ?? string.Empty, ReceteTuru, AtcKodu, Receteli)
        : new IlacDisiUrun(UrunAdi, Barkod, SatisFiyati, KdvOrani, KritikStok, Kategori, Marka);
}
