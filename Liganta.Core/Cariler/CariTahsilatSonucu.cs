using Liganta.Core.Kasalar;

namespace Liganta.Core.Cariler;

public sealed record CariTahsilatSonucu(
    CariHareket CariHareketi,
    KasaHareketi KasaHareketi,
    CariHesapOzeti Hesap,
    string Mesaj);
