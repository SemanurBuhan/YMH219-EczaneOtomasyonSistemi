using Liganta.Core.Stok;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class KarekodKutuEslemesi : IEntityTypeConfiguration<KarekodKutu>
{
    public void Configure(EntityTypeBuilder<KarekodKutu> kutu)
    {
        kutu.ToTable("karekod_kutulari", EslemeSabitleri.StokSemasi);

        kutu.HasKey(k => k.Id);
        kutu.Property(k => k.Id).ValueGeneratedNever();

        kutu.Property(k => k.Gtin)
            .HasConversion(new Gtin14Donusturucu())
            .HasMaxLength(EslemeSabitleri.BarkodUzunlugu)
            .IsRequired();

        kutu.Property(k => k.SeriNo)
            .HasMaxLength(KarekodKutu.SeriNoEnFazlaUzunluk)
            .IsRequired();

        kutu.Property(k => k.PartiNo)
            .HasMaxLength(KarekodKutu.PartiNoEnFazlaUzunluk)
            .IsRequired();

        kutu.Property(k => k.SonKullanmaTarihi).IsRequired();
        kutu.Property(k => k.StokPartisiId).IsRequired();

        kutu.Property(k => k.Durum)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        kutu.Property(k => k.SonDurumTarihi);

        kutu.Ignore(k => k.StoktaMi);

        kutu.HasOne<StokPartisi>()
            .WithMany()
            .HasForeignKey(k => k.StokPartisiId)
            .OnDelete(DeleteBehavior.Restrict);

        kutu.HasIndex(k => new { k.Gtin, k.SeriNo }).IsUnique();
    }
}
