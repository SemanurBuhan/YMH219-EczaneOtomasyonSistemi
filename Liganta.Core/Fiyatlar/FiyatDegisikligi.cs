using Liganta.Core.Urunler;

namespace Liganta.Core.Fiyatlar;

public sealed record FiyatDegisikligi(Guid UrunId, string UrunAdi, Barkod Barkod, decimal EskiFiyat, decimal YeniFiyat)
{
    public decimal Fark => YeniFiyat - EskiFiyat;

    public decimal? YuzdeDegisim => EskiFiyat == 0 ? null : Math.Round(Fark / EskiFiyat * 100, 2, MidpointRounding.AwayFromZero);

    public bool ArtisMi => Fark > 0;

    public string? Uyari => FiyatUyariEsikleri.UyariMesaji(UrunAdi, EskiFiyat, YeniFiyat);

    public bool UyariVar => Uyari is not null;
}
