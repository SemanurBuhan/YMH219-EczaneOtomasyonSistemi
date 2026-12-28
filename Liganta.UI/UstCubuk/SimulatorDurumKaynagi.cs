using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;

namespace Liganta.UI.UstCubuk;

public sealed class SimulatorDurumKaynagi : IDurumKaynagi, IBaglantiKaynagi
{
    private readonly ISimulatorAyarlari _ayarlar;

    public SimulatorDurumKaynagi(ISimulatorAyarlari ayarlar)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        _ayarlar = ayarlar;
        _ayarlar.DurumDegisti += (_, _) => DurumDegisti?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<BaglantiBilgisi> Baglantilar =>
    [
        Bilgi(DisSistemTuru.Medula),
        Bilgi(DisSistemTuru.Its),
        Bilgi(DisSistemTuru.Pos)
    ];

    public IReadOnlyList<DisSistemDurumu> Durumlar => Baglantilar.Select(Olustur).ToList();

    public event EventHandler? DurumDegisti;

    private BaglantiBilgisi Bilgi(DisSistemTuru tur) => new(tur, BaglantiBilgisi.HalBelirle(_ayarlar.DurumGetir(tur)));

    private static DisSistemDurumu Olustur(BaglantiBilgisi baglanti) => new(
        baglanti.Sistem switch
        {
            DisSistemTuru.Medula => DisSistem.Medula,
            DisSistemTuru.Its => DisSistem.Its,
            _ => DisSistem.Pos
        },
        baglanti.BagliMi ? BaglantiDurumu.Bagli : BaglantiDurumu.Kopuk,
        baglanti.HalMetni);
}
