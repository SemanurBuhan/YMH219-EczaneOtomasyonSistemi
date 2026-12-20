using Liganta.Core.Eczane;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class EczaneBilgisiEslemesi : IEntityTypeConfiguration<EczaneBilgisi>
{
    public void Configure(EntityTypeBuilder<EczaneBilgisi> eczane)
    {
        eczane.ToTable("eczane", EslemeSabitleri.KimlikSemasi);

        eczane.HasKey(e => e.Id);
        eczane.Property(e => e.Id).ValueGeneratedNever();

        eczane.Property(e => e.Ad)
            .HasMaxLength(EczaneBilgisi.AdEnFazlaUzunluk)
            .IsRequired();

        eczane.Property(e => e.Il)
            .HasMaxLength(EczaneBilgisi.IlEnFazlaUzunluk)
            .IsRequired();

        eczane.Property(e => e.Ilce)
            .HasMaxLength(EczaneBilgisi.IlceEnFazlaUzunluk)
            .IsRequired();

        eczane.Property(e => e.OlusturmaTarihi).IsRequired();

        eczane.Property(e => e.KronikBitisEsigiGun)
            .HasDefaultValue(EczaneBilgisi.VarsayilanKronikBitisEsigiGun)
            .IsRequired();

        eczane.Ignore(e => e.KonumMetni);
    }
}
