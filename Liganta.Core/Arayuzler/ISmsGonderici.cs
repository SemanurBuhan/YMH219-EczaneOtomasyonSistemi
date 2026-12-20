namespace Liganta.Core.Arayuzler;

public interface ISmsGonderici
{
    Task<SmsGondermeSonucu> GonderAsync(string telefon, string metin, CancellationToken iptal = default);
}

public sealed record SmsGondermeSonucu(bool Basarili, string? HataNedeni)
{
    public static SmsGondermeSonucu Tamam() => new(true, null);

    public static SmsGondermeSonucu Hatali(string nedeni) => new(false, nedeni);
}
