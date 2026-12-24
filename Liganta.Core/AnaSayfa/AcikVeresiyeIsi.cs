using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;

namespace Liganta.Core.AnaSayfa;

public sealed class AcikVeresiyeIsi : IBekleyenIsKaynagi
{
    private readonly ICariServisi _cariler;

    public AcikVeresiyeIsi(ICariServisi cariler)
    {
        ArgumentNullException.ThrowIfNull(cariler);
        _cariler = cariler;
    }

    public Yetki GerekliYetki => Yetki.CariVeVeresiye;

    public async Task<IlgilenilecekIs?> GetirAsync(CancellationToken iptal = default)
    {
        var borclular = await _cariler.BorcluHesaplariGetirAsync(iptal);
        return borclular.Count == 0 ? null : new IlgilenilecekIs(
            IlgilenilecekIsTuru.AcikVeresiye,
            IsOnemi.Dusuk,
            borclular.Count,
            $"{borclular.Count} hesabın açık veresiyesi var",
            $"Toplam borç {Para.Metin(borclular.Sum(b => b.Bakiye))}, en yüksek borç {Para.Metin(borclular.Max(b => b.Bakiye))}.",
            AnaSayfaOzetServisi.ListeyiAcMetni);
    }
}
