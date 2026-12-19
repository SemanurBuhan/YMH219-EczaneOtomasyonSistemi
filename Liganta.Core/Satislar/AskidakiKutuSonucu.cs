namespace Liganta.Core.Satislar;

public sealed record AskidakiKutuSonucu(int HareketsizSatistanBirakilan, int SahipsizBirakilan, IReadOnlyList<string> SatisNolari)
{
    public static AskidakiKutuSonucu Bos { get; } = new(0, 0, []);

    public IReadOnlyList<string> AtlananSatisNolari { get; init; } = [];

    public int Toplam => HareketsizSatistanBirakilan + SahipsizBirakilan;

    public bool KutuBirakildiMi => Toplam > 0;

    public string Aciklama()
    {
        if (!KutuBirakildiMi)
        {
            return "Askıda kalan kutu yok.";
        }
        var parcalar = new List<string>();
        if (HareketsizSatistanBirakilan > 0)
        {
            parcalar.Add($"{HareketsizSatistanBirakilan} kutu işlem görmeyen satışlardan ({string.Join(", ", SatisNolari)})");
        }
        if (SahipsizBirakilan > 0)
        {
            parcalar.Add($"{SahipsizBirakilan} kutu hiçbir açık satışa bağlı olmadığı için");
        }
        return $"{Toplam} ayrılmış kutu stoğa geri döndü: {string.Join("; ", parcalar)}.";
    }
}
