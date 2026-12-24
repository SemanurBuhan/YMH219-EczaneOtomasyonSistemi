using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Its;

public sealed class BozukKarekodServisi : IBozukKarekodServisi
{
    private readonly IKarekodListeRepository _depo;
    private readonly IUrunRepository _urunler;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public BozukKarekodServisi(IKarekodListeRepository depo, IUrunRepository urunler, IYetkiDenetleyici yetki, IOturum oturum, TimeProvider saat, IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _depo = depo;
        _urunler = urunler;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
    }

    public async Task<IReadOnlyList<Urun>> UrunAraAsync(string barkodYaDaAd, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.MalKabul);
        if (string.IsNullOrWhiteSpace(barkodYaDaAd))
        {
            throw new ItsHatasi("Kutunun üstündeki barkodu ya da ürün adını yazın.");
        }
        IReadOnlyList<Urun> urunler = Barkod.TryOlustur(barkodYaDaAd, out var barkod)
            ? await _urunler.GtinIleBulAsync(barkod, iptal) is { } urun ? [urun] : []
            : await _urunler.AdaGoreAraAsync(barkodYaDaAd.Trim(), iptal: iptal);
        return urunler.Count > 0 ? urunler : throw new ItsHatasi("Bu barkod ya da adla ürün bulunamadı.");
    }

    public async Task EkleAsync(BozukKarekodGirdisi girdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(girdi);
        _yetki.Gerektir(Yetki.MalKabul);
        var kullaniciId = _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(Yetki.MalKabul, false);
        var urun = await _urunler.GetirAsync(girdi.UrunId, iptal) ?? throw new ItsHatasi("Seçilen ürün bulunamadı.");
        await _depo.BozukEkleAsync(new BozukKarekod(urun.Id, girdi.Sorun, girdi.DepoAdi, girdi.Not, TurkiyeSaati.SimdiUtc(_saat), kullaniciId), iptal);
        await _depo.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.BozukKarekodKaydedildi, $"{urun.Ad}: {BozukKarekod.SorunAdi(girdi.Sorun)}.", iptal);
    }

    public async Task IlerletAsync(Guid kayitId, BozukKarekodDurumu gorulenDurum, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.MalKabul);
        var kayit = await _depo.BozukGetirAsync(kayitId, iptal) ?? throw new ItsHatasi("Kayıt bulunamadı. Listeyi yenileyin.");
        if (kayit.Durum != gorulenDurum || kayit.Durum == BozukKarekodDurumu.Cozuldu)
        {
            throw new ItsHatasi("Bu kaydın durumu siz bakarken değişti. Listeyi yenileyin.");
        }
        kayit.Ilerlet(TurkiyeSaati.SimdiUtc(_saat));
        await _depo.KaydetAsync(iptal);
    }

    public Task<IReadOnlyList<BozukKarekodSatiri>> ListeleAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.MalKabul);
        return _depo.BozuklariGetirAsync(iptal);
    }
}
