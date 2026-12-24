using Liganta.Core.Zaman;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Denetim;

public sealed class DenetimKaydiSunucusu
{
    public const int VarsayilanGunSayisi = 7;

    public const string TumKullanicilar = "Tüm kullanıcılar";

    public const string TumIslemler = "Tüm işlemler";

    private readonly IDenetimKaydiGorunumu _gorunum;
    private readonly IDenetimKaydiRepository _kayitlar;
    private readonly IKullaniciRepository _kullanicilar;
    private readonly TimeProvider _saat;
    private readonly IYetkiDenetleyici _yetki;
    private readonly SemaphoreSlim _veriKilidi;
    private readonly IDenetimZinciriServisi _zincir;
    private CancellationTokenSource? _listeIptal;

    public DenetimKaydiSunucusu(
        IDenetimKaydiGorunumu gorunum,
        IDenetimKaydiRepository kayitlar,
        IKullaniciRepository kullanicilar,
        TimeProvider saat,
        IYetkiDenetleyici yetki,
        SemaphoreSlim veriKilidi,
        IDenetimZinciriServisi zincir)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(kayitlar);
        ArgumentNullException.ThrowIfNull(kullanicilar);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(veriKilidi);
        _gorunum = gorunum;
        _kayitlar = kayitlar;
        _kullanicilar = kullanicilar;
        _saat = saat;
        _yetki = yetki;
        _veriKilidi = veriKilidi;
        ArgumentNullException.ThrowIfNull(zincir);
        _zincir = zincir;
    }

    public static IReadOnlyList<IslemSecenegi> IslemSecenekleri { get; } =
        [new IslemSecenegi(null, TumIslemler), .. Enum.GetValues<DenetimIslemi>().Select(i => new IslemSecenegi(i, DenetimKaydi.IslemAdiGetir(i)))];

    public static DenetimFiltresi FiltreOlustur(DateOnly? ilkGun, DateOnly? sonGun, string? kullaniciAdi, DenetimIslemi? islem)
    {
        var kullanici = string.IsNullOrWhiteSpace(kullaniciAdi) || kullaniciAdi == TumKullanicilar ? null : kullaniciAdi;
        return new DenetimFiltresi(
            ilkGun is { } ilk ? TurkiyeSaati.GunBaslangiciUtc(ilk) : null,
            sonGun is { } son ? TurkiyeSaati.GunBaslangiciUtc(son.AddDays(1)) : null,
            kullanici,
            islem,
            DenetimFiltresi.VarsayilanEnFazla);
    }

    public async Task YukleAsync(CancellationToken iptal = default)
    {
        if (!_yetki.YetkisiVarMi(Yetki.DenetimKaydi))
        {
            _gorunum.ListeleDugmesiniAyarla(false);
            _gorunum.MesajGoster("Denetim kaydını görme yetkiniz yok. Bu ekranı yalnızca eczacı açabilir; eczacıya danışın.", DurumRengi.Risk);
            return;
        }

        var bugun = TurkiyeSaati.Bugun(_saat);
        IReadOnlyList<string> kullaniciAdlari = [];
        try
        {
            await _veriKilidi.WaitAsync(iptal);
            try
            {
                kullaniciAdlari = (await _kullanicilar.ListeleAsync(false, iptal)).Select(k => k.KullaniciAdi).Order(StringComparer.Ordinal).ToList();
            }
            finally
            {
                _veriKilidi.Release();
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception hata)
        {
            _gorunum.MesajGoster($"Kullanıcı listesi yüklenemedi; kullanıcı süzgeci boş kalacak. Ayrıntı: {hata.GetBaseException().Message}", DurumRengi.Uyari);
        }

        _gorunum.FiltreleriHazirla(bugun.AddDays(-(VarsayilanGunSayisi - 1)), bugun, kullaniciAdlari, IslemSecenekleri);
        await ListeleAsync(bugun.AddDays(-(VarsayilanGunSayisi - 1)), bugun, null, null, iptal);
    }

    public async Task ZinciriDogrulaAsync(CancellationToken iptal = default)
    {
        _gorunum.YukleniyorGoster(true);
        try
        {
            ZincirSonucu sonuc;
            await _veriKilidi.WaitAsync(iptal);
            try
            {
                sonuc = await _zincir.DogrulaAsync(iptal);
            }
            finally
            {
                _veriKilidi.Release();
            }
            _gorunum.BozukKaydiIsaretle(sonuc.BozukKayitId);
            _gorunum.MesajGoster(sonuc.Mesaj, sonuc.SaglamMi ? DurumRengi.Uygun : DurumRengi.Risk);
        }
        catch (OperationCanceledException)
        {
        }
        catch (YetkisizIslemHatasi hata)
        {
            _gorunum.MesajGoster(hata.Message, DurumRengi.Risk);
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            _gorunum.MesajGoster($"Zincir doğrulanamadı. Veritabanı bağlantısını kontrol edip yeniden deneyin. Ayrıntı: {hata.GetBaseException().Message}", DurumRengi.Risk);
        }
        finally
        {
            _gorunum.YukleniyorGoster(false);
        }
    }

    public async Task ListeleAsync(DateOnly? ilkGun, DateOnly? sonGun, string? kullaniciAdi, DenetimIslemi? islem, CancellationToken iptal = default)
    {
        if (!_yetki.YetkisiVarMi(Yetki.DenetimKaydi))
        {
            _gorunum.MesajGoster("Denetim kaydını görme yetkiniz yok. Bu ekranı yalnızca eczacı açabilir; eczacıya danışın.", DurumRengi.Risk);
            return;
        }

        _listeIptal?.Cancel();
        _listeIptal?.Dispose();
        _listeIptal = null;

        DenetimFiltresi filtre;
        try
        {
            filtre = FiltreOlustur(ilkGun, sonGun, kullaniciAdi, islem);
        }
        catch (ArgumentException)
        {
            _gorunum.YukleniyorGoster(false);
            _gorunum.MesajGoster("Bitiş tarihi başlangıç tarihinden önce olamaz. Tarihleri düzeltin; liste değişmedi.", DurumRengi.Uyari);
            return;
        }

        var kaynak = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        _listeIptal = kaynak;
        var jeton = kaynak.Token;

        _gorunum.YukleniyorGoster(true);
        try
        {
            IReadOnlyList<DenetimKaydi> kayitlar;
            await _veriKilidi.WaitAsync(jeton);
            try
            {
                kayitlar = await _kayitlar.ListeleAsync(filtre, jeton);
            }
            finally
            {
                _veriKilidi.Release();
            }

            jeton.ThrowIfCancellationRequested();
            _gorunum.KayitlariGoster(kayitlar.Select(DenetimSatiri.Olustur).ToList());
            if (kayitlar.Count == 0)
            {
                _gorunum.MesajGoster("Bu süzgece uyan kayıt yok. Tarih aralığını genişletin ya da kullanıcı ve işlem seçimini kaldırın.", DurumRengi.Bilgi);
            }
            else if (kayitlar.Count >= filtre.EnFazla)
            {
                _gorunum.MesajGoster($"En yeni {filtre.EnFazla} kayıt gösteriliyor; daha eskilerini görmek için tarih aralığını daraltın.", DurumRengi.Uyari);
            }
            else
            {
                _gorunum.MesajGoster($"{kayitlar.Count} kayıt gösteriliyor, en yeni kayıt üstte. Bu liste yalnızca okunur.", DurumRengi.Bilgi);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!jeton.IsCancellationRequested)
        {
            _gorunum.MesajGoster($"Denetim kaydı yüklenemedi. Veritabanı bağlantısını kontrol edip Yenile'ye basın. Ayrıntı: {hata.GetBaseException().Message}", DurumRengi.Risk);
        }
        finally
        {
            if (!jeton.IsCancellationRequested)
            {
                _gorunum.YukleniyorGoster(false);
            }
        }
    }
}
