using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok;
using Liganta.Core.Zaman;

namespace Liganta.Core.Its;

public sealed class ItsKarsilastirmaServisi : IItsKarsilastirmaServisi
{
    private readonly IItsRepository _depo;
    private readonly IItsServisi _its;
    private readonly IItsBildirimKuyrugu _kuyruk;
    private readonly IStokServisi _stokServisi;
    private readonly IStokRepository _stok;
    private readonly IKarekodKutuRepository _kutular;
    private readonly ISiraliIslem _sira;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public ItsKarsilastirmaServisi(
        IItsRepository depo,
        IItsServisi its,
        IItsBildirimKuyrugu kuyruk,
        IStokServisi stokServisi,
        IStokRepository stok,
        IKarekodKutuRepository kutular,
        ISiraliIslem sira,
        IYetkiDenetleyici yetki,
        TimeProvider saat,
        IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(its);
        ArgumentNullException.ThrowIfNull(kuyruk);
        ArgumentNullException.ThrowIfNull(stokServisi);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(kutular);
        ArgumentNullException.ThrowIfNull(sira);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _depo = depo;
        _its = its;
        _kuyruk = kuyruk;
        _stokServisi = stokServisi;
        _stok = stok;
        _kutular = kutular;
        _sira = sira;
        _yetki = yetki;
        _saat = saat;
        _denetim = denetim;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<ItsKarsilastirmaSonucu> KarsilastirAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.MalKabul);
        return (await KarsilastirVeKaydetAsync(false, iptal)).Sonuc;
    }

    public async Task<ItsKarsilastirmaKaydi?> GunlukKarsilastirmaAsync(CancellationToken iptal = default)
    {
        var son = await _depo.SonKarsilastirmaAsync(iptal);
        if (son is not null && TurkiyeSaati.Gun(son.Zaman) >= TurkiyeSaati.Bugun(_saat))
        {
            return null;
        }
        return (await KarsilastirVeKaydetAsync(true, iptal)).Kayit;
    }

    public Task<ItsKarsilastirmaKaydi?> SonKarsilastirmaAsync(CancellationToken iptal = default) => _depo.SonKarsilastirmaAsync(iptal);

    public async Task<ItsIslemSonucu> FarkiGiderAsync(ItsFarki fark, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(fark);
        _yetki.Gerektir(Yetki.MalKabul);
        var sonuc = fark.Tur switch
        {
            ItsFarkTuru.SatisTusunaBasilmamis => await StoktanDusAsync(fark, StokHareketTuru.Satis, iptal),
            ItsFarkTuru.DeaktifKutuStokta => await StoktanDusAsync(fark, StokHareketTuru.Imha, iptal),
            ItsFarkTuru.StokKaydiYok => await StogaAlAsync(fark, iptal),
            ItsFarkTuru.SatisBildirilmemis => await BildirAsync(fark, ItsBildirimTuru.Satis, iptal),
            ItsFarkTuru.DeaktivasyonBildirilmemis => await BildirAsync(fark, ItsBildirimTuru.Deaktivasyon, iptal),
            ItsFarkTuru.AlimBildirilmemis => await BildirAsync(fark, ItsBildirimTuru.Alim, iptal),
            _ => throw new ArgumentOutOfRangeException(nameof(fark), fark.Tur, "Tanımsız İTS farkı.")
        };
        if (sonuc.Tamamlandi)
        {
            if (await _depo.SonKarsilastirmaAsync(iptal) is { } son)
            {
                son.FarkGiderildi();
                await _depo.KaydetAsync(iptal);
            }
            await _denetim.KaydetAsync(DenetimIslemi.ItsFarkiGiderildi, $"{fark.UrunAdi}, seri no {fark.SeriNo}: {fark.IslemAdi}.", iptal);
        }
        return sonuc;
    }

    private async Task<(ItsKarsilastirmaSonucu Sonuc, ItsKarsilastirmaKaydi Kayit)> KarsilastirVeKaydetAsync(bool otomatik, CancellationToken iptal)
    {
        await _kuyruk.BekleyenleriGonderAsync(iptal);
        IReadOnlyList<ItsKutuKaydi> itsKayitlari;
        try
        {
            itsKayitlari = await _its.EczaneKutulariniGetirAsync(iptal);
        }
        catch (ItsBaglantiHatasi hata)
        {
            throw new ItsHatasi($"{hata.Message} Karşılaştırma yapılamadı, stokta bir şey değişmedi. Birkaç dakika sonra yeniden deneyin.", hata);
        }
        var yerel = await _depo.YerelKutulariGetirAsync(iptal);
        var farklar = ItsKarsilastirici.Karsilastir(yerel, itsKayitlari, await _depo.SiradakiKutulariGetirAsync(iptal), await _depo.GtinUrunleriniGetirAsync(iptal));
        var kayit = new ItsKarsilastirmaKaydi(Simdi, yerel.Count, farklar.Count, otomatik);
        await _depo.KarsilastirmaEkleAsync(kayit, iptal);
        await _depo.KaydetAsync(iptal);
        return (new ItsKarsilastirmaSonucu(kayit.Zaman, kayit.KutuSayisi, farklar), kayit);
    }

    private async Task<ItsIslemSonucu> StoktanDusAsync(ItsFarki fark, StokHareketTuru tur, CancellationToken iptal)
    {
        var kutuId = fark.KutuId ?? throw new ItsHatasi("Kutu programda kayıtlı değil.");
        var urunId = fark.UrunId ?? throw new ItsHatasi("Kutunun ürün kartı bulunamadı.");
        await _sira.SiraylaAsync(SiraAnahtarlari.UrunStoklari([urunId]), async t =>
        {
            var simdi = Simdi;
            if (!await _kutular.AyirAsync(kutuId, simdi, t))
            {
                throw new ItsHatasi("Bu kutunun durumu siz bakarken değişti. Yeniden karşılaştırın.");
            }
            var kutu = await _kutular.KutuGetirAsync(kutuId, t) ?? throw new ItsHatasi("Kutu bulunamadı. Yeniden karşılaştırın.");
            var parti = await _stok.PartiGetirAsync(kutu.StokPartisiId, t) ?? throw new ItsHatasi("Kutunun partisi bulunamadı.");
            if (tur == StokHareketTuru.Imha)
            {
                kutu.AyirmayiBirak(simdi);
                kutu.ImhaEt(simdi);
            }
            else
            {
                kutu.SatisaCik(simdi);
            }
            parti.Dus(1);
            await _stok.KutuGuncelleAsync(kutu, t);
            await _stok.PartiGuncelleAsync(parti, t);
            await _stok.HareketEkleAsync(new StokHareketi(urunId, parti.Id, tur, 1, simdi, $"İTS karşılaştırması, seri no {kutu.SeriNo}"), t);
            await _stok.KaydetAsync(t);
            return true;
        }, iptal);
        return new ItsIslemSonucu(true, tur == StokHareketTuru.Imha
            ? $"{fark.UrunAdi} stoktan düşüldü. Kutuyu raftan ayırın."
            : $"{fark.UrunAdi} stoktan düşüldü. Ödemesi alındıysa kasaya ayrıca işleyin; bu işlem kasaya para yazmaz.");
    }

    private async Task<ItsIslemSonucu> StogaAlAsync(ItsFarki fark, CancellationToken iptal)
    {
        if (fark.UrunId is not { } urunId)
        {
            throw new ItsHatasi("Bu kutunun ürün kartı yok. Önce Stok ve ürünler ekranından ürün kartını ekleyin.");
        }
        var sonParti = (await _stok.UrununPartileriniGetirAsync(urunId, false, iptal)).MaxBy(p => p.GirisTarihi)
            ?? throw new ItsHatasi("Bu ürünün alış fiyatı bilinmiyor. Kutuyu Sipariş ve alım ekranında (F7) mal kabulle okutun.");
        var karekod = $"(01){fark.Gtin}(21){fark.SeriNo}(17){fark.SonKullanmaTarihi:yyMMdd}(10){fark.PartiNo}";
        await _stokServisi.KarekodlaGirisYapAsync(karekod, sonParti.AlisFiyati, iptal);
        return new ItsIslemSonucu(true, $"{fark.UrunAdi} stoğa alındı. Alış fiyatı son alımdan yazıldı.");
    }

    private async Task<ItsIslemSonucu> BildirAsync(ItsFarki fark, ItsBildirimTuru tur, CancellationToken iptal)
    {
        var kutuId = fark.KutuId ?? throw new ItsHatasi("Kutu programda kayıtlı değil.");
        var bildirim = await _depo.KutununBekleyenBildiriminiGetirAsync(kutuId, tur, iptal);
        if (bildirim is null)
        {
            var kutu = await _kutular.KutuGetirAsync(kutuId, iptal) ?? throw new ItsHatasi("Kutu bulunamadı. Yeniden karşılaştırın.");
            bildirim = new ItsBildirimi(kutu, tur, Simdi);
            await _depo.BildirimEkleAsync(bildirim, iptal);
        }
        ItsIslemSonucu sonuc;
        try
        {
            var yanit = await _its.BildirAsync(bildirim.Istek, iptal);
            if (yanit.KabulEdildi)
            {
                bildirim.Gonderildi(Simdi);
                sonuc = new ItsIslemSonucu(true, $"{fark.UrunAdi} için bildirim İTS'ye gönderildi.");
            }
            else
            {
                bildirim.Reddedildi(yanit.Mesaj, Simdi);
                sonuc = new ItsIslemSonucu(false, yanit.Mesaj);
            }
        }
        catch (ItsBaglantiHatasi hata)
        {
            bildirim.DenemeBasarisiz(hata.Message, Simdi);
            sonuc = new ItsIslemSonucu(false, $"{hata.Message} Bildirim sıraya alındı, bağlantı dönünce kendiliğinden gönderilecek.");
        }
        await _depo.KaydetAsync(iptal);
        return sonuc;
    }
}
