using Liganta.Core.Arayuzler;
using Liganta.Core.Receteler;
using Liganta.Core.Sut.Degerlendiriciler;

namespace Liganta.Core.Sut;

public sealed class SutKuralMotoru : ISutKuralMotoru
{
    private readonly IReadOnlyDictionary<SutKuralTipi, ISutKuralDegerlendirici> _degerlendiriciler;

    public SutKuralMotoru()
        : this(VarsayilanDegerlendiriciler())
    {
    }

    public SutKuralMotoru(IEnumerable<ISutKuralDegerlendirici> degerlendiriciler)
    {
        ArgumentNullException.ThrowIfNull(degerlendiriciler);
        var sozluk = new Dictionary<SutKuralTipi, ISutKuralDegerlendirici>();
        foreach (var degerlendirici in degerlendiriciler)
        {
            if (!sozluk.TryAdd(degerlendirici.Tip, degerlendirici))
            {
                throw new SutHatasi($"{degerlendirici.Tip.Ad()} için iki değerlendirici verildi.");
            }
        }
        _degerlendiriciler = sozluk;
    }

    public static IReadOnlyList<ISutKuralDegerlendirici> VarsayilanDegerlendiriciler() =>
    [
        new DozDegerlendirici(),
        new RaporGecerlilikSuresiDegerlendirici(),
        new TaniEndikasyonDegerlendirici(),
        new IlacGecmisiDegerlendirici(),
        new LaboratuvarEsigiDegerlendirici(),
        new RaporsuzKombinasyonDegerlendirici(),
        new MiktarSiniriDegerlendirici(),
        new BelgeSartiDegerlendirici(),
        new UzmanHekimBransiDegerlendirici(),
        new SureVeAraDegerlendirici()
    ];

    public IReadOnlyList<SutKurali> GecerliKurallariSec(IEnumerable<SutKurali> kurallar, DateOnly receteTarihi)
    {
        ArgumentNullException.ThrowIfNull(kurallar);
        return kurallar
            .Where(k => k.TarihteGecerliMi(receteTarihi))
            .GroupBy(k => k.Kod)
            .Select(g => g.OrderByDescending(k => k.GecerlilikBaslangic).First())
            .OrderBy(k => k.Kod, StringComparer.Ordinal)
            .ToList()
            .AsReadOnly();
    }

    public ReceteKontrolSonucu KontrolEt(SutKontrolBaglami baglam, IEnumerable<SutKurali> kurallar)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        var gecerli = GecerliKurallariSec(kurallar, baglam.Tarih);
        var recete = baglam.Recete;
        var kalemler = recete.Kalemler
            .Select(kalem => new KalemKontrolSonucu(kalem.Id, kalem.IlacAdi, KalemiDegerlendir(kalem, baglam, gecerli)))
            .ToList()
            .AsReadOnly();
        return new ReceteKontrolSonucu(recete.Id, recete.Tarih, kalemler, gecerli.Count);
    }

    private List<KuralBulgusu> KalemiDegerlendir(ReceteKalemi kalem, SutKontrolBaglami baglam, IReadOnlyList<SutKurali> kurallar)
    {
        var bulgular = new List<KuralBulgusu>();
        foreach (var kural in kurallar.Where(k => k.KapsamaGirerMi(kalem.IlacAdi, kalem.EtkenMadde, kalem.AtcKodu, baglam.Recete.ReceteTuru)))
        {
            bulgular.Add(_degerlendiriciler.TryGetValue(kural.Tip, out var degerlendirici)
                ? degerlendirici.Degerlendir(kural, kalem, baglam)
                : KuralBulgusu.Olustur(kural, KontrolDurumu.KontrolEdilemedi, $"{kural.Tip.Ad()} tipi kurallar için değerlendirici yok; bu ilacı elle kontrol edin."));
        }
        return bulgular;
    }
}
