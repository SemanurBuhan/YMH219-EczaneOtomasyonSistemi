using Liganta.Core.Cariler;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class CariHareketEslemesi : IEntityTypeConfiguration<CariHareket>
{
    public const string SatisinTekBorcuIndeksi = "ux_hareketler_satis_id_tur";

    private const string SatisaBagliTurler = "'VeresiyeSatis', 'KurumSatisi', 'SatisIadesi'";

    public void Configure(EntityTypeBuilder<CariHareket> hareket)
    {
        hareket.ToTable("hareketler", EslemeSabitleri.CariSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_hareketler_tutar_pozitif", "tutar > 0");
            tablo.HasCheckConstraint("ck_hareketler_satis_bagi", $"(tur IN ({SatisaBagliTurler})) = (satis_id IS NOT NULL)");
        });

        hareket.HasKey(h => h.Id).HasName("pk_hareketler");
        hareket.Property(h => h.Id).ValueGeneratedNever();

        hareket.Property(h => h.CariHesapId).IsRequired();

        hareket.Property(h => h.Tur)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        hareket.Property(h => h.Tutar)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        hareket.Property(h => h.Tarih).IsRequired();
        hareket.Property(h => h.KullaniciId).IsRequired();

        hareket.Property(h => h.Aciklama)
            .HasMaxLength(CariHareket.AciklamaEnFazlaUzunluk);

        hareket.Property(h => h.SatisId);

        hareket.Ignore(h => h.Yon);
        hareket.Ignore(h => h.Borc);
        hareket.Ignore(h => h.Alacak);
        hareket.Ignore(h => h.IsaretliTutar);
        hareket.Ignore(h => h.TurAdi);

        hareket.HasOne<CariHesap>()
            .WithMany()
            .HasForeignKey(h => h.CariHesapId)
            .OnDelete(DeleteBehavior.Restrict);

        hareket.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(h => h.KullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        hareket.HasOne<Satis>()
            .WithMany()
            .HasForeignKey(h => h.SatisId)
            .OnDelete(DeleteBehavior.Restrict);

        hareket.HasIndex(h => new { h.CariHesapId, h.Tarih });
        hareket.HasIndex(h => h.KullaniciId);
        hareket.HasIndex(h => h.SatisId);
        hareket.HasIndex(h => new { h.SatisId, h.Tur }, SatisinTekBorcuIndeksi)
            .HasDatabaseName(SatisinTekBorcuIndeksi)
            .IsUnique()
            .HasFilter("tur IN ('VeresiyeSatis', 'KurumSatisi')");
    }
}
