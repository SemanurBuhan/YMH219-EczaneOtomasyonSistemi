using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Sms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class SmsMesajiEslemesi : IEntityTypeConfiguration<SmsMesaji>
{
    public void Configure(EntityTypeBuilder<SmsMesaji> mesaj)
    {
        mesaj.ToTable("sms_kuyrugu", EslemeSabitleri.MesajSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_sms_kuyrugu_hata_nedeni", "durum <> 'Hata' OR hata_nedeni IS NOT NULL");
        });

        mesaj.HasKey(m => m.Id);
        mesaj.Property(m => m.Id).ValueGeneratedNever();
        mesaj.Property(m => m.HastaId).IsRequired();
        mesaj.Property(m => m.Telefon).HasMaxLength(TelefonNumarasi.Uzunluk).IsRequired();

        mesaj.Property(m => m.Sablon)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        mesaj.Property(m => m.Metin).HasMaxLength(SmsSablonlari.EnFazlaUzunluk).IsRequired();

        mesaj.Property(m => m.Durum)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        mesaj.Property(m => m.OlusturmaZamani).IsRequired();
        mesaj.Property(m => m.GonderimZamani);
        mesaj.Property(m => m.HataNedeni).HasMaxLength(SmsMesaji.HataNedeniEnFazlaUzunluk);
        mesaj.Property(m => m.GonderenKullaniciId);

        mesaj.HasOne<Hasta>()
            .WithMany()
            .HasForeignKey(m => m.HastaId)
            .OnDelete(DeleteBehavior.Restrict);

        mesaj.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(m => m.GonderenKullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        mesaj.HasIndex(m => m.HastaId);
        mesaj.HasIndex(m => m.GonderenKullaniciId);
        mesaj.HasIndex(m => m.OlusturmaZamani);
    }
}
