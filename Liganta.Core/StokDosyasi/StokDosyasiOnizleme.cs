namespace Liganta.Core.StokDosyasi;

public enum StokSatiriDurumu
{
    YeniUrun = 0,
    YeniStok = 1,
    YalnizcaKart = 2,
    ZatenKayitli = 3
}

public sealed record StokDosyasiOnizlemeSatiri(StokDosyasiSatiri Satir, StokSatiriDurumu Durum, Guid? UrunId);

public sealed record StokDosyasiOnizleme(
    string DosyaAdi,
    IReadOnlyList<TabloSatiri> Tablo,
    IReadOnlyList<StokDosyasiOnizlemeSatiri> Satirlar,
    IReadOnlyList<StokDosyasiHatasi> Hatalar)
{
    public int SatirSayisi => Math.Max(0, Tablo.Count - 1);

    public int HataliSatirSayisi => Hatalar.Select(h => h.SatirNo).Distinct().Count();

    public int YeniUrunSayisi => Satirlar.Where(s => s.UrunId is null).Select(s => s.Satir.Barkod.Gtin14).Distinct().Count();

    public IReadOnlyList<StokDosyasiOnizlemeSatiri> StokEklenecekler =>
        Satirlar.Where(s => s.Durum != StokSatiriDurumu.ZatenKayitli && s.Satir.Miktar > 0).ToList();

    public int KutuSayisi => StokEklenecekler.Sum(s => s.Satir.Miktar);

    public int ZatenKayitliSayisi => Satirlar.Count(s => s.Durum == StokSatiriDurumu.ZatenKayitli);

    public bool YeniKayitVarMi => YeniUrunSayisi > 0 || StokEklenecekler.Count > 0;

    public bool YuklenebilirMi => Hatalar.Count == 0 && YeniKayitVarMi;
}

public sealed record StokDosyasiSonucu(int UrunSayisi, int PartiSayisi, int KutuSayisi, int AtlananSatirSayisi);
