namespace Liganta.Core.AnaSayfa;

public sealed record BaslangicDurumu(bool StokVar, bool CalisanVar, bool KasaAcildi, bool SatisVar)
{
    public bool TamamMi => StokVar && CalisanVar && KasaAcildi;
}
