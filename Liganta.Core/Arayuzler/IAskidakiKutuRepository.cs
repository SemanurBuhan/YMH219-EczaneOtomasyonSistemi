namespace Liganta.Core.Arayuzler;

public interface IAskidakiKutuRepository
{
    Task<int> SahipsizAyrilmisKutulariBirakAsync(DateTime sinir, DateTime zaman, CancellationToken iptal = default);
}
