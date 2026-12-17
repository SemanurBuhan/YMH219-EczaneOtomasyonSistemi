using Liganta.Core.Arayuzler;

namespace Liganta.Core.Denetim;

public sealed class KaydetmeyenDenetimKaydedici : IDenetimKaydedici
{
    public static KaydetmeyenDenetimKaydedici Ornek { get; } = new();

    private KaydetmeyenDenetimKaydedici()
    {
    }

    public Task KaydetAsync(DenetimIslemi islem, string? aciklama = null, CancellationToken iptal = default) => Task.CompletedTask;

    public Task KullaniciAdinaKaydetAsync(DenetimIslemi islem, Guid? kullaniciId, string? kullaniciAdi, string? aciklama = null, CancellationToken iptal = default) => Task.CompletedTask;
}
