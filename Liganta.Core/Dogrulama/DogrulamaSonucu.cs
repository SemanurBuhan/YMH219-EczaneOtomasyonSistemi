namespace Liganta.Core.Dogrulama;

public sealed class DogrulamaSonucu
{
    public const string GenelAlan = "";

    private readonly List<AlanHatasi> _hatalar = [];

    public IReadOnlyList<AlanHatasi> Hatalar => _hatalar.AsReadOnly();

    public bool GecerliMi => _hatalar.Count == 0;

    public static DogrulamaSonucu Gecerli() => new();

    public static DogrulamaSonucu TekHata(string alan, string mesaj)
    {
        var sonuc = new DogrulamaSonucu();
        sonuc.HataEkle(alan, mesaj);
        return sonuc;
    }

    public void HataEkle(string alan, string mesaj) => _hatalar.Add(new AlanHatasi(alan, mesaj));

    public void GenelHataEkle(string mesaj) => HataEkle(GenelAlan, mesaj);

    public void Ekle(DogrulamaSonucu diger)
    {
        ArgumentNullException.ThrowIfNull(diger);
        _hatalar.AddRange(diger._hatalar);
    }

    public bool AlanGecerliMi(string alan) => !_hatalar.Any(h => h.Alan == alan);

    public IReadOnlyList<string> AlanHatalari(string alan) => _hatalar.Where(h => h.Alan == alan).Select(h => h.Mesaj).ToList();

    public string? IlkHata(string alan) => _hatalar.FirstOrDefault(h => h.Alan == alan)?.Mesaj;

    public override string ToString() => GecerliMi ? "Geçerli" : string.Join(Environment.NewLine, _hatalar.Select(h => h.Mesaj));
}
