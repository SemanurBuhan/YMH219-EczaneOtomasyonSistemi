using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Dogrulama;
using Liganta.Core.Fiyatlar;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;

namespace Liganta.Core.UrunKarti;

public sealed class UrunKartiServisi : IUrunKartiServisi
{
    public const string FiyatYetkisiMesaji = "Satış fiyatını yalnızca eczacı değiştirebilir. Fiyat değişikliği için eczacıya danışın.";

    public const string UrunBulunamadiMesaji = "Ürün bulunamadı. Liste değişmiş olabilir; ürünü yeniden arayıp kartını açın.";

    public const string BaskasiDegistirdiMesaji = "Bu kartı siz açtıktan sonra başka biri değiştirdi; değişikliğiniz kaydedilmedi. Kartı kapatıp yeniden açın, son hâlini görüp tekrar düzenleyin.";

    private readonly IUrunRepository _urunler;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IDenetimKaydedici _denetim;
    private readonly ISiraliIslem _sira;

    public UrunKartiServisi(IUrunRepository urunler)
        : this(urunler, HerkeseIzinVerenYetkiDenetleyici.Ornek, KaydetmeyenDenetimKaydedici.Ornek)
    {
    }

    public UrunKartiServisi(IUrunRepository urunler, IDenetimKaydedici denetim)
        : this(urunler, HerkeseIzinVerenYetkiDenetleyici.Ornek, denetim)
    {
    }

    public UrunKartiServisi(IUrunRepository urunler, IYetkiDenetleyici yetki, IDenetimKaydedici denetim)
        : this(urunler, yetki, denetim, DogrudanSiraliIslem.Ornek)
    {
    }

    public UrunKartiServisi(IUrunRepository urunler, IYetkiDenetleyici yetki, IDenetimKaydedici denetim, ISiraliIslem sira)
    {
        ArgumentNullException.ThrowIfNull(sira);
        _sira = sira;
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(denetim);
        _urunler = urunler;
        _yetki = yetki;
        _denetim = denetim;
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
        _yetki.Gerektir(Yetki.UrunKarti);
        return await _sira.SiraylaAsync(SiraAnahtarlari.UrunKartlari, t => YeniUrunuKaydetAsync(bilgi, t), iptal);
    }

    private async Task<UrunKartiKayitSonucu> YeniUrunuKaydetAsync(UrunKartiBilgisi bilgi, CancellationToken iptal)
    {
        var (sonuc, _) = await DogrulaVeGetirAsync(bilgi, null, iptal);
        if (!sonuc.GecerliMi)
        {
            return UrunKartiKayitSonucu.Kaydedilmedi(sonuc);
        }
        if (FiyatUyarisi(bilgi, null) is { } yeniUrunUyarisi)
        {
            return UrunKartiKayitSonucu.FiyatOnayiBekliyor(yeniUrunUyarisi);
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
        await _denetim.KaydetAsync(DenetimIslemi.UrunEklendi, $"{urun.TurAdi}: {urun}, satış fiyatı {Para.Metin(urun.SatisFiyati)}.", iptal);
        return UrunKartiKayitSonucu.Kaydedildi(urun.Id);
    }

    public async Task<UrunKartiKayitSonucu> GuncelleAsync(Guid urunId, UrunKartiBilgisi bilgi, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.UrunKarti);
        return await _sira.SiraylaAsync(SiraAnahtarlari.UrunKartlari, t => GuncellemeyiKaydetAsync(urunId, bilgi, t), iptal);
    }

    private async Task<UrunKartiKayitSonucu> GuncellemeyiKaydetAsync(Guid urunId, UrunKartiBilgisi bilgi, CancellationToken iptal)
    {
        var (sonuc, urun) = await DogrulaVeGetirAsync(bilgi, urunId, iptal);
        if (urun is not null && bilgi.Surum is { } acilanSurum && acilanSurum != urun.Surum)
        {
            return UrunKartiKayitSonucu.Kaydedilmedi(DogrulamaSonucu.TekHata(DogrulamaSonucu.GenelAlan, BaskasiDegistirdiMesaji));
        }
        if (!sonuc.GecerliMi || urun is null)
        {
            return UrunKartiKayitSonucu.Kaydedilmedi(sonuc);
        }
        if (FiyatUyarisi(bilgi, urun.SatisFiyati) is { } uyari)
        {
            return UrunKartiKayitSonucu.FiyatOnayiBekliyor(uyari);
        }

        var eskiFiyat = urun.SatisFiyati;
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
        var fiyatNotu = eskiFiyat == urun.SatisFiyati
            ? string.Empty
            : $" Satış fiyatı {Para.Metin(eskiFiyat)} → {Para.Metin(urun.SatisFiyati)}.";
        await _denetim.KaydetAsync(DenetimIslemi.UrunGuncellendi, $"{urun.TurAdi}: {urun} kartı güncellendi.{fiyatNotu}", iptal);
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
            if (bilgi.SatisFiyati != mevcut.SatisFiyati && !_yetki.YetkisiVarMi(Yetki.FiyatOnayi))
            {
                sonuc.HataEkle(nameof(UrunKartiBilgisi.SatisFiyati), FiyatYetkisiMesaji);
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

    private static string? FiyatUyarisi(UrunKartiBilgisi bilgi, decimal? eskiFiyat) =>
        bilgi.FiyatUyarisiOnaylandi ? null : FiyatUyariEsikleri.UyariMesaji(bilgi.Ad?.Trim() ?? "Ürün", eskiFiyat, bilgi.SatisFiyati);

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
