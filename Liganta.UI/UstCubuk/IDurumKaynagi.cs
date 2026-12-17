namespace Liganta.UI.UstCubuk;

public interface IDurumKaynagi
{
    IReadOnlyList<DisSistemDurumu> Durumlar { get; }

    event EventHandler? DurumDegisti;
}
