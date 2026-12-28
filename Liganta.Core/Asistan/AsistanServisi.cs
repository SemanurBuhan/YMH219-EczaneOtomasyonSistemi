using Liganta.Core.Arayuzler;
using Liganta.Core.Sut.Takip;
using Liganta.Core.Zaman;
using Microsoft.Extensions.AI;

namespace Liganta.Core.Asistan;

public sealed class AsistanServisi : IAsistanServisi
{
    public const int EnFazlaSoruUzunlugu = 500;

    public const string BosSoruMetni = "Bir soru yazın; örneğin “Veresiye nasıl kapatılır?” ya da “Kritik stokta ne var?”";

    public const string KararNotu = "Kararı kural motoru verdi; bu metin yalnızca açıklamadır. Kurallar örnek kuraldır.";

    public static readonly TimeSpan OzetZamanAsimi = TimeSpan.FromSeconds(8);

    private static readonly string[] EczaneVerisiKokleri = ["stok", "stog", "kutu", "satis", "sattik", "ciro", "hasilat", "recete", "hasta", "veresiye", "borc", "miad", "kritik"];

    private static readonly string[] SayiSorusuKokleri = ["kac", "ne kadar", "toplam", "sayisi", "miktar", "nasil git", "durum", "ne alemde", "kazandi", "yaptik", "sattik", "var mi", "kaldi"];

    private readonly IChatClient? _istemci;
    private readonly IAsistanSorgulari _sorgular;
    private readonly AsistanSorguYanitlayici _yanitlayici;
    private readonly TimeProvider _saat;

    public AsistanServisi(IChatClient? istemci, IAsistanSorgulari sorgular, TimeProvider saat, IYetkiDenetleyici? yetki = null, SutOzetDeposu? ozetler = null, IBaglantiKaynagi? baglantilar = null)
    {
        ArgumentNullException.ThrowIfNull(sorgular);
        ArgumentNullException.ThrowIfNull(saat);
        _istemci = istemci;
        _sorgular = sorgular;
        _saat = saat;
        _yanitlayici = new AsistanSorguYanitlayici(sorgular, saat, yetki, ozetler, baglantilar);
    }

    public bool YapayZekaVarMi => _istemci is not null;

    public async Task<AsistanYaniti> SorAsync(string? soru, AsistanSohbeti sohbet, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(sohbet);
        var temiz = (soru ?? string.Empty).Trim();
        if (temiz.Length == 0)
        {
            return new AsistanYaniti(BosSoruMetni, YanitKaynagi.HazirRehber);
        }
        if (temiz.Length > EnFazlaSoruUzunlugu)
        {
            temiz = temiz[..EnFazlaSoruUzunlugu];
        }

        var adlar = await _sorgular.HastaAdlariAsync(iptal);
        var maskeli = KisiselVeriMaskeleyici.Maskele(temiz, adlar);
        var yerel = YerelSorguEslestirici.Eslestir(temiz);
        if (yerel is { Kesin: true, Istek.Sorgu: HazirSorgu.SutDegisiklikleri or HazirSorgu.BaglantiDurumu })
        {
            return await KaydetAsync(sohbet, adlar, maskeli, await _yanitlayici.YanitlaAsync(yerel.Istek, iptal), iptal);
        }
        var sozluk = EczaneSozlugu.Eslestir(temiz);
        if (sozluk.Count > 0)
        {
            return await KaydetAsync(sohbet, adlar, maskeli, EczaneSozlugu.Yanit(sozluk), iptal);
        }
        var rehber = NasilYaparimRehberi.Eslestir(temiz);
        if (rehber is { Kesin: true })
        {
            return await KaydetAsync(sohbet, adlar, maskeli, RehberYaniti(rehber.Konu, YanitKaynagi.HazirRehber), iptal);
        }
        if (yerel is { Kesin: true })
        {
            return await KaydetAsync(sohbet, adlar, maskeli, await _yanitlayici.YanitlaAsync(yerel.Istek, iptal), iptal);
        }
        if (_istemci is null)
        {
            return await KaydetAsync(sohbet, adlar, maskeli, await CevrimdisiYanitAsync(rehber, yerel, "Yapay zekâ anahtarı tanımlı değil.", iptal), iptal);
        }

        ModelKarari karar;
        YanitKaynagi kaynak;
        try
        {
            var mesajlar = AsistanIstemi.SoruMesajlari(TurkiyeSaati.Bugun(_saat), sohbet, maskeli);
            var yanit = await _istemci.GetResponseAsync(mesajlar, AsistanIstemi.SoruSecenekleri(), iptal);
            karar = ModelKarari.Coz(yanit.Text);
            kaynak = (_istemci as YedekliSohbetIstemcisi)?.SonKaynak ?? YanitKaynagi.AnaModel;
        }
        catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
        {
            return await KaydetAsync(sohbet, adlar, maskeli, await CevrimdisiYanitAsync(rehber, yerel, "Yapay zekâya şu an ulaşılamıyor.", iptal), iptal);
        }

        var sonuc = await KarariUygulaAsync(karar, kaynak, temiz, rehber, yerel, iptal);
        return await KaydetAsync(sohbet, adlar, maskeli, sonuc, iptal);
    }

    public async Task<AsistanYaniti> AciklaAsync(UyariAciklamaIstegi istek, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        var maddeler = new List<string> { $"Uyarı: {istek.Baslik}" };
        if (istek.Kaynak is { } kaynakMetni)
        {
            maddeler.Add(kaynakMetni);
        }
        if (_istemci is null)
        {
            return KuralinKendiAciklamasi(istek, maddeler);
        }
        var adlar = await _sorgular.HastaAdlariAsync(iptal);
        try
        {
            var mesajlar = AsistanIstemi.AciklamaMesajlari(istek, m => KisiselVeriMaskeleyici.Maskele(m, adlar));
            var yanit = await _istemci.GetResponseAsync(mesajlar, AsistanIstemi.AciklamaSecenekleri(), iptal);
            var metin = yanit.Text?.Trim();
            if (string.IsNullOrWhiteSpace(metin))
            {
                return KuralinKendiAciklamasi(istek, maddeler);
            }
            var kaynak = (_istemci as YedekliSohbetIstemcisi)?.SonKaynak ?? YanitKaynagi.AnaModel;
            return new AsistanYaniti(metin, kaynak, maddeler, not: KararNotu, hedef: null);
        }
        catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
        {
            return KuralinKendiAciklamasi(istek, maddeler);
        }
    }

    public async Task<SutOzeti> DuyuruOzetleAsync(SutDuyurusu duyuru, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(duyuru);
        if (_istemci is not { } istemci)
        {
            return SutOzeti.Hazir(duyuru);
        }
        using var sure = new CancellationTokenSource(OzetZamanAsimi, _saat);
        using var bagli = CancellationTokenSource.CreateLinkedTokenSource(sure.Token, iptal);
        try
        {
            var yanit = await istemci.GetResponseAsync(AsistanIstemi.OzetMesajlari(duyuru), AsistanIstemi.OzetSecenekleri(), bagli.Token).WaitAsync(bagli.Token);
            return SutOzetDenetleyici.Denetle(yanit.Text, $"{duyuru.Baslik} {duyuru.AsilMetin}") is { } ozet
                ? new SutOzeti(ozet, true)
                : SutOzeti.Hazir(duyuru);
        }
        catch (Exception) when (!iptal.IsCancellationRequested)
        {
            return SutOzeti.Hazir(duyuru);
        }
    }

    private static AsistanYaniti KuralinKendiAciklamasi(UyariAciklamaIstegi istek, IReadOnlyList<string> maddeler) =>
        new(istek.Gerekce.Length > 0 ? istek.Gerekce : istek.Baslik, YanitKaynagi.Cevrimdisi, maddeler, not: KararNotu);

    private async Task<AsistanYaniti> KarariUygulaAsync(ModelKarari karar, YanitKaynagi kaynak, string soru, RehberEslesmesi? rehber, YerelSorguEslesmesi? yerel, CancellationToken iptal)
    {
        switch (karar.Tur)
        {
            case ModelKararTuru.Sorgu when karar.Sorgu is { } sorgu:
                var urun = sorgu == HazirSorgu.StokDurumu ? karar.Urun ?? yerel?.Istek.Urun : null;
                var sistem = sorgu == HazirSorgu.BaglantiDurumu ? BaglantiSorusu.SistemBul(karar.Urun) ?? BaglantiSorusu.SistemBul(soru) : null;
                return await _yanitlayici.YanitlaAsync(new SorguIstegi(sorgu, urun, karar.Gun, sistem), iptal);
            case ModelKararTuru.Sorgu:
                return new AsistanYaniti(AsistanSorguYanitlayici.BulunamadiMetni, kaynak);
            case ModelKararTuru.Rehber when NasilYaparimRehberi.Bul(karar.Rehber) is { } konu:
                return RehberYaniti(konu, YanitKaynagi.HazirRehber);
            case ModelKararTuru.Rehber when rehber is not null:
                return RehberYaniti(rehber.Konu, YanitKaynagi.HazirRehber);
        }
        var metin = karar.Yanit.Trim();
        if (metin.Length == 0)
        {
            return new AsistanYaniti("Bu soruya şu an cevap veremedim. Soruyu biraz farklı yazıp yeniden deneyin.", kaynak);
        }
        if (UydurulmusSayiOlabilirMi(soru, metin))
        {
            return new AsistanYaniti(AsistanSorguYanitlayici.BulunamadiMetni + " Sayıları yalnızca programın hazır sorgularından veririm.", YanitKaynagi.ProgramKayitlari);
        }
        return new AsistanYaniti(metin, kaynak);
    }

    public static bool UydurulmusSayiOlabilirMi(string soru, string yanit)
    {
        var duz = AsistanMetni.Duzle(soru);
        return yanit.Any(char.IsDigit)
            && AsistanMetni.HerhangiKokVarMi(duz, EczaneVerisiKokleri)
            && AsistanMetni.HerhangiKokVarMi(duz, SayiSorusuKokleri);
    }

    private async Task<AsistanYaniti> CevrimdisiYanitAsync(RehberEslesmesi? rehber, YerelSorguEslesmesi? yerel, string neden, CancellationToken iptal)
    {
        if (rehber is not null && (yerel is null || rehber.Puan >= NasilYaparimRehberi.KesinPuan))
        {
            return RehberYaniti(rehber.Konu, YanitKaynagi.Cevrimdisi);
        }
        if (yerel is not null && (yerel.Istek.Sorgu != HazirSorgu.StokDurumu || yerel.Istek.Urun is not null))
        {
            return await _yanitlayici.YanitlaAsync(yerel.Istek, iptal);
        }
        if (rehber is not null)
        {
            return RehberYaniti(rehber.Konu, YanitKaynagi.Cevrimdisi);
        }
        return new AsistanYaniti(
            $"{neden} Programın nasıl kullanılacağını ve stok, satış, reçete sayılarını yine sorabilirsiniz.",
            YanitKaynagi.Cevrimdisi,
            ["Veresiye nasıl kapatılır?", "Kritik stokta ne var?", "Bugün kaç satış yaptık?"],
            not: "Genel kültür soruları için internet bağlantısı gerekir.");
    }

    private static AsistanYaniti RehberYaniti(RehberKonusu konu, YanitKaynagi kaynak) =>
        new(konu.Ozet, kaynak, konu.Adimlar, numarali: true, hedef: konu.Hedef);

    private static Task<AsistanYaniti> KaydetAsync(AsistanSohbeti sohbet, IReadOnlyList<string> adlar, string maskeliSoru, AsistanYaniti yanit, CancellationToken iptal)
    {
        iptal.ThrowIfCancellationRequested();
        sohbet.Ekle(true, maskeliSoru);
        sohbet.Ekle(false, KisiselVeriMaskeleyici.Maskele(yanit.SohbetMetni, adlar));
        return Task.FromResult(yanit);
    }
}
