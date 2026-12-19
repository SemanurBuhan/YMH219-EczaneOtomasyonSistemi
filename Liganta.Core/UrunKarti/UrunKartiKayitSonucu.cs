using Liganta.Core.Dogrulama;

namespace Liganta.Core.UrunKarti;

public sealed record UrunKartiKayitSonucu(DogrulamaSonucu Dogrulama, Guid? UrunId)
{
    public const string FiyatOnayMetni = "Fiyat doğruysa Fiyatı kaydet'e basın; yanlış yazıldıysa Vazgeç ile dönüp düzeltin.";

    public string? FiyatUyarisi { get; private init; }

    public bool FiyatOnayiGerekli => FiyatUyarisi is not null;

    public bool Basarili => Dogrulama.GecerliMi && UrunId is not null;

    public static UrunKartiKayitSonucu Kaydedildi(Guid urunId) => new(DogrulamaSonucu.Gecerli(), urunId);

    public static UrunKartiKayitSonucu Kaydedilmedi(DogrulamaSonucu dogrulama) => new(dogrulama, null);

    public static UrunKartiKayitSonucu FiyatOnayiBekliyor(string uyari) => new(DogrulamaSonucu.Gecerli(), null) { FiyatUyarisi = uyari };
}
