namespace Liganta.Core.Stok.Hatalar;

public sealed class UrunBulunamadiHatasi : StokHatasi
{
    public string? Barkod { get; }

    public Guid? UrunId { get; }

    public UrunBulunamadiHatasi(string barkod)
        : base($"{barkod} barkodlu ürün kayıtlı değil. Önce ürün kartı açılmalıdır.")
    {
        Barkod = barkod;
    }

    public UrunBulunamadiHatasi(Guid urunId)
        : base($"{urunId} kimlikli ürün bulunamadı. Ürün silinmiş ya da hiç kaydedilmemiş olabilir.")
    {
        UrunId = urunId;
    }
}
