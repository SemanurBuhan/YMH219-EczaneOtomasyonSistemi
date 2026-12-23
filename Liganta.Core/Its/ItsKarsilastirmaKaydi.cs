namespace Liganta.Core.Its;

public class ItsKarsilastirmaKaydi
{
    public Guid Id { get; private set; }

    public DateTime Zaman { get; private set; }

    public int KutuSayisi { get; private set; }

    public int FarkSayisi { get; private set; }

    public bool Otomatik { get; private set; }

    protected ItsKarsilastirmaKaydi()
    {
    }

    public ItsKarsilastirmaKaydi(DateTime zaman, int kutuSayisi, int farkSayisi, bool otomatik)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(kutuSayisi);
        ArgumentOutOfRangeException.ThrowIfNegative(farkSayisi);
        Id = Guid.NewGuid();
        Zaman = zaman;
        KutuSayisi = kutuSayisi;
        FarkSayisi = farkSayisi;
        Otomatik = otomatik;
    }

    public void FarkGiderildi()
    {
        if (FarkSayisi > 0)
        {
            FarkSayisi--;
        }
    }
}
