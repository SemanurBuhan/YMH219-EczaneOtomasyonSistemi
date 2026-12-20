using Liganta.Core.Hastalar;
using Liganta.Core.Sms;

namespace Liganta.Core.Arayuzler;

public interface ISmsServisi
{
    Task<SmsMesaji> HatirlatmaGonderAsync(Guid hastaId, SmsSablonTuru tur, DateOnly? tarih, CancellationToken iptal = default);

    Task<SmsMesaji> KronikIlacHatirlatmasiGonderAsync(Guid kronikIlacId, CancellationToken iptal = default);

    Task<IReadOnlyList<SmsGonderilenSatiri>> GonderilenleriGetirAsync(int enFazla = 100, CancellationToken iptal = default);

    Task<bool> GelenYanitiIsleAsync(string telefon, string metin, CancellationToken iptal = default);
}
