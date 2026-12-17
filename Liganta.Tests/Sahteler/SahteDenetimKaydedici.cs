using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;

namespace Liganta.Tests.Sahteler;

public sealed class SahteDenetimKaydedici : IDenetimKaydedici
{
    public sealed record Kayit(DenetimIslemi Islem, Guid? KullaniciId, string? KullaniciAdi, string? Aciklama);

    public List<Kayit> Kayitlar { get; } = [];

    public Task KaydetAsync(DenetimIslemi islem, string? aciklama = null, CancellationToken iptal = default)
    {
        Kayitlar.Add(new Kayit(islem, null, null, aciklama));
        return Task.CompletedTask;
    }

    public Task KullaniciAdinaKaydetAsync(DenetimIslemi islem, Guid? kullaniciId, string? kullaniciAdi, string? aciklama = null, CancellationToken iptal = default)
    {
        Kayitlar.Add(new Kayit(islem, kullaniciId, kullaniciAdi, aciklama));
        return Task.CompletedTask;
    }
}
