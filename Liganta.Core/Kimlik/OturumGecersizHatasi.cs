namespace Liganta.Core.Kimlik;

public sealed class OturumGecersizHatasi : Exception
{
    public const string Mesaj = "Hesabınız pasifleştirilmiş, silinmiş ya da demo verisi sıfırlanmış; işlem yapılmadı. Oturumu kapatıp yeniden giriş yapın, giremiyorsanız eczacıya danışın.";

    public OturumGecersizHatasi()
        : base(Mesaj)
    {
    }
}
