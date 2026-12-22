using System.Globalization;
using System.Text;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Core.Metin;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Sut.Takip;

public sealed class KesintiServisi : IKesintiServisi
{
    public const int OneriEsigi = 2;
    public const int OneriGunSayisi = 180;
    public const int ListeGunSayisi = 365;
    public const double BenzerlikEsigi = 0.75;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly (string[] Kokler, string Tip)[] TipIpuclari =
    [
        (["miktar", "adet", "kutu", "fazla verilmis"], "miktar sınırı"),
        (["rapor suresi", "raporun suresi", "suresi dolmus", "gecerlilik"], "rapor geçerlilik süresi"),
        (["doz"], "doz"),
        (["uzman", "brans"], "uzman hekim branşı"),
        (["tani", "endikasyon", "icd"], "tanı ve endikasyon"),
        (["rapor"], "belge şartı"),
        (["tetkik", "ldl", "hba1c", "laboratuvar", "deger"], "laboratuvar eşiği"),
        (["aralik", "erken"], "süre ve ara")
    ];

    private readonly IKesintiRepository _depo;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public KesintiServisi(IKesintiRepository depo, IYetkiDenetleyici yetki, IOturum oturum, TimeProvider saat, IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _depo = depo;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
    }

    public async Task<KesintiKaydi> KaydetAsync(KesintiGirdisi girdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(girdi);
        HerhangiGerektir();
        var kullaniciId = _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(Yetki.FaturaVeKurumlar, false);
        var bugun = TurkiyeSaati.Bugun(_saat);
        if (girdi.Tarih > bugun)
        {
            throw new SutHatasi("Kesinti tarihi bugünden sonra olamaz.");
        }
        Guid? receteId = null;
        if (!string.IsNullOrWhiteSpace(girdi.EReceteNo))
        {
            var no = girdi.EReceteNo.Trim().ToUpperInvariant();
            receteId = await _depo.ReceteIdBulAsync(no, iptal)
                ?? throw new SutHatasi($"{no} numaralı reçete programda bulunamadı. Numarayı kontrol edin ya da boş bırakın.");
        }
        if (girdi.IlgiliKuralId is { } kuralId && !await _depo.KuralVarMiAsync(kuralId, iptal))
        {
            throw new SutHatasi("Seçilen kural bulunamadı. Listeyi yenileyip yeniden seçin.");
        }
        var kayit = new KesintiKaydi(receteId, girdi.Tarih, girdi.Tutar, girdi.SgkGerekcesi, girdi.IlgiliKuralId, TurkiyeSaati.SimdiUtc(_saat), kullaniciId);
        await _depo.EkleAsync(kayit, iptal);
        await _depo.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KesintiKaydedildi, $"Kesinti kaydedildi: {Para.Metin(kayit.Tutar)}, {kayit.Tarih:dd.MM.yyyy}. Gerekçe: {kayit.SgkGerekcesi}", iptal);
        return kayit;
    }

    public async Task<IReadOnlyList<KesintiSatiri>> SonKesintileriGetirAsync(CancellationToken iptal = default)
    {
        HerhangiGerektir();
        var baslangic = TurkiyeSaati.Bugun(_saat).AddDays(-ListeGunSayisi);
        return (await _depo.TarihtenSonrakileriGetirAsync(baslangic, iptal)).OrderByDescending(k => k.Tarih).ToList();
    }

    public async Task<IReadOnlyList<KuralOnerisi>> OnerileriGetirAsync(CancellationToken iptal = default)
    {
        HerhangiGerektir();
        var baslangic = TurkiyeSaati.Bugun(_saat).AddDays(-OneriGunSayisi);
        var kesintiler = await _depo.TarihtenSonrakileriGetirAsync(baslangic, iptal);
        return OnerileriCikar(kesintiler);
    }

    public static IReadOnlyList<KuralOnerisi> OnerileriCikar(IEnumerable<KesintiSatiri> kesintiler)
    {
        ArgumentNullException.ThrowIfNull(kesintiler);
        var gruplar = new List<(HashSet<string> Kelimeler, List<KesintiSatiri> Kesintiler)>();
        foreach (var kesinti in kesintiler.OrderBy(k => k.Tarih))
        {
            var kelimeler = GerekceAnahtari(kesinti.SgkGerekcesi).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
            if (kelimeler.Count == 0)
            {
                continue;
            }
            var grup = gruplar.FirstOrDefault(g => Benzerlik(g.Kelimeler, kelimeler) >= BenzerlikEsigi);
            if (grup.Kesintiler is null)
            {
                gruplar.Add((kelimeler, [kesinti]));
            }
            else
            {
                grup.Kesintiler.Add(kesinti);
            }
        }
        return gruplar
            .Where(g => g.Kesintiler.Count >= OneriEsigi)
            .Select(g => OneriOlustur(g.Kesintiler))
            .OrderByDescending(o => o.Sayi)
            .ThenByDescending(o => o.SonTarih)
            .ToList();
    }

    public static bool AyniGerekceMi(string? birinci, string? ikinci)
    {
        var a = GerekceAnahtari(birinci).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var b = GerekceAnahtari(ikinci).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        return a.Count > 0 && Benzerlik(a, b) >= BenzerlikEsigi;
    }

    private static double Benzerlik(HashSet<string> a, HashSet<string> b)
    {
        var ortak = a.Count(b.Contains);
        var birlesim = a.Count + b.Count - ortak;
        return birlesim == 0 ? 0 : (double)ortak / birlesim;
    }

    public static string GerekceAnahtari(string? gerekce)
    {
        var katli = TurkceArama.Katla(gerekce ?? string.Empty);
        var sonuc = new StringBuilder(katli.Length);
        var bosluk = true;
        foreach (var harf in katli)
        {
            if (char.IsLetter(harf))
            {
                sonuc.Append(harf);
                bosluk = false;
            }
            else if (!bosluk)
            {
                sonuc.Append(' ');
                bosluk = true;
            }
        }
        return sonuc.ToString().Trim();
    }

    public static string? TahminiKuralTipi(string gerekce)
    {
        var anahtar = GerekceAnahtari(gerekce);
        return TipIpuclari.FirstOrDefault(i => i.Kokler.Any(anahtar.Contains)).Tip;
    }

    private static KuralOnerisi OneriOlustur(IReadOnlyList<KesintiSatiri> grup)
    {
        var ilk = grup[0];
        var son = grup[^1];
        var toplam = grup.Sum(k => k.Tutar);
        var kural = grup.Where(k => k.IlgiliKuralKodu is not null).GroupBy(k => k.IlgiliKuralKodu).MaxBy(g => g.Count())?.Key;
        var donem = ilk.Tarih.Month == son.Tarih.Month && ilk.Tarih.Year == son.Tarih.Year
            ? ilk.Tarih.ToString("MMMM yyyy", Turkce)
            : $"{ilk.Tarih.ToString("MMMM", Turkce)} - {son.Tarih.ToString("MMMM yyyy", Turkce)}";
        var ozet = $"{BuyukBasla(donem)} döneminde {grup.Count} reçete aynı gerekçeyle kesildi, toplam {Para.Metin(toplam)}.";
        string oneri;
        if (kural is not null)
        {
            oneri = $"{kural} kuralı bu kesintileri önleyemedi. Kuralı sıkılaştırmayı ya da uyarıyı risk düzeyine çıkarmayı öneriyoruz.";
        }
        else if (TahminiKuralTipi(ilk.SgkGerekcesi) is { } tip)
        {
            oneri = $"Bu gerekçeyi yakalayan bir kural yok. Bir {tip} kuralı eklemeyi öneriyoruz.";
        }
        else
        {
            oneri = "Bu gerekçeyi yakalayan bir kural yok. Gerekçeye göre yeni bir kural eklemeyi öneriyoruz.";
        }
        return new KuralOnerisi(son.SgkGerekcesi, grup.Count, toplam, ilk.Tarih, son.Tarih, kural, ozet, oneri, grup);
    }

    private static string BuyukBasla(string metin) =>
        metin.Length == 0 ? metin : char.ToUpper(metin[0], Turkce) + metin[1..];

    private void HerhangiGerektir()
    {
        if (!_yetki.YetkisiVarMi(Yetki.FaturaVeKurumlar) && !_yetki.YetkisiVarMi(Yetki.SutTakibi))
        {
            _yetki.Gerektir(Yetki.FaturaVeKurumlar);
        }
    }
}
