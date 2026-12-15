namespace Liganta.Core.Stok.Hatalar;

public sealed class GecersizKarekodHatasi : StokHatasi
{
    public string? HamVeri { get; }

    public GecersizKarekodHatasi(string neden, string? hamVeri = null, Exception? icHata = null)
        : base($"Karekod okunamadı: {neden}", icHata)
    {
        HamVeri = hamVeri;
    }
}
