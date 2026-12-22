using System.Globalization;
using System.Reflection;
using Liganta.Core.Urunler;

namespace Liganta.Data.Demo;

public static class DemoUrunKatalogu
{
    public const string IlacKaynagi = "Liganta.Data.Demo.Kaynaklar.demo-ilaclar.csv";

    public const string IlacDisiKaynagi = "Liganta.Data.Demo.Kaynaklar.demo-ilac-disi.csv";

    private static readonly Lazy<IReadOnlyList<DemoIlacSatiri>> IlacListesi = new(() => Oku(IlacKaynagi, 8, s => new DemoIlacSatiri(
        s[0], s[1], s[2], s[3], Enum.Parse<ReceteTuru>(s[4]), s[5] == "1", s[6] == "1", Tutar(s[7]))));

    private static readonly Lazy<IReadOnlyList<DemoIlacDisiSatiri>> IlacDisiListesi = new(() => Oku(IlacDisiKaynagi, 6, s => new DemoIlacDisiSatiri(
        s[0], s[1], Enum.Parse<UrunKategorisi>(s[2]), s[3], int.Parse(s[4], CultureInfo.InvariantCulture), Tutar(s[5]))));

    public static IReadOnlyList<DemoIlacSatiri> Ilaclar => IlacListesi.Value;

    public static IReadOnlyList<DemoIlacDisiSatiri> IlacDisiUrunler => IlacDisiListesi.Value;

    private static decimal Tutar(string metin) => decimal.Parse(metin, NumberStyles.Number, CultureInfo.InvariantCulture);

    private static IReadOnlyList<T> Oku<T>(string kaynak, int sutunSayisi, Func<string[], T> donustur)
    {
        using var akis = Assembly.GetExecutingAssembly().GetManifestResourceStream(kaynak)
            ?? throw new InvalidOperationException($"Demo ürün listesi bulunamadı: {kaynak}");
        using var okuyucu = new StreamReader(akis);
        var satirlar = new List<T>();
        okuyucu.ReadLine();
        while (okuyucu.ReadLine() is { } satir)
        {
            if (string.IsNullOrWhiteSpace(satir))
            {
                continue;
            }
            var sutunlar = satir.Split(';');
            if (sutunlar.Length != sutunSayisi)
            {
                throw new InvalidOperationException($"Demo ürün listesinde bozuk satır: {satir}");
            }
            satirlar.Add(donustur(sutunlar));
        }
        return satirlar.AsReadOnly();
    }
}

public sealed record DemoIlacSatiri(string Ad, string Barkod, string AtcKodu, string EtkenMadde, ReceteTuru ReceteTuru, bool Receteli, bool TemelIlac, decimal Fiyat);

public sealed record DemoIlacDisiSatiri(string Ad, string Barkod, UrunKategorisi Kategori, string Marka, int KdvOrani, decimal Fiyat);
