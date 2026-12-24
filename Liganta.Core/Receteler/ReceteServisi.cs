using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Hastalar;
using Liganta.Core.Kalicilik;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Metin;
using Liganta.Core.Satislar;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Receteler;

public sealed class ReceteServisi : IReceteServisi
{
    private readonly IReceteRepository _receteler;
    private readonly IGidenKutusuRepository _giden;
    private readonly IGidenKutusuServisi _gidenKutusu;
    private readonly IHastaRepository _hastalar;
    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly IKarekodCozucu _cozucu;
    private readonly IMedulaServisi _medula;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly ISatisServisi? _satislar;

    public ReceteServisi(
        IReceteRepository receteler,
        IGidenKutusuRepository giden,
        IGidenKutusuServisi gidenKutusu,
        IHastaRepository hastalar,
        IUrunRepository urunler,
        IStokRepository stok,
        IKarekodCozucu cozucu,
        IMedulaServisi medula,
        IYetkiDenetleyici yetki,
        IOturum oturum,
        TimeProvider saat,
        ISatisServisi? satisServisi = null)
    {
        ArgumentNullException.ThrowIfNull(receteler);
        ArgumentNullException.ThrowIfNull(giden);
        ArgumentNullException.ThrowIfNull(gidenKutusu);
        ArgumentNullException.ThrowIfNull(hastalar);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(cozucu);
        ArgumentNullException.ThrowIfNull(medula);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        _receteler = receteler;
        _giden = giden;
        _gidenKutusu = gidenKutusu;
        _hastalar = hastalar;
        _urunler = urunler;
        _stok = stok;
        _cozucu = cozucu;
        _medula = medula;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _satislar = satisServisi;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    private Guid KullaniciId => _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(Yetki.ReceteKarsilama, false);

    public async Task<ReceteSorguSonucu> EReceteSorgulaAsync(string eReceteNo, Guid? hastaId = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        var no = Recete.EReceteNoDogrula(eReceteNo);
        if (await _receteler.EReceteNoIleBulAsync(no, iptal) is { } kayitli)
        {
            return new ReceteSorguSonucu(kayitli, MedulaSonucTuru.Onaylandi, $"{no} numaralı reçete daha önce girilmiş; kaldığınız yerden devam edebilirsiniz.", true);
        }

        var sonuc = await _medula.EReceteSorgulaAsync(no, iptal);
        if (sonuc.BaglantiSorunuMu)
        {
            return new ReceteSorguSonucu(null, sonuc.Tur, $"{sonuc.Mesaj} Reçeteyi elle girebilirsiniz; bilgiler kaybolmaz, bağlantı dönünce sırayla MEDULA'ya gönderilir.");
        }
        if (!sonuc.OnaylandiMi || sonuc.EReceteBilgisi is not { } bilgi)
        {
            return new ReceteSorguSonucu(null, sonuc.Tur, sonuc.Mesaj);
        }

        var simdi = Simdi;
        var (hasta, adaylar) = await HastaBelirleAsync(bilgi, hastaId, simdi, iptal);
        if (hasta is null)
        {
            return new ReceteSorguSonucu(null, sonuc.Tur, $"\"{bilgi.HastaAdSoyad}\" adıyla {adaylar.Count} hasta var. Yanlış hastaya bağlanmasın diye otomatik seçilmedi; doğru hastayı seçip tekrar sorgulayın.", false, adaylar);
        }
        var recete = new Recete(bilgi.EReceteNo, hasta.Id, bilgi.DoktorAdi, bilgi.DoktorBransi, bilgi.Tarih, bilgi.ReceteTuru, bilgi.KatilimStatusu, simdi, KullaniciId);
        var eklenenRaporlar = new Dictionary<string, Rapor>(StringComparer.OrdinalIgnoreCase);
        foreach (var ilac in bilgi.Ilaclar)
        {
            Guid? raporId = null;
            if (ilac.Rapor is { } r)
            {
                if (!eklenenRaporlar.TryGetValue(r.RaporNo, out var rapor))
                {
                    rapor = await _receteler.RaporBulAsync(hasta.Id, r.RaporNo, iptal);
                    if (rapor is null)
                    {
                        rapor = new Rapor(hasta.Id, r.RaporNo, r.TaniKodu, r.TaniAdi, r.Baslangic, r.Bitis);
                        await _receteler.RaporEkleAsync(rapor, iptal);
                    }
                    eklenenRaporlar[r.RaporNo] = rapor;
                }
                raporId = rapor.Id;
            }
            recete.KalemEkle(ilac.IlacAdi, ilac.EtkenMadde, ilac.AtcKodu, ilac.Doz, ilac.KutuAdedi, ilac.KullanimSuresiGun, raporId);
        }
        await _receteler.EkleAsync(recete, iptal);
        try
        {
            await _receteler.KaydetAsync(iptal);
        }
        catch (BenzersizlikHatasi hata)
        {
            var acilan = await _receteler.EReceteNoIleBulAsync(no, iptal)
                ?? throw new ReceteHatasi($"{hasta.AdSoyad} için aynı anda başka bir bilgisayarda kayıt açıldı. {no} numaralı reçeteyi yeniden sorgulayın.", hata);
            return new ReceteSorguSonucu(acilan, MedulaSonucTuru.Onaylandi, $"{no} numaralı reçete az önce başka bir bilgisayarda da açıldı. Aynı reçeteyi iki kişi karşılamasın; kimin devam edeceğine karar verin.");
        }
        return new ReceteSorguSonucu(recete, sonuc.Tur, $"{recete.EReceteNo} numaralı reçete geldi: {hasta.AdSoyad}, {recete.Kalemler.Count} ilaç. Kutuların karekodunu okutun.");
    }

    public async Task<Recete> GetirAsync(Guid receteId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        return await ReceteBulAsync(receteId, iptal);
    }

    public async Task<EslenenKutu> KarekodEsleAsync(Guid receteId, string hamKarekod, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        var recete = await ReceteBulAsync(receteId, iptal);
        if (!recete.DegistirilebilirMi)
        {
            throw new ReceteHatasi("Bu reçete MEDULA'ya gönderildi; yeni kutu okutulamaz.");
        }
        var bilgi = _cozucu.Coz(hamKarekod);
        var urun = await _urunler.GtinIleBulAsync(bilgi.Gtin, iptal) ?? throw new UrunBulunamadiHatasi(bilgi.Gtin.Deger);
        if (urun is not Ilac ilac)
        {
            throw new ReceteHatasi($"{urun.Ad} ilaç değil; reçeteye eklenmez. Perakende satıştan satın.");
        }
        if (bilgi.MiadiDolmusMu(TurkiyeSaati.Bugun(_saat)))
        {
            throw new MiadiGecmisUrunHatasi(bilgi.SonKullanmaTarihi, ilac.Ad);
        }
        if (ilac.ReceteTuru != ReceteTuru.Normal && ilac.ReceteTuru != recete.ReceteTuru)
        {
            throw new ReceteHatasi($"{ilac.Ad} {ReceteTuruAdi(ilac.ReceteTuru)} reçeteyle verilir; bu reçete {ReceteTuruAdi(recete.ReceteTuru)}.");
        }
        var kutu = await _stok.KutuBulAsync(bilgi.Gtin, bilgi.SeriNo, iptal)
            ?? throw new ReceteHatasi($"{ilac.Ad} kutusu stokta kayıtlı değil. Önce Mal kabul (F7) ile stoğa alın.");
        if (!kutu.StoktaMi)
        {
            throw new ReceteHatasi($"{ilac.Ad} kutusu stokta görünmüyor (durumu: {kutu.Durum}); başka bir kutu okutun.");
        }

        var uyanlar = recete.Kalemler.Where(k => k.IlacUyarMi(ilac.EtkenMadde, ilac.AtcKodu)).ToList();
        if (uyanlar.Count == 0)
        {
            throw new ReceteHatasi($"{ilac.Ad} bu reçetede yok. Reçetedeki ilaçlar: {string.Join(", ", recete.Kalemler.Select(k => k.IlacAdi))}.");
        }
        var kalem = uyanlar.FirstOrDefault(k => !k.TamamlandiMi)
            ?? throw new ReceteHatasi($"{uyanlar[0].IlacAdi} için reçetedeki kutular zaten okutuldu. Fazla kutu verilemez.");

        var eslenen = recete.KutuEsle(kalem.Id, ilac.Id, kutu.Id, ilac.Ad, hamKarekod.Trim(), ilac.SatisFiyati, Simdi);
        await _receteler.GuncelleAsync(recete, iptal);
        await _receteler.KaydetAsync(iptal);
        return eslenen;
    }

    public async Task KutuEslemesiniKaldirAsync(Guid receteId, Guid eslenenKutuId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        var recete = await ReceteBulAsync(receteId, iptal);
        recete.KutuEslemesiniKaldir(eslenenKutuId, Simdi);
        await _receteler.GuncelleAsync(recete, iptal);
        await _receteler.KaydetAsync(iptal);
    }

    public async Task<KatilimPayiHesabi> KatilimPayiHesaplaAsync(Guid receteId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        var recete = await ReceteBulAsync(receteId, iptal);
        var hesap = await HesaplaAsync(recete, iptal);
        if (recete.DegistirilebilirMi)
        {
            recete.KatilimPayiAta(hesap);
            await _receteler.GuncelleAsync(recete, iptal);
            await _receteler.KaydetAsync(iptal);
        }
        return hesap;
    }

    public async Task<Recete> ElleReceteOlusturAsync(ElleReceteGirdisi girdi, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        ArgumentNullException.ThrowIfNull(girdi);
        if (girdi.Kalemler is not { Count: > 0 })
        {
            throw new ReceteHatasi("Reçetede en az bir ilaç olmalı.");
        }
        var no = Recete.EReceteNoDogrula(girdi.EReceteNo);
        if (await _receteler.EReceteNoIleBulAsync(no, iptal) is not null)
        {
            throw new ReceteHatasi($"{no} numaralı reçete zaten girilmiş; listeden açın.");
        }
        var hasta = await _hastalar.GetirAsync(girdi.HastaId, iptal)
            ?? throw new ReceteHatasi("Hasta bulunamadı. Önce Hastalar ekranından hastayı ekleyin.");
        var recete = new Recete(no, hasta.Id, girdi.DoktorAdi, girdi.DoktorBransi, girdi.Tarih, girdi.ReceteTuru, girdi.KatilimStatusu, Simdi, KullaniciId, elleGirildi: true);
        foreach (var kalem in girdi.Kalemler)
        {
            recete.KalemEkle(kalem.IlacAdi, kalem.EtkenMadde, kalem.AtcKodu, kalem.Doz, kalem.KutuAdedi, kalem.KullanimSuresiGun);
        }
        await _receteler.EkleAsync(recete, iptal);
        try
        {
            await _receteler.KaydetAsync(iptal);
        }
        catch (BenzersizlikHatasi hata)
        {
            throw new ReceteHatasi($"{no} numaralı reçete az önce başka bir bilgisayarda girildi; numarayı sorgulayıp oradan devam edin.", hata);
        }
        return recete;
    }

    public async Task<ReceteKarsilamaSonucu> KarsilaAsync(Guid receteId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        var recete = await ReceteBulAsync(receteId, iptal);
        if (!recete.DegistirilebilirMi)
        {
            throw new ReceteHatasi(recete.Durum == ReceteDurumu.GidenKutusunda
                ? "Bu reçete zaten giden kutusunda; bağlantı dönünce gönderilecek."
                : "Bu reçete daha önce MEDULA'ya gönderildi.");
        }
        var hesap = await HesaplaAsync(recete, iptal);
        recete.KatilimPayiAta(hesap);
        recete.GidenKutusunaAl(Simdi);
        var istek = new MedulaReceteIstegi(
            Guid.NewGuid(),
            recete.EReceteNo,
            recete.Kalemler.SelectMany(k => k.Kutular.Select(kutu => new MedulaKutuBilgisi(k.Id, kutu.KarekodKutuId, kutu.HamKarekod, kutu.BirimFiyat))).ToList(),
            recete.IlacToplami,
            recete.ToplamKatilimPayi);
        await _receteler.GuncelleAsync(recete, iptal);
        await _giden.EkleAsync(new GidenMesaj(GidenMesajTuru.MedulaReceteKaydi, recete.Id, GidenKutusuServisi.IcerikYaz(istek), Simdi), iptal);
        await _receteler.KaydetAsync(iptal);

        var gonderim = await _gidenKutusu.BekleyenleriGonderAsync(zamaniBeklemeden: true, iptal);
        var guncel = await _receteler.GetirAsync(recete.Id, iptal) ?? recete;
        var mesaj = guncel.Durum switch
        {
            ReceteDurumu.Karsilandi => $"Reçete MEDULA'ya kaydedildi. Provizyon no: {guncel.ProvizyonNo}. Hastadan {Para.Metin(guncel.ToplamKatilimPayi)} katılım payı alın.",
            ReceteDurumu.Reddedildi => $"{guncel.RetNedeni} Kutuları hastaya vermeyin; reçeteyi doktora düzelttirin.",
            _ => $"{gonderim.BaglantiHatasi ?? "MEDULA'ya henüz gönderilemedi."} Reçete giden kutusuna alındı; girdiğiniz bilgiler kaybolmaz, bağlantı dönünce sırayla gönderilir. Hastadan {Para.Metin(guncel.ToplamKatilimPayi)} katılım payını alıp ilaçlarını verebilirsiniz."
        };
        return new ReceteKarsilamaSonucu(guncel, hesap, mesaj);
    }

    public async Task<IReadOnlyList<Recete>> DurumaGoreGetirAsync(ReceteDurumu durum, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        return await _receteler.DurumaGoreGetirAsync(durum, 200, iptal);
    }

    public async Task<IReadOnlyList<string>> HastaninDigerEReceteleriAsync(Guid receteId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        var recete = await ReceteBulAsync(receteId, iptal);
        var hasta = await _hastalar.GetirAsync(recete.HastaId, iptal);
        if (hasta is null)
        {
            return [];
        }
        var sonuc = await _medula.HastaninEReceteleriniSorgulaAsync(hasta.AdSoyad, hasta.TcKimlikNo?.Deger, recete.EReceteNo, iptal);
        if (!sonuc.OnaylandiMi || sonuc.EReceteNolari is not { } numaralar)
        {
            return [];
        }
        var bugun = TurkiyeSaati.Bugun(_saat);
        var yereldekiler = (await _receteler.HastaninReceteleriAsync(hasta.Id, TurkiyeSaati.GunBaslangiciUtc(bugun), iptal))
            .Where(r => r.SatisId is not null || r.Durum is ReceteDurumu.Reddedildi or ReceteDurumu.IptalEdildi)
            .Select(r => r.EReceteNo)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return numaralar.Where(n => !string.Equals(n, recete.EReceteNo, StringComparison.OrdinalIgnoreCase) && !yereldekiler.Contains(n)).ToList();
    }

    public async Task<IReadOnlyList<Recete>> HastaninOdenecekReceteleriAsync(Guid hastaId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        var bugun = TurkiyeSaati.Bugun(_saat);
        var receteler = await _receteler.HastaninReceteleriAsync(hastaId, TurkiyeSaati.GunBaslangiciUtc(bugun), iptal);
        return receteler.Where(r => r.OdenebilirMi).OrderBy(r => r.KayitZamani).ToList();
    }

    public async Task<TopluReceteOdemesi> TekOdemedeToplaAsync(Guid hastaId, IReadOnlyCollection<Guid> receteIdleri, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        ArgumentNullException.ThrowIfNull(receteIdleri);
        var satislar = _satislar ?? throw new InvalidOperationException("Reçete ödemesi için satış servisi bağlanmadı.");
        var idler = receteIdleri.Distinct().ToList();
        if (idler.Count == 0)
        {
            throw new ReceteHatasi("Ödemesi alınacak en az bir reçete seçin.");
        }
        var receteler = new List<Recete>();
        foreach (var id in idler)
        {
            var recete = await ReceteBulAsync(id, iptal);
            if (recete.HastaId != hastaId)
            {
                throw new ReceteHatasi($"{recete.EReceteNo} numaralı reçete başka bir hastanın; tek ödemede yalnızca aynı hastanın reçeteleri toplanır.");
            }
            if (!recete.OdenebilirMi)
            {
                throw new ReceteHatasi(recete.SatisId is not null
                    ? $"{recete.EReceteNo} numaralı reçetenin ödemesi zaten alındı."
                    : $"{recete.EReceteNo} numaralı reçete henüz karşılanmadı ya da reddedildi.");
            }
            receteler.Add(recete);
        }
        receteler = receteler.OrderBy(r => r.KayitZamani).ToList();

        var satis = await satislar.ReceteliSatisBaslatAsync(hastaId, receteler[0].Id, iptal);
        try
        {
            foreach (var kutu in receteler.SelectMany(r => r.Kalemler).SelectMany(k => k.Kutular))
            {
                await satislar.KarekodlaEkleAsync(satis.Id, kutu.HamKarekod, iptal);
            }
            satis = await satislar.GetirAsync(satis.Id, iptal);
            var kurum = Math.Min(receteler.Sum(r => r.KurumPayi), satis.Toplam);
            if (kurum > 0)
            {
                await satislar.OdemeAlAsync(satis.Id, OdemeTipi.Kurum, kurum, iptal);
            }
        }
        catch
        {
            await SatisiGeriAlAsync(satislar, satis.Id);
            throw;
        }

        var guncelReceteler = new List<Recete>();
        foreach (var recete in receteler)
        {
            guncelReceteler.Add(await ReceteBulAsync(recete.Id, iptal));
        }
        receteler = guncelReceteler;

        var simdi = Simdi;
        foreach (var recete in receteler)
        {
            recete.SatisaBagla(satis.Id, simdi);
            await _receteler.GuncelleAsync(recete, iptal);
        }
        await _receteler.KaydetAsync(iptal);
        satis = await satislar.GetirAsync(satis.Id, iptal);
        var fis = receteler.SelectMany(r => r.Kalemler.SelectMany(k => k.Kutular.Select(kutu => new FisSatiri(r.EReceteNo, kutu.UrunAdi, kutu.BirimFiyat, 0m)))
                .Concat([new FisSatiri(r.EReceteNo, "Reçete katılım payı", 0m, r.ToplamKatilimPayi)]))
            .ToList();
        return new TopluReceteOdemesi(satis, receteler, fis);
    }

    private static async Task SatisiGeriAlAsync(ISatisServisi satislar, Guid satisId)
    {
        try
        {
            var satis = await satislar.GetirAsync(satisId);
            if (satis.AcikMi)
            {
                await satislar.IptalEtAsync(satisId);
            }
        }
        catch (Exception)
        {
        }
    }

    public async Task<string?> DemoKarekodOnerAsync(Guid receteId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.ReceteKarsilama);
        var recete = await ReceteBulAsync(receteId, iptal);
        if (!recete.DegistirilebilirMi)
        {
            return null;
        }
        var bugun = TurkiyeSaati.Bugun(_saat);
        var eslenenler = recete.Kalemler.SelectMany(k => k.Kutular).Select(k => k.KarekodKutuId).ToHashSet();
        var ilaclar = (await _urunler.ListeleAsync(true, iptal)).OfType<Ilac>().ToList();
        foreach (var kalem in recete.Kalemler.Where(k => !k.TamamlandiMi))
        {
            foreach (var ilac in ilaclar.Where(i => kalem.IlacUyarMi(i.EtkenMadde, i.AtcKodu) && (i.ReceteTuru == ReceteTuru.Normal || i.ReceteTuru == recete.ReceteTuru)))
            {
                foreach (var parti in await _stok.UrununPartileriniGetirAsync(ilac.Id, true, iptal))
                {
                    var kutu = (await _stok.PartininKutulariniGetirAsync(parti.Id, iptal))
                        .FirstOrDefault(k => k.StoktaMi && !eslenenler.Contains(k.Id) && k.SonKullanmaTarihi >= bugun);
                    if (kutu is not null)
                    {
                        return $"01{ilac.Barkod.Gtin14}17{kutu.SonKullanmaTarihi:yyMMdd}10{kutu.PartiNo}<GS>21{kutu.SeriNo}";
                    }
                }
            }
        }
        return null;
    }

    public static string ReceteTuruAdi(ReceteTuru tur) => tur switch
    {
        ReceteTuru.Normal => "normal",
        ReceteTuru.Kirmizi => "kırmızı",
        ReceteTuru.Yesil => "yeşil",
        ReceteTuru.Mor => "mor",
        ReceteTuru.Turuncu => "turuncu",
        _ => tur.ToString()
    };

    private async Task<KatilimPayiHesabi> HesaplaAsync(Recete recete, CancellationToken iptal)
    {
        var raporIdleri = recete.Kalemler.Where(k => k.RaporId is not null).Select(k => k.RaporId!.Value).ToList();
        var raporlar = await _receteler.RaporlariGetirAsync(raporIdleri, iptal);
        return KatilimPayiHesaplayici.Hesapla(recete, raporlar);
    }

    private async Task<Recete> ReceteBulAsync(Guid receteId, CancellationToken iptal) =>
        await _receteler.GetirAsync(receteId, iptal)
        ?? throw new ReceteHatasi("Reçete bulunamadı. Liste yenilenmiş olabilir; e-reçete numarasıyla tekrar sorgulayın.");

    private async Task<(Hasta? Hasta, IReadOnlyList<Hasta> Adaylar)> HastaBelirleAsync(EReceteBilgisi bilgi, Guid? hastaId, DateTime simdi, CancellationToken iptal)
    {
        if (hastaId is { } secilen)
        {
            var hasta = await _hastalar.GetirAsync(secilen, iptal)
                ?? throw new ReceteHatasi("Seçilen hasta bulunamadı. Hasta listesini yenileyip tekrar seçin.");
            return (hasta, [hasta]);
        }

        TcKimlikNo? tc = null;
        var tcAnahtariVar = false;
        if (TcKimlikNo.TryOlustur(bilgi.HastaTcKimlikNo, out var okunan, out _))
        {
            tc = okunan;
            try
            {
                if (await _hastalar.TcIleBulAsync(okunan!, iptal) is { } tcIleBulunan)
                {
                    return (tcIleBulunan, [tcIleBulunan]);
                }
                tcAnahtariVar = true;
            }
            catch (HastaHatasi)
            {
            }
        }

        var aranan = TurkceArama.Katla(bilgi.HastaAdSoyad.Trim());
        var adaylar = (await _hastalar.AraAsync(bilgi.HastaAdSoyad.Trim(), 20, iptal))
            .Where(h => h.Aktif && TurkceArama.Katla(h.AdSoyad) == aranan && (tc is null || h.TcKimlikNo is null || h.TcKimlikNo.Deger == tc.Deger))
            .ToList();
        if (adaylar.Count == 1)
        {
            return (adaylar[0], adaylar);
        }
        if (adaylar.Count > 1)
        {
            return (null, adaylar);
        }
        var yeni = new Hasta(bilgi.HastaAdSoyad, tcAnahtariVar ? tc : null, null, bilgi.HastaDogumTarihi, simdi);
        await _hastalar.EkleAsync(yeni, iptal);
        return (yeni, [yeni]);
    }
}
