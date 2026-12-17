namespace Liganta.Core.Kimlik;

public sealed record GirisSonucu(bool Basarili, string? HataMesaji, OturumBilgisi? Oturum)
{
    public static GirisSonucu Basarisiz(string hataMesaji) => new(false, hataMesaji, null);

    public static GirisSonucu Basariyla(OturumBilgisi oturum)
    {
        ArgumentNullException.ThrowIfNull(oturum);
        return new GirisSonucu(true, null, oturum);
    }
}
