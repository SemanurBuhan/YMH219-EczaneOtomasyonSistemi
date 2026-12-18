namespace Liganta.Core.DisSistemler;

public sealed class SimulatorDurumuDegistiOlayBilgisi : EventArgs
{
    public DisSistemTuru Sistem { get; }

    public SimulatorDurumu Onceki { get; }

    public SimulatorDurumu Yeni { get; }

    public SimulatorDurumuDegistiOlayBilgisi(DisSistemTuru sistem, SimulatorDurumu onceki, SimulatorDurumu yeni)
    {
        Sistem = sistem;
        Onceki = onceki;
        Yeni = yeni;
    }
}
