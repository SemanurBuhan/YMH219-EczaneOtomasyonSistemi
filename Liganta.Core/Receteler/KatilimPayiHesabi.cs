namespace Liganta.Core.Receteler;

public sealed record KatilimPayiHesabi(
    Guid ReceteId,
    KatilimStatusu KatilimStatusu,
    IReadOnlyList<KalemKatilimi> Kalemler,
    decimal ReceteBasiPay,
    decimal IlacToplami)
{
    public decimal IlacKatilimi => Kalemler.Sum(k => k.KatilimPayi);

    public decimal ToplamKatilimPayi => IlacKatilimi + ReceteBasiPay;

    public decimal KurumPayi => Math.Max(0, IlacToplami - ToplamKatilimPayi);
}

public sealed record KalemKatilimi(Guid KalemId, string IlacAdi, decimal IlacTutari, decimal Oran, bool RaporluMu, decimal KatilimPayi);
