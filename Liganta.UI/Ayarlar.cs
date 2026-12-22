using System.Globalization;
using Liganta.Core.Asistan;
using Microsoft.Extensions.Configuration;

namespace Liganta.UI;

public sealed class Ayarlar
{
    public const string BaglantiAdi = "Liganta";

    private readonly IConfiguration _yapilandirma;

    public Ayarlar()
    {
        _yapilandirma = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddUserSecrets<Ayarlar>(optional: true)
            .AddEnvironmentVariables()
            .Build();
    }

    public string? GroqAnahtari => Deger("Liganta:GroqAnahtari");

    public string? GeminiAnahtari => Deger("Liganta:GeminiAnahtari");

    public Uri AsistanAnaAdresi => Adres("Liganta:Asistan:AnaAdres", AsistanModelAyarlari.VarsayilanAnaAdres);

    public Uri AsistanYedekAdresi => Adres("Liganta:Asistan:YedekAdres", AsistanModelAyarlari.VarsayilanYedekAdres);

    public AsistanModelAyarlari AsistanModelAyarlari => new(
        Deger("Liganta:Asistan:AnaModel"),
        Deger("Liganta:Asistan:YedekModel"),
        Saniye("Liganta:Asistan:AnaZamanAsimiSaniye"),
        Saniye("Liganta:Asistan:YedekZamanAsimiSaniye"));

    private string? Deger(string anahtar)
    {
        var deger = _yapilandirma[anahtar];
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }

    private TimeSpan? Saniye(string anahtar) =>
        int.TryParse(Deger(anahtar), NumberStyles.None, CultureInfo.InvariantCulture, out var saniye) && saniye > 0
            ? TimeSpan.FromSeconds(saniye)
            : null;

    private Uri Adres(string anahtar, string varsayilan) =>
        Uri.TryCreate(Deger(anahtar), UriKind.Absolute, out var adres) && adres.Scheme == Uri.UriSchemeHttps
            ? adres
            : new Uri(varsayilan);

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
