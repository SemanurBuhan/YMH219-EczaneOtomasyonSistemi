namespace Liganta.Core.Asistan;

public sealed record UrunStokSatiri(string Ad, int Kutu, int KritikSeviye)
{
    public bool KritikMi => KritikSeviye > 0 && Kutu < KritikSeviye;

    public bool TukendiMi => Kutu <= 0;
}

public sealed record MiadSatiri(string Ad, int Kutu, DateOnly SonKullanma);

public sealed record SatisToplami(int SatisSayisi, decimal Ciro);

public sealed record CokSatanSatiri(string Ad, int Adet);

public sealed record ReceteSayilari(int Karsilanan, int GidenKutusunda, int Reddedilen)
{
    public int Toplam => Karsilanan + GidenKutusunda + Reddedilen;
}

public sealed record VeresiyeToplami(int BorcluHesap, decimal ToplamBorc);
