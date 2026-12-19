using Liganta.Core.Satislar;

namespace Liganta.UI.Ekranlar.PerakendeSatis;

public sealed class SepetSatiri
{
    public SepetSatiri(Guid kalemId, string urunAdi, bool karekodluMu, int miktar, decimal birimFiyat, decimal tutar)
    {
        KalemId = kalemId;
        UrunAdi = urunAdi;
        KarekodluMu = karekodluMu;
        Miktar = miktar;
        BirimFiyat = birimFiyat;
        Tutar = tutar;
    }

    public Guid KalemId { get; }

    public string UrunAdi { get; }

    public bool KarekodluMu { get; }

    public int Miktar { get; set; }

    public decimal BirimFiyat { get; }

    public decimal Tutar { get; }

    public string Aciklama => KarekodluMu ? "Karekodlu kutu" : string.Empty;

    public static SepetSatiri Olustur(SatisKalemi kalem)
    {
        ArgumentNullException.ThrowIfNull(kalem);
        return new SepetSatiri(kalem.Id, kalem.UrunAdi, kalem.KarekodluMu, kalem.Miktar, kalem.BirimFiyat, kalem.Tutar);
    }
}
