namespace Liganta.Core.DisSistemler;

public sealed record PosIstegi
{
    public decimal Tutar { get; }

    public string BelgeNo { get; }

    public PosIstegi(decimal tutar, string belgeNo)
    {
        if (tutar <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tutar), tutar, "POS'a gönderilecek tutar sıfırdan büyük olmalıdır.");
        }
        if (string.IsNullOrWhiteSpace(belgeNo))
        {
            throw new ArgumentException("POS isteği bir satış numarasına bağlı olmalıdır.", nameof(belgeNo));
        }
        Tutar = decimal.Round(tutar, 2, MidpointRounding.AwayFromZero);
        BelgeNo = belgeNo.Trim();
    }
}
