namespace Liganta.Core.Asistan;

public sealed class AsistanModelAyarlari
{
    public const string VarsayilanAnaModel = "openai/gpt-oss-120b";

    public const string VarsayilanYedekModel = "gemini-3.8-flash";

    public const string VarsayilanAnaAdres = "https://api.groq.com/openai/v1";

    public const string VarsayilanYedekAdres = "https://generativelanguage.googleapis.com/v1beta/openai/";

    public AsistanModelAyarlari(
        string? anaModel = null,
        string? yedekModel = null,
        TimeSpan? anaZamanAsimi = null,
        TimeSpan? yedekZamanAsimi = null,
        int dakikalikSinir = 10,
        int gunlukSinir = 100,
        TimeSpan? sinirBeklemesi = null,
        TimeSpan? hataBeklemesi = null)
    {
        AnaModel = string.IsNullOrWhiteSpace(anaModel) ? VarsayilanAnaModel : anaModel.Trim();
        YedekModel = string.IsNullOrWhiteSpace(yedekModel) ? VarsayilanYedekModel : yedekModel.Trim();
        AnaZamanAsimi = Pozitif(anaZamanAsimi ?? TimeSpan.FromSeconds(12), nameof(anaZamanAsimi));
        YedekZamanAsimi = Pozitif(yedekZamanAsimi ?? TimeSpan.FromSeconds(20), nameof(yedekZamanAsimi));
        if (dakikalikSinir <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dakikalikSinir), "Dakikalık istek sınırı sıfırdan büyük olmalı.");
        }
        if (gunlukSinir < dakikalikSinir)
        {
            throw new ArgumentOutOfRangeException(nameof(gunlukSinir), "Günlük istek sınırı dakikalık sınırdan küçük olamaz.");
        }
        DakikalikSinir = dakikalikSinir;
        GunlukSinir = gunlukSinir;
        SinirBeklemesi = Pozitif(sinirBeklemesi ?? TimeSpan.FromSeconds(60), nameof(sinirBeklemesi));
        HataBeklemesi = Pozitif(hataBeklemesi ?? TimeSpan.FromSeconds(20), nameof(hataBeklemesi));
    }

    public string AnaModel { get; }

    public string YedekModel { get; }

    public TimeSpan AnaZamanAsimi { get; }

    public TimeSpan YedekZamanAsimi { get; }

    public int DakikalikSinir { get; }

    public int GunlukSinir { get; }

    public TimeSpan SinirBeklemesi { get; }

    public TimeSpan HataBeklemesi { get; }

    private static TimeSpan Pozitif(TimeSpan deger, string ad) =>
        deger > TimeSpan.Zero ? deger : throw new ArgumentOutOfRangeException(ad, "Süre sıfırdan büyük olmalı.");
}
