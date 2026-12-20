using Liganta.Core.Arayuzler;
using Liganta.Core.Sms;

namespace Liganta.Core.DisSistemler;

public sealed class SmsSimulatoru : ISmsGonderici
{
    public const string RetNedeni = "operatör mesajı kabul etmedi";

    private readonly ISimulatorAyarlari _ayarlar;

    public SmsSimulatoru(ISimulatorAyarlari ayarlar)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        _ayarlar = ayarlar;
    }

    public Task<SmsGondermeSonucu> GonderAsync(string telefon, string metin, CancellationToken iptal = default)
    {
        iptal.ThrowIfCancellationRequested();
        return _ayarlar.DurumGetir(DisSistemTuru.Sms) switch
        {
            SimulatorDurumu.Onay => Task.FromResult(SmsGondermeSonucu.Tamam()),
            SimulatorDurumu.Ret => Task.FromResult(SmsGondermeSonucu.Hatali(RetNedeni)),
            SimulatorDurumu.Kilitlenme => throw new SmsHatasi("SMS servisi yanıt vermiyor. Biraz sonra tekrar deneyin."),
            _ => throw new SmsHatasi("SMS servisine bağlanılamadı. Biraz sonra tekrar deneyin.")
        };
    }
}
