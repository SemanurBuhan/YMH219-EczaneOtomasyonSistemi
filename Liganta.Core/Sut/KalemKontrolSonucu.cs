namespace Liganta.Core.Sut;

public sealed class KalemKontrolSonucu
{
    public KalemKontrolSonucu(Guid kalemId, string ilacAdi, IReadOnlyList<KuralBulgusu> bulgular)
    {
        ArgumentNullException.ThrowIfNull(bulgular);
        KalemId = kalemId;
        IlacAdi = string.IsNullOrWhiteSpace(ilacAdi) ? throw new SutHatasi("İlaç adı boş olamaz.") : ilacAdi;
        Bulgular = bulgular.OrderByDescending(b => b.Durum).ToList().AsReadOnly();
    }

    public Guid KalemId { get; }

    public string IlacAdi { get; }

    public IReadOnlyList<KuralBulgusu> Bulgular { get; }

    public KontrolDurumu Durum => Bulgular.Select(b => b.Durum).EnAgiri();

    public IEnumerable<KuralBulgusu> Sorunlar => Bulgular.Where(b => b.Durum != KontrolDurumu.Uygun);

    public string Ozet => Sorunlar.FirstOrDefault()?.Gerekce
        ?? (Bulgular.Count == 0 ? "Bu ilaç için örnek kural yok." : "Kurallara uygun.");
}
