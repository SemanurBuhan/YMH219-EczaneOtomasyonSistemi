using Liganta.Core.Dogrulama;

namespace Liganta.Core.UrunKarti;

public sealed record UrunKartiKayitSonucu(DogrulamaSonucu Dogrulama, Guid? UrunId)
{
    public bool Basarili => Dogrulama.GecerliMi && UrunId is not null;

    public static UrunKartiKayitSonucu Kaydedildi(Guid urunId) => new(DogrulamaSonucu.Gecerli(), urunId);

    public static UrunKartiKayitSonucu Kaydedilmedi(DogrulamaSonucu dogrulama) => new(dogrulama, null);
}
