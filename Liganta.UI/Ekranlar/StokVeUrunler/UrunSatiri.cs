namespace Liganta.UI.Ekranlar.StokVeUrunler;

public sealed record UrunSatiri(
    Guid Id,
    string Ad,
    string Barkod,
    string Tur,
    decimal SatisFiyati,
    int KdvOrani,
    int ToplamStok,
    int KritikSeviye,
    StokDurumu Durum)
{
    public string DurumMetni => Durum switch
    {
        StokDurumu.Tukendi => "Tükendi",
        StokDurumu.KritikAltinda => "Kritik altında",
        _ => "Yeterli"
    };

    public static StokDurumu DurumBelirle(int toplamStok, int kritikSeviye)
    {
        if (toplamStok <= 0)
        {
            return StokDurumu.Tukendi;
        }
        return kritikSeviye > 0 && toplamStok < kritikSeviye ? StokDurumu.KritikAltinda : StokDurumu.Yeterli;
    }
}
