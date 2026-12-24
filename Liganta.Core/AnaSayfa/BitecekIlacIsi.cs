using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.Core.AnaSayfa;

public sealed class BitecekIlacIsi : IBekleyenIsKaynagi
{
    private readonly IKronikIlacServisi _ilaclar;

    public BitecekIlacIsi(IKronikIlacServisi ilaclar)
    {
        ArgumentNullException.ThrowIfNull(ilaclar);
        _ilaclar = ilaclar;
    }

    public Yetki GerekliYetki => Yetki.Hastalar;

    public async Task<IlgilenilecekIs?> GetirAsync(CancellationToken iptal = default)
    {
        var satirlar = await _ilaclar.BitisListesiAsync(iptal: iptal);
        var hastaSayisi = satirlar.Select(s => s.HastaId).Distinct().Count();
        if (hastaSayisi == 0)
        {
            return null;
        }
        var alinabilir = satirlar.Count(s => s.AlinabilirMi);
        return new IlgilenilecekIs(
            IlgilenilecekIsTuru.BitecekIlac,
            IsOnemi.Orta,
            hastaSayisi,
            $"{hastaSayisi} hastanın düzenli ilacı bitiyor",
            $"Listede {satirlar.Count} ilaç var, {alinabilir} tanesi şimdiden alınabilir. Hastayı arayıp haber verebilirsiniz.",
            AnaSayfaOzetServisi.ListeyiAcMetni);
    }
}
