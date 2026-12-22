namespace Liganta.Core.Sut.Takip;

public sealed record KesintiGirdisi(DateOnly Tarih, decimal Tutar, string SgkGerekcesi, string? EReceteNo = null, Guid? IlgiliKuralId = null);

public sealed record KesintiSatiri(
    Guid Id,
    DateOnly Tarih,
    decimal Tutar,
    string SgkGerekcesi,
    string? EReceteNo,
    Guid? IlgiliKuralId,
    string? IlgiliKuralKodu,
    SutKuralTipi? IlgiliKuralTipi,
    KesintiItirazDurumu ItirazDurumu);

public sealed record KuralOnerisi(
    string Gerekce,
    int Sayi,
    decimal ToplamTutar,
    DateOnly IlkTarih,
    DateOnly SonTarih,
    string? KuralKodu,
    string Ozet,
    string Oneri,
    IReadOnlyList<KesintiSatiri> Kesintiler);
