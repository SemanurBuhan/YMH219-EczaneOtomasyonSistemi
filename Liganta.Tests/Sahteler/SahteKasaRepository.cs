using Liganta.Core.Arayuzler;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kasalar;

namespace Liganta.Tests.Sahteler;

public sealed class SahteKasaRepository : IKasaRepository
{
    public List<KasaOturumu> Oturumlar { get; } = [];

    public int KaydetSayisi { get; private set; }

    public int BenzersizlikHatasiVerilecekKaydetSayisi { get; set; }

    public Action? YarisKaybedildi { get; set; }

    public Task<KasaOturumu?> AcikOturumGetirAsync(CancellationToken iptal = default)
        => Task.FromResult(Oturumlar.FirstOrDefault(o => o.AcikMi));

    public Task<KasaOturumu?> GetirAsync(Guid kasaOturumuId, CancellationToken iptal = default)
        => Task.FromResult(Oturumlar.FirstOrDefault(o => o.Id == kasaOturumuId));

    public Task<IReadOnlyList<KasaOturumu>> OturumlariGetirAsync(DateOnly baslangic, DateOnly bitis, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<KasaOturumu>>(Oturumlar.Where(o => o.AcilisGunu >= baslangic && o.AcilisGunu <= bitis).ToList());

    public Task EkleAsync(KasaOturumu oturum, CancellationToken iptal = default)
    {
        Oturumlar.Add(oturum);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(KasaOturumu oturum, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        if (BenzersizlikHatasiVerilecekKaydetSayisi > 0)
        {
            BenzersizlikHatasiVerilecekKaydetSayisi--;
            Oturumlar.RemoveAll(o => o.AcikMi && o.Hareketler.Count == 0);
            YarisKaybedildi?.Invoke();
            throw new BenzersizlikHatasi("ux_kasa_oturumlari_acik", new InvalidOperationException("sahte"));
        }
        return Task.FromResult(0);
    }
}
