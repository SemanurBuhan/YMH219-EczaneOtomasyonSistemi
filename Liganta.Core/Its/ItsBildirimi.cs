using Liganta.Core.Stok;

namespace Liganta.Core.Its;

public class ItsBildirimi
{
    public const int NedenEnFazlaUzunluk = 300;

    public Guid Id { get; private set; }

    public Guid KarekodKutuId { get; private set; }

    public ItsBildirimTuru Tur { get; private set; }

    public ItsBildirimDurumu Durum { get; private set; }

    public string Gtin { get; private set; }

    public string SeriNo { get; private set; }

    public string PartiNo { get; private set; }

    public DateOnly SonKullanmaTarihi { get; private set; }

    public DateTime OlusturmaZamani { get; private set; }

    public DateTime? SonDenemeZamani { get; private set; }

    public int DenemeSayisi { get; private set; }

    public string? SonHata { get; private set; }

    protected ItsBildirimi()
    {
        Gtin = null!;
        SeriNo = null!;
        PartiNo = null!;
    }

    public ItsBildirimi(KarekodKutu kutu, ItsBildirimTuru tur, DateTime zaman)
    {
        ArgumentNullException.ThrowIfNull(kutu);
        if (!Enum.IsDefined(tur))
        {
            throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız İTS bildirimi.");
        }
        Id = Guid.NewGuid();
        KarekodKutuId = kutu.Id;
        Tur = tur;
        Durum = ItsBildirimDurumu.Bekliyor;
        Gtin = kutu.Gtin.Gtin14;
        SeriNo = kutu.SeriNo;
        PartiNo = kutu.PartiNo;
        SonKullanmaTarihi = kutu.SonKullanmaTarihi;
        OlusturmaZamani = zaman;
    }

    public ItsBildirimIstegi Istek => new(Tur, Gtin, SeriNo, PartiNo, SonKullanmaTarihi);

    public void Gonderildi(DateTime zaman) => Isle(ItsBildirimDurumu.Gonderildi, null, zaman);

    public void Reddedildi(string neden, DateTime zaman) => Isle(ItsBildirimDurumu.Reddedildi, neden, zaman);

    public void DenemeBasarisiz(string neden, DateTime zaman) => Isle(ItsBildirimDurumu.Bekliyor, neden, zaman);

    private void Isle(ItsBildirimDurumu durum, string? neden, DateTime zaman)
    {
        if (Durum == ItsBildirimDurumu.Gonderildi)
        {
            throw new InvalidOperationException("Gönderilmiş İTS bildirimi değiştirilemez.");
        }
        Durum = durum;
        SonDenemeZamani = zaman;
        DenemeSayisi++;
        SonHata = neden is { Length: > NedenEnFazlaUzunluk } ? neden[..NedenEnFazlaUzunluk] : neden;
    }
}
