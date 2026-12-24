using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;

namespace Liganta.UI.UstCubuk;

public sealed class SimulatorDurumKaynagi : IDurumKaynagi
{
    private readonly ISimulatorAyarlari _ayarlar;

    public SimulatorDurumKaynagi(ISimulatorAyarlari ayarlar)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        _ayarlar = ayarlar;
        _ayarlar.DurumDegisti += (_, _) => DurumDegisti?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<DisSistemDurumu> Durumlar =>
    [
        Olustur(DisSistem.Medula, DisSistemTuru.Medula),
        Olustur(DisSistem.Its, DisSistemTuru.Its),
        Olustur(DisSistem.Pos, DisSistemTuru.Pos)
    ];

    public event EventHandler? DurumDegisti;

    private DisSistemDurumu Olustur(DisSistem sistem, DisSistemTuru tur)
    {
        var durum = _ayarlar.DurumGetir(tur);
        return durum switch
        {
            SimulatorDurumu.Cokus => new DisSistemDurumu(sistem, BaglantiDurumu.Kopuk, "bağlantı yok"),
            SimulatorDurumu.Kilitlenme => new DisSistemDurumu(sistem, BaglantiDurumu.Kopuk, "yanıt vermiyor"),
            SimulatorDurumu.Ret => new DisSistemDurumu(sistem, BaglantiDurumu.Bagli, "bağlı, işlemleri reddediyor"),
            _ => new DisSistemDurumu(sistem, BaglantiDurumu.Bagli, DisSistemDurumu.BagliMetni)
        };
    }
}
