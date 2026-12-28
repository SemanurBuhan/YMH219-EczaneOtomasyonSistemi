namespace Liganta.Core.DisSistemler;

public enum BaglantiHali
{
    Bagli = 0,
    Reddediyor = 1,
    BaglantiYok = 2,
    YanitVermiyor = 3
}

public sealed record BaglantiBilgisi(DisSistemTuru Sistem, BaglantiHali Hal)
{
    public bool BagliMi => Hal is BaglantiHali.Bagli or BaglantiHali.Reddediyor;

    public string Ad => Sistem switch
    {
        DisSistemTuru.Medula => "MEDULA",
        DisSistemTuru.Its => "İTS",
        DisSistemTuru.Pos => "POS",
        _ => Sistem.ToString()
    };

    public string HalMetni => Hal switch
    {
        BaglantiHali.Reddediyor => "bağlı, işlemleri reddediyor",
        BaglantiHali.BaglantiYok => "bağlantı yok",
        BaglantiHali.YanitVermiyor => "yanıt vermiyor",
        _ => "bağlı"
    };

    public static BaglantiHali HalBelirle(SimulatorDurumu durum) => durum switch
    {
        SimulatorDurumu.Cokus => BaglantiHali.BaglantiYok,
        SimulatorDurumu.Kilitlenme => BaglantiHali.YanitVermiyor,
        SimulatorDurumu.Ret => BaglantiHali.Reddediyor,
        _ => BaglantiHali.Bagli
    };
}
