namespace Liganta.Core.Dogrulama;

public sealed record AlanHatasi
{
    public string Alan { get; }

    public string Mesaj { get; }

    public AlanHatasi(string alan, string mesaj)
    {
        ArgumentNullException.ThrowIfNull(alan);
        if (string.IsNullOrWhiteSpace(mesaj))
        {
            throw new ArgumentException("Doğrulama mesajı boş olamaz.", nameof(mesaj));
        }
        Alan = alan.Trim();
        Mesaj = mesaj.Trim();
    }

    public bool GenelMi => Alan.Length == 0;

    public override string ToString() => GenelMi ? Mesaj : $"{Alan}: {Mesaj}";
}
