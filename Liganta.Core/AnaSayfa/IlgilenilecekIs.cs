namespace Liganta.Core.AnaSayfa;

public sealed record IlgilenilecekIs(
    IlgilenilecekIsTuru Tur,
    IsOnemi Onem,
    int Adet,
    string Baslik,
    string Aciklama,
    string BaglantiMetni);
