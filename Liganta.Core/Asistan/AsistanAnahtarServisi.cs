using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Kurulum;

namespace Liganta.Core.Asistan;

public sealed class AsistanAnahtarServisi : IAsistanAnahtarServisi
{
    public const int EnKisaUzunluk = 20;

    private readonly SirDeposu _sirlar;
    private readonly IYetkiDenetleyici _yetki;
    private readonly Action _yenile;

    public AsistanAnahtarServisi(SirDeposu sirlar, IYetkiDenetleyici yetki, Action yenile)
    {
        ArgumentNullException.ThrowIfNull(sirlar);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(yenile);
        _sirlar = sirlar;
        _yetki = yetki;
        _yenile = yenile;
    }

    public bool KayitliMi(AsistanSaglayicisi saglayici)
    {
        _yetki.Gerektir(Yetki.Ayarlar);
        return _sirlar.Getir(SirAdi(saglayici)) is not null;
    }

    public void Kaydet(AsistanSaglayicisi saglayici, string? anahtar)
    {
        _yetki.Gerektir(Yetki.Ayarlar);
        var temiz = anahtar?.Trim() ?? string.Empty;
        if (temiz.Length == 0)
        {
            throw new AsistanAnahtarHatasi("Önce anahtarı kutuya yapıştırın.");
        }
        if (temiz.Length < EnKisaUzunluk || temiz.Any(k => char.IsWhiteSpace(k) || char.IsControl(k) || k > 126))
        {
            throw new AsistanAnahtarHatasi("Bu bir anahtara benzemiyor. Sağlayıcının sayfasından anahtarın tamamını kopyalayıp yeniden yapıştırın.");
        }
        _sirlar.Yaz(SirAdi(saglayici), temiz);
        _yenile();
    }

    public void Sil(AsistanSaglayicisi saglayici)
    {
        _yetki.Gerektir(Yetki.Ayarlar);
        _sirlar.Yaz(SirAdi(saglayici), null);
        _yenile();
    }

    private static string SirAdi(AsistanSaglayicisi saglayici) => saglayici switch
    {
        AsistanSaglayicisi.Groq => SirDeposu.GroqAnahtari,
        AsistanSaglayicisi.Gemini => SirDeposu.GeminiAnahtari,
        _ => throw new ArgumentOutOfRangeException(nameof(saglayici), saglayici, null)
    };
}
