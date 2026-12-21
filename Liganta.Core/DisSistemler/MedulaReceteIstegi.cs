namespace Liganta.Core.DisSistemler;

public sealed record MedulaReceteIstegi(
    Guid IslemAnahtari,
    string EReceteNo,
    IReadOnlyList<MedulaKutuBilgisi> Kutular,
    decimal IlacToplami,
    decimal KatilimPayi);

public sealed record MedulaKutuBilgisi(Guid ReceteKalemiId, Guid KarekodKutuId, string HamKarekod, decimal BirimFiyat);
