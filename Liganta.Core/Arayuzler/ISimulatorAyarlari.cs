using Liganta.Core.DisSistemler;

namespace Liganta.Core.Arayuzler;

public interface ISimulatorAyarlari
{
    event EventHandler<SimulatorDurumuDegistiOlayBilgisi>? DurumDegisti;

    TimeSpan YanitGecikmesi { get; set; }

    ReceteSenaryosu SiradakiReceteSenaryosu { get; set; }

    IReadOnlyDictionary<DisSistemTuru, SimulatorDurumu> Durumlar { get; }

    SimulatorDurumu DurumGetir(DisSistemTuru sistem);

    void DurumAyarla(DisSistemTuru sistem, SimulatorDurumu durum);

    void VarsayilanaDon();
}
