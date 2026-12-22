using Liganta.Core.Arayuzler;

namespace Liganta.Core.DisSistemler;

public sealed class SimulatorAyarlari : ISimulatorAyarlari
{
    public static TimeSpan VarsayilanYanitGecikmesi { get; } = TimeSpan.FromSeconds(2);

    public static TimeSpan EnFazlaYanitGecikmesi { get; } = TimeSpan.FromMinutes(1);

    private readonly Lock _kilit = new();
    private readonly Dictionary<DisSistemTuru, SimulatorDurumu> _durumlar;
    private TimeSpan _yanitGecikmesi = VarsayilanYanitGecikmesi;
    private ReceteSenaryosu _receteSenaryosu = ReceteSenaryosu.Rastgele;

    public SimulatorAyarlari()
    {
        _durumlar = Enum.GetValues<DisSistemTuru>().ToDictionary(s => s, _ => SimulatorDurumu.Onay);
    }

    public event EventHandler<SimulatorDurumuDegistiOlayBilgisi>? DurumDegisti;

    public TimeSpan YanitGecikmesi
    {
        get
        {
            lock (_kilit)
            {
                return _yanitGecikmesi;
            }
        }
        set
        {
            if (value < TimeSpan.Zero || value > EnFazlaYanitGecikmesi)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"Yanıt gecikmesi 0 ile {EnFazlaYanitGecikmesi.TotalSeconds} saniye arasında olmalıdır.");
            }
            lock (_kilit)
            {
                _yanitGecikmesi = value;
            }
        }
    }

    public ReceteSenaryosu SiradakiReceteSenaryosu
    {
        get
        {
            lock (_kilit)
            {
                return _receteSenaryosu;
            }
        }
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Tanımsız reçete senaryosu.");
            }
            lock (_kilit)
            {
                _receteSenaryosu = value;
            }
        }
    }

    public IReadOnlyDictionary<DisSistemTuru, SimulatorDurumu> Durumlar
    {
        get
        {
            lock (_kilit)
            {
                return new Dictionary<DisSistemTuru, SimulatorDurumu>(_durumlar);
            }
        }
    }

    public SimulatorDurumu DurumGetir(DisSistemTuru sistem)
    {
        SistemDogrula(sistem);
        lock (_kilit)
        {
            return _durumlar[sistem];
        }
    }

    public void DurumAyarla(DisSistemTuru sistem, SimulatorDurumu durum)
    {
        SistemDogrula(sistem);
        if (!Enum.IsDefined(durum))
        {
            throw new ArgumentOutOfRangeException(nameof(durum), durum, "Tanımsız simülatör durumu.");
        }
        SimulatorDurumu onceki;
        lock (_kilit)
        {
            onceki = _durumlar[sistem];
            if (onceki == durum)
            {
                return;
            }
            _durumlar[sistem] = durum;
        }
        DurumDegisti?.Invoke(this, new SimulatorDurumuDegistiOlayBilgisi(sistem, onceki, durum));
    }

    public void VarsayilanaDon()
    {
        foreach (var sistem in Enum.GetValues<DisSistemTuru>())
        {
            DurumAyarla(sistem, SimulatorDurumu.Onay);
        }
        YanitGecikmesi = VarsayilanYanitGecikmesi;
        SiradakiReceteSenaryosu = ReceteSenaryosu.Rastgele;
    }

    private static void SistemDogrula(DisSistemTuru sistem)
    {
        if (!Enum.IsDefined(sistem))
        {
            throw new ArgumentOutOfRangeException(nameof(sistem), sistem, "Tanımsız dış sistem.");
        }
    }
}
