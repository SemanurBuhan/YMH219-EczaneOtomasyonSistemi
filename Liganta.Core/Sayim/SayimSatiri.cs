using Liganta.Core.Stok;

namespace Liganta.Core.Sayim;

public sealed class SayimSatiri
{
    private readonly StokSayimi _sayim;

    public Guid UrunId { get; }

    public string UrunAdi { get; }

    public string? Barkod { get; }

    public Guid StokPartisiId { get; }

    public string PartiNo { get; }

    public DateOnly SonKullanmaTarihi { get; }

    public decimal AlisFiyati { get; }

    public int BaslangictakiMiktar { get; }

    public int SistemMiktari { get; private set; }

    public int? SayilanMiktar { get; private set; }

    public DateTime? SayimZamani { get; private set; }

    public bool SayildiMi => SayilanMiktar.HasValue;

    public int Fark => SayilanMiktar is { } sayilan ? sayilan - SistemMiktari : 0;

    public bool FarkVarMi => Fark != 0;

    public decimal TutarFarki => Fark * AlisFiyati;

    internal SayimSatiri(StokSayimi sayim, string urunAdi, string? barkod, StokPartisi parti)
    {
        ArgumentNullException.ThrowIfNull(sayim);
        ArgumentNullException.ThrowIfNull(parti);
        if (string.IsNullOrWhiteSpace(urunAdi))
        {
            throw new ArgumentException("Sayım satırında ürün adı boş olamaz.", nameof(urunAdi));
        }

        _sayim = sayim;
        UrunId = parti.UrunId;
        UrunAdi = urunAdi.Trim();
        Barkod = string.IsNullOrWhiteSpace(barkod) ? null : barkod.Trim();
        StokPartisiId = parti.Id;
        PartiNo = parti.PartiNo;
        SonKullanmaTarihi = parti.SonKullanmaTarihi;
        AlisFiyati = parti.AlisFiyati;
        BaslangictakiMiktar = parti.Miktar;
        SistemMiktari = parti.Miktar;
    }

    public void Say(int sayilanMiktar)
    {
        DegistirilebilirOlmali();
        if (sayilanMiktar < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sayilanMiktar), sayilanMiktar, "Sayılan miktar negatif olamaz.");
        }
        SayilanMiktar = sayilanMiktar;
        SayimZamani = _sayim.SimdiUtc();
    }

    public void SayimiTemizle()
    {
        DegistirilebilirOlmali();
        SayilanMiktar = null;
        SayimZamani = null;
    }

    internal void SayimAnindakiMiktariBelirle(int miktar)
    {
        DegistirilebilirOlmali();
        SistemMiktari = miktar;
    }

    public override string ToString()
    {
        var sayilan = SayilanMiktar?.ToString() ?? "sayılmadı";
        return $"{UrunAdi} / {PartiNo}: sistem {SistemMiktari}, sayılan {sayilan}, fark {Fark}";
    }

    private void DegistirilebilirOlmali()
    {
        if (_sayim.Uygulandi)
        {
            throw new InvalidOperationException("Uygulanmış sayımın satırları değiştirilemez.");
        }
    }
}
