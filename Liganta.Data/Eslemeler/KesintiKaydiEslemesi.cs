using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class KesintiKaydiEslemesi : IEntityTypeConfiguration<KesintiKaydi>
{
    public void Configure(EntityTypeBuilder<KesintiKaydi> kayit)
    {
        kayit.ToTable("kesinti_kayitlari", EslemeSabitleri.KuralSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_kesinti_kayitlari_tutar_pozitif", "tutar > 0");
        });

        kayit.HasKey(k => k.Id);
        kayit.Property(k => k.Id).ValueGeneratedNever();
        kayit.Property(k => k.ReceteId);
        kayit.Property(k => k.Tarih).IsRequired();

        kayit.Property(k => k.Tutar)
            .HasField("_tutar")
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        kayit.Property(k => k.SgkGerekcesi).HasField("_sgkGerekcesi").HasMaxLength(KesintiKaydi.GerekceEnFazlaUzunluk).IsRequired();
        kayit.Property(k => k.IlgiliSutKuraliId);

        kayit.Property(k => k.ItirazDurumu)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        kayit.Property(k => k.KayitZamani).IsRequired();
        kayit.Property(k => k.KaydedenKullaniciId).IsRequired();

        kayit.HasOne<SutKurali>()
            .WithMany()
            .HasForeignKey(k => k.IlgiliSutKuraliId)
            .OnDelete(DeleteBehavior.Restrict);

        kayit.HasOne<Recete>()
            .WithMany()
            .HasForeignKey(k => k.ReceteId)
            .OnDelete(DeleteBehavior.Restrict);

        kayit.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(k => k.KaydedenKullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        kayit.HasIndex(k => k.ReceteId);
        kayit.HasIndex(k => k.IlgiliSutKuraliId);
        kayit.HasIndex(k => k.KaydedenKullaniciId);
        kayit.HasIndex(k => k.Tarih);
    }
}
