using System.Text.Json;

namespace Liganta.Core.Asistan;

public enum ModelKararTuru
{
    Genel,
    Sorgu,
    Rehber
}

public sealed record ModelKarari(ModelKararTuru Tur, string Yanit, HazirSorgu? Sorgu = null, string? Urun = null, int? Gun = null, string? Rehber = null)
{
    public static ModelKarari Coz(string? metin)
    {
        var temiz = (metin ?? string.Empty).Trim();
        var bas = temiz.IndexOf('{', StringComparison.Ordinal);
        var son = temiz.LastIndexOf('}');
        if (bas < 0 || son <= bas)
        {
            return new ModelKarari(ModelKararTuru.Genel, temiz);
        }
        try
        {
            using var belge = JsonDocument.Parse(temiz[bas..(son + 1)]);
            var kok = belge.RootElement;
            if (kok.ValueKind != JsonValueKind.Object)
            {
                return new ModelKarari(ModelKararTuru.Genel, temiz);
            }
            var tur = Metin(kok, "tur")?.ToLowerInvariant() switch
            {
                "sorgu" => ModelKararTuru.Sorgu,
                "rehber" => ModelKararTuru.Rehber,
                _ => ModelKararTuru.Genel
            };
            HazirSorgu? sorgu = Enum.TryParse<HazirSorgu>(Metin(kok, "sorgu"), true, out var s) && Enum.IsDefined(s) ? s : null;
            return new ModelKarari(tur, Metin(kok, "yanit") ?? string.Empty, sorgu, Metin(kok, "urun"), Sayi(kok, "gun"), Metin(kok, "rehber"));
        }
        catch (JsonException)
        {
            return new ModelKarari(ModelKararTuru.Genel, temiz);
        }
    }

    private static JsonElement? Ozellik(JsonElement kok, string ad)
    {
        foreach (var ozellik in kok.EnumerateObject())
        {
            if (string.Equals(ozellik.Name, ad, StringComparison.OrdinalIgnoreCase))
            {
                return ozellik.Value;
            }
        }
        return null;
    }

    private static string? Metin(JsonElement kok, string ad) =>
        Ozellik(kok, ad) is { ValueKind: JsonValueKind.String } deger && !string.IsNullOrWhiteSpace(deger.GetString())
            ? deger.GetString()!.Trim()
            : null;

    private static int? Sayi(JsonElement kok, string ad) => Ozellik(kok, ad) switch
    {
        { ValueKind: JsonValueKind.Number } deger when deger.TryGetInt32(out var sayi) && sayi > 0 => sayi,
        { ValueKind: JsonValueKind.String } deger when int.TryParse(deger.GetString(), out var sayi) && sayi > 0 => sayi,
        _ => null
    };
}
