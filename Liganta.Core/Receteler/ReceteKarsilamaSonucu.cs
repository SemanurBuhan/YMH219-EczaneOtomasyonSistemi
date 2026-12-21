namespace Liganta.Core.Receteler;

public sealed record ReceteKarsilamaSonucu(Recete Recete, KatilimPayiHesabi KatilimPayi, string Mesaj)
{
    public bool ProvizyonAlindiMi => Recete.Durum == ReceteDurumu.Karsilandi;

    public bool GidenKutusundaMi => Recete.Durum == ReceteDurumu.GidenKutusunda;

    public bool ReddedildiMi => Recete.Durum == ReceteDurumu.Reddedildi;
}
