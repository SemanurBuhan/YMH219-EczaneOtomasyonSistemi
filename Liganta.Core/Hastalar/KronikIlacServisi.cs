using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Eczane;
using Liganta.Core.Kimlik;
using Liganta.Core.Metin;
using Liganta.Core.Zaman;

namespace Liganta.Core.Hastalar;

public sealed class KronikIlacServisi : IKronikIlacServisi
{
    private readonly IKronikIlacRepository _ilaclar;
    private readonly IHastaRepository _hastalar;
    private readonly IEczaneBilgisiRepository _eczane;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public KronikIlacServisi(
        IKronikIlacRepository ilaclar,
        IHastaRepository hastalar,
        IEczaneBilgisiRepository eczane,
        IYetkiDenetleyici yetki,
        TimeProvider saat,
        IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(ilaclar);
        ArgumentNullException.ThrowIfNull(hastalar);
        ArgumentNullException.ThrowIfNull(eczane);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _ilaclar = ilaclar;
        _hastalar = hastalar;
        _eczane = eczane;
        _yetki = yetki;
        _saat = saat;
        _denetim = denetim;
    }

    private DateOnly Bugun => TurkiyeSaati.Gun(TurkiyeSaati.SimdiUtc(_saat));

    public async Task<KronikIlac> EkleAsync(Guid hastaId, string ilacAdi, Guid? urunId, DateOnly sonAlim, int kullanimSuresiGun, DateOnly? raporBitis, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var hasta = await _hastalar.GetirAsync(hastaId, iptal) ?? throw new HastaHatasi("Hasta bulunamadı. Listeyi yenileyip tekrar deneyin.");
        var ilac = new KronikIlac(hastaId, ilacAdi, urunId, sonAlim, kullanimSuresiGun, raporBitis, Bugun);
        var mevcut = await _ilaclar.HastaninIlaclariniGetirAsync(hastaId, iptal);
        if (mevcut.Any(m => m.Aktif && string.Equals(TurkceArama.Katla(m.IlacAdi), TurkceArama.Katla(ilac.IlacAdi), StringComparison.Ordinal)))
        {
            throw new HastaHatasi($"{hasta.KisaAd} için {ilac.IlacAdi} zaten takipte. Yeni alım yazmak için mevcut satırı kullanın.");
        }
        await _ilaclar.EkleAsync(ilac, iptal);
        await _ilaclar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KronikIlacEklendi, $"{hasta.KisaAd} için {ilac.IlacAdi} kronik ilaç takibine alındı.", iptal);
        return ilac;
    }

    public async Task<KronikIlac> YeniAlimKaydetAsync(Guid kronikIlacId, DateOnly alimTarihi, int kullanimSuresiGun, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var ilac = await _ilaclar.GetirAsync(kronikIlacId, iptal) ?? throw new HastaHatasi("Kronik ilaç kaydı bulunamadı. Listeyi yenileyin.");
        ilac.YeniAlimKaydet(alimTarihi, kullanimSuresiGun, Bugun);
        await _ilaclar.GuncelleAsync(ilac, iptal);
        await _ilaclar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KronikIlacGuncellendi, $"{ilac.IlacAdi} için yeni alım yazıldı, tahmini bitiş {ilac.TahminiBitis:dd.MM.yyyy}.", iptal);
        return ilac;
    }

    public async Task TakibiBirakAsync(Guid kronikIlacId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var ilac = await _ilaclar.GetirAsync(kronikIlacId, iptal) ?? throw new HastaHatasi("Kronik ilaç kaydı bulunamadı. Listeyi yenileyin.");
        ilac.TakibiBirak();
        await _ilaclar.GuncelleAsync(ilac, iptal);
        await _ilaclar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KronikIlacGuncellendi, $"{ilac.IlacAdi} takibi bırakıldı.", iptal);
    }

    public async Task<IReadOnlyList<KronikIlac>> HastaninIlaclariAsync(Guid hastaId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var liste = await _ilaclar.HastaninIlaclariniGetirAsync(hastaId, iptal);
        return liste.Where(i => i.Aktif).OrderBy(i => i.TahminiBitis).ToList();
    }

    public async Task<IReadOnlyList<KronikBitisSatiri>> BitisListesiAsync(int? esikGun = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var esik = esikGun ?? await EsikGetirAsync(iptal);
        if (esik < 0)
        {
            throw new HastaHatasi("Eşik gün sayısı eksi olamaz.");
        }
        var bugun = Bugun;
        var ilaclar = (await _ilaclar.AktifleriGetirAsync(iptal)).Where(i => i.KalanGun(bugun) <= esik).ToList();
        if (ilaclar.Count == 0)
        {
            return [];
        }
        var hastaIdler = ilaclar.Select(i => i.HastaId).Distinct().ToList();
        var satirlar = new List<KronikBitisSatiri>();
        foreach (var id in hastaIdler)
        {
            var hasta = await _hastalar.GetirAsync(id, iptal);
            if (hasta is not { Aktif: true })
            {
                continue;
            }
            satirlar.AddRange(ilaclar.Where(i => i.HastaId == id).Select(i => new KronikBitisSatiri(
                i.Id, id, hasta.AdSoyad, hasta.Telefon?.Bicimli, i.IlacAdi, i.SonAlimTarihi, i.TahminiBitis, i.KalanGun(bugun), i.RaporBitisTarihi, i.AlinabilirMi(bugun))));
        }
        return satirlar.OrderBy(s => s.TahminiBitis).ThenBy(s => s.HastaAdi, TurkceArama.Siralayici).ToList();
    }

    public async Task<int> EsikGetirAsync(CancellationToken iptal = default)
    {
        var eczane = await _eczane.GetirAsync(iptal);
        return eczane?.KronikBitisEsigiGun ?? EczaneBilgisi.VarsayilanKronikBitisEsigiGun;
    }

    public async Task EsikDegistirAsync(int gun, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Ayarlar);
        var eczane = await _eczane.GetirAsync(iptal) ?? throw new HastaHatasi("Eczane bilgisi bulunamadı. Önce ilk kurulumu tamamlayın.");
        try
        {
            eczane.KronikBitisEsigiAta(gun);
        }
        catch (ArgumentException hata)
        {
            throw new HastaHatasi(hata.Message);
        }
        await _eczane.GuncelleAsync(eczane, iptal);
        await _eczane.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KronikEsikDegistirildi, $"Kronik ilaç bitiş eşiği {gun} gün yapıldı.", iptal);
    }
}
