using Liganta.Core.Cariler;
using Liganta.Core.Hastalar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class CariHesapEslemesi : IEntityTypeConfiguration<CariHesap>
{
    public void Configure(EntityTypeBuilder<CariHesap> hesap)
    {
        hesap.ToTable("hesaplar", EslemeSabitleri.CariSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_hesaplar_bakiye_negatif_degil", "bakiye >= 0");
            tablo.HasCheckConstraint("ck_hesaplar_kredi_limiti_negatif_degil", "kredi_limiti >= 0");
            tablo.HasCheckConstraint("ck_hesaplar_hasta_hesabi",
                "(tur = 'Hasta') = (hasta_id IS NOT NULL) AND (tur <> 'Hasta' OR kredi_limiti IS NOT NULL)");
            tablo.HasCheckConstraint("ck_hesaplar_kurum_adi", "(tur = 'Kurum') = (kurum_adi IS NOT NULL)");
        });

        hesap.HasKey(h => h.Id);
        hesap.Property(h => h.Id).ValueGeneratedNever();

        hesap.Property(h => h.Tur)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        hesap.Property(h => h.HastaId);

        hesap.Property(h => h.KurumAdi)
            .HasMaxLength(CariHesap.KurumAdiEnFazlaUzunluk);

        hesap.Property(h => h.Bakiye)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        hesap.Property(h => h.KrediLimiti)
            .HasField("_krediLimiti")
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik);

        hesap.Property(h => h.AcilisZamani).IsRequired();
        hesap.Property(h => h.Aktif).IsRequired();

        hesap.Ignore(h => h.BorcluMu);
        hesap.Ignore(h => h.KalanLimit);

        hesap.HasOne<Hasta>()
            .WithMany()
            .HasForeignKey(h => h.HastaId)
            .OnDelete(DeleteBehavior.Restrict);

        hesap.HasIndex(h => h.HastaId).IsUnique();
        hesap.HasIndex(h => h.Bakiye)
            .HasDatabaseName("ix_hesaplar_borclu_bakiye")
            .HasFilter("bakiye > 0");
    }
}
