namespace Liganta.Core.AnaSayfa;

public enum BaslangicAdimiTuru
{
    StokYukle = 0,
    CalisanEkle = 1,
    KasaAc = 2
}

public sealed record BaslangicAdimi(BaslangicAdimiTuru Tur, bool Tamam, string Baslik, string Aciklama, string BaglantiMetni);
