namespace Liganta.Core.Asistan;

public sealed record UyariAciklamaIstegi
{
    public UyariAciklamaIstegi(string baslik, string gerekce, string? kaynak)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baslik);
        Baslik = baslik.Trim();
        Gerekce = (gerekce ?? string.Empty).Trim();
        Kaynak = string.IsNullOrWhiteSpace(kaynak) ? null : kaynak.Trim();
    }

    public string Baslik { get; }

    public string Gerekce { get; }

    public string? Kaynak { get; }

    public string Anahtar => $"{Baslik}|{Gerekce}|{Kaynak}";
}
