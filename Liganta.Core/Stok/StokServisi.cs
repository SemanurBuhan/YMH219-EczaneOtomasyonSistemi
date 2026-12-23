using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Its;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Zaman;

namespace Liganta.Core.Stok;

public sealed class StokServisi : IStokServisi
{
    public const string SilinmisUrunAdi = "(silinmiş ürün)";

    private static readonly StringComparer AdKarsilastirici = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly IKarekodCozucu _cozucu;
    private readonly TimeProvider _saat;
    private readonly ISiraliIslem _sira;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IItsBildirimKuyrugu? _its;

    public StokServisi(IUrunRepository urunler, IStokRepository stok, IKarekodCozucu cozucu, TimeProvider saat)
        : this(urunler, stok, cozucu, saat, DogrudanSiraliIslem.Ornek, HerkeseIzinVerenYetkiDenetleyici.Ornek)
    {
    }

    public StokServisi(IUrunRepository urunler, IStokRepository stok, IKarekodCozucu cozucu, TimeProvider saat, ISiraliIslem sira, IYetkiDenetleyici yetki, IItsBildirimKuyrugu? itsKuyrugu = null)
    {
        ArgumentNullException.ThrowIfNull(yetki);
        _yetki = yetki;
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(cozucu);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(sira);
        _urunler = urunler;
        _stok = stok;
        _cozucu = cozucu;
        _saat = saat;
        _sira = sira;
        _its = itsKuyrugu;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<StokGirisSonucu> KarekodlaGirisYapAsync(string hamKarekod, decimal alisFiyati, CancellationToken iptal = default)
    {
        if (alisFiyati < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(alisFiyati), alisFiyati, "Alış fiyatı negatif olamaz.");
        }
        _yetki.Gerektir(Yetki.MalKabul);

        var bilgi = _cozucu.Coz(hamKarekod);
        var bulunan = await _urunler.GtinIleBulAsync(bilgi.Gtin, iptal)
            ?? throw new UrunBulunamadiHatasi(bilgi.Gtin.Deger);

        return await _sira.SiraylaAsync(SiraAnahtarlari.UrunStogu(bulunan.Id), t => KarekodluKutuyuGirAsync(bilgi, bulunan.Id, bulunan.Ad, alisFiyati, t), iptal);
    }

    private async Task<StokGirisSonucu> KarekodluKutuyuGirAsync(KarekodBilgisi bilgi, Guid urunId, string urunAdi, decimal alisFiyati, CancellationToken iptal)
    {
        var simdi = Simdi;
        var bugun = TurkiyeSaati.Gun(simdi);
        if (bilgi.MiadiDolmusMu(bugun))
        {
            throw new MiadiGecmisUrunHatasi(bilgi.SonKullanmaTarihi, urunAdi);
        }

        var mevcutKutu = await _stok.KutuBulAsync(bilgi.Gtin, bilgi.SeriNo, iptal);
        if (mevcutKutu is not null)
        {
            if (mevcutKutu.StoktaMi)
            {
                throw new KarekodTekrarHatasi(bilgi.Gtin.Gtin14, bilgi.SeriNo);
            }
            throw new InvalidOperationException(
                $"{bilgi.Gtin.Gtin14} / {bilgi.SeriNo} karekodlu kutu daha önce {mevcutKutu.Durum} olarak kaydedildi; müşteri iadesi satış iadesinden yapılır.");
        }

        var parti = await _stok.PartiBulAsync(urunId, bilgi.PartiNo, bilgi.SonKullanmaTarihi, iptal);
        var yeniParti = parti is null;
        if (parti is null)
        {
            parti = new StokPartisi(urunId, bilgi.PartiNo, bilgi.SonKullanmaTarihi, 1, alisFiyati, simdi);
            await _stok.PartiEkleAsync(parti, iptal);
        }
        else
        {
            parti.Ekle(1);
            await _stok.PartiGuncelleAsync(parti, iptal);
        }

        var kutu = new KarekodKutu(bilgi.Gtin, bilgi.SeriNo, bilgi.PartiNo, bilgi.SonKullanmaTarihi, parti.Id);
        await _stok.KutuEkleAsync(kutu, iptal);

        var hareket = new StokHareketi(urunId, parti.Id, StokHareketTuru.MalKabul, 1, simdi, $"Karekod {bilgi.Gtin.Gtin14} / {bilgi.SeriNo}");
        await _stok.HareketEkleAsync(hareket, iptal);
        if (_its is not null)
        {
            await _its.EkleAsync(kutu, ItsBildirimTuru.Alim, iptal);
        }

        await _stok.KaydetAsync(iptal);

        return new StokGirisSonucu(
            urunId,
            urunAdi,
            parti.Id,
            kutu.Id,
            parti.PartiNo,
            parti.SonKullanmaTarihi,
            yeniParti,
            parti.Miktar);
    }

    public async Task<IReadOnlyList<StokDusumu>> StokDusAsync(Guid urunId, int adet, string? aciklama = null, CancellationToken iptal = default)
    {
        if (adet <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(adet), adet, "Düşülecek adet sıfırdan büyük olmalıdır.");
        }

        _yetki.Gerektir(Yetki.Satis);
        return await _sira.SiraylaAsync(SiraAnahtarlari.UrunStogu(urunId), t => StoktanDusAsync(urunId, adet, aciklama, t), iptal);
    }

    private async Task<IReadOnlyList<StokDusumu>> StoktanDusAsync(Guid urunId, int adet, string? aciklama, CancellationToken iptal)
    {
        var urun = await _urunler.GetirAsync(urunId, iptal)
            ?? throw new UrunBulunamadiHatasi(urunId);

        var simdi = Simdi;
        var bugun = TurkiyeSaati.Gun(simdi);
        var partiler = await _stok.UrununPartileriniGetirAsync(urunId, true, iptal);
        var siraliPartiler = partiler
            .Where(p => !p.MiadiDolmusMu(bugun) && p.Miktar > 0)
            .OrderBy(p => p.SonKullanmaTarihi)
            .ThenBy(p => p.GirisTarihi)
            .ToList();

        var toplam = siraliPartiler.Sum(p => p.Miktar);
        if (toplam < adet)
        {
            throw new YetersizStokHatasi(adet, toplam, urun.Ad);
        }

        var dusumler = new List<StokDusumu>();
        var kalan = adet;
        foreach (var parti in siraliPartiler)
        {
            if (kalan == 0)
            {
                break;
            }
            var dusulecek = Math.Min(kalan, parti.Miktar);
            parti.Dus(dusulecek);
            await _stok.PartiGuncelleAsync(parti, iptal);
            await _stok.HareketEkleAsync(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.Satis, dusulecek, simdi, aciklama), iptal);
            dusumler.Add(new StokDusumu(parti.Id, parti.PartiNo, parti.SonKullanmaTarihi, dusulecek));
            kalan -= dusulecek;
        }

        await _stok.KaydetAsync(iptal);
        return dusumler;
    }

    public async Task<IReadOnlyList<MiadiYaklasanParti>> MiadiYaklasanlarAsync(int gun, CancellationToken iptal = default)
    {
        if (gun < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(gun), gun, "Gün sayısı negatif olamaz.");
        }

        var bugun = TurkiyeSaati.Bugun(_saat);
        var partiler = (await _stok.MiadiYaklasanPartileriGetirAsync(bugun.AddDays(gun), iptal))
            .Where(p => p.Miktar > 0)
            .ToList();

        var urunAdlari = await _urunler.AdlariGetirAsync(partiler.Select(p => p.UrunId).Distinct().ToList(), iptal);

        return partiler
            .Select(p => new MiadiYaklasanParti(
                p.Id,
                p.UrunId,
                urunAdlari.TryGetValue(p.UrunId, out var ad) ? ad : SilinmisUrunAdi,
                p.PartiNo,
                p.SonKullanmaTarihi,
                p.Miktar,
                p.MiadinaKalanGun(bugun)))
            .OrderBy(m => m.SonKullanmaTarihi)
            .ThenBy(m => m.UrunAdi, AdKarsilastirici)
            .ToList();
    }

    public async Task<IReadOnlyList<KritikStokBilgisi>> KritikStoktakilerAsync(CancellationToken iptal = default) =>
        await StokBilgileriAsync(k => k.KritikStokSeviyesi > 0 && k.MevcutMiktar < k.KritikStokSeviyesi, iptal);

    public async Task<IReadOnlyList<KritikStokBilgisi>> TukenenlerAsync(CancellationToken iptal = default) =>
        await StokBilgileriAsync(k => k.MevcutMiktar <= 0, iptal);

    private async Task<IReadOnlyList<KritikStokBilgisi>> StokBilgileriAsync(Func<KritikStokBilgisi, bool> kosul, CancellationToken iptal)
    {
        var urunler = await _urunler.ListeleAsync(true, iptal);
        var miktarlar = await _stok.UrunlerinToplamMiktarlariniGetirAsync(iptal);

        return urunler
            .Select(u => new KritikStokBilgisi(
                u.Id,
                u.Ad,
                miktarlar.TryGetValue(u.Id, out var miktar) ? miktar : 0,
                u.KritikStokSeviyesi))
            .Where(kosul)
            .OrderByDescending(k => k.Eksik)
            .ThenBy(k => k.UrunAdi, AdKarsilastirici)
            .ToList();
    }
}
