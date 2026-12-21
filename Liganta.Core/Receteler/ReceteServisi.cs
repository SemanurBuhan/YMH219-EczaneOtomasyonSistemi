using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Hastalar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Metin;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Receteler;

public sealed class ReceteServisi : IReceteServisi
{
    private readonly IReceteRepository _receteler;
    private readonly IHastaRepository _hastalar;
    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly IKarekodCozucu _cozucu;
    private readonly IMedulaServisi _medula;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;

    public ReceteServisi(
        IReceteRepository receteler,
        IHastaRepository hastalar,
        IUrunRepository urunler,
        IStokRepository stok,
        IKarekodCozucu cozucu,
        IMedulaServisi medula,
        IYetkiDenetleyici yetki,
        IOturum oturum,
        TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(receteler);
        ArgumentNullException.ThrowIfNull(hastalar);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(cozucu);
        ArgumentNullException.ThrowIfNull(medula);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        _receteler = receteler;
        _hastalar = hastalar;
        _urunler = urunler;
        _stok = stok;
        _cozucu = cozucu;
        _medula = medula;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    private Guid KullaniciId => _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(Yetki.ReceteKarsilama, false);

    public async Task<ReceteSorguSonucu> EReceteSorgulaAsync(string eReceteNo, CancellationToken iptal = default)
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
        var hasta = await HastaBulYaDaEkleAsync(bilgi.HastaAdSoyad, simdi, iptal);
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
        await _receteler.KaydetAsync(iptal);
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

    private async Task<Hasta> HastaBulYaDaEkleAsync(string adSoyad, DateTime simdi, CancellationToken iptal)
    {
        var aranan = TurkceArama.Katla(adSoyad.Trim());
        var adaylar = await _hastalar.AraAsync(adSoyad.Trim(), 20, iptal);
        var hasta = adaylar.FirstOrDefault(h => h.Aktif && TurkceArama.Katla(h.AdSoyad) == aranan);
        if (hasta is not null)
        {
            return hasta;
        }
        hasta = new Hasta(adSoyad, null, null, null, simdi);
        await _hastalar.EkleAsync(hasta, iptal);
        return hasta;
    }
}
