using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;

namespace Liganta.UI.Ekranlar.AnaSayfa;

public sealed class AnaSayfaSunucusu
{
    private readonly IAnaSayfaGorunumu _gorunum;
    private readonly IAnaSayfaOzetServisi _ozetServisi;
    private readonly IOturum _oturum;

    public AnaSayfaSunucusu(IAnaSayfaGorunumu gorunum, IAnaSayfaOzetServisi ozetServisi, IOturum oturum)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(ozetServisi);
        ArgumentNullException.ThrowIfNull(oturum);
        _gorunum = gorunum;
        _ozetServisi = ozetServisi;
        _oturum = oturum;
    }

    public async Task YukleAsync(CancellationToken iptal = default)
    {
        try
        {
            var ozet = await _ozetServisi.OzetGetirAsync(iptal);
            iptal.ThrowIfCancellationRequested();
            _gorunum.SelamGoster(GunSelami.KisiyeSelam(ozet.Zaman, _oturum.AdSoyad), ozet.TarihMetni);
            _gorunum.KartlariGoster(ozet.Stok);
            _gorunum.IsleriGoster(ozet.Isler);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            _gorunum.HataGoster($"Ana sayfa bilgileri yüklenemedi. Veritabanı bağlantısını kontrol edip ekranı yeniden açın. Ayrıntı: {hata.GetBaseException().Message}");
        }
    }
}
