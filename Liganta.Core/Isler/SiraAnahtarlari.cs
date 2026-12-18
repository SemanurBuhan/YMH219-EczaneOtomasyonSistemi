using Liganta.Core.Kimlik;

namespace Liganta.Core.Isler;

public static class SiraAnahtarlari
{
    public const string KullaniciYonetimi = "kimlik:kullanici-yonetimi";

    public static string UrunStogu(Guid urunId) => $"stok:urun:{urunId:N}";

    public const string UrunKartlari = "katalog:urun-kartlari";

    public static string Giris(string kullaniciAdi) => $"kimlik:giris:{Kullanici.KullaniciAdiNormallestir(kullaniciAdi)}";

    public static IReadOnlyCollection<string> UrunStoklari(IEnumerable<Guid> urunIdler) =>
        urunIdler.Distinct().Select(UrunStogu).Order(StringComparer.Ordinal).ToList();
}
