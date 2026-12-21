namespace Liganta.Core.GidenKutusu;

public sealed record GidenKutusuGonderimSonucu(int Gonderilen, int Reddedilen, int Bekleyen, string? BaglantiHatasi, bool BaskaGonderimSuruyordu = false)
{
    public bool BaglantiVarMi => BaglantiHatasi is null;

    public string Ozet => BaskaGonderimSuruyordu
        ? "Giden kutusu zaten gönderiliyor; birazdan tekrar bakın."
        : BaglantiHatasi is not null
            ? $"MEDULA'ya ulaşılamıyor. Giden kutusunda {Bekleyen} reçete bekliyor; bilgiler kaybolmaz, bağlantı dönünce sırayla gönderilir."
            : Bekleyen == 0 && Gonderilen == 0 && Reddedilen == 0
                ? "Giden kutusu boş."
                : $"{Gonderilen} reçete gönderildi, {Reddedilen} reçete reddedildi, {Bekleyen} reçete bekliyor.";
}
