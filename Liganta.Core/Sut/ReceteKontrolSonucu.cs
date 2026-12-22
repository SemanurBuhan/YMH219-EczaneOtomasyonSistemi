namespace Liganta.Core.Sut;

public sealed class ReceteKontrolSonucu
{
    public ReceteKontrolSonucu(Guid receteId, DateOnly receteTarihi, IReadOnlyList<KalemKontrolSonucu> kalemler, int uygulananKuralSayisi)
    {
        ArgumentNullException.ThrowIfNull(kalemler);
        if (uygulananKuralSayisi < 0)
        {
            throw new SutHatasi("Uygulanan kural sayısı eksi olamaz.");
        }
        ReceteId = receteId;
        ReceteTarihi = receteTarihi;
        Kalemler = kalemler;
        UygulananKuralSayisi = uygulananKuralSayisi;
    }

    public Guid ReceteId { get; }

    public DateOnly ReceteTarihi { get; }

    public IReadOnlyList<KalemKontrolSonucu> Kalemler { get; }

    public int UygulananKuralSayisi { get; }

    public KontrolDurumu Durum => Kalemler.Select(k => k.Durum).EnAgiri();

    public int SorunSayisi => Kalemler.Sum(k => k.Sorunlar.Count() + k.Etkilesimler.Count);

    public KalemKontrolSonucu? KalemSonucu(Guid kalemId) => Kalemler.FirstOrDefault(k => k.KalemId == kalemId);
}
