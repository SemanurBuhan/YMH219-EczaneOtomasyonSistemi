using System.Globalization;
using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Etkilesimler;

public sealed class EtkilesimDenetleyici : IEtkilesimDenetleyici
{
    private readonly IReadOnlyList<EtkilesimKurali> _ilacIlac;
    private readonly IReadOnlyList<BesinEtkilesimi> _ilacBesin;
    private readonly string _kaynak;

    public EtkilesimDenetleyici()
        : this(OrnekEtkilesimler.IlacIlac, OrnekEtkilesimler.IlacBesin, OrnekEtkilesimler.Kaynak)
    {
    }

    public EtkilesimDenetleyici(IReadOnlyList<EtkilesimKurali> ilacIlac, IReadOnlyList<BesinEtkilesimi> ilacBesin, string kaynak)
    {
        ArgumentNullException.ThrowIfNull(ilacIlac);
        ArgumentNullException.ThrowIfNull(ilacBesin);
        if (string.IsNullOrWhiteSpace(kaynak))
        {
            throw new SutHatasi("Etkileşim listesinin kaynağı boş olamaz.");
        }
        _ilacIlac = ilacIlac;
        _ilacBesin = ilacBesin;
        _kaynak = kaynak;
    }

    public IReadOnlyList<EtkilesimBulgusu> Denetle(SutKontrolBaglami baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        var bulgular = new List<EtkilesimBulgusu>();
        var kalemler = baglam.Recete.Kalemler;
        foreach (var kalem in kalemler)
        {
            foreach (var diger in kalemler.Where(k => k.Id != kalem.Id))
            {
                foreach (var kural in _ilacIlac.Where(k => k.Eslesir(kalem.AtcKodu, diger.AtcKodu)))
                {
                    bulgular.Add(IlacIlac(kalem, kural, diger.IlacAdi, $"Bu reçetedeki {diger.IlacAdi} ile: {kural.Aciklama}"));
                }
            }
            foreach (var gecmis in baglam.Gecmis.Where(g => !kalem.IlacUyarMi(g.EtkenMadde, g.AtcKodu)))
            {
                foreach (var kural in _ilacIlac.Where(k => k.Eslesir(kalem.AtcKodu, gecmis.AtcKodu)))
                {
                    var tarih = gecmis.Tarih.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                    bulgular.Add(IlacIlac(kalem, kural, gecmis.IlacAdi, $"{tarih} tarihinde verilen {gecmis.IlacAdi} ile: {kural.Aciklama}"));
                }
            }
            foreach (var besin in _ilacBesin.Where(b => b.Eslesir(kalem.AtcKodu)))
            {
                bulgular.Add(new EtkilesimBulgusu(kalem.Id, besin.Kod, EtkilesimTuru.IlacBesin, besin.Siddet, besin.Besin, $"{besin.Besin}: {besin.Aciklama}", _kaynak));
            }
        }
        return bulgular
            .DistinctBy(b => (b.KalemId, b.Kod, b.KarsiTaraf))
            .ToList()
            .AsReadOnly();
    }

    private EtkilesimBulgusu IlacIlac(ReceteKalemi kalem, EtkilesimKurali kural, string karsi, string gerekce) =>
        new(kalem.Id, kural.Kod, EtkilesimTuru.IlacIlac, kural.Siddet, karsi, gerekce, _kaynak);
}
