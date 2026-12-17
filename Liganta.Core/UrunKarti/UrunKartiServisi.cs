using Liganta.Core.Arayuzler;
using Liganta.Core.Dogrulama;
using Liganta.Core.Urunler;

namespace Liganta.Core.UrunKarti;

public sealed class UrunKartiServisi : IUrunKartiServisi
{
    public const string UrunBulunamadiMesaji = "Ürün bulunamadı. Liste değişmiş olabilir; ürünü yeniden arayıp kartını açın.";

    private readonly IUrunRepository _urunler;

    public UrunKartiServisi(IUrunRepository urunler)
    {
        ArgumentNullException.ThrowIfNull(urunler);
        _urunler = urunler;
    }

    public async Task<UrunKartiBilgisi?> KartiGetirAsync(Guid urunId, CancellationToken iptal = default)
    {
        var urun = await _urunler.GetirAsync(urunId, iptal);
        return urun is null ? null : UrunKartiBilgisi.UrundenOlustur(urun);
    }

    public async Task<DogrulamaSonucu> DogrulaAsync(UrunKartiBilgisi bilgi, Guid? urunId = null, CancellationToken iptal = default)
    {
        var (sonuc, _) = await DogrulaVeGetirAsync(bilgi, urunId, iptal);
        return sonuc;
    }

    public async Task<UrunKartiKayitSonucu> YeniUrunEkleAsync(UrunKartiBilgisi bilgi, CancellationToken iptal = default)
    {
        var (sonuc, _) = await DogrulaVeGetirAsync(bilgi, null, iptal);
        if (!sonuc.GecerliMi)
        {
            return UrunKartiKayitSonucu.Kaydedilmedi(sonuc);
        }

        Urun urun;
        try
        {
            urun = UrunOlustur(bilgi);
        }
        catch (ArgumentException hata)
        {
            return UrunKartiKayitSonucu.Kaydedilmedi(DogrulamaSonucu.TekHata(DogrulamaSonucu.GenelAlan, hata.Message));
        }

        await _urunler.EkleAsync(urun, iptal);
        await _urunler.KaydetAsync(iptal);
        return UrunKartiKayitSonucu.Kaydedildi(urun.Id);
    }

    public async Task<UrunKartiKayitSonucu> GuncelleAsync(Guid urunId, UrunKartiBilgisi bilgi, CancellationToken iptal = default)
    {
        var (sonuc, urun) = await DogrulaVeGetirAsync(bilgi, urunId, iptal);
        if (!sonuc.GecerliMi || urun is null)
        {
            return UrunKartiKayitSonucu.Kaydedilmedi(sonuc);
        }

        try
        {
            Uygula(urun, bilgi);
        }
        catch (ArgumentException hata)
        {
            return UrunKartiKayitSonucu.Kaydedilmedi(DogrulamaSonucu.TekHata(DogrulamaSonucu.GenelAlan, hata.Message));
        }

        await _urunler.GuncelleAsync(urun, iptal);
        await _urunler.KaydetAsync(iptal);
        return UrunKartiKayitSonucu.Kaydedildi(urun.Id);
    }

    private async Task<(DogrulamaSonucu Sonuc, Urun? Urun)> DogrulaVeGetirAsync(UrunKartiBilgisi bilgi, Guid? urunId, CancellationToken iptal)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        var sonuc = UrunKartiDogrulayici.Dogrula(bilgi);

        Urun? mevcut = null;
        if (urunId is { } id)
        {
            mevcut = await _urunler.GetirAsync(id, iptal);
            if (mevcut is null)
            {
                sonuc.GenelHataEkle(UrunBulunamadiMesaji);
                return (sonuc, null);
            }
            if (Enum.IsDefined(bilgi.Tur) && UrunKartiBilgisi.TurBul(mevcut) != bilgi.Tur)
            {
                sonuc.HataEkle(nameof(UrunKartiBilgisi.Tur), "Kayıtlı ürünün türü değiştirilemez. Farklı türde bir ürün için yeni ürün kartı açın.");
            }
        }

        if (Barkod.TryOlustur(bilgi.BarkodMetni, out var barkod))
        {
            var kayitli = await _urunler.GtinIleBulAsync(barkod, iptal);
            if (kayitli is not null && kayitli.Id != urunId)
            {
                sonuc.HataEkle(nameof(UrunKartiBilgisi.BarkodMetni), $"Bu barkod başka bir üründe kayıtlı: {kayitli.Ad}. Barkodu kontrol edin ya da o ürünün kartını açın.");
            }
        }

        return (sonuc, mevcut);
    }

    private static Urun UrunOlustur(UrunKartiBilgisi bilgi)
    {
        var barkod = new Barkod(bilgi.BarkodMetni!);
        return bilgi.Tur == UrunKartiTuru.Ilac
            ? new Ilac(
                bilgi.Ad!,
                barkod,
                bilgi.SatisFiyati,
                bilgi.KdvOrani,
                bilgi.KritikStokSeviyesi,
                bilgi.EtkenMadde!,
                bilgi.ReceteTuru,
                bilgi.AtcKodu,
                bilgi.Receteli)
            : new IlacDisiUrun(
                bilgi.Ad!,
                barkod,
                bilgi.SatisFiyati,
                bilgi.KdvOrani,
                bilgi.KritikStokSeviyesi,
                bilgi.Kategori,
                bilgi.Marka);
    }

    private static void Uygula(Urun urun, UrunKartiBilgisi bilgi)
    {
        var barkod = new Barkod(bilgi.BarkodMetni!);
        urun.AdDegistir(bilgi.Ad!);
        if (urun.Barkod != barkod)
        {
            urun.BarkodDegistir(barkod);
        }
        urun.FiyatGuncelle(bilgi.SatisFiyati);
        urun.KdvOraniGuncelle(bilgi.KdvOrani);
        urun.KritikStokSeviyesiBelirle(bilgi.KritikStokSeviyesi);

        switch (urun)
        {
            case Ilac ilac:
                ilac.EtkenMaddeDegistir(bilgi.EtkenMadde!);
                ilac.AtcKoduBelirle(bilgi.AtcKodu);
                ilac.ReceteTuruBelirle(bilgi.ReceteTuru);
                ilac.RecetelilikBelirle(bilgi.Receteli);
                break;
            case IlacDisiUrun ilacDisi:
                ilacDisi.KategoriDegistir(bilgi.Kategori);
                ilacDisi.MarkaBelirle(bilgi.Marka);
                break;
        }
    }
}
