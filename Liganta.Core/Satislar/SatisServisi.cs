using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Isler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Its;
using Liganta.Core.Kalicilik;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Satislar;

public sealed class SatisServisi : ISatisServisi
{
    public const int SatisNoDenemeSayisi = 5;

    private readonly ISatisRepository _satislar;
    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly IKarekodKutuRepository _kutular;
    private readonly IStokServisi _stokServisi;
    private readonly IKarekodCozucu _cozucu;
    private readonly IPosServisi _pos;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;
    private readonly IReadOnlyList<ISatisOlayDinleyicisi> _dinleyiciler;
    private readonly IVeresiyeDefteri? _veresiye;
    private readonly ISiraliIslem _sira;
    private readonly IItsBildirimKuyrugu? _its;

    public SatisServisi(
        ISatisRepository satislar,
        IUrunRepository urunler,
        IStokRepository stok,
        IKarekodKutuRepository kutular,
        IStokServisi stokServisi,
        IKarekodCozucu cozucu,
        IPosServisi pos,
        IYetkiDenetleyici yetki,
        IOturum oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim,
        IEnumerable<ISatisOlayDinleyicisi>? dinleyiciler = null,
        IVeresiyeDefteri? veresiyeDefteri = null,
        ISiraliIslem? siraliIslem = null,
        IItsBildirimKuyrugu? itsKuyrugu = null)
    {
        ArgumentNullException.ThrowIfNull(satislar);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(kutular);
        ArgumentNullException.ThrowIfNull(stokServisi);
        ArgumentNullException.ThrowIfNull(cozucu);
        ArgumentNullException.ThrowIfNull(pos);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _satislar = satislar;
        _urunler = urunler;
        _stok = stok;
        _kutular = kutular;
        _stokServisi = stokServisi;
        _cozucu = cozucu;
        _pos = pos;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
        _dinleyiciler = dinleyiciler?.ToList() ?? [];
        _veresiye = veresiyeDefteri;
        _sira = siraliIslem ?? DogrudanSiraliIslem.Ornek;
        _its = itsKuyrugu;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public Task<Satis> YeniSatisBaslatAsync(Guid? hastaId = null, CancellationToken iptal = default) =>
        SatisBaslatAsync(hastaId, null, iptal);

    public Task<Satis> ReceteliSatisBaslatAsync(Guid hastaId, Guid receteId, CancellationToken iptal = default)
    {
        if (hastaId == Guid.Empty || receteId == Guid.Empty)
        {
            throw new SatisHatasi("Reçeteli satış için hasta ve reçete belli olmalı.");
        }
        return SatisBaslatAsync(hastaId, receteId, iptal);
    }

    private async Task<Satis> SatisBaslatAsync(Guid? hastaId, Guid? receteId, CancellationToken iptal)
    {
        _yetki.Gerektir(Yetki.Satis);
        var kullaniciId = _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(Yetki.Satis, false);
        var simdi = Simdi;
        var gun = TurkiyeSaati.Gun(simdi);
        for (var deneme = 1; ; deneme++)
        {
            var sira = await _satislar.GunlukSatisSayisiAsync(gun, iptal) + 1;
            var satis = new Satis(SatisNumarasi(gun, sira), simdi, kullaniciId, hastaId, receteId);
            await _satislar.EkleAsync(satis, iptal);
            try
            {
                await _satislar.KaydetAsync(iptal);
                return satis;
            }
            catch (BenzersizlikHatasi) when (deneme < SatisNoDenemeSayisi)
            {
            }
            catch (BenzersizlikHatasi hata)
            {
                throw new SatisHatasi("Satış numarası şu an alınamadı; başka kasalar da aynı anda satış başlatıyor. Birkaç saniye sonra yeniden deneyin.", hata);
            }
        }
    }

    public static string SatisNumarasi(DateOnly gun, int sira) => $"S{gun:yyMMdd}-{sira:0000}";

    public async Task<Satis> HastaAtaAsync(Guid satisId, Guid? hastaId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        var satis = await SatisBul(satisId, iptal);
        if (satis.HastaId == hastaId)
        {
            return satis;
        }
        if (satis.ReceteId is not null)
        {
            throw new SatisHatasi("Reçeteli satışın hastası değiştirilemez; reçete kime yazıldıysa satış da onundur.");
        }
        if (satis.Odemeler.Any(o => o.OdemeTipi == OdemeTipi.Veresiye))
        {
            throw new SatisHatasi("Bu satışa veresiye yazıldı; müşteri değiştirilemez. Satışı iptal edip yeniden başlatın.");
        }
        satis.HastaAta(hastaId, Simdi);
        await _satislar.GuncelleAsync(satis, iptal);
        await _satislar.KaydetAsync(iptal);
        return satis;
    }

    public async Task<Satis> GetirAsync(Guid satisId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        return await SatisBul(satisId, iptal);
    }

    public async Task<IReadOnlyList<Satis>> AcikSatislariGetirAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        return await _satislar.AcikSatislariGetirAsync(null, iptal);
    }

    public async Task<SatisKalemi> UrunEkleAsync(Guid satisId, Guid urunId, int miktar = 1, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        if (miktar <= 0)
        {
            throw new SatisHatasi("Miktar en az 1 olmalı.");
        }
        var satis = await SatisBul(satisId, iptal);
        var urun = await _urunler.GetirAsync(urunId, iptal) ?? throw new UrunBulunamadiHatasi(urunId);
        UrunSatilabilirMi(urun, satis);
        if (urun.KarekodTakibiGerekir)
        {
            throw new SatisHatasi($"{urun.Ad} karekodlu bir ilaç. Elle eklenemez; kutunun karekodunu okutun.");
        }

        var sepettekiMiktar = satis.Kalemler.Where(k => k.UrunId == urun.Id && !k.KarekodluMu).Sum(k => k.Miktar);
        var mevcut = await KullanilabilirStokAsync(urun.Id, iptal);
        if (mevcut < sepettekiMiktar + miktar)
        {
            throw new YetersizStokHatasi(sepettekiMiktar + miktar, mevcut, urun.Ad);
        }

        var kalem = satis.KalemEkle(urun.Id, urun.Ad, miktar, urun.SatisFiyati, urun.KdvOrani, islemZamani: Simdi);
        await _satislar.GuncelleAsync(satis, iptal);
        await _satislar.KaydetAsync(iptal);
        return kalem;
    }

    public async Task<SatisKalemi> KarekodlaEkleAsync(Guid satisId, string hamKarekod, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        var satis = await SatisBul(satisId, iptal);
        var bilgi = _cozucu.Coz(hamKarekod);
        var urun = await _urunler.GtinIleBulAsync(bilgi.Gtin, iptal) ?? throw new UrunBulunamadiHatasi(bilgi.Gtin.Deger);
        UrunSatilabilirMi(urun, satis);

        if (bilgi.MiadiDolmusMu(TurkiyeSaati.Bugun(_saat)))
        {
            throw new MiadiGecmisUrunHatasi(bilgi.SonKullanmaTarihi, urun.Ad);
        }
        var kutu = await _stok.KutuBulAsync(bilgi.Gtin, bilgi.SeriNo, iptal)
            ?? throw new SatisHatasi($"{urun.Ad} kutusu stokta kayıtlı değil. Mal kabulde okutulmamış olabilir; önce Mal kabul (F7) ile stoğa alın.");
        if (!kutu.StoktaMi)
        {
            throw new SatisHatasi($"{urun.Ad} kutusu stokta görünmüyor (durumu: {kutu.Durum}). Daha önce satılmış ya da iade edilmiş olabilir; başka bir kutu okutun.");
        }

        var kalem = satis.KalemEkle(urun.Id, urun.Ad, 1, urun.SatisFiyati, urun.KdvOrani, kutu.Id, islemZamani: Simdi);
        await _satislar.GuncelleAsync(satis, iptal);
        await _satislar.KaydetAsync(iptal);
        return kalem;
    }

    public async Task KalemMiktariDegistirAsync(Guid satisId, Guid kalemId, int yeniMiktar, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        var satis = await SatisBul(satisId, iptal);
        var kalem = satis.Kalemler.FirstOrDefault(k => k.Id == kalemId);
        if (kalem is not null && !kalem.KarekodluMu && yeniMiktar > kalem.Miktar)
        {
            var mevcut = await KullanilabilirStokAsync(kalem.UrunId, iptal);
            var digerleri = satis.Kalemler.Where(k => k.UrunId == kalem.UrunId && !k.KarekodluMu && k.Id != kalem.Id).Sum(k => k.Miktar);
            if (mevcut < digerleri + yeniMiktar)
            {
                throw new YetersizStokHatasi(digerleri + yeniMiktar, mevcut, kalem.UrunAdi);
            }
        }
        satis.KalemMiktariDegistir(kalemId, yeniMiktar, Simdi);
        await _satislar.GuncelleAsync(satis, iptal);
        await _satislar.KaydetAsync(iptal);
    }

    public async Task KalemCikarAsync(Guid satisId, Guid kalemId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        var satis = await SatisBul(satisId, iptal);
        var kalem = satis.Kalemler.FirstOrDefault(k => k.Id == kalemId);
        satis.KalemCikar(kalemId, Simdi);
        if (kalem is { KutuAyrildi: true })
        {
            await _kutular.AyirmayiBirakAsync(kalem.KarekodKutuId!.Value, Simdi, iptal);
        }
        await _satislar.GuncelleAsync(satis, iptal);
        await _satislar.KaydetAsync(iptal);
    }

    public async Task<OdemeSonucu> OdemeAlAsync(Guid satisId, OdemeTipi tip, decimal tutar, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        var satis = await SatisBul(satisId, iptal);
        satis.OdemeDogrula(tip, tutar);
        if (tip == OdemeTipi.Veresiye)
        {
            await VeresiyeDefteriGerektir().VeresiyeDenetleAsync(satis, tutar, iptal);
        }

        Odeme odeme;
        if (tip == OdemeTipi.Kart)
        {
            await StokYeterliligiDenetleAsync(satis, iptal);
            var ayrilanlar = await KutulariAyirAsync(satis, iptal);
            if (ayrilanlar.Count > 0)
            {
                await _satislar.GuncelleAsync(satis, iptal);
                await _satislar.KaydetAsync(iptal);
            }
            PosSonucu pos;
            try
            {
                pos = await _pos.OdemeCekAsync(new PosIstegi(tutar, satis.SatisNo), iptal);
            }
            catch
            {
                await AyrilanlariBirakipKaydetAsync(satis, ayrilanlar);
                throw;
            }
            if (!pos.OnaylandiMi)
            {
                await AyrilanlariBirakipKaydetAsync(satis, ayrilanlar);
                return OdemeSonucu.PosBasarisiz(pos, satis.KalanTutar);
            }
            odeme = satis.OdemeEkle(OdemeTipi.Kart, tutar, Simdi, pos.OnayKodu);
        }
        else
        {
            if (tutar >= satis.KalanTutar)
            {
                await StokYeterliligiDenetleAsync(satis, iptal);
                await KutulariAyirAsync(satis, iptal);
            }
            odeme = satis.OdemeEkle(tip, tutar, Simdi);
        }
        await _satislar.GuncelleAsync(satis, iptal);
        await _satislar.KaydetAsync(iptal);

        if (!satis.TamamenOdendiMi)
        {
            return OdemeSonucu.Alindi(odeme, satis.KalanTutar, false, $"{AlindiMetni(odeme)} Kalan {Para.Metin(satis.KalanTutar)} için ödeme alın.");
        }

        satis = await TamamlaIcAsync(satis, iptal);
        return OdemeSonucu.Alindi(odeme, 0, true, $"{AlindiMetni(odeme)} {satis.SatisNo} numaralı satış tamamlandı, stoktan düşüldü.");
    }

    private static string AlindiMetni(Odeme odeme) => odeme.OdemeTipi == OdemeTipi.Veresiye
        ? $"{Para.Metin(odeme.Tutar)} veresiye yazıldı."
        : $"{odeme.OdemeTipiAdi} {Para.Metin(odeme.Tutar)} alındı.";

    public async Task<Satis> TamamlaAsync(Guid satisId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        var satis = await SatisBul(satisId, iptal);
        return await TamamlaIcAsync(satis, iptal);
    }

    public async Task IptalEtAsync(Guid satisId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        var satis = await SatisBul(satisId, iptal);
        satis.IptalEt(Simdi);
        await KutulariBirakAsync(satis, satis.Kalemler.Where(k => k.KutuAyrildi).Select(k => k.Id).ToList(), iptal);
        await _satislar.GuncelleAsync(satis, iptal);
        await _satislar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.SatisIptalEdildi, $"{satis.SatisNo} iptal edildi ({Para.Metin(satis.Toplam)}, {satis.Kalemler.Count} satır).", iptal);
    }

    private async Task<Satis> TamamlaIcAsync(Satis satis, CancellationToken iptal)
    {
        satis.TamamlamaDenetle();
        var satisId = satis.Id;
        var anahtarlar = SiraAnahtarlari.UrunStoklari(satis.Kalemler.Select(k => k.UrunId));
        var tamamlanan = await _sira.SiraylaAsync(anahtarlar, t => StokVeSatisiKaydetAsync(satisId, t), iptal);
        await _denetim.KaydetAsync(DenetimIslemi.SatisTamamlandi, $"{tamamlanan.SatisNo} tamamlandı: {Para.Metin(tamamlanan.Toplam)}, {tamamlanan.Kalemler.Count} satır.", iptal);
        await DinleyicilereBildirAsync(tamamlanan);
        return tamamlanan;
    }

    private async Task<Satis> StokVeSatisiKaydetAsync(Guid satisId, CancellationToken iptal)
    {
        var satis = await SatisBul(satisId, iptal);
        satis.TamamlamaDenetle();
        await StokYeterliligiDenetleAsync(satis, iptal);
        await KutulariAyirAsync(satis, iptal);
        if (satis.Odemeler.Any(o => o.OdemeTipi == OdemeTipi.Veresiye))
        {
            await VeresiyeDefteriGerektir().BorcYazAsync(satis, iptal);
        }

        var simdi = Simdi;
        var aciklama = $"Satış {satis.SatisNo}";
        foreach (var kalem in satis.Kalemler.Where(k => k.KarekodluMu))
        {
            var kutu = await _kutular.KutuGetirAsync(kalem.KarekodKutuId!.Value, iptal)
                ?? throw new SatisHatasi($"{kalem.UrunAdi} kutusu stok kaydında bulunamadı. Satırı silip kutuyu yeniden okutun.");
            var parti = await _stok.PartiGetirAsync(kutu.StokPartisiId, iptal)
                ?? throw new SatisHatasi($"{kalem.UrunAdi} kutusunun partisi bulunamadı. Eczacıya haber verin; stok sayımı gerekebilir.");
            kutu.SatisaCik(simdi);
            parti.Dus(1);
            await _stok.KutuGuncelleAsync(kutu, iptal);
            await _stok.PartiGuncelleAsync(parti, iptal);
            await _stok.HareketEkleAsync(new StokHareketi(kalem.UrunId, parti.Id, StokHareketTuru.Satis, 1, simdi, $"{aciklama}, karekod"), iptal);
            if (_its is not null)
            {
                await _its.EkleAsync(kutu, ItsBildirimTuru.Satis, iptal);
            }
        }

        foreach (var grup in satis.Kalemler.Where(k => !k.KarekodluMu).GroupBy(k => k.UrunId))
        {
            await _stokServisi.StokDusAsync(grup.Key, grup.Sum(k => k.Miktar), aciklama, iptal);
        }

        satis.Tamamla(simdi);
        await _satislar.GuncelleAsync(satis, iptal);
        await _stok.KaydetAsync(iptal);
        await _satislar.KaydetAsync(iptal);
        return satis;
    }

    private IVeresiyeDefteri VeresiyeDefteriGerektir() =>
        _veresiye ?? throw new SatisHatasi("Veresiye bu kurulumda kullanılamıyor; cari hesap modülü bağlı değil. Nakit ya da kartla alın.");

    private async Task DinleyicilereBildirAsync(Satis satis)
    {
        foreach (var dinleyici in _dinleyiciler)
        {
            try
            {
                await dinleyici.SatisTamamlandiAsync(satis, CancellationToken.None);
            }
            catch (Exception hata) when (hata is not OperationCanceledException)
            {
                throw new SatisHatasi($"{satis.SatisNo} numaralı satış tamamlandı ve stoktan düşüldü, ancak ödeme kasaya yazılamadı: {hata.Message} Kasa ekranından kontrol edin.", hata);
            }
        }
    }

    private async Task StokYeterliligiDenetleAsync(Satis satis, CancellationToken iptal)
    {
        foreach (var grup in satis.Kalemler.Where(k => !k.KarekodluMu).GroupBy(k => k.UrunId))
        {
            var istenen = grup.Sum(k => k.Miktar);
            var mevcut = await KullanilabilirStokAsync(grup.Key, iptal);
            if (mevcut < istenen)
            {
                throw new YetersizStokHatasi(istenen, mevcut, grup.First().UrunAdi);
            }
        }
    }

    private async Task<IReadOnlyList<Guid>> KutulariAyirAsync(Satis satis, CancellationToken iptal)
    {
        var simdi = Simdi;
        var ayrilanlar = new List<Guid>();
        var ayrilamayanlar = new List<SatisKalemi>();
        foreach (var kalem in satis.Kalemler.Where(k => k.KarekodluMu && !k.KutuAyrildi).ToList())
        {
            if (await _kutular.AyirAsync(kalem.KarekodKutuId!.Value, simdi, iptal))
            {
                satis.KutuAyriminiIsaretle(kalem.Id, true, simdi);
                ayrilanlar.Add(kalem.Id);
            }
            else
            {
                ayrilamayanlar.Add(kalem);
            }
        }

        if (ayrilamayanlar.Count == 0)
        {
            return ayrilanlar;
        }

        await KutulariBirakAsync(satis, ayrilanlar, CancellationToken.None);
        var cikarilabilir = satis.KutuSatiriCikarilabilirMi;
        if (cikarilabilir)
        {
            foreach (var kalem in ayrilamayanlar)
            {
                satis.KalemCikar(kalem.Id, simdi);
            }
            await _satislar.GuncelleAsync(satis, CancellationToken.None);
            await _satislar.KaydetAsync(CancellationToken.None);
        }
        throw new KutuBaskaSatistaHatasi(ayrilamayanlar.Select(k => k.UrunAdi).Distinct().ToList(), cikarilabilir);
    }

    private async Task KutulariBirakAsync(Satis satis, IReadOnlyCollection<Guid> kalemIdler, CancellationToken iptal)
    {
        var simdi = Simdi;
        foreach (var kalem in satis.Kalemler.Where(k => kalemIdler.Contains(k.Id) && k.KutuAyrildi).ToList())
        {
            await _kutular.AyirmayiBirakAsync(kalem.KarekodKutuId!.Value, simdi, iptal);
            satis.KutuAyriminiIsaretle(kalem.Id, false);
        }
    }

    private async Task AyrilanlariBirakipKaydetAsync(Satis satis, IReadOnlyCollection<Guid> ayrilanlar)
    {
        await KutulariBirakAsync(satis, ayrilanlar, CancellationToken.None);
        if (ayrilanlar.Count > 0)
        {
            await _satislar.GuncelleAsync(satis, CancellationToken.None);
            await _satislar.KaydetAsync(CancellationToken.None);
        }
    }

    private async Task<int> KullanilabilirStokAsync(Guid urunId, CancellationToken iptal)
    {
        var bugun = TurkiyeSaati.Bugun(_saat);
        var partiler = await _stok.UrununPartileriniGetirAsync(urunId, true, iptal);
        return partiler.Where(p => !p.MiadiDolmusMu(bugun)).Sum(p => p.Miktar);
    }

    private async Task<Satis> SatisBul(Guid satisId, CancellationToken iptal) =>
        await _satislar.GetirAsync(satisId, iptal)
        ?? throw new SatisHatasi("Satış bulunamadı. Ekran yenilenmiş olabilir; yeni satış başlatın.");

    private static void UrunSatilabilirMi(Urun urun, Satis satis)
    {
        if (!urun.Aktif)
        {
            throw new SatisHatasi($"{urun.Ad} satışa kapalı (pasif ürün). Ürün kartından aktifleştirilmeden satılamaz.");
        }
        if (urun.ReceteGerekir && satis.ReceteId is null)
        {
            throw new SatisHatasi($"{urun.Ad} reçeteyle verilir. Reçete karşıla (F4) ekranından satın.");
        }
    }
}
