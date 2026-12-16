using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class IlacEslemesi : IEntityTypeConfiguration<Ilac>
{
    public const int AtcKoduUzunlugu = 7;

    public void Configure(EntityTypeBuilder<Ilac> ilac)
    {
        ilac.HasBaseType<Urun>();

        ilac.Property(i => i.EtkenMadde)
            .HasMaxLength(Ilac.EtkenMaddeEnFazlaUzunluk)
            .IsRequired();

        ilac.Property(i => i.AtcKodu)
            .HasMaxLength(AtcKoduUzunlugu);

        ilac.Property(i => i.ReceteTuru)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu);

        ilac.Property(i => i.Receteli);
    }
}
