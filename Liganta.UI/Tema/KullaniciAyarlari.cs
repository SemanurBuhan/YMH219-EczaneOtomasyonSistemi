using System.Text.Json;

namespace Liganta.UI.Tema;

public sealed class KullaniciAyarlari
{
    public TemaSecimi Tema { get; set; } = TemaSecimi.WindowsaUy;
}

public sealed class KullaniciAyarDeposu
{
    private static readonly JsonSerializerOptions JsonSecenekleri = new()
    {
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    private readonly string _dosyaYolu;

    public KullaniciAyarDeposu()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Liganta", "ayarlar.json"))
    {
    }

    public KullaniciAyarDeposu(string dosyaYolu)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dosyaYolu);
        _dosyaYolu = dosyaYolu;
    }

    public KullaniciAyarlari Oku()
    {
        try
        {
            if (!File.Exists(_dosyaYolu))
            {
                return new KullaniciAyarlari();
            }
            return JsonSerializer.Deserialize<KullaniciAyarlari>(File.ReadAllText(_dosyaYolu), JsonSecenekleri) ?? new KullaniciAyarlari();
        }
        catch (Exception hata) when (hata is IOException or JsonException or UnauthorizedAccessException)
        {
            return new KullaniciAyarlari();
        }
    }

    public void Yaz(KullaniciAyarlari ayarlar)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_dosyaYolu)!);
            File.WriteAllText(_dosyaYolu, JsonSerializer.Serialize(ayarlar, JsonSecenekleri));
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
        }
    }
}
