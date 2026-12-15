namespace Liganta.Core.Stok.Hatalar;

public sealed class MiadiGecmisUrunHatasi : StokHatasi
{
    public DateOnly SonKullanmaTarihi { get; }

    public MiadiGecmisUrunHatasi(DateOnly sonKullanmaTarihi, string? urunAdi = null)
        : base(MesajOlustur(sonKullanmaTarihi, urunAdi))
    {
        SonKullanmaTarihi = sonKullanmaTarihi;
    }

    private static string MesajOlustur(DateOnly sonKullanmaTarihi, string? urunAdi)
    {
        var urun = string.IsNullOrWhiteSpace(urunAdi) ? "Ürünün" : $"{urunAdi.Trim()} ürününün";
        return $"{urun} son kullanma tarihi geçmiş ({sonKullanmaTarihi:dd.MM.yyyy}). Bu ürünle işlem yapılamaz.";
    }
}
