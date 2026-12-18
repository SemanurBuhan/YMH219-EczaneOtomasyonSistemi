namespace Liganta.Core.DisSistemler;

public static class DisSistemAdlari
{
    public static string SistemAdi(DisSistemTuru sistem) => sistem switch
    {
        DisSistemTuru.Medula => "MEDULA",
        DisSistemTuru.Its => "İTS",
        DisSistemTuru.Pos => "POS",
        DisSistemTuru.Sms => "SMS",
        DisSistemTuru.EFatura => "e-Fatura",
        _ => sistem.ToString()
    };

    public static string DurumAdi(SimulatorDurumu durum) => durum switch
    {
        SimulatorDurumu.Onay => "Onay veriyor",
        SimulatorDurumu.Ret => "Reddediyor",
        SimulatorDurumu.Cokus => "Bağlantı yok (çöktü)",
        SimulatorDurumu.Kilitlenme => "Yanıt vermiyor (kilitlendi)",
        _ => durum.ToString()
    };

    public static bool BagliMi(SimulatorDurumu durum) => durum is SimulatorDurumu.Onay or SimulatorDurumu.Ret;
}
