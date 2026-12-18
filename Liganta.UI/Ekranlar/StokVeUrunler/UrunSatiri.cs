using System.Globalization;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public sealed record UrunSatiri(
    Guid Id,
    string Ad,
    string Aciklama,
    string Barkod,
    string Tur,
    decimal SatisFiyati,
    int KdvOrani,
    int ToplamStok,
    int KritikSeviye,
    DateOnly? EnYakinMiad,
    bool MiadiYaklasiyor,
    StokDurumu Durum)
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public string DurumMetni => Durum switch
    {
        StokDurumu.Tukendi => "Tükendi",
        StokDurumu.KritikAltinda => "Kritik seviyede",
        StokDurumu.MiadiYaklasiyor => "Miadı yaklaşıyor",
        _ => "Normal"
    };

    public string EnYakinMiadMetni
    {
        get
        {
            if (EnYakinMiad is not { } miad)
            {
                return "Stok yok";
            }
            var metin = miad.ToString("MMMM yyyy", Turkce);
            return char.ToUpper(metin[0], Turkce) + metin[1..];
        }
    }

    public static StokDurumu DurumBelirle(int toplamStok, int kritikSeviye, bool miadiYaklasiyor = false)
    {
        if (toplamStok <= 0)
        {
            return StokDurumu.Tukendi;
        }
        if (kritikSeviye > 0 && toplamStok < kritikSeviye)
        {
            return StokDurumu.KritikAltinda;
        }
        return miadiYaklasiyor ? StokDurumu.MiadiYaklasiyor : StokDurumu.Normal;
    }
}
