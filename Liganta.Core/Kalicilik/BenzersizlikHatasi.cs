namespace Liganta.Core.Kalicilik;

public sealed class BenzersizlikHatasi : KayitCakismasiHatasi
{
    public BenzersizlikHatasi(string? kisitAdi = null, Exception? icHata = null)
        : base("Aynı değerle başka bir kayıt az önce kaydedildi. Yeniden deneyin.", icHata)
    {
        KisitAdi = kisitAdi;
    }

    public string? KisitAdi { get; }
}
