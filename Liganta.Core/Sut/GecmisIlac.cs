using Liganta.Core.Urunler;

namespace Liganta.Core.Sut;

public sealed record GecmisIlac(
    DateOnly Tarih,
    string IlacAdi,
    string EtkenMadde,
    string? AtcKodu,
    int KutuAdedi,
    int KullanimSuresiGun,
    ReceteTuru ReceteTuru)
{
    public DateOnly BitisTarihi => Tarih.AddDays(Math.Max(1, KullanimSuresiGun));
}
