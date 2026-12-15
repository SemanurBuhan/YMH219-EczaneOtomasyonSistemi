namespace Liganta.Core.Arayuzler;

public sealed record KritikStokBilgisi(Guid UrunId, string UrunAdi, int MevcutMiktar, int KritikStokSeviyesi)
{
    public int Eksik => Math.Max(0, KritikStokSeviyesi - MevcutMiktar);
}
