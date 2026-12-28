using System.Collections.Concurrent;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Asistan;

public sealed class SutOzetDeposu
{
    private readonly Func<SutDuyurusu, CancellationToken, Task<SutOzeti>> _ozetle;
    private readonly ConcurrentDictionary<Guid, SutOzeti> _hazirlar = new();
    private readonly Dictionary<Guid, Task> _surenler = [];
    private readonly Lock _kilit = new();

    public SutOzetDeposu(Func<SutDuyurusu, CancellationToken, Task<SutOzeti>> ozetle)
    {
        ArgumentNullException.ThrowIfNull(ozetle);
        _ozetle = ozetle;
    }

    public SutOzeti Getir(SutDuyurusu duyuru)
    {
        ArgumentNullException.ThrowIfNull(duyuru);
        return _hazirlar.TryGetValue(duyuru.Id, out var ozet) ? ozet : SutOzeti.Hazir(duyuru);
    }

    public Task HazirlaAsync(IEnumerable<SutDuyurusu> duyurular, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(duyurular);
        return Task.WhenAll(duyurular.DistinctBy(d => d.Id).Select(d => BirDuyuruAsync(d, iptal)).ToList());
    }

    private Task BirDuyuruAsync(SutDuyurusu duyuru, CancellationToken iptal)
    {
        lock (_kilit)
        {
            if (_hazirlar.ContainsKey(duyuru.Id))
            {
                return Task.CompletedTask;
            }
            if (_surenler.TryGetValue(duyuru.Id, out var suren))
            {
                return suren.WaitAsync(iptal);
            }
            return _surenler[duyuru.Id] = Task.Run(() => OzetleAsync(duyuru, iptal), CancellationToken.None);
        }
    }

    private async Task OzetleAsync(SutDuyurusu duyuru, CancellationToken iptal)
    {
        try
        {
            var ozet = await _ozetle(duyuru, iptal);
            if (ozet.YapayZekaMi)
            {
                _hazirlar[duyuru.Id] = ozet;
            }
        }
        finally
        {
            lock (_kilit)
            {
                _surenler.Remove(duyuru.Id);
            }
        }
    }
}
