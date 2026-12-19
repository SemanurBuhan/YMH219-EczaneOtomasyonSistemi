using Liganta.Core.Arayuzler;

namespace Liganta.Tests.Sahteler;

public sealed class SahteAskidakiKutuRepository : IAskidakiKutuRepository
{
    private readonly SahteStokRepository _stok;
    private readonly SahteSatisRepository _satislar;

    public SahteAskidakiKutuRepository(SahteStokRepository stok, SahteSatisRepository satislar)
    {
        _stok = stok;
        _satislar = satislar;
    }

    public Task<int> SahipsizAyrilmisKutulariBirakAsync(DateTime sinir, DateTime zaman, CancellationToken iptal = default)
    {
        lock (_stok.Kutular)
        {
            var sahipli = _satislar.Satislar
                .Where(s => s.AcikMi)
                .SelectMany(s => s.Kalemler)
                .Where(k => k.KutuAyrildi && k.KarekodKutuId is not null)
                .Select(k => k.KarekodKutuId!.Value)
                .ToHashSet();
            var birakilacaklar = _stok.Kutular
                .Where(k => k.AyrildiMi && k.SonDurumTarihi is { } tarih && tarih < sinir && !sahipli.Contains(k.Id))
                .ToList();
            foreach (var kutu in birakilacaklar)
            {
                kutu.AyirmayiBirak(zaman);
            }
            return Task.FromResult(birakilacaklar.Count);
        }
    }
}
