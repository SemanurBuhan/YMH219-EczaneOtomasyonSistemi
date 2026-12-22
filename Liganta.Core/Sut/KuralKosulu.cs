using System.Text.Json;

namespace Liganta.Core.Sut;

public sealed class KuralKosulu
{
    private readonly Dictionary<string, JsonElement> _alanlar;

    private KuralKosulu(Dictionary<string, JsonElement> alanlar)
    {
        _alanlar = alanlar;
    }

    public static KuralKosulu Oku(string kosul)
    {
        try
        {
            using var belge = JsonDocument.Parse(kosul);
            if (belge.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new SutHatasi("Kural koşulu bir JSON nesnesi değil.");
            }
            var alanlar = belge.RootElement.EnumerateObject()
                .ToDictionary(a => a.Name, a => a.Value.Clone(), StringComparer.OrdinalIgnoreCase);
            return new KuralKosulu(alanlar);
        }
        catch (JsonException)
        {
            throw new SutHatasi("Kural koşulu okunamadı (JSON bozuk).");
        }
    }

    public bool VarMi(string ad) => _alanlar.ContainsKey(ad);

    public decimal Sayi(string ad) =>
        SayiVarsa(ad) ?? throw new SutHatasi($"Kural koşulunda \"{ad}\" sayısı yok.");

    public decimal? SayiVarsa(string ad)
    {
        if (!_alanlar.TryGetValue(ad, out var deger))
        {
            return null;
        }
        if (deger.ValueKind != JsonValueKind.Number || !deger.TryGetDecimal(out var sayi))
        {
            throw new SutHatasi($"Kural koşulundaki \"{ad}\" bir sayı olmalı.");
        }
        if (sayi < 0)
        {
            throw new SutHatasi($"Kural koşulundaki \"{ad}\" eksi olamaz.");
        }
        return sayi;
    }

    public int TamSayi(string ad)
    {
        var sayi = Sayi(ad);
        if (sayi != decimal.Truncate(sayi) || sayi > int.MaxValue)
        {
            throw new SutHatasi($"Kural koşulundaki \"{ad}\" tam sayı olmalı.");
        }
        return (int)sayi;
    }

    public string Metin(string ad)
    {
        if (!_alanlar.TryGetValue(ad, out var deger) || deger.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(deger.GetString()))
        {
            throw new SutHatasi($"Kural koşulunda \"{ad}\" yazısı yok.");
        }
        return deger.GetString()!.Trim();
    }

    public string? MetinVarsa(string ad) => VarMi(ad) ? Metin(ad) : null;

    public bool Mantik(string ad, bool varsayilan)
    {
        if (!_alanlar.TryGetValue(ad, out var deger))
        {
            return varsayilan;
        }
        return deger.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new SutHatasi($"Kural koşulundaki \"{ad}\" true ya da false olmalı.")
        };
    }

    public IReadOnlyList<string> Liste(string ad)
    {
        if (!_alanlar.TryGetValue(ad, out var deger))
        {
            return [];
        }
        if (deger.ValueKind != JsonValueKind.Array)
        {
            throw new SutHatasi($"Kural koşulundaki \"{ad}\" bir liste olmalı.");
        }
        return deger.EnumerateArray()
            .Select(e => e.ValueKind == JsonValueKind.String ? e.GetString()?.Trim() : throw new SutHatasi($"\"{ad}\" listesinde yalnızca yazı olmalı."))
            .Where(e => !string.IsNullOrEmpty(e))
            .Select(e => e!)
            .ToList();
    }
}
