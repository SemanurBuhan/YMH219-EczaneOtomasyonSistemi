using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class IlacDisiUrunEslemesi : IEntityTypeConfiguration<IlacDisiUrun>
{
    public void Configure(EntityTypeBuilder<IlacDisiUrun> urun)
    {
        urun.HasBaseType<Urun>();

        urun.Property(u => u.Kategori)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu);

        urun.Property(u => u.Marka)
            .HasMaxLength(IlacDisiUrun.MarkaEnFazlaUzunluk);
    }
}
