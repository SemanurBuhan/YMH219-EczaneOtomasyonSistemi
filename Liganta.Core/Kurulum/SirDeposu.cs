using System.Security.Cryptography;
using System.Text.Json;
using Liganta.Core.Arayuzler;

namespace Liganta.Core.Kurulum;

public sealed class SirDeposu
{
    public const string VeritabaniParolasi = "VeritabaniParolasi";

    public const string TcAnahtari = "TcAnahtari";

    public const string GroqAnahtari = "GroqAnahtari";

    public const string GeminiAnahtari = "GeminiAnahtari";

    public const string OkunamadiMesaji = "Programın şifreli ayar dosyası bu Windows kullanıcısıyla açılamadı.";

    private readonly string _dosya;
    private readonly ISirKoruyucu _koruyucu;
    private readonly Lock _kilit = new();
    private Dictionary<string, string>? _degerler;

    public SirDeposu(string dosya, ISirKoruyucu koruyucu)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dosya);
        ArgumentNullException.ThrowIfNull(koruyucu);
        _dosya = dosya;
        _koruyucu = koruyucu;
    }

    public string? Getir(string ad)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ad);
        lock (_kilit)
        {
            return Degerler().GetValueOrDefault(ad);
        }
    }

    public void Yaz(string ad, string? deger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ad);
        lock (_kilit)
        {
            var yeni = new Dictionary<string, string>(Degerler());
            if (string.IsNullOrWhiteSpace(deger))
            {
                yeni.Remove(ad);
            }
            else
            {
                yeni[ad] = deger.Trim();
            }
            Kaydet(yeni);
            _degerler = yeni;
        }
    }

    public string GetirYaDaUret(string ad)
    {
        lock (_kilit)
        {
            if (Getir(ad) is { } var)
            {
                return var;
            }
            var uretilen = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            Yaz(ad, uretilen);
            return uretilen;
        }
    }

    private Dictionary<string, string> Degerler()
    {
        if (_degerler is not null)
        {
            return _degerler;
        }
        if (!File.Exists(_dosya))
        {
            return _degerler = [];
        }
        try
        {
            var acik = _koruyucu.Coz(File.ReadAllBytes(_dosya));
            return _degerler = JsonSerializer.Deserialize<Dictionary<string, string>>(acik) ?? [];
        }
        catch (Exception hata) when (hata is CryptographicException or JsonException or IOException or UnauthorizedAccessException)
        {
            throw new SirDeposuHatasi(OkunamadiMesaji, hata);
        }
    }

    private void Kaydet(Dictionary<string, string> degerler)
    {
        if (Path.GetDirectoryName(_dosya) is { Length: > 0 } klasor)
        {
            Directory.CreateDirectory(klasor);
        }
        var gecici = _dosya + ".yeni";
        File.WriteAllBytes(gecici, _koruyucu.Koru(JsonSerializer.SerializeToUtf8Bytes(degerler)));
        File.Move(gecici, _dosya, true);
    }
}
