using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Liganta.Data.Eslemeler;

internal sealed class BarkodDonusturucu : ValueConverter<Barkod, string>
{
    public BarkodDonusturucu()
        : base(barkod => barkod.Deger, deger => new Barkod(deger))
    {
    }
}

internal sealed class Gtin14Donusturucu : ValueConverter<Barkod, string>
{
    public Gtin14Donusturucu()
        : base(barkod => barkod.Gtin14, deger => new Barkod(deger))
    {
    }
}
