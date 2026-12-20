using Microsoft.Extensions.Configuration;

namespace Liganta.UI;

public sealed class Ayarlar
{
    public const string BaglantiAdi = "Liganta";

    private readonly IConfiguration _yapilandirma;

    public Ayarlar()
    {
        _yapilandirma = new ConfigurationBuilder()
            .AddUserSecrets<Ayarlar>(optional: true)
            .AddEnvironmentVariables()
            .Build();
    }

    public string? TcAnahtari
    {
        get
        {
            var deger = _yapilandirma["Liganta:TcAnahtari"];
            return string.IsNullOrWhiteSpace(deger) ? null : deger;
        }
    }

    public string BaglantiCumlesi
    {
        get
        {
            var deger = _yapilandirma.GetConnectionString(BaglantiAdi);
            if (string.IsNullOrWhiteSpace(deger))
            {
                throw new InvalidOperationException(
                    $"Veritabanı bağlantı cümlesi bulunamadı. Liganta.UI klasöründe şu komutla ekleyin: dotnet user-secrets set \"ConnectionStrings:{BaglantiAdi}\" \"<bağlantı cümlesi>\"");
            }
            return deger;
        }
    }
}
