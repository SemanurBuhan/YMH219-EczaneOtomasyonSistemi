namespace Liganta.Core.Stok.Hatalar;

public sealed class YetersizStokHatasi : StokHatasi
{
    public int IstenenAdet { get; }

    public int MevcutAdet { get; }

    public YetersizStokHatasi(int istenenAdet, int mevcutAdet, string? urunAdi = null)
        : base(MesajOlustur(istenenAdet, mevcutAdet, urunAdi))
    {
        IstenenAdet = istenenAdet;
        MevcutAdet = mevcutAdet;
    }

    private static string MesajOlustur(int istenenAdet, int mevcutAdet, string? urunAdi)
    {
        var urun = string.IsNullOrWhiteSpace(urunAdi) ? "Ürün" : urunAdi.Trim();
        return $"{urun} için yeterli stok yok. İstenen: {istenenAdet} adet, mevcut: {mevcutAdet} adet.";
    }
}
