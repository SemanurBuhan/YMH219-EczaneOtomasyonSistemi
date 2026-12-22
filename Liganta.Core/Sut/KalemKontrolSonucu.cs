using Liganta.Core.Sut.Etkilesimler;

namespace Liganta.Core.Sut;

public sealed class KalemKontrolSonucu
{
    public KalemKontrolSonucu(Guid kalemId, string ilacAdi, IReadOnlyList<KuralBulgusu> bulgular, IReadOnlyList<EtkilesimBulgusu>? etkilesimler = null)
    {
        ArgumentNullException.ThrowIfNull(bulgular);
        KalemId = kalemId;
        IlacAdi = string.IsNullOrWhiteSpace(ilacAdi) ? throw new SutHatasi("İlaç adı boş olamaz.") : ilacAdi;
        Bulgular = bulgular.OrderByDescending(b => b.Durum).ToList().AsReadOnly();
        Etkilesimler = (etkilesimler ?? []).Where(e => e.KalemId == kalemId).OrderByDescending(e => e.Durum).ThenBy(e => e.Tur).ToList().AsReadOnly();
    }

    public Guid KalemId { get; }

    public string IlacAdi { get; }

    public IReadOnlyList<KuralBulgusu> Bulgular { get; }

    public IReadOnlyList<EtkilesimBulgusu> Etkilesimler { get; }

    public KontrolDurumu SutDurumu => Bulgular.Select(b => b.Durum).EnAgiri();

    public KontrolDurumu EtkilesimDurumu => Etkilesimler.Select(e => e.Durum).EnAgiri();

    public KontrolDurumu Durum => new[] { SutDurumu, EtkilesimDurumu }.EnAgiri();

    public IEnumerable<KuralBulgusu> Sorunlar => Bulgular.Where(b => b.Durum != KontrolDurumu.Uygun);

    public string Ozet
    {
        get
        {
            var sut = Sorunlar.FirstOrDefault();
            var etkilesim = Etkilesimler.FirstOrDefault();
            if (etkilesim is not null && (sut is null || etkilesim.Durum > sut.Durum))
            {
                return etkilesim.Gerekce;
            }
            return sut?.Gerekce ?? (Bulgular.Count == 0 ? "Bu ilaç için örnek kural yok." : "Kurallara uygun.");
        }
    }
}
