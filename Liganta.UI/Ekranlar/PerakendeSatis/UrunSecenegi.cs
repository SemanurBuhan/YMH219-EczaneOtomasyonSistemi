using Liganta.Core.Urunler;

namespace Liganta.UI.Ekranlar.PerakendeSatis;

public sealed class UrunSecenegi
{
    public UrunSecenegi(Guid urunId, string ad, string barkod, decimal fiyat, string tur)
    {
        UrunId = urunId;
        Ad = ad;
        Barkod = barkod;
        Fiyat = fiyat;
        Tur = tur;
    }

    public Guid UrunId { get; }

    public string Ad { get; }

    public string Barkod { get; }

    public decimal Fiyat { get; }

    public string Tur { get; }

    public static UrunSecenegi Olustur(Urun urun)
    {
        ArgumentNullException.ThrowIfNull(urun);
        return new UrunSecenegi(urun.Id, urun.Ad, urun.Barkod.Deger, urun.SatisFiyati, urun.TurAdi);
    }
}
