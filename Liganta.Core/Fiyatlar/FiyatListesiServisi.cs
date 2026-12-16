using System.Globalization;
using Liganta.Core.Arayuzler;

namespace Liganta.Core.Fiyatlar;

public sealed class FiyatListesiServisi : IFiyatListesiServisi
{
    private static readonly StringComparer AdKarsilastirici = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly IUrunRepository _urunler;

    public FiyatListesiServisi(IUrunRepository urunler)
    {
        ArgumentNullException.ThrowIfNull(urunler);
        _urunler = urunler;
    }

    public static decimal FiyatYuvarla(decimal fiyat) => Math.Round(fiyat, 2, MidpointRounding.AwayFromZero);

    public async Task<FiyatKarsilastirmaSonucu> KarsilastirAsync(IReadOnlyList<FiyatListesiSatiri> liste, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(liste);

        var degisenler = new List<FiyatDegisikligi>();
        var bulunamayanlar = new List<FiyatListesiSatiri>();
        var degismeyenSayisi = 0;

        foreach (var satir in liste)
        {
            var urun = await _urunler.GtinIleBulAsync(satir.Barkod, iptal);
            if (urun is null)
            {
                bulunamayanlar.Add(satir);
                continue;
            }

            var yeniFiyat = FiyatYuvarla(satir.YeniFiyat);
            if (yeniFiyat != urun.SatisFiyati)
            {
                degisenler.Add(new FiyatDegisikligi(urun.Id, urun.Ad, urun.Barkod, urun.SatisFiyati, yeniFiyat));
            }
            else
            {
                degismeyenSayisi++;
            }
        }

        var sirali = degisenler.OrderBy(d => d.UrunAdi, AdKarsilastirici).ToList();
        return new FiyatKarsilastirmaSonucu(sirali, bulunamayanlar, degismeyenSayisi);
    }

    public async Task<FiyatUygulamaSonucu> UygulaAsync(IReadOnlyCollection<FiyatDegisikligi> onaylananlar, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(onaylananlar);

        var atlananlar = new List<FiyatDegisikligi>();
        var uygulananSayisi = 0;

        foreach (var degisiklik in onaylananlar)
        {
            var urun = await _urunler.GetirAsync(degisiklik.UrunId, iptal);
            if (urun is null || urun.SatisFiyati != degisiklik.EskiFiyat)
            {
                atlananlar.Add(degisiklik);
                continue;
            }

            urun.FiyatGuncelle(degisiklik.YeniFiyat);
            await _urunler.GuncelleAsync(urun, iptal);
            uygulananSayisi++;
        }

        if (uygulananSayisi > 0)
        {
            await _urunler.KaydetAsync(iptal);
        }

        return new FiyatUygulamaSonucu(uygulananSayisi, atlananlar);
    }
}
