using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Sayim;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Sayim;

public sealed class StokSayimiSunucusu
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IStokSayimiGorunumu _gorunum;
    private readonly IStokSayimServisi _servis;
    private readonly IUrunRepository _urunler;
    private readonly IKarekodCozucu _karekod;
    private readonly SemaphoreSlim _veriKilidi;

    private StokSayimi? _sayim;
    private List<SayimSatiriGorunumu> _satirlar = [];
    private SayimSatiriGorunumu? _sonSayilan;
    private bool _mesgul;

    public StokSayimiSunucusu(
        IStokSayimiGorunumu gorunum,
        IStokSayimServisi servis,
        IUrunRepository urunler,
        IKarekodCozucu karekod,
        SemaphoreSlim veriKilidi)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(servis);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(karekod);
        ArgumentNullException.ThrowIfNull(veriKilidi);
        _gorunum = gorunum;
        _servis = servis;
        _urunler = urunler;
        _karekod = karekod;
        _veriKilidi = veriKilidi;
    }

    public const string SayimYokMesaji = "Önce sayımı başlatın. Sayılacak ürünleri sınırlamak için ad ya da barkod yazın; boş bırakırsanız tüm ürünler sayılır.";

    public bool SayimAcikMi => _sayim is { Uygulandi: false };

    public void Baslat()
    {
        _gorunum.SatirlariGoster([]);
        _gorunum.OzetGoster(SayimOzeti.Bos);
        _gorunum.MesajGoster(SayimYokMesaji, DurumRengi.Bilgi);
        EylemleriGuncelle();
    }

    public static IReadOnlyList<Urun> UrunleriSuz(IEnumerable<Urun> urunler, string? arama)
    {
        ArgumentNullException.ThrowIfNull(urunler);
        if (string.IsNullOrWhiteSpace(arama))
        {
            return urunler.ToList();
        }
        var aranan = arama.Trim();
        return urunler
            .Where(u => Turkce.CompareInfo.IndexOf(u.Ad, aranan, CompareOptions.IgnoreCase) >= 0
                || u.Barkod.Deger.Contains(aranan, StringComparison.Ordinal))
            .ToList();
    }

    public async Task BaslatAsync(string? arama, CancellationToken iptal = default)
    {
        if (_mesgul)
        {
            return;
        }
        if (SayimAcikMi && _sayim!.SayilanSatirSayisi > 0
            && !_gorunum.OnayIste(
                $"Başlamış bir sayımınız var ve {_sayim.SayilanSatirSayisi} parti sayıldı. Yeni sayım başlatırsanız bu sayım uygulanmadan silinir. Yeni sayım başlatılsın mı?",
                "Yeni sayım başlat"))
        {
            _gorunum.OkutmayaOdaklan();
            return;
        }

        _mesgul = true;
        EylemleriGuncelle();
        _gorunum.YukleniyorGoster(true);
        try
        {
            StokSayimi sayim;
            await _veriKilidi.WaitAsync(iptal);
            try
            {
                IReadOnlyList<Guid>? kapsam = null;
                if (!string.IsNullOrWhiteSpace(arama))
                {
                    var uyanlar = UrunleriSuz(await _urunler.ListeleAsync(true, iptal), arama);
                    if (uyanlar.Count == 0)
                    {
                        _gorunum.MesajGoster($"\"{arama.Trim()}\" aramasına uyan ürün yok. Adı ya da barkodu kontrol edin; tüm ürünleri saymak için kutuyu boş bırakın.", DurumRengi.Uyari);
                        return;
                    }
                    kapsam = uyanlar.Select(u => u.Id).ToList();
                }
                sayim = await _servis.SayimBaslatAsync(kapsam, iptal);
            }
            finally
            {
                _veriKilidi.Release();
            }

            _sayim = sayim;
            _satirlar = sayim.Satirlar.Select(s => new SayimSatiriGorunumu(s)).ToList();
            _sonSayilan = null;
            _gorunum.SatirlariGoster(_satirlar);
            OzetiGuncelle();
            if (_satirlar.Count == 0)
            {
                _gorunum.MesajGoster("Seçilen ürünlerin stokta partisi yok; sayılacak bir şey bulunamadı. Başka bir ürün arayın ya da kutuyu boş bırakıp tümünü sayın.", DurumRengi.Uyari);
            }
            else
            {
                _gorunum.MesajGoster($"{_satirlar.Count} parti sayıma alındı. Barkodu ya da karekodu okutun; her okutma sayılan miktarı bir artırır. Elle saymak için Sayılan sütununa miktarı yazın.", DurumRengi.Bilgi);
            }
        }
        catch (YetkisizIslemHatasi hata)
        {
            _gorunum.MesajGoster(hata.Message, DurumRengi.Risk);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata)
        {
            _gorunum.MesajGoster($"Sayım başlatılamadı. Veritabanı bağlantısını kontrol edip yeniden deneyin. Ayrıntı: {hata.GetBaseException().Message}", DurumRengi.Risk);
        }
        finally
        {
            _mesgul = false;
            _gorunum.YukleniyorGoster(false);
            EylemleriGuncelle();
            _gorunum.OkutmayaOdaklan();
        }
    }

    public void Okut(string? metin, SayimSatiriGorunumu? secilenSatir)
    {
        if (!SayimAcikMi)
        {
            _gorunum.MesajGoster(SayimYokMesaji, DurumRengi.Uyari);
            return;
        }
        var temiz = metin?.Trim();
        if (string.IsNullOrEmpty(temiz))
        {
            _gorunum.MesajGoster("Okutulan değer boş. Barkodu ya da karekodu okutucuyla yeniden okutun.", DurumRengi.Uyari);
            _gorunum.OkutmayaOdaklan();
            return;
        }

        string gtin;
        string? partiNo = null;
        if (_karekod.TryCoz(temiz, out var bilgi))
        {
            gtin = bilgi.Gtin.Gtin14;
            partiNo = bilgi.PartiNo;
        }
        else if (Barkod.TryOlustur(temiz, out var barkod))
        {
            gtin = barkod.Gtin14;
        }
        else
        {
            _gorunum.MesajGoster("Okutulan değer barkod ya da karekod olarak okunamadı. Yeniden okutun ya da ürünü listeden seçip Sayılan sütununa miktarı yazın.", DurumRengi.Risk);
            _gorunum.OkutmayaOdaklan();
            return;
        }

        var adaylar = _satirlar.Where(s => s.Gtin14 == gtin).ToList();
        if (adaylar.Count == 0)
        {
            _gorunum.MesajGoster("Bu ürün sayım listesinde yok. Ürünün stokta partisi yoksa ya da sayım başka ürünlerle sınırlandıysa listede çıkmaz; sayımı yeniden başlatıp ürünü ekleyin.", DurumRengi.Uyari);
            _gorunum.OkutmayaOdaklan();
            return;
        }

        var hedef = partiNo is not null ? adaylar.FirstOrDefault(a => a.PartiNo == partiNo) : null;
        hedef ??= adaylar.Count == 1 ? adaylar[0] : null;
        hedef ??= secilenSatir is not null && adaylar.Contains(secilenSatir) ? secilenSatir : null;
        hedef ??= _sonSayilan is not null && adaylar.Contains(_sonSayilan) ? _sonSayilan : null;
        if (hedef is null)
        {
            _gorunum.SatiriSec(adaylar[0]);
            _gorunum.MesajGoster($"{adaylar[0].UrunAdi} ürününün {adaylar.Count} partisi var. İlk parti seçildi; elinizdeki partiyi listeden seçin ve yeniden okutun.", DurumRengi.Uyari);
            _gorunum.OkutmayiTemizle();
            _gorunum.OkutmayaOdaklan();
            return;
        }

        hedef.SayilanMiktar = (hedef.SayilanMiktar ?? 0) + 1;
        _sonSayilan = hedef;
        _gorunum.SatirlariYenile();
        _gorunum.SatiriSec(hedef);
        OzetiGuncelle();
        _gorunum.MesajGoster($"{hedef.UrunAdi}, {hedef.PartiNo} partisi: sayılan {hedef.SayilanMiktar}, sistemde {hedef.SistemMiktari}.", DurumRengi.Bilgi);
        _gorunum.OkutmayiTemizle();
        _gorunum.OkutmayaOdaklan();
    }

    public void SayilanDegisti()
    {
        OzetiGuncelle();
        EylemleriGuncelle();
    }

    public async Task UygulaAsync(CancellationToken iptal = default)
    {
        if (_mesgul)
        {
            return;
        }
        if (!SayimAcikMi)
        {
            _gorunum.MesajGoster(SayimYokMesaji, DurumRengi.Uyari);
            return;
        }
        var sayim = _sayim!;
        if (sayim.SayilanSatirSayisi == 0)
        {
            _gorunum.MesajGoster("Henüz hiçbir parti sayılmadı. Barkod okutun ya da Sayılan sütununa miktar yazın, sonra sayımı uygulayın.", DurumRengi.Uyari);
            return;
        }

        var onayMetni =
            $"{sayim.SayilanSatirSayisi} parti sayıldı: fazla {sayim.ToplamFazla} adet, eksik {sayim.ToplamEksik} adet, tutar farkı {TutarMetni(sayim.TutarFarki)}. "
            + $"Sayılmayan {sayim.SayilmayanSatirSayisi} parti olduğu gibi kalır. Stok miktarları sayıma göre düzeltilecek; bu işlem geri alınamaz. Sayım uygulansın mı?";
        if (!_gorunum.OnayIste(onayMetni, "Sayımı uygula"))
        {
            _gorunum.OkutmayaOdaklan();
            return;
        }

        _mesgul = true;
        EylemleriGuncelle();
        _gorunum.YukleniyorGoster(true);
        try
        {
            SayimUygulamaSonucu sonuc;
            await _veriKilidi.WaitAsync(iptal);
            try
            {
                sonuc = await _servis.SayimiUygulaAsync(sayim, iptal);
            }
            finally
            {
                _veriKilidi.Release();
            }

            _gorunum.SatirlariYenile();
            _gorunum.MesajGoster(SonucMetniOlustur(sonuc), sonuc.FarkVarMi ? DurumRengi.Uyari : DurumRengi.Uygun);
        }
        catch (YetkisizIslemHatasi hata)
        {
            _gorunum.MesajGoster(hata.Message, DurumRengi.Risk);
        }
        catch (YetersizStokHatasi hata)
        {
            _gorunum.MesajGoster($"Sayım uygulanamadı: {hata.Message} Bu arada stok değişmiş olabilir; sayımı yeniden başlatıp tekrar sayın.", DurumRengi.Risk);
        }
        catch (InvalidOperationException hata)
        {
            _gorunum.MesajGoster($"Sayım uygulanamadı: {hata.Message}", DurumRengi.Risk);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata)
        {
            _gorunum.MesajGoster($"Sayım uygulanamadı. Stok değişmedi; Stok ve ürünler ekranından kontrol edip yeniden deneyin. Ayrıntı: {hata.GetBaseException().Message}", DurumRengi.Risk);
        }
        finally
        {
            _mesgul = false;
            _gorunum.YukleniyorGoster(false);
            EylemleriGuncelle();
        }
    }

    public static string TutarMetni(decimal tutar) => tutar.ToString("+#,##0.00 ₺;-#,##0.00 ₺;0.00 ₺", Turkce);

    public static string SonucMetniOlustur(SayimUygulamaSonucu sonuc)
    {
        ArgumentNullException.ThrowIfNull(sonuc);
        if (!sonuc.FarkVarMi)
        {
            return $"Sayım uygulandı; sayılan miktarlar sistemle aynı olduğu için stokta değişiklik yapılmadı. Sayılmayan {sonuc.SayilmayanSatirSayisi} parti olduğu gibi kaldı.";
        }
        return $"Sayım uygulandı: {sonuc.DuzeltilenPartiSayisi} partinin stoğu düzeltildi, fazla {sonuc.ToplamFazla} adet, eksik {sonuc.ToplamEksik} adet, tutar farkı {TutarMetni(sonuc.TutarFarki)}. "
            + $"Sayılmayan {sonuc.SayilmayanSatirSayisi} parti olduğu gibi kaldı. Stok ve ürünler ekranında miktarlar güncellendi.";
    }

    private void OzetiGuncelle()
    {
        if (_sayim is null)
        {
            _gorunum.OzetGoster(SayimOzeti.Bos);
            return;
        }
        _gorunum.OzetGoster(new SayimOzeti(_sayim.SayilanSatirSayisi, _sayim.Satirlar.Count, _sayim.ToplamFazla, _sayim.ToplamEksik, _sayim.TutarFarki));
    }

    private void EylemleriGuncelle() =>
        _gorunum.EylemleriAyarla(!_mesgul, !_mesgul && SayimAcikMi && _sayim!.SayilanSatirSayisi > 0, !_mesgul && SayimAcikMi);
}
