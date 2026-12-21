namespace Liganta.Core.Receteler;

public static class KatilimPayiKurallari
{
    public const int ReceteBasiSabitKalemSayisi = 3;

    public const decimal ReceteBasiSabitPay = 3.00m;

    public const decimal EkKalemBasinaPay = 1.00m;

    public const decimal CalisanOrani = 0.20m;

    public const decimal EmekliOrani = 0.10m;

    public static decimal IlacOrani(KatilimStatusu statu, bool gecerliRaporluMu) => statu switch
    {
        KatilimStatusu.Muaf => 0m,
        _ when gecerliRaporluMu => 0m,
        KatilimStatusu.Emekli => EmekliOrani,
        _ => CalisanOrani
    };

    public static decimal ReceteBasiPay(KatilimStatusu statu, int kalemSayisi)
    {
        if (statu == KatilimStatusu.Muaf || kalemSayisi <= 0)
        {
            return 0m;
        }
        return ReceteBasiSabitPay + Math.Max(0, kalemSayisi - ReceteBasiSabitKalemSayisi) * EkKalemBasinaPay;
    }
}
