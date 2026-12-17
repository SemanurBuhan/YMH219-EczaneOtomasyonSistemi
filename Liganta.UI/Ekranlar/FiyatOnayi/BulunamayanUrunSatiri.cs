using Liganta.Core.Fiyatlar;

namespace Liganta.UI.Ekranlar.FiyatOnayi;

public sealed record BulunamayanUrunSatiri(string Barkod, string ListedekiAd, decimal ListedekiFiyat)
{
    public static BulunamayanUrunSatiri Olustur(FiyatListesiSatiri satir)
    {
        ArgumentNullException.ThrowIfNull(satir);
        return new BulunamayanUrunSatiri(satir.Barkod.Deger, satir.UrunAdi ?? "Adı listede yok", satir.YeniFiyat);
    }
}
