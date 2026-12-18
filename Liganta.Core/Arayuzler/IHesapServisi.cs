using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IHesapServisi
{
    Task<KullaniciIslemSonucu> ParolaDegistirAsync(string eskiParola, string yeniParola, string yeniParolaTekrar, CancellationToken iptal = default);

    Task OturumuKapatAsync(CancellationToken iptal = default);
}
