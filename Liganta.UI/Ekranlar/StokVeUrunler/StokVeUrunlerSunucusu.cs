using Liganta.Core.Arayuzler;
using Liganta.Core.Urunler;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public sealed class StokVeUrunlerSunucusu
{
    private readonly IStokVeUrunlerGorunumu _gorunum;
    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;

    public StokVeUrunlerSunucusu(IStokVeUrunlerGorunumu gorunum, IUrunRepository urunler, IStokRepository stok)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        _gorunum = gorunum;
        _urunler = urunler;
        _stok = stok;
    }

    public async Task YukleAsync(CancellationToken iptal = default)
    {
        _gorunum.YukleniyorGoster(true);
        try
        {
            var urunler = await _urunler.ListeleAsync(true, iptal);
            var miktarlar = await _stok.UrunlerinToplamMiktarlariniGetirAsync(iptal);

            var satirlar = urunler
                .Select(u =>
                {
                    var toplam = miktarlar.TryGetValue(u.Id, out var miktar) ? miktar : 0;
                    return new UrunSatiri(
                        u.Id,
                        u.Ad,
                        u.Barkod.Deger,
                        u is Ilac ? "İlaç" : "İlaç dışı",
                        u.SatisFiyati,
                        u.KdvOrani,
                        toplam,
                        u.KritikStokSeviyesi,
                        UrunSatiri.DurumBelirle(toplam, u.KritikStokSeviyesi));
                })
                .ToList();

            iptal.ThrowIfCancellationRequested();
            _gorunum.SatirlariGoster(satirlar);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            _gorunum.HataGoster($"Ürün listesi yüklenemedi. Veritabanı bağlantısını kontrol edip ekranı yeniden açın. Ayrıntı: {hata.GetBaseException().Message}");
        }
        finally
        {
            if (!iptal.IsCancellationRequested)
            {
                _gorunum.YukleniyorGoster(false);
            }
        }
    }
}
