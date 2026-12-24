using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Kasalar;

public sealed class KasaServisi : IKasaServisi, ISatisOlayDinleyicisi
{
    public const int OtomatikAcmaDenemeSayisi = KasaAcici.OtomatikAcmaDenemeSayisi;

    private readonly IKasaRepository _kasalar;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;
    private readonly IDenetimZinciriServisi? _zincir;

    public KasaServisi(IKasaRepository kasalar, IYetkiDenetleyici yetki, IOturum oturum, TimeProvider saat, IDenetimKaydedici denetim, IDenetimZinciriServisi? zincir = null)
    {
        ArgumentNullException.ThrowIfNull(kasalar);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _kasalar = kasalar;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
        _zincir = zincir;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<KasaOturumu?> AcikKasaGetirAsync(CancellationToken iptal = default)
    {
        HerhangiGerektir(Yetki.Satis, Yetki.KasaRaporlari);
        return await _kasalar.AcikOturumGetirAsync(iptal);
    }

    public async Task<KasaOturumu> KasaAcAsync(decimal acilisNakdi, CancellationToken iptal = default)
    {
        HerhangiGerektir(Yetki.Satis, Yetki.KasaRaporlari);
        var kullaniciId = KullaniciIdGerektir(Yetki.Satis);
        if (await _kasalar.AcikOturumGetirAsync(iptal) is { } acik)
        {
            throw ZatenAcikHatasi(acik);
        }
        var oturum = new KasaOturumu(acilisNakdi, kullaniciId, Simdi);
        await _kasalar.EkleAsync(oturum, iptal);
        try
        {
            await _kasalar.KaydetAsync(iptal);
        }
        catch (BenzersizlikHatasi hata)
        {
            var baskasi = await _kasalar.AcikOturumGetirAsync(iptal);
            throw baskasi is null ? new KasaHatasi("Kasa şu an açılamadı. Birkaç saniye sonra yeniden deneyin.", hata) : ZatenAcikHatasi(baskasi);
        }
        await _denetim.KaydetAsync(DenetimIslemi.KasaAcildi, $"Kasa açıldı, açılış nakdi {Para.Metin(oturum.AcilisNakdi)}.", iptal);
        return oturum;
    }

    public Task<KasaHareketi> MasrafEkleAsync(decimal tutar, string aciklama, CancellationToken iptal = default)
    {
        HerhangiGerektir(Yetki.Satis, Yetki.KasaRaporlari);
        return ElleHareketEkleAsync(KasaHareketTuru.Masraf, tutar, aciklama, null, iptal);
    }

    public Task<KasaHareketi> ParaCekAsync(decimal tutar, string? aciklama = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KasaRaporlari);
        return ElleHareketEkleAsync(KasaHareketTuru.ParaCekme, tutar, aciklama, null, iptal);
    }

    public Task<KasaHareketi> ParaYatirAsync(decimal tutar, string? aciklama = null, CancellationToken iptal = default)
    {
        HerhangiGerektir(Yetki.Satis, Yetki.KasaRaporlari);
        return ElleHareketEkleAsync(KasaHareketTuru.ParaYatirma, tutar, aciklama, null, iptal);
    }

    public async Task<KasaHareketi> TahsilatEkleAsync(OdemeTipi tip, decimal tutar, string? aciklama = null, Guid? cariHesapId = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        var tur = tip switch
        {
            OdemeTipi.Nakit => KasaHareketTuru.NakitTahsilat,
            OdemeTipi.Kart => KasaHareketTuru.KartTahsilat,
            _ => throw new KasaHatasi("Tahsilat nakit ya da kartla alınır.")
        };
        var kullaniciId = KullaniciIdGerektir(Yetki.CariVeVeresiye);
        var oturum = await AcikYaDaOtomatikAcAsync(kullaniciId, iptal);
        var hareket = oturum.HareketEkle(tur, tutar, Simdi, kullaniciId, aciklama, null, cariHesapId);
        await _kasalar.GuncelleAsync(oturum, iptal);
        await _kasalar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KasaHareketiEklendi, $"{hareket.TurAdi}: {Para.Metin(hareket.Tutar)}{AciklamaEki(hareket)}", iptal);
        return hareket;
    }

    public async Task<GunSonuOzeti?> GunSonuOzetiGetirAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KasaRaporlari);
        var oturum = await _kasalar.AcikOturumGetirAsync(iptal);
        return oturum is null ? null : GunSonuOzeti.Olustur(oturum);
    }

    public async Task<GunSonuOzeti> GunSonuYapAsync(decimal sayilanNakit, decimal? posToplami = null, string? aciklama = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KasaRaporlari);
        var kullaniciId = KullaniciIdGerektir(Yetki.KasaRaporlari);
        var oturum = await _kasalar.AcikOturumGetirAsync(iptal)
            ?? throw new KasaHatasi("Açık kasa yok; gün sonu zaten yapılmış olabilir. Kasa ekranında geçmiş günlere bakın.");
        oturum.Kapat(sayilanNakit, posToplami, Simdi, kullaniciId, aciklama);
        await _kasalar.GuncelleAsync(oturum, iptal);
        try
        {
            await _kasalar.KaydetAsync(iptal);
        }
        catch (EszamanlilikHatasi hata)
        {
            throw new KasaHatasi("Gün sonu sırasında kasaya başka bir işlem yazıldı ya da kasa başka ekranda kapatıldı. Kasa ekranını yenileyip yeniden sayın.", hata);
        }
        var ozet = GunSonuOzeti.Olustur(oturum);
        await _denetim.KaydetAsync(DenetimIslemi.GunSonuYapildi,
            $"Gün sonu: beklenen {Para.Metin(ozet.BeklenenNakit)}, sayılan {Para.Metin(ozet.SayilanNakit!.Value)}. {ozet.FarkMetni} {ozet.PosMetni}", iptal);
        if (_zincir is not null)
        {
            await _zincir.GunlukOzetiYazAsync(iptal);
        }
        return ozet;
    }

    public async Task<IReadOnlyList<GunSonuOzeti>> GecmisGunleriGetirAsync(DateOnly baslangic, DateOnly bitis, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.KasaRaporlari);
        if (bitis < baslangic)
        {
            throw new KasaHatasi("Bitiş tarihi başlangıçtan önce olamaz.");
        }
        var oturumlar = await _kasalar.OturumlariGetirAsync(baslangic, bitis, iptal);
        return oturumlar.OrderByDescending(o => o.AcilisZamani).Select(GunSonuOzeti.Olustur).ToList();
    }

    public async Task SatisTamamlandiAsync(Satis satis, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(satis);
        var odemeler = satis.Odemeler.Where(o => o.OdemeTipi is OdemeTipi.Nakit or OdemeTipi.Kart).ToList();
        if (odemeler.Count == 0)
        {
            return;
        }
        var oturum = await AcikYaDaOtomatikAcAsync(satis.KullaniciId, iptal);
        if (oturum.SatisYazildiMi(satis.Id))
        {
            return;
        }
        var zaman = Simdi;
        var aciklama = $"Satış {satis.SatisNo}";
        foreach (var grup in odemeler.GroupBy(o => o.OdemeTipi))
        {
            var tur = grup.Key == OdemeTipi.Nakit ? KasaHareketTuru.NakitSatis : KasaHareketTuru.KartSatis;
            oturum.HareketEkle(tur, grup.Sum(o => o.Tutar), zaman, satis.KullaniciId, aciklama, satis.Id);
        }
        await _kasalar.GuncelleAsync(oturum, iptal);
        await _kasalar.KaydetAsync(iptal);
    }

    private async Task<KasaHareketi> ElleHareketEkleAsync(KasaHareketTuru tur, decimal tutar, string? aciklama, Guid? cariHesapId, CancellationToken iptal)
    {
        var kullaniciId = KullaniciIdGerektir(Yetki.KasaRaporlari);
        var oturum = await _kasalar.AcikOturumGetirAsync(iptal)
            ?? throw new KasaHatasi($"Kasa açık değil. {tur.Ad()} yazmadan önce Kasa ekranından kasayı açın; çekmecedeki parayı sayıp açılış nakdi olarak girin.");
        var hareket = oturum.HareketEkle(tur, tutar, Simdi, kullaniciId, aciklama, null, cariHesapId);
        await _kasalar.GuncelleAsync(oturum, iptal);
        await _kasalar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KasaHareketiEklendi, $"{hareket.TurAdi}: {Para.Metin(hareket.Tutar)}{AciklamaEki(hareket)}", iptal);
        return hareket;
    }

    private Task<KasaOturumu> AcikYaDaOtomatikAcAsync(Guid kullaniciId, CancellationToken iptal) =>
        KasaAcici.AcikYaDaOtomatikAcAsync(_kasalar, _denetim, _saat, kullaniciId, iptal);

    private void HerhangiGerektir(Yetki birinci, Yetki ikinci)
    {
        if (!_yetki.YetkisiVarMi(birinci) && !_yetki.YetkisiVarMi(ikinci))
        {
            _yetki.Gerektir(birinci);
        }
    }

    private Guid KullaniciIdGerektir(Yetki yetki) => _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(yetki, false);

    private static KasaHatasi ZatenAcikHatasi(KasaOturumu acik) =>
        new($"Kasa zaten açık ({TurkiyeSaati.Yerel(acik.AcilisZamani):dd.MM.yyyy HH:mm} açıldı). Yeni kasa açmak için önce gün sonu yapın.");

    private static string AciklamaEki(KasaHareketi hareket) => hareket.Aciklama is null ? "." : $" ({hareket.Aciklama}).";
}
