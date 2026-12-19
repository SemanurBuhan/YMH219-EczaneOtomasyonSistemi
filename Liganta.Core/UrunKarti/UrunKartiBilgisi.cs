using Liganta.Core.Urunler;

namespace Liganta.Core.UrunKarti;

public sealed class UrunKartiBilgisi
{
    public UrunKartiTuru Tur { get; set; }

    public string? Ad { get; set; }

    public string? BarkodMetni { get; set; }

    public decimal SatisFiyati { get; set; }

    public int KdvOrani { get; set; }

    public int KritikStokSeviyesi { get; set; }

    public string? EtkenMadde { get; set; }

    public string? AtcKodu { get; set; }

    public ReceteTuru ReceteTuru { get; set; } = ReceteTuru.Normal;

    public bool Receteli { get; set; } = true;

    public UrunKategorisi Kategori { get; set; } = UrunKategorisi.Diger;

    public string? Marka { get; set; }

    public uint? Surum { get; set; }

    public bool FiyatUyarisiOnaylandi { get; set; }

    public bool IlacMi => Tur == UrunKartiTuru.Ilac;

    public static UrunKartiTuru TurBul(Urun urun)
    {
        ArgumentNullException.ThrowIfNull(urun);
        return urun is Ilac ? UrunKartiTuru.Ilac : UrunKartiTuru.IlacDisi;
    }

    public static UrunKartiBilgisi UrundenOlustur(Urun urun)
    {
        ArgumentNullException.ThrowIfNull(urun);
        var bilgi = new UrunKartiBilgisi
        {
            Tur = TurBul(urun),
            Ad = urun.Ad,
            BarkodMetni = urun.Barkod.Deger,
            SatisFiyati = urun.SatisFiyati,
            KdvOrani = urun.KdvOrani,
            KritikStokSeviyesi = urun.KritikStokSeviyesi,
            Surum = urun.Surum
        };

        switch (urun)
        {
            case Ilac ilac:
                bilgi.EtkenMadde = ilac.EtkenMadde;
                bilgi.AtcKodu = ilac.AtcKodu;
                bilgi.ReceteTuru = ilac.ReceteTuru;
                bilgi.Receteli = ilac.Receteli;
                break;
            case IlacDisiUrun ilacDisi:
                bilgi.Kategori = ilacDisi.Kategori;
                bilgi.Marka = ilacDisi.Marka;
                bilgi.Receteli = false;
                break;
        }

        return bilgi;
    }
}
