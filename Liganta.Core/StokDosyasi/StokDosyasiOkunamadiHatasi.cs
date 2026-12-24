namespace Liganta.Core.StokDosyasi;

public sealed class StokDosyasiOkunamadiHatasi : Exception
{
    public StokDosyasiOkunamadiHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public StokDosyasiOkunamadiHatasi(string mesaj, Exception icHata)
        : base(mesaj, icHata)
    {
    }
}
