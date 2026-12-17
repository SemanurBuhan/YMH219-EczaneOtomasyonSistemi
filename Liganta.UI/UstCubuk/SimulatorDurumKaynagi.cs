namespace Liganta.UI.UstCubuk;

public sealed class SimulatorDurumKaynagi : IDurumKaynagi
{
    private const string BagliAciklamasi = "Simülatör: bağlı";

    public IReadOnlyList<DisSistemDurumu> Durumlar { get; } =
    [
        new(DisSistem.Medula, BaglantiDurumu.Bagli, BagliAciklamasi),
        new(DisSistem.Its, BaglantiDurumu.Bagli, BagliAciklamasi),
        new(DisSistem.Pos, BaglantiDurumu.Bagli, BagliAciklamasi)
    ];

    public event EventHandler? DurumDegisti
    {
        add { }
        remove { }
    }
}
