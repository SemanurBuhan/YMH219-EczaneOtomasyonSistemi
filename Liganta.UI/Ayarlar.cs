using System.Globalization;
using Liganta.Core.Asistan;
using Liganta.Core.Kurulum;
using Microsoft.Extensions.Configuration;

namespace Liganta.UI;

public sealed class Ayarlar
{
    public const string BaglantiAdi = "Liganta";

    private readonly IConfiguration _yapilandirma;
    private readonly SirDeposu? _sirlar;
    private readonly string? _yerelBaglanti;

    public Ayarlar(SirDeposu? sirlar = null)
    {
        _sirlar = sirlar;
        _yapilandirma = Temel()
            .AddUserSecrets<Ayarlar>(optional: true)
            .AddEnvironmentVariables()
            .Build();
    }

    public Ayarlar(SirDeposu sirlar, string yerelBaglanti)
    {
        ArgumentNullException.ThrowIfNull(sirlar);
        ArgumentException.ThrowIfNullOrWhiteSpace(yerelBaglanti);
        _sirlar = sirlar;
        _yerelBaglanti = yerelBaglanti;
        _yapilandirma = Temel().Build();
    }

    public SirDeposu? Sirlar => _sirlar;

    public string? GroqAnahtari => _sirlar?.Getir(SirDeposu.GroqAnahtari) ?? Deger("Liganta:GroqAnahtari");

    public string? GeminiAnahtari => _sirlar?.Getir(SirDeposu.GeminiAnahtari) ?? Deger("Liganta:GeminiAnahtari");

    public Uri AsistanAnaAdresi => Adres("Liganta:Asistan:AnaAdres", AsistanModelAyarlari.VarsayilanAnaAdres);

    public Uri AsistanYedekAdresi => Adres("Liganta:Asistan:YedekAdres", AsistanModelAyarlari.VarsayilanYedekAdres);

    public AsistanModelAyarlari AsistanModelAyarlari => new(
        Deger("Liganta:Asistan:AnaModel"),
        Deger("Liganta:Asistan:YedekModel"),
        Saniye("Liganta:Asistan:AnaZamanAsimiSaniye"),
        Saniye("Liganta:Asistan:YedekZamanAsimiSaniye"));

    private static IConfigurationBuilder Temel() => new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: true);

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

    public string? TcAnahtari => _yerelBaglanti is null ? Deger("Liganta:TcAnahtari") : _sirlar?.Getir(SirDeposu.TcAnahtari);

    public string BaglantiCumlesi
    {
        get
        {
            if (_yerelBaglanti is not null)
            {
                return _yerelBaglanti;
            }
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
