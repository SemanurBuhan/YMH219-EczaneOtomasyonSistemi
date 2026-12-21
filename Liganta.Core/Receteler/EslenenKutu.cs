namespace Liganta.Core.Receteler;

public class EslenenKutu
{
    public const int HamKarekodEnFazlaUzunluk = 200;

    public Guid Id { get; private set; }

    public Guid ReceteKalemiId { get; private set; }

    public Guid UrunId { get; private set; }

    public Guid KarekodKutuId { get; private set; }

    public string UrunAdi { get; private set; }

    public string HamKarekod { get; private set; }

    public decimal BirimFiyat { get; private set; }

    public DateTime EslemeZamani { get; private set; }

    protected EslenenKutu()
    {
        UrunAdi = null!;
        HamKarekod = null!;
    }

    internal EslenenKutu(Guid receteKalemiId, Guid urunId, Guid karekodKutuId, string urunAdi, string hamKarekod, decimal birimFiyat, DateTime eslemeZamani)
    {
        if (urunId == Guid.Empty || karekodKutuId == Guid.Empty)
        {
            throw new ReceteHatasi("Eşlenen kutunun ürünü ve karekod kaydı belli olmalı.");
        }
        if (birimFiyat < 0)
        {
            throw new ReceteHatasi("Kutu fiyatı eksi olamaz.");
        }
        Id = Guid.NewGuid();
        ReceteKalemiId = receteKalemiId;
        UrunId = urunId;
        KarekodKutuId = karekodKutuId;
        UrunAdi = Rapor.Zorunlu(urunAdi, 200, "Ürün adı");
        HamKarekod = Rapor.Zorunlu(hamKarekod, HamKarekodEnFazlaUzunluk, "Karekod");
        BirimFiyat = decimal.Round(birimFiyat, 2, MidpointRounding.AwayFromZero);
        EslemeZamani = eslemeZamani;
    }
}
