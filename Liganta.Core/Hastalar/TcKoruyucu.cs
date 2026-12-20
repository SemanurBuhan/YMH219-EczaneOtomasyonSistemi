using System.Security.Cryptography;
using System.Text;

namespace Liganta.Core.Hastalar;

public sealed class TcKoruyucu : ITcKoruyucu
{
    public const int AnahtarUzunlugu = 32;

    private const int NonceUzunlugu = 12;
    private const int EtiketUzunlugu = 16;

    private readonly byte[] _ozetAnahtari;
    private readonly byte[] _sifreAnahtari;

    public TcKoruyucu(byte[] anahtar)
    {
        ArgumentNullException.ThrowIfNull(anahtar);
        if (anahtar.Length != AnahtarUzunlugu)
        {
            throw new HastaHatasi($"TC şifreleme anahtarı {AnahtarUzunlugu} bayt olmalı.");
        }
        _ozetAnahtari = HKDF.DeriveKey(HashAlgorithmName.SHA256, anahtar, AnahtarUzunlugu, info: Encoding.UTF8.GetBytes("liganta-tc-ozet"));
        _sifreAnahtari = HKDF.DeriveKey(HashAlgorithmName.SHA256, anahtar, AnahtarUzunlugu, info: Encoding.UTF8.GetBytes("liganta-tc-sifre"));
    }

    public static TcKoruyucu Base64Anahtardan(string? base64)
    {
        if (string.IsNullOrWhiteSpace(base64))
        {
            throw new HastaHatasi("TC kimlik numarası şifreleme anahtarı tanımlı değil. README'deki User Secrets komutuyla anahtarı ekleyin.");
        }
        try
        {
            return new TcKoruyucu(Convert.FromBase64String(base64.Trim()));
        }
        catch (FormatException)
        {
            throw new HastaHatasi("TC kimlik numarası şifreleme anahtarı base64 biçiminde olmalı.");
        }
    }

    public string Ozet(TcKimlikNo tc)
    {
        ArgumentNullException.ThrowIfNull(tc);
        return Convert.ToHexStringLower(HMACSHA256.HashData(_ozetAnahtari, Encoding.UTF8.GetBytes(tc.Deger)));
    }

    public string Sifrele(TcKimlikNo tc)
    {
        ArgumentNullException.ThrowIfNull(tc);
        var acik = Encoding.UTF8.GetBytes(tc.Deger);
        var cikti = new byte[NonceUzunlugu + EtiketUzunlugu + acik.Length];
        var nonce = cikti.AsSpan(0, NonceUzunlugu);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_sifreAnahtari, EtiketUzunlugu);
        aes.Encrypt(nonce, acik, cikti.AsSpan(NonceUzunlugu + EtiketUzunlugu), cikti.AsSpan(NonceUzunlugu, EtiketUzunlugu));
        return Convert.ToBase64String(cikti);
    }

    public TcKimlikNo Coz(string sifreli)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sifreli);
        try
        {
            var veri = Convert.FromBase64String(sifreli);
            var acik = new byte[veri.Length - NonceUzunlugu - EtiketUzunlugu];
            using var aes = new AesGcm(_sifreAnahtari, EtiketUzunlugu);
            aes.Decrypt(veri.AsSpan(0, NonceUzunlugu), veri.AsSpan(NonceUzunlugu + EtiketUzunlugu), veri.AsSpan(NonceUzunlugu, EtiketUzunlugu), acik);
            return TcKimlikNo.Olustur(Encoding.UTF8.GetString(acik));
        }
        catch (Exception hata) when (hata is CryptographicException or FormatException or ArgumentException)
        {
            throw new HastaHatasi("TC kimlik numarası çözülemedi; şifreleme anahtarı kayıtları şifrelerken kullanılandan farklı olabilir.");
        }
    }
}
