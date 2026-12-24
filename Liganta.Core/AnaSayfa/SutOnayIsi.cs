using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.Core.AnaSayfa;

public sealed class SutOnayIsi : IBekleyenIsKaynagi
{
    private readonly ISutTakipRepository _duyurular;

    public SutOnayIsi(ISutTakipRepository duyurular)
    {
        ArgumentNullException.ThrowIfNull(duyurular);
        _duyurular = duyurular;
    }

    public Yetki GerekliYetki => Yetki.SutTakibi;

    public async Task<IlgilenilecekIs?> GetirAsync(CancellationToken iptal = default)
    {
        var bekleyen = await _duyurular.BekleyenleriGetirAsync(iptal);
        return bekleyen.Count == 0 ? null : new IlgilenilecekIs(
            IlgilenilecekIsTuru.SutOnayi,
            IsOnemi.Orta,
            bekleyen.Count,
            $"{bekleyen.Count} SUT değişikliği onayınızı bekliyor",
            "Onaylanana kadar yeni kural reçete kontrolüne girmez; bu reçeteleri elle kontrol edin.",
            "SUT takibini aç");
    }
}
