using Liganta.Core.Urunler;

namespace Liganta.Core.Arayuzler;

public static class UrunRepositoryUzantilari
{
    public static async Task<Urun?> GtinIleBulAsync(this IUrunRepository repository, Barkod barkod, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(barkod);

        var urun = await repository.BarkodlaBulAsync(barkod, iptal);
        if (urun is not null)
        {
            return urun;
        }

        var esdeger = EsdegerBarkod(barkod);
        return esdeger is null ? null : await repository.BarkodlaBulAsync(esdeger, iptal);
    }

    public static Barkod? EsdegerBarkod(Barkod barkod)
    {
        ArgumentNullException.ThrowIfNull(barkod);
        var deger = barkod.Deger;
        if (deger.Length == 14 && deger[0] == '0')
        {
            return new Barkod(deger[1..]);
        }
        if (deger.Length == 13)
        {
            return new Barkod("0" + deger);
        }
        return null;
    }
}
