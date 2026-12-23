using Liganta.Core.Its;

namespace Liganta.Data.Its;

public class ItsSimulatorKutusu
{
    public string Gtin { get; private set; }

    public string SeriNo { get; private set; }

    public string PartiNo { get; private set; }

    public DateOnly SonKullanmaTarihi { get; private set; }

    public ItsKutuDurumu Durum { get; private set; }

    protected ItsSimulatorKutusu()
    {
        Gtin = null!;
        SeriNo = null!;
        PartiNo = null!;
    }

    public ItsSimulatorKutusu(ItsKutuKaydi kayit)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        ArgumentException.ThrowIfNullOrWhiteSpace(kayit.Gtin);
        ArgumentException.ThrowIfNullOrWhiteSpace(kayit.SeriNo);
        Gtin = kayit.Gtin;
        SeriNo = kayit.SeriNo;
        PartiNo = kayit.PartiNo;
        SonKullanmaTarihi = kayit.SonKullanmaTarihi;
        Durum = kayit.Durum;
    }
}
