namespace Liganta.Core.Its;

public sealed record ItsKarsilastirmaSonucu(DateTime Zaman, int KutuSayisi, IReadOnlyList<ItsFarki> Farklar);

public sealed record ItsIslemSonucu(bool Tamamlandi, string Mesaj);

public sealed record ItsGonderimSonucu(int Gonderilen, int Reddedilen, string? BaglantiHatasi);
