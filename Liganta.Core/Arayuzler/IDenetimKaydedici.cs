using Liganta.Core.Denetim;

namespace Liganta.Core.Arayuzler;

public interface IDenetimKaydedici
{
    Task KaydetAsync(DenetimIslemi islem, string? aciklama = null, CancellationToken iptal = default);

    Task KullaniciAdinaKaydetAsync(DenetimIslemi islem, Guid? kullaniciId, string? kullaniciAdi, string? aciklama = null, CancellationToken iptal = default);
}
