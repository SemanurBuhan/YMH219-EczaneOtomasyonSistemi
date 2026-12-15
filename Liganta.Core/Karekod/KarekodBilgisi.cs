using Liganta.Core.Urunler;

namespace Liganta.Core.Karekod;

public sealed record KarekodBilgisi(Barkod Gtin, string SeriNo, string PartiNo, DateOnly SonKullanmaTarihi)
{
    public bool MiadiDolmusMu(DateOnly bugun) => SonKullanmaTarihi < bugun;
}
