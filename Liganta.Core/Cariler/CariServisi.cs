using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Hastalar;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Metin;
using Liganta.Core.Satislar;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Cariler;

public sealed class CariServisi : ICariServisi, IVeresiyeDefteri, ISatisOlayDinleyicisi
{
    private readonly ICariHesapRepository _cariler;
    private readonly IHastaRepository _hastalar;
    private readonly IKasaRepository _kasalar;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public CariServisi(
        ICariHesapRepository cariler,
        IHastaRepository hastalar,
        IKasaRepository kasalar,
        IYetkiDenetleyici yetki,
        IOturum oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(cariler);
        ArgumentNullException.ThrowIfNull(hastalar);
        ArgumentNullException.ThrowIfNull(kasalar);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _cariler = cariler;
        _hastalar = hastalar;
        _kasalar = kasalar;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<CariHesapOzeti> HastaHesabiAcAsync(Guid hastaId, decimal krediLimiti = CariHesap.VarsayilanHastaKrediLimiti, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        KullaniciIdGerektir(Yetki.CariVeVeresiye);
        var hasta = await HastaBulAsync(hastaId, iptal);
        if (!hasta.Aktif)
        {
            throw new CariHatasi($"{hasta.KisaAd} hasta kaydı pasif; cari hesap açılamaz. Önce Hastalar ekranından hastayı aktifleştirin.");
        }
        if (await _cariler.HastaninHesabiniGetirAsync(hastaId, iptal) is not null)
        {
            throw HesapZatenVarHatasi(hasta);
        }
        var hesap = CariHesap.HastaIcin(hastaId, Simdi, krediLimiti);
        await _cariler.EkleAsync(hesap, iptal);
        try
        {
            await _cariler.KaydetAsync(iptal);
        }
        catch (BenzersizlikHatasi hata)
        {
            throw new CariHatasi(HesapZatenVarHatasi(hasta).Message, hata);
        }
        await _denetim.KaydetAsync(DenetimIslemi.CariHesapAcildi, $"{hasta.KisaAd} için cari hesap açıldı, veresiye limiti {Para.Metin(hesap.KrediLimiti ?? 0)}.", iptal);
        return CariHesapOzeti.Olustur(hesap, hasta.AdSoyad);
    }

    public async Task<CariHesapOzeti> KurumHesabiAcAsync(string kurumAdi, decimal? krediLimiti = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        KullaniciIdGerektir(Yetki.CariVeVeresiye);
        var hesap = CariHesap.KurumIcin(kurumAdi, Simdi, krediLimiti);
        var kurumlar = await _cariler.KurumlariGetirAsync(iptal);
        if (kurumlar.Any(k => KurumAdiAyniMi(k.KurumAdi, hesap.KurumAdi)))
        {
            throw KurumZatenVarHatasi(hesap.KurumAdi!);
        }
        await _cariler.EkleAsync(hesap, iptal);
        try
        {
            await _cariler.KaydetAsync(iptal);
        }
        catch (BenzersizlikHatasi hata)
        {
            throw new CariHatasi(KurumZatenVarHatasi(hesap.KurumAdi!).Message, hata);
        }
        var limitMetni = hesap.KrediLimiti is { } limit ? $"limit {Para.Metin(limit)}" : "limitsiz";
        await _denetim.KaydetAsync(DenetimIslemi.CariHesapAcildi, $"{hesap.KurumAdi} kurum hesabı açıldı ({limitMetni}).", iptal);
        return CariHesapOzeti.Olustur(hesap, hesap.KurumAdi!);
    }

    public async Task<CariHesapOzeti> HesapGetirAsync(Guid cariHesapId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        var hesap = await HesapBulAsync(cariHesapId, iptal);
        return await OzetAsync(hesap, iptal);
    }

    public async Task<CariHesapOzeti?> HastaHesabiGetirAsync(Guid hastaId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        var hesap = await _cariler.HastaninHesabiniGetirAsync(hastaId, iptal);
        return hesap is null ? null : await OzetAsync(hesap, iptal);
    }

    public async Task<IReadOnlyList<CariHesapOzeti>> BorcluHesaplariGetirAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        var hesaplar = await _cariler.BorcluHesaplariGetirAsync(iptal);
        var ozetler = await OzetlerAsync(hesaplar.Where(h => h.BorcluMu).ToList(), iptal);
        return ozetler.OrderByDescending(o => o.Bakiye).ThenBy(o => o.Ad, TurkceArama.Siralayici).ToList();
    }

    public async Task<IReadOnlyList<CariHesapOzeti>> KurumHesaplariGetirAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        var kurumlar = await _cariler.KurumlariGetirAsync(iptal);
        return kurumlar.Select(k => CariHesapOzeti.Olustur(k, k.KurumAdi ?? "Kurum")).OrderBy(o => o.Ad, TurkceArama.Siralayici).ToList();
    }

    public async Task<CariEkstre> EkstreGetirAsync(Guid cariHesapId, DateOnly? baslangic = null, DateOnly? bitis = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        if (baslangic is { } b && bitis is { } s && s < b)
        {
            throw new CariHatasi("Bitiş tarihi başlangıçtan önce olamaz. Tarihleri düzeltin.");
        }
        var hesap = await HesapBulAsync(cariHesapId, iptal);
        var ozet = await OzetAsync(hesap, iptal);
        var hareketler = await _cariler.HareketleriGetirAsync(cariHesapId, null, null, iptal);

        var devir = 0m;
        var yuruyen = 0m;
        var satirlar = new List<CariEkstreSatiri>();
        foreach (var hareket in hareketler.OrderBy(h => h.Tarih).ThenBy(h => h.Id))
        {
            yuruyen += hareket.IsaretliTutar;
            var gun = TurkiyeSaati.Gun(hareket.Tarih);
            if (baslangic is { } bas && gun < bas)
            {
                devir = yuruyen;
                continue;
            }
            if (bitis is { } bit && gun > bit)
            {
                continue;
            }
            satirlar.Add(new CariEkstreSatiri(hareket.Id, hareket.Tarih, hareket.Tur, hareket.TurAdi, hareket.Aciklama, hareket.SatisId, hareket.Borc, hareket.Alacak, yuruyen));
        }
        return new CariEkstre(ozet, baslangic, bitis, devir, satirlar);
    }

    public async Task<CariTahsilatSonucu> TahsilatAlAsync(Guid cariHesapId, OdemeTipi tip, decimal tutar, string? aciklama = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        var kullaniciId = KullaniciIdGerektir(Yetki.CariVeVeresiye);
        var kasaTuru = tip switch
        {
            OdemeTipi.Nakit => KasaHareketTuru.NakitTahsilat,
            OdemeTipi.Kart => KasaHareketTuru.KartTahsilat,
            _ => throw new CariHatasi("Tahsilat nakit ya da kartla alınır. Ödeme tipini Nakit veya Kart seçin.")
        };
        var kurus = Para.Kurusa(tutar);
        if (kurus <= 0 || !Para.SinirdaMi(kurus))
        {
            throw new CariHatasi("Tahsilat tutarı sıfırdan büyük olmalı. Alınan parayı yazın.");
        }
        var hesap = await HesapBulAsync(cariHesapId, iptal);
        var ad = await KisaAdAsync(hesap, iptal);
        if (!hesap.BorcluMu)
        {
            throw new CariHatasi($"{ad} hesabının borcu yok; tahsil edilecek tutar kalmadı. Ekstreye bakarak kontrol edin.");
        }
        if (kurus > hesap.Bakiye)
        {
            throw new CariHatasi($"{ad} hesabının borcu {Para.Metin(hesap.Bakiye)}; {Para.Metin(kurus)} tahsil edilemez. En fazla borç kadar alın, fazlasını para üstü olarak verin.");
        }

        var kasa = await KasaAcici.AcikYaDaOtomatikAcAsync(_kasalar, _denetim, _saat, kullaniciId, iptal);
        var zaman = Simdi;
        var cariHareketi = hesap.HareketEkle(CariHareketTuru.Tahsilat, kurus, zaman, kullaniciId, aciklama);
        var kasaHareketi = kasa.HareketEkle(kasaTuru, kurus, zaman, kullaniciId, aciklama ?? $"Cari tahsilat: {ad}", null, hesap.Id);
        await _cariler.HareketEkleAsync(cariHareketi, iptal);
        await _cariler.GuncelleAsync(hesap, iptal);
        await _kasalar.GuncelleAsync(kasa, iptal);
        try
        {
            await _cariler.KaydetAsync(iptal);
        }
        catch (EszamanlilikHatasi hata)
        {
            throw new CariHatasi($"{ad} hesabına ya da kasaya aynı anda başka bir işlem yazıldı. Tahsilat kaydedilmedi; ne cariye ne kasaya yazıldı. Ekranı yenileyip yeniden deneyin.", hata);
        }
        await _kasalar.KaydetAsync(iptal);

        await _denetim.KaydetAsync(DenetimIslemi.CariTahsilatAlindi, $"{ad}: {Odeme.TipAdi(tip).ToLower(TurkceKultur)} tahsilat {Para.Metin(kurus)}, kalan borç {Para.Metin(hesap.Bakiye)}.", iptal);
        var mesaj = hesap.BorcluMu
            ? $"{ad} hesabından {Para.Metin(kurus)} tahsil edildi, kasaya yazıldı. Kalan borç {Para.Metin(hesap.Bakiye)}."
            : $"{ad} hesabından {Para.Metin(kurus)} tahsil edildi, kasaya yazıldı. Borç kapandı.";
        return new CariTahsilatSonucu(cariHareketi, kasaHareketi, await OzetAsync(hesap, iptal), mesaj);
    }

    public async Task<CariHesapOzeti> KrediLimitiDegistirAsync(Guid cariHesapId, decimal? yeniLimit, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        KullaniciIdGerektir(Yetki.CariVeVeresiye);
        var hesap = await HesapBulAsync(cariHesapId, iptal);
        var ad = await KisaAdAsync(hesap, iptal);
        var eski = hesap.KrediLimiti;
        hesap.KrediLimitiDegistir(yeniLimit);
        await _cariler.GuncelleAsync(hesap, iptal);
        await EszamanliKaydetAsync(ad, iptal);
        await _denetim.KaydetAsync(DenetimIslemi.CariLimitDegistirildi, $"{ad}: veresiye limiti {LimitMetni(eski)} → {LimitMetni(hesap.KrediLimiti)}.", iptal);
        return await OzetAsync(hesap, iptal);
    }

    public async Task<CariHesapOzeti> PasiflestirAsync(Guid cariHesapId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        KullaniciIdGerektir(Yetki.CariVeVeresiye);
        var hesap = await HesapBulAsync(cariHesapId, iptal);
        var ad = await KisaAdAsync(hesap, iptal);
        if (!hesap.Aktif)
        {
            throw new CariHatasi($"{ad} hesabı zaten pasif.");
        }
        hesap.Pasiflestir();
        await _cariler.GuncelleAsync(hesap, iptal);
        await EszamanliKaydetAsync(ad, iptal);
        await _denetim.KaydetAsync(DenetimIslemi.CariHesapPasiflestirildi, $"{ad} hesabı pasifleştirildi, borç {Para.Metin(hesap.Bakiye)}.", iptal);
        return await OzetAsync(hesap, iptal);
    }

    public async Task<CariHesapOzeti> AktiflestirAsync(Guid cariHesapId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.CariVeVeresiye);
        KullaniciIdGerektir(Yetki.CariVeVeresiye);
        var hesap = await HesapBulAsync(cariHesapId, iptal);
        var ad = await KisaAdAsync(hesap, iptal);
        if (hesap.Aktif)
        {
            throw new CariHatasi($"{ad} hesabı zaten aktif.");
        }
        hesap.Aktiflestir();
        await _cariler.GuncelleAsync(hesap, iptal);
        await EszamanliKaydetAsync(ad, iptal);
        await _denetim.KaydetAsync(DenetimIslemi.CariHesapAktiflestirildi, $"{ad} hesabı yeniden aktifleştirildi.", iptal);
        return await OzetAsync(hesap, iptal);
    }

    public async Task<VeresiyeDurumu> VeresiyeDurumuGetirAsync(Guid hastaId, CancellationToken iptal = default)
    {
        HerhangiGerektir(Yetki.Satis, Yetki.CariVeVeresiye);
        var hasta = await HastaBulAsync(hastaId, iptal);
        var hesap = await _cariler.HastaninHesabiniGetirAsync(hastaId, iptal);
        if (hesap is null)
        {
            return new VeresiyeDurumu(hastaId, hasta.KisaAd, null, 0, null, 0, false, HesapYokMesaji(hasta));
        }
        var engel = VeresiyeEngeli(hasta, hesap);
        var kalan = hesap.KalanLimit ?? 0;
        var mesaj = engel ?? $"{hasta.KisaAd}: borç {Para.Metin(hesap.Bakiye)}, veresiye limiti {Para.Metin(hesap.KrediLimiti ?? 0)}, kalan {Para.Metin(kalan)}.";
        return new VeresiyeDurumu(hastaId, hasta.KisaAd, hesap.Id, hesap.Bakiye, hesap.KrediLimiti, kalan, engel is null && kalan > 0, mesaj);
    }

    public async Task VeresiyeDenetleAsync(Satis satis, decimal eklenecekTutar, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(satis);
        _yetki.Gerektir(Yetki.Satis);
        var toplam = VeresiyeToplami(satis) + Para.Kurusa(eklenecekTutar);
        await VeresiyeHesabiniDenetleAsync(satis, toplam, iptal);
    }

    public async Task BorcYazAsync(Satis satis, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(satis);
        _yetki.Gerektir(Yetki.Satis);
        var toplam = VeresiyeToplami(satis);
        if (toplam <= 0)
        {
            return;
        }
        var kullaniciId = _oturum.KullaniciId ?? satis.KullaniciId;
        var (_, hesap) = await VeresiyeHesabiniDenetleAsync(satis, toplam, iptal);
        var hareket = hesap.HareketEkle(CariHareketTuru.VeresiyeSatis, toplam, Simdi, kullaniciId, $"Satış {satis.SatisNo}", satis.Id);
        await _cariler.HareketEkleAsync(hareket, iptal);
        await _cariler.GuncelleAsync(hesap, iptal);
    }

    public async Task SatisTamamlandiAsync(Satis satis, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(satis);
        var toplam = VeresiyeToplami(satis);
        if (toplam <= 0 || satis.HastaId is not { } hastaId)
        {
            return;
        }
        var hasta = await _hastalar.GetirAsync(hastaId, iptal);
        var hesap = await _cariler.HastaninHesabiniGetirAsync(hastaId, iptal);
        var ad = hasta?.KisaAd ?? "Hasta";
        var borc = hesap is null ? string.Empty : $", toplam borç {Para.Metin(hesap.Bakiye)}";
        await _denetim.KaydetAsync(DenetimIslemi.VeresiyeYazildi, $"{ad}: {satis.SatisNo} için veresiye {Para.Metin(toplam)}{borc}.", iptal);
    }

    private async Task<(Hasta Hasta, CariHesap Hesap)> VeresiyeHesabiniDenetleAsync(Satis satis, decimal satistakiVeresiye, CancellationToken iptal)
    {
        if (satis.HastaId is not { } hastaId)
        {
            throw new SatisHatasi("Veresiye yazmak için önce hastayı seçin; borç onun hesabına yazılır.");
        }
        var hasta = await _hastalar.GetirAsync(hastaId, iptal)
            ?? throw new SatisHatasi("Satıştaki hasta kaydı bulunamadı. Hastayı yeniden seçin.");
        var hesap = await _cariler.HastaninHesabiniGetirAsync(hastaId, iptal)
            ?? throw new SatisHatasi(HesapYokMesaji(hasta));
        if (VeresiyeEngeli(hasta, hesap) is { } engel)
        {
            throw new SatisHatasi(engel);
        }
        var yeniBorc = hesap.Bakiye + satistakiVeresiye;
        if (hesap.KrediLimiti is { } limit && yeniBorc > limit)
        {
            var kalan = Math.Max(0, limit - hesap.Bakiye);
            var kalanMetni = hesap.Bakiye > 0 ? $" (mevcut borç {Para.Metin(hesap.Bakiye)}, en fazla {Para.Metin(kalan)} yazılabilir)" : string.Empty;
            throw new SatisHatasi($"{hasta.KisaAd} için veresiye limiti {Para.Metin(limit)}; bu satışla borç {Para.Metin(yeniBorc)} olur{kalanMetni}. Limiti eczacı artırabilir ya da farkı nakit veya kartla alın.");
        }
        return (hasta, hesap);
    }

    private static string? VeresiyeEngeli(Hasta hasta, CariHesap hesap)
    {
        if (!hasta.Aktif)
        {
            return $"{hasta.KisaAd} hasta kaydı pasif; veresiye yazılamaz. Nakit ya da kartla alın.";
        }
        if (!hesap.Aktif)
        {
            return $"{hasta.KisaAd} cari hesabı pasif; veresiye yazılamaz. Hesabı eczacı ya da muhasebeci aktifleştirebilir; şimdilik nakit ya da kartla alın.";
        }
        if (hesap.KrediLimiti == 0)
        {
            return $"{hasta.KisaAd} için veresiye kapalı (limit {Para.Metin(0)}). Limiti eczacı açabilir ya da nakit veya kartla alın.";
        }
        return null;
    }

    private static string HesapYokMesaji(Hasta hasta) =>
        $"{hasta.KisaAd} için cari hesap açılmamış; veresiye yazılamaz. Eczacı ya da muhasebeci Hastalar ekranından hesap açabilir; şimdilik nakit ya da kartla alın.";

    private static decimal VeresiyeToplami(Satis satis) =>
        satis.Odemeler.Where(o => o.OdemeTipi == OdemeTipi.Veresiye).Sum(o => o.Tutar);

    private async Task EszamanliKaydetAsync(string ad, CancellationToken iptal)
    {
        try
        {
            await _cariler.KaydetAsync(iptal);
        }
        catch (EszamanlilikHatasi hata)
        {
            throw new CariHatasi($"{ad} hesabı bu sırada başka bir ekranda değişti; değişiklik kaydedilmedi. Ekranı yenileyip yeniden deneyin.", hata);
        }
    }

    private async Task<CariHesap> HesapBulAsync(Guid cariHesapId, CancellationToken iptal) =>
        await _cariler.GetirAsync(cariHesapId, iptal)
        ?? throw new CariHatasi("Cari hesap bulunamadı. Liste yenilenmiş olabilir; hesabı yeniden seçin.");

    private async Task<Hasta> HastaBulAsync(Guid hastaId, CancellationToken iptal) =>
        await _hastalar.GetirAsync(hastaId, iptal)
        ?? throw new CariHatasi("Hasta kaydı bulunamadı. Hastayı yeniden seçin.");

    private async Task<CariHesapOzeti> OzetAsync(CariHesap hesap, CancellationToken iptal)
    {
        if (hesap.Tur == CariHesapTuru.Kurum || hesap.HastaId is not { } hastaId)
        {
            return CariHesapOzeti.Olustur(hesap, hesap.KurumAdi ?? "Kurum");
        }
        var hasta = await _hastalar.GetirAsync(hastaId, iptal);
        return CariHesapOzeti.Olustur(hesap, hasta?.AdSoyad ?? "Silinmiş hasta");
    }

    private async Task<IReadOnlyList<CariHesapOzeti>> OzetlerAsync(IReadOnlyList<CariHesap> hesaplar, CancellationToken iptal)
    {
        var hastaIdler = hesaplar.Where(h => h.HastaId is not null).Select(h => h.HastaId!.Value).Distinct().ToList();
        var adlar = hastaIdler.Count == 0 ? new Dictionary<Guid, string>() : await _hastalar.AdlariGetirAsync(hastaIdler, iptal);
        return hesaplar.Select(h => CariHesapOzeti.Olustur(h, h.HastaId is { } id
            ? (adlar.TryGetValue(id, out var ad) ? ad : "Silinmiş hasta")
            : h.KurumAdi ?? "Kurum")).ToList();
    }

    private async Task<string> KisaAdAsync(CariHesap hesap, CancellationToken iptal)
    {
        if (hesap.HastaId is not { } hastaId)
        {
            return hesap.KurumAdi ?? "Kurum";
        }
        var hasta = await _hastalar.GetirAsync(hastaId, iptal);
        return hasta?.KisaAd ?? "Silinmiş hasta";
    }

    private static bool KurumAdiAyniMi(string? birinci, string? ikinci) =>
        birinci is not null && ikinci is not null && TurkceArama.Katla(birinci) == TurkceArama.Katla(ikinci);

    private static CariHatasi HesapZatenVarHatasi(Hasta hasta) =>
        new($"{hasta.KisaAd} için cari hesap zaten açık. Listeden mevcut hesabı açın.");

    private static CariHatasi KurumZatenVarHatasi(string kurumAdi) =>
        new($"{kurumAdi} adında bir kurum hesabı zaten var. Listeden mevcut hesabı açın.");

    private static string LimitMetni(decimal? limit) => limit is { } deger ? Para.Metin(deger) : "limitsiz";

    private static readonly System.Globalization.CultureInfo TurkceKultur = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");

    private void HerhangiGerektir(Yetki birinci, Yetki ikinci)
    {
        if (!_yetki.YetkisiVarMi(birinci) && !_yetki.YetkisiVarMi(ikinci))
        {
            _yetki.Gerektir(birinci);
        }
    }

    private Guid KullaniciIdGerektir(Yetki yetki) => _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(yetki, false);
}
