using System.Globalization;
using Bogus;
using Liganta.Core.StokDosyasi;
using Liganta.Core.Urunler;

namespace Liganta.Data.Demo;

public static class OrnekStokDosyasi
{
    public const int UrunSayisi = 1200;

    private const int Tohum = 24122026;
    private const string SeriKarakterleri = "ABCDEFGHJKLMNPQRSTUVWXYZ0123456789";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly DateOnly IlkMiat = new(2028, 1, 1);

    public static IEnumerable<IReadOnlyList<string>> Satirlar()
    {
        yield return StokDosyasiSutunlari.Hepsi;
        var zar = new Randomizer(Tohum);
        foreach (var ilac in DemoUrunKatalogu.Ilaclar)
        {
            var miktar = DemoStokPlani.PahaliMi(ilac.Fiyat) ? 1 : ilac.Fiyat > DemoStokPlani.SeyrekSatisSiniri ? zar.Int(1, 3) : zar.Int(2, 6);
            var seriler = Enumerable.Range(0, miktar).Select(_ => zar.String2(12, SeriKarakterleri));
            yield return Satir(ilac.Barkod, ilac.Ad, "İlaç", ilac.EtkenMadde, ilac.AtcKodu, ReceteTuruAdi(ilac.ReceteTuru), ilac.Receteli ? "Evet" : "Hayır",
                string.Empty, string.Empty, ilac.Fiyat, 10, miktar, zar, string.Join(' ', seriler));
        }
        foreach (var urun in DemoUrunKatalogu.IlacDisiUrunler)
        {
            yield return Satir(urun.Barkod, urun.Ad, "İlaç dışı", string.Empty, string.Empty, string.Empty, "Hayır",
                KategoriAdi(urun.Kategori), urun.Marka, urun.Fiyat, urun.KdvOrani, zar.Int(3, 12), zar, string.Empty);
        }
    }

    private static string[] Satir(string barkod, string ad, string tur, string etkenMadde, string atc, string receteTuru, string receteli,
        string kategori, string marka, decimal fiyat, int kdv, int miktar, Randomizer zar, string seriler)
    {
        var ay = IlkMiat.AddMonths(zar.Int(0, 23));
        var miat = new DateOnly(ay.Year, ay.Month, DateTime.DaysInMonth(ay.Year, ay.Month));
        var alis = Para.Kurusa(fiyat * zar.Decimal(0.68m, 0.85m));
        return
        [
            barkod, ad, tur, etkenMadde, atc, receteTuru, receteli, kategori, marka, Tutar(fiyat), kdv.ToString(Turkce), DemoStokPlani.EnAzKritikStok(fiyat).ToString(Turkce),
            miktar.ToString(Turkce), zar.String2(7, SeriKarakterleri), miat.ToString("dd.MM.yyyy", Turkce), Tutar(alis), seriler
        ];
    }

    private static string Tutar(decimal tutar) => tutar.ToString("0.00", Turkce);

    private static string ReceteTuruAdi(ReceteTuru tur) => tur switch
    {
        ReceteTuru.Kirmizi => "Kırmızı",
        ReceteTuru.Yesil => "Yeşil",
        ReceteTuru.Mor => "Mor",
        ReceteTuru.Turuncu => "Turuncu",
        _ => "Normal"
    };

    private static string KategoriAdi(UrunKategorisi kategori) => kategori switch
    {
        UrunKategorisi.Dermokozmetik => "Dermokozmetik",
        UrunKategorisi.MedikalMalzeme => "Medikal malzeme",
        UrunKategorisi.BesinTakviyesi => "Besin takviyesi",
        UrunKategorisi.BebekUrunu => "Bebek ürünü",
        _ => "Diğer"
    };
}
