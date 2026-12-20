namespace Liganta.Core.Hastalar;

public sealed record KronikBitisSatiri(
    Guid KronikIlacId,
    Guid HastaId,
    string HastaAdi,
    string? Telefon,
    string IlacAdi,
    DateOnly SonAlimTarihi,
    DateOnly TahminiBitis,
    int KalanGun,
    DateOnly? RaporBitisTarihi,
    bool AlinabilirMi)
{
    public KronikBitisDurumu Durum => KalanGun < 0 ? KronikBitisDurumu.Gecikti : KalanGun == 0 ? KronikBitisDurumu.Bugun : KronikBitisDurumu.Yaklasiyor;

    public string DurumMetni => Durum switch
    {
        KronikBitisDurumu.Gecikti => $"{-KalanGun} gün önce bitti",
        KronikBitisDurumu.Bugun => "Bugün bitiyor",
        _ => $"{KalanGun} gün kaldı"
    };
}
