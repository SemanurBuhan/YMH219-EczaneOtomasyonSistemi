using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Sayim;

public sealed class StokSayimServisi : IStokSayimServisi
{
    public const string HareketAciklamasi = "Stok sayımı farkı";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly StringComparer AdKarsilastirici = StringComparer.Create(Turkce, ignoreCase: true);

    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly TimeProvider _saat;
    private readonly IOturum _oturum;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IDenetimKaydedici _denetim;
    private readonly ISiraliIslem _sira;

    public StokSayimServisi(IUrunRepository urunler, IStokRepository stok, TimeProvider saat)
        : this(urunler, stok, saat, new OturumYoneticisi(), HerkeseIzinVerenYetkiDenetleyici.Ornek, KaydetmeyenDenetimKaydedici.Ornek)
    {
    }

    public StokSayimServisi(IUrunRepository urunler, IStokRepository stok, TimeProvider saat, IOturum oturum, IDenetimKaydedici denetim)
        : this(urunler, stok, saat, oturum, HerkeseIzinVerenYetkiDenetleyici.Ornek, denetim)
    {
    }

    public StokSayimServisi(IUrunRepository urunler, IStokRepository stok, TimeProvider saat, IOturum oturum, IYetkiDenetleyici yetki, IDenetimKaydedici denetim)
        : this(urunler, stok, saat, oturum, yetki, denetim, DogrudanSiraliIslem.Ornek)
    {
    }

    public StokSayimServisi(IUrunRepository urunler, IStokRepository stok, TimeProvider saat, IOturum oturum, IYetkiDenetleyici yetki, IDenetimKaydedici denetim, ISiraliIslem sira)
    {
        ArgumentNullException.ThrowIfNull(sira);
        _sira = sira;
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(denetim);
        _urunler = urunler;
        _stok = stok;
        _saat = saat;
        _oturum = oturum;
        _yetki = yetki;
        _denetim = denetim;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<StokSayimi> SayimBaslatAsync(IEnumerable<Guid>? urunIdler = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.StokSayimi);
        var urunler = await SayilacakUrunleriGetirAsync(urunIdler, iptal);
        var sayim = new StokSayimi(Simdi, SayanKullaniciAdi(), _saat);

        foreach (var urun in urunler.OrderBy(u => u.Ad, AdKarsilastirici))
        {
            var partiler = await _stok.UrununPartileriniGetirAsync(urun.Id, true, iptal);
            foreach (var parti in partiler.Where(p => p.Miktar > 0).OrderBy(p => p.SonKullanmaTarihi).ThenBy(p => p.PartiNo, StringComparer.Ordinal))
            {
                sayim.SatirEkle(urun.Ad, urun.Barkod.Deger, parti);
            }
        }

        return sayim;
    }

    public async Task<SayimUygulamaSonucu> SayimiUygulaAsync(StokSayimi sayim, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(sayim);
        _yetki.Gerektir(Yetki.StokSayimi);
        var anahtarlar = SiraAnahtarlari.UrunStoklari(sayim.Satirlar.Where(s => s.SayildiMi).Select(s => s.UrunId)).Prepend($"sayim:{sayim.Id:N}").ToList();
        return await _sira.SiraylaAsync(anahtarlar, t => SayimiSiraylaUygulaAsync(sayim, t), iptal);
    }

    private async Task<SayimUygulamaSonucu> SayimiSiraylaUygulaAsync(StokSayimi sayim, CancellationToken iptal)
    {
        if (sayim.Uygulandi)
        {
            throw new InvalidOperationException("Bu sayım zaten uygulandı; aynı sayım ikinci kez uygulanamaz. Yeni bir sayım başlatın.");
        }

        var duzeltmeler = new List<(SayimSatiri Satir, StokPartisi Parti)>();
        var urunHareketleri = new Dictionary<Guid, IReadOnlyList<StokHareketi>>();
        foreach (var satir in sayim.Satirlar.Where(s => s.SayildiMi))
        {
            var parti = await _stok.PartiGetirAsync(satir.StokPartisiId, iptal)
                ?? throw new InvalidOperationException($"{satir.UrunAdi} ürününün {satir.PartiNo} partisi bulunamadı. Sayımı yeniden başlatın.");
            if (!urunHareketleri.TryGetValue(satir.UrunId, out var hareketler))
            {
                hareketler = await _stok.HareketleriGetirAsync(satir.UrunId, sayim.BaslamaZamani, null, iptal);
                urunHareketleri[satir.UrunId] = hareketler;
            }
            var sayimdanSonra = hareketler
                .Where(h => h.StokPartisiId == parti.Id && h.Tarih > satir.SayimZamani)
                .Sum(h => h.IsaretliMiktar);
            satir.SayimAnindakiMiktariBelirle(parti.Miktar - sayimdanSonra);
            if (!satir.FarkVarMi)
            {
                continue;
            }
            if (parti.Miktar + satir.Fark < 0)
            {
                throw new YetersizStokHatasi(-satir.Fark, parti.Miktar, $"{satir.UrunAdi} ({satir.PartiNo} partisi)");
            }
            duzeltmeler.Add((satir, parti));
        }

        var simdi = Simdi;
        var toplamFazla = 0;
        var toplamEksik = 0;
        var tutarFarki = 0m;

        foreach (var (satir, parti) in duzeltmeler)
        {
            var fark = satir.Fark;
            if (fark > 0)
            {
                parti.Ekle(fark);
                toplamFazla += fark;
            }
            else
            {
                parti.Dus(-fark);
                toplamEksik += -fark;
            }
            tutarFarki += fark * parti.AlisFiyati;

            await _stok.PartiGuncelleAsync(parti, iptal);
            await _stok.HareketEkleAsync(new StokHareketi(parti.UrunId, parti.Id, StokHareketTuruUzantilari.SayimFarkiTuru(fark), Math.Abs(fark), simdi, HareketAciklamasi), iptal);
        }

        if (duzeltmeler.Count > 0)
        {
            await _stok.KaydetAsync(iptal);
        }

        sayim.UygulandiOlarakIsaretle(simdi);

        var sonuc = new SayimUygulamaSonucu(duzeltmeler.Count, toplamFazla, toplamEksik, tutarFarki, sayim.SayilmayanSatirSayisi);
        await _denetim.KaydetAsync(DenetimIslemi.StokSayimiUygulandi, SayimAciklamasi(sayim, sonuc), iptal);
        return sonuc;
    }

    private string? SayanKullaniciAdi() => _oturum.Bilgi?.KullaniciAdi;

    private static string SayimAciklamasi(StokSayimi sayim, SayimUygulamaSonucu sonuc) =>
        $"{TurkiyeSaati.Yerel(sayim.BaslamaZamani).ToString("dd.MM.yyyy HH:mm", Turkce)} tarihli sayım: {sayim.Satirlar.Count} parti listelendi, "
        + $"{sonuc.DuzeltilenPartiSayisi} parti düzeltildi, fazla {sonuc.ToplamFazla} adet, eksik {sonuc.ToplamEksik} adet, "
        + $"tutar farkı {Para.IsaretliMetin(sonuc.TutarFarki)}, sayılmayan {sonuc.SayilmayanSatirSayisi} parti.";

    private async Task<IReadOnlyList<Urun>> SayilacakUrunleriGetirAsync(IEnumerable<Guid>? urunIdler, CancellationToken iptal)
    {
        if (urunIdler is null)
        {
            return await _urunler.ListeleAsync(true, iptal);
        }

        var urunler = new List<Urun>();
        foreach (var urunId in urunIdler.Distinct())
        {
            var urun = await _urunler.GetirAsync(urunId, iptal)
                ?? throw new UrunBulunamadiHatasi(urunId);
            urunler.Add(urun);
        }
        return urunler;
    }
}
